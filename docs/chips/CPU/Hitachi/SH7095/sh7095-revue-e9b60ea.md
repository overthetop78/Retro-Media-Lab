# **SH7095 — Audit du commit&#x20;**`e9b60ea`

[Consulter le commit GitHub](https://github.com/overthetop78/Retro-Media-Lab/commit/e9b60ea93bb124044eb25ce9aa5baad16d0b28e3?utm_source=chatgpt.com)

Les six optimisations précédemment demandées sont présentes. En revanche, le rapport précise qu'elles n'ont pas encore fait l'objet de la validation fonctionnelle finale ni des mesures intrinsèques avant/après.

## **1. Analyse du profilage**

### **Performances sur Space Harrier**

| Configuration        | FPS sous profilage |
| -------------------- | ------------------ |
| Debug interpréteur   | 16,159             |
| Debug dynarec        | 11,314             |
| Release interpréteur | 83,845             |
| Release dynarec      | 47,965             |

Le dynarec est moins rapide de **30 % en Debug et 42,8 % en Release** dans ces captures. Ces résultats concernent la machine complète, avec également le changement de moteur 68000, et pas uniquement le SH7095.

### **Fonctions SH7095 les plus coûteuses**

Temps CPU propre estimé par AMD uProf en Debug dynarec, sur 600 images :

| Fonction                       | Total        | Par image    |
| ------------------------------ | ------------ | ------------ |
| `AdvanceCycles`                | 1 824 ms     | 3,040 ms     |
| `SynchronizePeripherals`       | 1 020 ms     | 1,700 ms     |
| `AdvanceFreeRunningTimerSteps` | 894 ms       | 1,490 ms     |
| `NextFreeRunningTimerEvent`    | 689 ms       | 1,148 ms     |
| `AdvanceDma`                   | 668 ms       | 1,113 ms     |
| `SchedulePeripheralEvent`      | 621 ms       | 1,035 ms     |
| **Total**                      | **5 716 ms** | **9,527 ms** |

Ces six fonctions représentent le principal chantier d'optimisation identifié pour la puce.

Le problème n'est plus principalement le coût arithmétique des compteurs. C'est la fréquence des synchronisations, des recalculs d'échéances et des appels aux périphériques, notamment lorsqu'ils n'ont rien à faire.

## **2. DMA — Éliminer le passage dans la machine d'état inactive**

**Fichier :** `Services/DMAC/Sh7095.DMAC.Timing.cs`

`AdvanceDma()` entre systématiquement dans un bloc `try/finally`, active `_inDma`, entre dans une boucle et un switch, avant de déterminer qu'aucun transfert n'est nécessaire.

Il faut sortir avant tout cela.

Remplacer :

```
private void AdvanceDma()
{
    if (_inDma) return;
```

Par :

```
private void AdvanceDma()
{
    if (_inDma)
        return;

    if (_dmaTransaction.Phase == Sh7095DmaPhase.Idle &&
        !DmaReady())
    {
        _dmaBurstOwned = false;
        return;
    }
```

Conserver le reste de la méthode.

Pour permettre au JIT d'intégrer cette garde dans l'appelant, séparer ensuite le chemin actif dans une méthode `AdvanceDmaCore()`, contenant la machine d'état existante.

```
[System.Runtime.CompilerServices.MethodImpl(
    System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
private void AdvanceDma()
{
    if (_inDma)
        return;

    if (_dmaTransaction.Phase == Sh7095DmaPhase.Idle &&
        !DmaReady())
    {
        _dmaBurstOwned = false;
        return;
    }

    AdvanceDmaCore();
}
```

Aucune modification de la logique des transferts actifs.

## **3. AdvanceCycles — Séparer le chemin sans événement**

**Fichier :** `Services/Timing/Sh7095.Timing.cs`

C'est la fonction la plus coûteuse identifiée par AMD.

Le parcours courant contient une boucle, des contrôles DMA, des vérifications de génération et un `try/finally`, même si la majorité des appels ne franchissent aucune échéance.

Renommer la méthode actuelle `AdvanceCycles()` en `AdvanceCyclesCore()` et retirer ses deux validations initiales, qui seront effectuées dans le nouveau point d'entrée.

Ajouter :

```
[System.Runtime.CompilerServices.MethodImpl(
    System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
public void AdvanceCycles(int cycles)
{
    if (cycles < 0)
        throw new ArgumentOutOfRangeException(nameof(cycles));

    if (_inDackSignal || _fallingClockEdge)
        throw new InvalidOperationException(
            "A DACK signal callback cannot recursively advance the clock.");

    ulong end = Ticks + (uint)cycles;

    if (_nextPeripheralEvent > end &&
        (_dackReleaseAt == 0 ||
         _dackReleaseAt > end ||
         DackChanged is null))
    {
        Ticks = end;
        _elapsedClocks += (uint)cycles;

        _external.AdvanceCycles(cycles);
        return;
    }

    AdvanceCyclesCore(cycles);
}
```

Le chemin lent conserve intégralement les frontières DMA, DACK, resets, restaurations et événements.

Cette séparation permet au JIT de traiter le chemin ordinaire indépendamment du moteur complexe.

## **4. FRT — Ne plus programmer les événements sans effet observable**

**Fichier :** `Services/FRT/Sh7095.FRT.Timing.cs`

Le regroupement des événements FRT existe déjà, mais présente deux limitations :

- Il dépend de `UseCoalescedLatchedTimerEvents`.
- Il exige que les trois flags soient simultanément positionnés.

Or, chaque événement peut être ignoré indépendamment lorsque son flag est déjà mémorisé et que la sortie correspondante ne change plus.

Remplacer `NextFreeRunningTimerEvent()` par :

```
[System.Runtime.CompilerServices.MethodImpl(
    System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
private ulong NextFreeRunningTimerEvent(ulong next)
{
    if (TimerModuleStopped)
        return next;

    int select = _io[C.FrtControlRegister] & 3;

    if (select == 3)
        return next;

    int shift = 3 + (select << 1);

    int counter = (_io[0x12] << 8) | _io[0x13];

    int a = (_ocra - counter) & 65535;
    int b = (_ocrb - counter) & 65535;

    if (a == 0) a = 65536;
    if (b == 0) b = 65536;

    int overflow = 65536 - counter;

    if (_useCoalescedLatchedTimerEvents)
    {
        byte flags = _io[0x11];
        byte outputs = _io[0x17];

        bool clearOnA =
            (flags & 1) != 0 && _ocra != 0;

        bool needA =
            (flags & 8) == 0 ||
            _timerOutputA != ((outputs & 2) != 0);

        bool needB =
            (flags & 4) == 0 ||
            _timerOutputB != ((outputs & 1) != 0);

        bool needOverflow = (flags & 2) == 0;

        // A peut rester nécessaire pour calculer
        // correctement une future échéance B ou OVF.
        if (clearOnA)
        {
            if (!needA && !needB && !needOverflow)
            {
                return Math.Min(
                    next,
                    Ticks + (ulong)(
                        (65536 << shift) - _frtRemainder));
            }
        }
        else
        {
            if (!needA) a = 65536;
            if (!needB) b = 65536;
            if (!needOverflow) overflow = 65536;
        }
    }

    int steps = Math.Min(overflow, Math.Min(a, b));

    return Math.Min(
        next,
        Ticks + (ulong)((steps << shift) - _frtRemainder));
}
```

Cette version conserve un comportement conservateur lorsque le compteur est réinitialisé par OCRA, mais réduit les réveils inutiles dans les autres cas.

Il faut ensuite comparer les résultats avec le regroupement activé et désactivé avant d'en faire le comportement par défaut.

## **5. FRT — Chemin rapide lorsque les flags sont déjà mémorisés**

**Fichier :** `Services/FRT/Sh7095.FRT.Timing.cs`

Dans `AdvanceFreeRunningTimerSteps()`, lorsque les trois flags sont déjà positionnés, que les sorties ne changent plus et que le clear-on-compare est désactivé, aucune comparaison n'est nécessaire.

Ajouter immédiatement après la lecture de `counter` :

```
byte flags = _io[0x11];

if ((flags & 0x0f) == 0x0e)
{
    byte outputs = _io[0x17];

    if (_timerOutputA == ((outputs & 2) != 0) &&
        _timerOutputB == ((outputs & 1) != 0))
    {
        counter += steps;

        _io[0x12] = (byte)(counter >> 8);
        _io[0x13] = (byte)counter;

        return;
    }
}
```

Le débordement naturel sur 16 bits est conservé.

Aucun calcul de distance, aucune publication de sortie et aucun callback ne sont nécessaires dans ce cas.

## **6. SynchronizePeripherals — Éviter les appels aux unités inactives**

**Fichier :** `Services/Timing/Sh7095.Timing.Synchronize.cs`

Le scheduler appelle actuellement toutes les unités lors de chaque synchronisation.

Les gardes existent généralement dans les méthodes appelées, mais leur déplacement dans l'appelant permet d'éviter certains appels, notamment en Debug.

Remplacer :

```
AdvanceDivision();
AdvanceRefreshTimer(cycles);
AdvanceFreeRunningTimer(cycles);
```

Par :

```
if (_divisionCompletesAt != 0 &&
    _divisionCompletesAt <= Ticks)
{
    AdvanceDivision();
}

if ((_io[0x1f3] & 0x38) != 0)
    AdvanceRefreshTimer(cycles);

if (cycles != 0)
    AdvanceFreeRunningTimer(cycles);
```

Remplacer également :

```
CompleteSerialTransmission();
```

Par :

```
if ((_serialReady |
     _serialRxSample |
     _serialNextClock) != 0)
{
    CompleteSerialTransmission();
}
```

Et :

```
AdvancePhysicalBus();
```

Par :

```
if (_physicalBus is not null)
    AdvancePhysicalBus();
```

Conserver les protections `_signalGeneration` entre les unités.

L'objectif est de réduire le coût de la synchronisation sans modifier l'ordre des événements.

## **7. SchedulePeripheralEvent — Éviter la consultation des unités inactives**

**Fichier :** `Services/Timing/Sh7095.Timing.Event.cs`

Remplacer la partie normale du scheduler, après les traitements standby et watchdog, par :

```
ulong next = ulong.MaxValue;

next = NextFreeRunningTimerEvent(next);

if ((_io[0x80] & 0x20) != 0 ||
    _watchdogReleaseAt != 0)
{
    next = NextWatchdogEvent(next);
}

if ((_io[0x1f3] & 0x38) != 0)
    next = NextRefreshEvent(next);

if ((_serialReady |
     _serialRxSample |
     _serialNextClock) != 0)
{
    next = NextSerialEvent(next);
}

if (_divisionCompletesAt != 0)
    next = Math.Min(next, _divisionCompletesAt);

if (_physicalBus is not null)
    next = NextPhysicalBusEvent(next);

_nextNonDmaEvent = next;

_nextPeripheralEvent = NextDmaEvent(next);
```

Ne pas introduire de file de priorité, de dictionnaire, de délégués ou d'objets représentant les événements. Le SH7095 possède suffisamment peu d'unités pour qu'un calcul direct reste adapté.

## **8. Mesures nécessaires**

Pour identifier les gains architecturaux, relever temporairement les nombres réels d'appels suivants, séparément du profilage temporel :

| Compteur                                 |
| ---------------------------------------- |
| `AdvanceCycles`                          |
| `AdvanceCyclesCore`                      |
| `SynchronizePeripherals`                 |
| `SchedulePeripheralEvent`                |
| `AdvanceFreeRunningTimerSteps`           |
| `NextFreeRunningTimerEvent`              |
| `AdvanceDmaCore`                         |
| Événements FRT effectivement observables |

Effectuer une comparaison avant/après sur les quatre configurations, avec les mêmes 600 images de Space Harrier.

Le temps propre doit être comparé en millisecondes, en plus des FPS. Pour les benchmarks hors profilage, utiliser une chauffe suffisante pour ne pas inclure les compilations tierées du CLR dans les résultats.

## **9. Conclusion**

Les optimisations doivent désormais cibler essentiellement :

- La fréquence des réveils FRT.
- Le coût du scheduler.
- Les synchronisations inutiles.
- L'entrée dans les moteurs DMA inactifs.

Ces fonctions représentent environ **9,53 ms de temps CPU propre estimé par image en Debug dynarec**. C'est un potentiel d'optimisation bien plus intéressant que les précédentes modifications de quelques nanosecondes sur les registres DIVU.

Les propositions sont fondées sur le code du commit et son rapport de profilage, mais restent non compilées et non mesurées. Aucun gain chiffré supplémentaire ne peut encore être garanti.
## Exécution — actions concrètes dans l’ordre

- [x] Référence avant modification
  - [x] Créer `artifacts/sh7095-review-e9b60ea/game/Game.csproj` et `game/Program.cs` : banc Space Harrier commun, scène/sauvegarde précédente, libération en finally, chauffe sans JIT tieré, 600 images, empreintes et compteurs séparés.
  - [x] Créer `artifacts/sh7095-review-e9b60ea/before-Debug/` et `before-Release/` : copies du banc et des assemblies e9b60ea compilées avant les changements.
- [x] 2 — DMA inactif
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH7095/Services/DMAC/Sh7095.DMAC.Timing.cs` : garde inline et extraction exacte de la machine d’état dans AdvanceDmaCore, transferts actifs inchangés.
- [x] 3 — Progression sans événement
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH7095/Services/Timing/Sh7095.Timing.cs` : point d’entrée inline et ancien moteur dans AdvanceCyclesCore, protections conservées.
- [x] 4 — Échéances FRT
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH7095/Services/FRT/Sh7095.FRT.Timing.cs` : programmation indépendante des événements non observables suivant le code fourni ; conserver le réglage activable et son défaut actuel jusqu’aux comparaisons.
- [x] 5 — FRT mémorisé
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH7095/Services/FRT/Sh7095.FRT.Timing.cs` : chemin direct si les trois flags et les sorties sont stables, sans clear-on-compare.
- [x] 6 — Unités inactives
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH7095/Services/Timing/Sh7095.Timing.Synchronize.cs` : gardes DIVU, BSC, FRT, SCI et bus physique ; conserver l’ordre et les protections de génération.
- [x] 7 — Scheduler
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH7095/Services/Timing/Sh7095.Timing.Event.cs` : ne consulter que les unités actives suivant le code fourni, sans nouvelle structure d’événements.
- [x] 8 — Validation et mesures finales groupées
  - [x] Modifier les seuls fichiers de tests SH7095 existants nécessaires : équivalence FRT regroupé/non regroupé, sorties et clear-on-compare, échéances et transitions ; consigner les résultats ciblés Debug/Release dans ce document.
  - [x] Créer les copies du banc après modification dans `artifacts/sh7095-review-e9b60ea/after-Debug/` et `after-Release/` ; écrire les relevés des quatre modes avant/après, 600 images, FRT regroupé activé/désactivé, et les empreintes dans `results/` et ce document.
  - [x] Créer `artifacts/sh7095-review-e9b60ea/instrumentation/` : instruments temporaires sur copies d’assemblies uniquement, pour compter les huit points demandés ; écrire les comptages séparés des mesures temporelles dans `results/` et ce document.
  - [x] Créer le script temporaire `artifacts/sh7095-review-e9b60ea/game/Profile.ps1` et les profils temporels avant/après dans `artifacts/sh7095-review-e9b60ea/profiles/` ; conserver les métadonnées JIT dès le lancement et exclure la chauffe lors de l’analyse ; écrire les temps propres en ms et leurs limites dans ce document.
- [x] Activation par défaut autorisée après validation complète
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH7095/Services/FRT/Sh7095.FRT.Timing.cs` : initialiser le regroupement à true uniquement si les quatre comparaisons confirment gain et fidélité ; conserver la propriété de désactivation.
  - [x] Modifier les comparaisons existantes dans `tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/SH7095/Sh7095.Tests.FRT.cs` pour sélectionner explicitement leur référence non regroupée et vérifier le nouveau défaut ; consigner la validation ciblée Debug/Release après ce changement.
- [x] Clôture
  - [x] Supprimer `artifacts/sh7095-review-e9b60ea/game/`, `instrumentation/`, copies de bancs/assemblies et autres sources/bin/obj temporaires après exploitation ; conserver checkpoint, résultats, traces utiles et journaux.
  - [x] Modifier ce document avec le bilan des changements conservés/retirés, performances, fidélité et limites réellement constatées, puis vérifier le diff final.


Validation ciblée : 779/779 Debug et 779/779 Release. Huit cas ajoutés dans le fichier FRT existant pour flags partiels, sorties et clear-on-compare ; les contrôles DMA, DACK, resets/restaurations, SCI/BSC/UBC et invalidations existants restent réussis.






## Résultats — validation et mesures hors profilage

### Protocole commun

Référence : e9b60ea. Chaque exécution possède son processus et sa machine, libérés en finally. Space Harrier (USA), checkpoint commun conservé dans `artifacts/sh7095-review-5f02770/game.state`, mêmes entrées sans boutons. Chauffe de 120 images, rechargement du checkpoint, 30 images de chauffe puis les mêmes 600 images mesurées. `DOTNET_TieredCompilation=0` et `DOTNET_TieredPGO=0` éliminent les compilations tierées.

Pour chaque configuration : avant/off → après/off → après/on → après/on → après/off → avant/off. Deux passages par variante, 24 passages au total. Les moyennes ci-dessous sont celles des deux passages ; les minimum et maximum sont conservés dans le CSV. Chaque passage conserve également les 30 fenêtres de 20 images. Le banc calcule les empreintes des flux complets ; leur coût est identique dans les variantes.

Ces valeurs ne sont pas directement comparables aux anciens FPS sous profilage : collecte désactivée ici, JIT tieré/PGO désactivés et empreinte de chacune des 600 images, au lieu de la seule dernière image.

### Débit avant/après

| Build / CPU | Avant, FPS min–moy–max | Après FRT off, FPS min–moy–max | Après FRT on, FPS min–moy–max | Gain off / on |
|---|---:|---:|---:|---:|
| Debug / interpreter | 11.303 / 11.672 / 12.041 | 12.832 / 12.906 / 12.979 | 17.635 / 17.896 / 18.157 | +10.57 % / +53.32 % |
| Debug / native | 9.891 / 10.040 / 10.189 | 10.600 / 10.615 / 10.630 | 13.147 / 13.218 / 13.288 | +5.73 % / +31.65 % |
| Release / interpreter | 59.129 / 60.726 / 62.323 | 64.081 / 65.608 / 67.135 | 92.414 / 92.986 / 93.557 | +8.04 % / +53.12 % |
| Release / native | 36.974 / 37.424 / 37.874 | 39.232 / 39.436 / 39.640 | 47.795 / 48.201 / 48.606 | +5.38 % / +28.80 % |

### Temps CPU de la machine entière, hors profilage

Ces valeurs proviennent de Process.TotalProcessorTime, sur les mêmes 600 images ; elles incluent le coût du banc commun. Ce ne sont pas des temps propres de fonction.

| Build / CPU | Avant | Après off | Après on |
|---|---:|---:|---:|
| Debug / interpreter | 50523.44 ms | 45734.38 ms | 33218.75 ms |
| Debug / native | 58875.00 ms | 55601.56 ms | 44609.38 ms |
| Release / interpreter | 9718.75 ms | 8968.75 ms | 6367.19 ms |
| Release / native | 15593.75 ms | 14953.12 ms | 12257.81 ms |

### Contrôles fonctionnels réellement exécutés

- 779/779 tests ciblés Debug, 779/779 Release : SH7095, 32X et raccordements concernés du bus/cache/dynarec ; aucun build général des 24 modules.
- Huit scénarios ajoutés au fichier FRT existant : flags partiellement mémorisés, clear-on-compare activé/désactivé, transitions de sortie avec horodatages et état sérialisé identique entre regroupement on/off. Les cas existants couvrent également DMA/DACK, BSC/SCI/WDT, resets/restaurations, UBC et invalidations.
- Les 24 passages ont une empreinte identique pour tout le flux des 600 images : `6636E10A268D795A1CE4F797B2A5548841FEC92B84D537E4CD77467573E5660C`.
- État final identique : `6914EDE9975E0BD9AA78510DC5F5E57CB02C50BAB3413C02E82090F9AFE1F434`. Ticks maître : 470859556 ; esclave : 470859552, identiques avant/après pour chaque CPU.
- Le flux PCM complet est comparé ici, pas seulement le dernier tampon : `C7B82D265703EB11DCAC479A2326B613EACE64A5C700B05164F3778A00F34295`. Tous ses échantillons sont nuls dans ce banc : cela vérifie son identité mais ne constitue pas une validation sonore non silencieuse. Aucun chantier audio ajouté.

### Comptages séparés des temps

Les huit exécutions instrumentées (avant/off et après/on, dans les quatre configurations) donnent exactement les mêmes nombres pour une variante donnée. Les copies Mono.Cecil ajoutent uniquement des compteurs aux assemblies temporaires ; aucune instrumentation n’est conservée dans la production. Les performances de ces copies ne sont pas utilisées. Les empreintes des flux et des états sont identiques à celles du banc sans instrumentation. Les compteurs cumulent les deux SH7095.

| Compteur / chemin | Avant | Après | Écart |
|---|---:|---:|---:|
| AdvanceCycles | 61,837,663 | 35,493,144 | -42.60 % |
| AdvanceCyclesCore | 61,837,663 | 21,697,263 | -64.91 % |
| SynchronizePeripherals | 57,924,043 | 29,279,073 | -49.45 % |
| SchedulePeripheralEvent | 58,037,037 | 29,438,963 | -49.28 % |
| AdvanceFreeRunningTimerSteps | 57,602,572 | 29,231,155 | -49.25 % |
| NextFreeRunningTimerEvent | 58,037,037 | 29,438,963 | -49.28 % |
| AdvanceDmaCore | 57,876,122 | 0 | -100.00 % |
| ObservableFrt | 160,516 | 160,516 | +0.00 % |

Avant extraction, le compteur Core désigne l’ancien corps monolithique : AdvanceCycles pour AdvanceCyclesCore ; entrée réelle dans le try de AdvanceDma pour AdvanceDmaCore. Il ne prétend pas qu’une méthode nommée Core existait auparavant. Après extraction, il compte les appels aux méthodes Core.

Les événements FRT observables comptent les captures d’entrée et les nouvelles transitions de flag ou de sortie des comparaisons A/B et du débordement ; une comparaison qui change à la fois son flag et sa sortie compte une seule fois. Les 160 516 événements sont conservés dans les quatre configurations. Aucun transfert DMA SH7095 actif n’a lieu dans cette scène ; sa correction fonctionnelle est couverte par les tests DMA, et aucun gain sur DMA actif n’est déduit de ces FPS.

Les détails de tous les passages sont dans `artifacts/sh7095-review-e9b60ea/results/` : `fps-*.json`, `fps-summary.csv/json`, `counts-*.json`, `counts-summary.csv/json`.

## Temps CPU propres — AMD uProf TBP

Collecte active dès le lancement pour conserver les informations JIT ; analyse limitée aux bornes QPC des mêmes 600 images après chauffe. Le début de session AMD et les horodatages du banc utilisent le compteur monotone Windows en nanosecondes : `--time-filter (beginNs-sessionStart)/1e9:(endNs-sessionStart)/1e9`. Chaque rapport conserve cette commande. Aucun compteur matériel PMC ni réglage Hyper-V modifié.

Un passage temporel par variante, séparé des deux passages FPS et du passage de comptage. Résolution nominale : 1 ms. Les fichiers JNC sont générés pendant la conversion ; le contrôle a été corrigé pour intervenir après celle-ci, en réutilisant la capture existante. Les huit rapports contiennent les noms .NET.

`n/i` signifie non isolé dans les échantillons, notamment pour une méthode inlinée ; ce n’est pas une preuve de coût nul. `—` : méthode Core absente de la référence. `0 appel` : moteur actif non exécuté dans cette scène, confirmé par le comptage. Les gains de l’ensemble proviennent du banc sans instrumentation, pas des FPS ralentis par le profileur.

### Debug / interpreter — millisecondes propres sur 600 images

| Fonction | Avant | Après, FRT on |
|---|---:|---:|
| AdvanceCycles | 2776 ms | 27 ms |
| AdvanceCyclesCore | — | 1410 ms |
| SynchronizePeripherals | 1674 ms | 1182 ms |
| AdvanceFreeRunningTimerSteps | 1616 ms | 1020 ms |
| NextFreeRunningTimerEvent | 1127 ms | 753 ms |
| SchedulePeripheralEvent | 1111 ms | 453 ms |
| AdvanceDma | 1174 ms | 172 ms |
| AdvanceDmaCore | — | 0 appel |

### Debug / native — millisecondes propres sur 600 images

| Fonction | Avant | Après, FRT on |
|---|---:|---:|
| AdvanceCycles | 2982 ms | 23 ms |
| AdvanceCyclesCore | — | 1425 ms |
| SynchronizePeripherals | 1868 ms | 1261 ms |
| AdvanceFreeRunningTimerSteps | 1936 ms | 1069 ms |
| NextFreeRunningTimerEvent | 1323 ms | 783 ms |
| SchedulePeripheralEvent | 1244 ms | 530 ms |
| AdvanceDma | 1325 ms | 161 ms |
| AdvanceDmaCore | — | 0 appel |

### Release / interpreter — millisecondes propres sur 600 images

| Fonction | Avant | Après, FRT on |
|---|---:|---:|
| AdvanceCycles | 382 ms | n/i |
| AdvanceCyclesCore | — | 190 ms |
| SynchronizePeripherals | 438 ms | 281 ms |
| AdvanceFreeRunningTimerSteps | 422 ms | 210 ms |
| NextFreeRunningTimerEvent | n/i | n/i |
| SchedulePeripheralEvent | 289 ms | 229 ms |
| AdvanceDma | 246 ms | n/i |
| AdvanceDmaCore | — | 0 appel |

### Release / native — millisecondes propres sur 600 images

| Fonction | Avant | Après, FRT on |
|---|---:|---:|
| AdvanceCycles | 473 ms | n/i |
| AdvanceCyclesCore | — | 215 ms |
| SynchronizePeripherals | 569 ms | 309 ms |
| AdvanceFreeRunningTimerSteps | 484 ms | 247 ms |
| NextFreeRunningTimerEvent | n/i | n/i |
| SchedulePeripheralEvent | 341 ms | 263 ms |
| AdvanceDma | 330 ms | n/i |
| AdvanceDmaCore | — | 0 appel |

Les nouvelles gardes inline déplacent une partie du coût vers leur appelant. En Release, AdvanceCycles, AdvanceDma et NextFreeRunningTimerEvent ne possèdent donc pas nécessairement un temps isolé. Il ne faut pas soustraire leur absence comme un gain de 100 %. Les extractions Core sont indiquées séparément. Les données de toutes les autres fonctions restent dans les CSV AMD.

Les compteurs existants FullNativeInstructions confirment l’exécution native : 112 150 797 avant et 98 092 908 après, en Debug comme en Release, cumulés sur les deux SH-2. Ils comptent les instructions exécutées par les chemins natifs dans le cœur et ne constituent pas une trace exhaustive des instructions ISA, notamment pour les boucles accélérées. La validation repose aussi sur les cycles, les événements observables, les 600 images et l’état final, pas sur ces seuls compteurs.

Sources de méthode : [AMD — lancement et rapport .NET](https://docs.amd.com/r/en-US/57368-uProf-user-guide/Launching-a-.NET-Application?contentId=pEPypLAy~zAwQ7FhlRxgYw).

## Clôture de cette revue

Les six changements demandés sont conservés. Après les 24 passages FPS, les huit comptages et les huit profils temporels, le regroupement FRT a été activé par défaut avec l’autorisation explicite de l’utilisateur. La propriété `UseCoalescedLatchedTimerEvents` permet toujours de le désactiver pour les diagnostics et comparaisons.

Les tests de comparaison sélectionnent explicitement leur référence non regroupée. Le contrôle existant du compteur clear-on-compare vérifie aussi le nouveau défaut réel et le retour au comportement non regroupé. Après activation : **779/779 Debug et 779/779 Release**, journaux `tests-default-Debug.log` et `tests-default-Release.log`.

Les mesures avaient déjà sélectionné explicitement ce même mode regroupé ; le changement final porte seulement sur sa valeur initiale, sans autre algorithme. Aucune campagne FPS supplémentaire ni compilation globale n’a été relancée pour le nettoyage.

Les bancs, projets, bin/obj, copies d’assemblies et copies instrumentées de ce lot sont supprimés. Les résultats CSV/JSON, les traces AMD avec JNC et bases de données, les journaux de mesures et de validation restent dans `artifacts/sh7095-review-e9b60ea/`. Le checkpoint commun demeure à son emplacement de référence antérieur. Aucune instrumentation n’est conservée dans le code livré.

Limites : résultats établis sur ces scénarios et cette scène 32X, PCM silencieux dans le banc, DMA SH7095 inactif dans la scène ; les transferts actifs sont couverts fonctionnellement par les tests. Les compteurs matériels et le coût complet du code x64 anonyme ne sont pas déduits des échantillons .NET. Aucun gain individuel n’est attribué isolément à chacun des six changements : les FPS valident l’ensemble, les comptages et temps propres en expliquent les effets.
