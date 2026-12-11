# **SH7095 — Audit du commit&#x20;**`c1a960f`

[Commit GitHub — Optimiser le scheduler SH7095 et activer le regroupement FRT](https://github.com/overthetop78/Retro-Media-Lab/commit/c1a960f6ae82e26a25c18862b982a6829dc36359?utm_source=chatgpt.com)

Les six modifications précédentes sont correctement intégrées. Les 779 tests passent dans chaque build après activation du regroupement FRT par défaut.

## **1. Analyse du nouveau profilage**

### **Nombre réel d'appels sur 600 images, pour les deux SH7095**

| Fonction                     | Avant      | Après      | Réduction |
| ---------------------------- | ---------- | ---------- | --------- |
| AdvanceCycles                | 61 837 663 | 35 493 144 | 42,60 %   |
| AdvanceCyclesCore            | 61 837 663 | 21 697 263 | 64,91 %   |
| SynchronizePeripherals       | 57 924 043 | 29 279 073 | 49,45 %   |
| SchedulePeripheralEvent      | 58 037 037 | 29 438 963 | 49,28 %   |
| AdvanceFreeRunningTimerSteps | 57 602 572 | 29 231 155 | 49,25 %   |
| NextFreeRunningTimerEvent    | 58 037 037 | 29 438 963 | 49,28 %   |
| AdvanceDmaCore               | 57 876 122 | 0          | 100 %     |
| Événements FRT observables   | 160 516    | 160 516    | 0 %       |

Il reste **29 millions de synchronisations pour seulement 160 516 événements FRT observables**. Tous ces appels ne sont pas imputables au FRT, mais cela justifie d'examiner encore le fonctionnement du scheduler.

### **Temps CPU propres — Debug dynarec**

| Fonction                | Avant         | Après        | Réduction   |
| ----------------------- | ------------- | ------------ | ----------- |
| AdvanceCycles + Core    | 2 982 ms      | 1 448 ms     | 51,44 %     |
| SynchronizePeripherals  | 1 868 ms      | 1 261 ms     | 32,49 %     |
| FRT Steps               | 1 936 ms      | 1 069 ms     | 44,78 %     |
| FRT NextEvent           | 1 323 ms      | 783 ms       | 40,82 %     |
| SchedulePeripheralEvent | 1 244 ms      | 530 ms       | 57,40 %     |
| AdvanceDma              | 1 325 ms      | 161 ms       | 87,85 %     |
| **Total isolé**         | **10 678 ms** | **5 252 ms** | **50,82 %** |

Le coût propre attribué à ces fonctions a été divisé par deux, même si une partie du coût peut désormais être attribuée aux appelants à cause de l'inlining.

Il reste environ **8,75 ms par image** attribués à ces six fonctions en Debug dynarec.

## **2. FRT — Supprimer les réveils OCRA lorsque le compteur est réinitialisé automatiquement**

**Priorité haute.**

**Fichier :** `Services/FRT/Sh7095.FRT.Timing.cs`

C'est la principale limitation restante du regroupement.

Lorsque clear-on-compare est activé, le code continue de programmer chaque comparaison A, sauf si les trois flags A, B et OVF sont déjà mémorisés.

Or, si OCRA réinitialise continuellement le compteur avant son débordement naturel, **OVF peut ne jamais être positionné**. Le regroupement reste alors bloqué, même si les comparaisons A et B ne produisent plus aucun effet observable.

Il faut calculer directement la prochaine échéance réellement observable en tenant compte du retour à zéro sur OCRA.

Ajouter :

```
private static int FrtDistance(int counter, int target)
{
    int distance = (target - counter) & 0xffff;
    return distance == 0 ? 65536 : distance;
}
```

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

    int a = FrtDistance(counter, _ocra);
    int b = FrtDistance(counter, _ocrb);
    int overflow = 65536 - counter;

    int steps;

    if (!_useCoalescedLatchedTimerEvents)
    {
        steps = Math.Min(overflow, Math.Min(a, b));
    }
    else
    {
        byte flags = _io[0x11];
        byte outputs = _io[0x17];

        bool needA =
            (flags & 8) == 0 ||
            _timerOutputA != ((outputs & 2) != 0);

        bool needB =
            (flags & 4) == 0 ||
            _timerOutputB != ((outputs & 1) != 0);

        bool needOverflow = (flags & 2) == 0;

        bool clearOnA =
            (flags & 1) != 0 && _ocra != 0;

        steps = 65536;

        if (needA)
            steps = Math.Min(steps, a);

        if (!clearOnA)
        {
            if (needB)
                steps = Math.Min(steps, b);

            if (needOverflow)
                steps = Math.Min(steps, overflow);
        }
        else
        {
            if (needB)
            {
                if (b <= a)
                {
                    steps = Math.Min(steps, b);
                }
                else if (_ocrb != 0 && _ocrb <= _ocra)
                {
                    steps = Math.Min(steps, a + _ocrb);
                }
            }

            // Après la première comparaison A,
            // le compteur ne peut plus déborder
            // tant que clear-on-compare reste actif.
            if (needOverflow && overflow <= a)
                steps = Math.Min(steps, overflow);
        }
    }

    return Math.Min(
        next,
        Ticks + (ulong)(
            (steps << shift) - _frtRemainder));
}
```

Le compteur continue à être matérialisé par `AdvanceFreeRunningTimerSteps()` lors des synchronisations, des accès aux registres et des sauvegardes.

Cette optimisation pourrait supprimer une partie importante des 21,7 millions d'entrées restantes dans `AdvanceCyclesCore()`. Il faut toutefois mesurer combien proviennent effectivement de ce cas FRT avant d'attribuer un gain précis.

## **3. FRT — Simplifier le traitement des périodes répétées**

**Fichier :** `Services/FRT/Sh7095.FRT.Timing.cs`

Le chemin rapide actuel ne fonctionne que lorsque clear-on-compare est désactivé.

On peut également accélérer le compteur avec clear-on-compare lorsque tous les flags nécessaires et les sorties sont stables.

Remplacer le premier chemin rapide de `AdvanceFreeRunningTimerSteps()` par :

```
byte flags = _io[0x11];

if ((flags & 0x0e) == 0x0e)
{
    byte outputs = _io[0x17];

    if (_timerOutputA == ((outputs & 2) != 0) &&
        _timerOutputB == ((outputs & 1) != 0))
    {
        if ((flags & 1) != 0 && _ocra != 0)
        {
            int distance = FrtDistance(counter, _ocra);

            counter = steps >= distance
                ? (steps - distance) % _ocra
                : counter + steps;
        }
        else
        {
            counter += steps;
        }

        _io[0x12] = (byte)(counter >> 8);
        _io[0x13] = (byte)counter;
        return;
    }
}
```

Réutiliser également `FrtDistance()` dans le reste de la méthode, à la place de la fonction locale `Distance()`.

## **4. Scheduler — Ne pas tenter un regroupement DMA sur une échéance non-DMA**

**Fichier :** `Services/Timing/Sh7095.Timing.cs`

`AdvanceCyclesCore()` appelle encore `AdvanceLogicalDmaBatch()` lors des événements FRT, WDT, SCI et DIVU.

Le moteur de regroupement vérifie ensuite lui-même que `_nextNonDmaEvent > Ticks`.

Il est possible d'éviter cet appel lorsque l'échéance traitée n'est pas une échéance DMA.

Remplacer :

```
bool batched = _physicalBus is null &&
    AdvanceLogicalDmaBatch(ref remaining);
```

Par :

```
bool batched =
    _physicalBus is null &&
    _nextPeripheralEvent < _nextNonDmaEvent &&
    AdvanceLogicalDmaBatch(ref remaining);
```

En cas d'égalité, conserver le traitement normal : les périphériques doivent continuer à être synchronisés dans leur ordre actuel.

Dans Space Harrier, aucun DMA SH7095 actif n'a été exécuté pendant la mesure. Cette optimisation vise donc particulièrement les 21,7 millions d'appels restants à `AdvanceCyclesCore()`.

## **5. Scheduler — Éviter les appels WDT et SCI prématurés**

**Fichier :** `Services/Timing/Sh7095.Timing.Synchronize.cs`

Le WDT est encore appelé systématiquement.

Remplacer :

```
AdvanceWatchdog(cycles);
```

Par :

```
if ((_io[0x80] & 0x20) != 0 ||
    _watchdogReleaseAt != 0)
{
    AdvanceWatchdog(cycles);
}
```

Pour SCI, la présence d'une échéance ne signifie pas nécessairement qu'elle est atteinte. Cependant, son moteur matérialise également des états intermédiaires de transmission.

**Conserver le traitement SCI actuel**, afin de ne pas modifier la progression observable des broches série.

## **6. Correction — Écritures internes après un Reset/Load réentrant**

**Priorité fonctionnelle.**

**Fichier :** `Services/Memory/Sh7095.Memory.Write.cs`

Les lectures internes ont été protégées lors des précédents commits. Les écritures internes ne bénéficient pas toutes de la même protection.

Par exemple :

```
SynchronizePeripherals();
WriteInternalByte((int)(address & 511), value);
SchedulePeripheralEvent();
```

Si un callback déclenche une restauration pendant `SynchronizePeripherals()`, l'ancienne écriture peut modifier le nouveau contexte.

Ajouter dans `Services/Timing/Sh7095.Timing.Synchronize.cs` :

```
private bool SynchronizeBeforeRegisterWrite()
{
    uint generation = _signalGeneration;

    SynchronizePeripherals();

    if (generation == _signalGeneration)
        return true;

    if (_cpuTransition != CpuTransition.None)
        AbortCpuTransition();

    return false;
}
```

Dans `Write8()`, remplacer le traitement des registres internes par :

```
if (address >= C.InternalRegisterStart)
{
    if (IsUbcRegister(address))
        return;

    if (!SynchronizeBeforeRegisterWrite())
        return;

    uint generation = _signalGeneration;

    WriteInternalByte((int)(address & 511), value);

    if (generation == _signalGeneration)
        SchedulePeripheralEvent();

    return;
}
```

Appliquer également cette protection avant les écritures synchronisées :

- WDT : `WriteWatchdog()` et `WriteWatchdogReset()`.
- DMA : `WriteDmaChannelRegister()` et `WriteDmaOperation()`.
- BSC : `WriteBscRegister()`.

Pour les écritures larges décomposées en plusieurs écritures, interrompre la décomposition si `_signalGeneration` change entre deux sous-accès.

Exemple pour le repli de `Write16()` :

```
uint generation = _signalGeneration;

Write8(a, (byte)(v >> 8));

if (generation != _signalGeneration)
    return;

Write8(a + 1, (byte)v);
```

Même principe pour le repli de `Write32()`.

## **7. Correction — Entrées FRT pendant une transition réentrante**

**Fichier :** `Services/FRT/Sh7095.FRT.Pins.cs`

`SetTimerClockInput()` et `SetTimerCaptureInput()` synchronisent le CPU et les périphériques avant de modifier leurs entrées, sans vérifier si le contexte a été remplacé.

Remplacer les deux méthodes par :

```
public void SetTimerClockInput(bool level)
{
    if (level == _timerClockInput)
        return;

    uint generation = _signalGeneration;

    Cpu.SynchronizeBusClock();

    if (generation != _signalGeneration)
        return;

    SynchronizePeripherals();

    if (generation != _signalGeneration)
        return;

    bool rising = !_timerClockInput && level;
    _timerClockInput = level;

    if (TimerModuleStopped ||
        !rising ||
        (_io[0x16] & 3) != 3)
        return;

    AdvanceFreeRunningTimerSteps(1);

    if (generation != _signalGeneration)
        return;

    UpdateInterrupt();
    SchedulePeripheralEvent();
}

public void SetTimerCaptureInput(bool level)
{
    if (level == _timerCaptureInput)
        return;

    uint generation = _signalGeneration;

    Cpu.SynchronizeBusClock();

    if (generation != _signalGeneration)
        return;

    SynchronizePeripherals();

    if (generation != _signalGeneration)
        return;

    _timerCaptureInput = level;

    if (!TimerModuleStopped &&
        level == ((_io[0x16] & 0x80) != 0))
    {
        LatchTimerCapture();
    }
}
```

**Fichier :** `Services/FRT/Sh7095.FRT.Capture.cs`

Séparer la synchronisation de la capture proprement dite :

```
public void CaptureTimerInput()
{
    uint generation = _signalGeneration;

    Cpu.SynchronizeBusClock();

    if (generation != _signalGeneration)
        return;

    SynchronizePeripherals();

    if (generation != _signalGeneration ||
        TimerModuleStopped)
        return;

    LatchTimerCapture();
}

private void LatchTimerCapture()
{
    _io[0x18] = _io[0x12];
    _io[0x19] = _io[0x13];
    _io[0x11] |= 0x80;

    UpdateInterrupt();
    SchedulePeripheralEvent();
}
```

Cela supprime également la seconde synchronisation actuellement effectuée lorsque `SetTimerCaptureInput()` appelle `CaptureTimerInput()`.

## **8. Bilan du travail restant**

| Unité          | Action restante                                      | Priorité |
| -------------- | ---------------------------------------------------- | -------- |
| FRT            | Regroupement avec clear-on-compare                   | Haute    |
| Scheduler      | Éviter les tentatives DMA inutiles                   | Haute    |
| Scheduler      | Garde WDT inactif                                    | Moyenne  |
| Registres      | Protection des écritures réentrantes                 | Haute    |
| FRT            | Protection des entrées et capture directe            | Haute    |
| Cache          | Aucune nouvelle optimisation justifiée par ce profil | —        |
| DIVU           | Aucune nouvelle correction établie                   | —        |
| SCI            | Conserver le moteur actuel                           | —        |
| BSC            | Pas de refonte nécessaire sur la base de ce profil   | —        |
| INTC           | Pas de nouvelle correction établie                   | —        |
| UBC            | Pas de nouvelle correction établie                   | —        |
| Dynarec SH7095 | Pas de nouveau moteur nécessaire                     | —        |

## **9. Validation finale**

Reprendre exactement le protocole du dernier document, dans les quatre configurations, avec les compteurs d'appels séparés et les empreintes fonctionnelles.

La référence est désormais :

| Configuration        | FPS de référence |
| -------------------- | ---------------- |
| Debug interpréteur   | 17,896           |
| Debug dynarec        | 13,218           |
| Release interpréteur | 92,986           |
| Release dynarec      | 48,201           |

Les optimisations proposées ciblent les coûts encore identifiés dans le dernier profilage. Elles ne nécessitent aucune modification du SH-2 générique ni du SegaEmu.

Je n'ai pas compilé ces propositions. La réserve MSTP4 demeure, et le profilage actuel ne permet pas de quantifier les performances des transferts DMA actifs. Je n'ai pas identifié de nouvelle unité entière à ajouter au SH7095.
## Exécution — actions concrètes dans l’ordre

- [x] Référence c1a960f avant modification
  - [x] Créer `artifacts/sh7095-review-c1a960f/game/Game.csproj` et `game/Program.cs` : même checkpoint, chauffe 120 images, recharge puis 30 images de chauffe, 600 images, JIT tieré/PGO désactivés, mêmes moteurs et empreintes des flux complets ; libération en finally.
  - [x] Créer `artifacts/sh7095-review-c1a960f/before-Debug/` et `before-Release/` avec les assemblies compilées de la référence et le banc.
- [x] 2 — Prochaine échéance FRT observable
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH7095/Services/FRT/Sh7095.FRT.Timing.cs` : ajouter FrtDistance et appliquer le calcul fourni des échéances avec clear-on-compare, conserver le mode diagnostique non regroupé.
- [x] 3 — Périodes FRT répétées
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH7095/Services/FRT/Sh7095.FRT.Timing.cs` : chemin rapide avec clear-on-compare et FrtDistance partagé à la place de la fonction locale.
- [x] 4 — Tentative DMA
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH7095/Services/Timing/Sh7095.Timing.cs` : n’appeler AdvanceLogicalDmaBatch que si l’échéance DMA précède strictement l’échéance non-DMA.
- [x] 5 — WDT inactif
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH7095/Services/Timing/Sh7095.Timing.Synchronize.cs` : garde WDT fournie ; conserver SCI inchangé.
- [x] 6 — Écritures réentrantes
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH7095/Services/Timing/Sh7095.Timing.Synchronize.cs` : ajouter SynchronizeBeforeRegisterWrite suivant le code fourni.
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH7095/Services/Memory/Sh7095.Memory.Write.cs` : protéger les écritures synchronisées internes/WDT/DMA/BSC et interrompre les replis larges après remplacement de contexte.
- [x] 7 — Entrées et capture FRT
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH7095/Services/FRT/Sh7095.FRT.Pins.cs` : gardes de génération autour des synchronisations et capture sans seconde synchronisation.
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH7095/Services/FRT/Sh7095.FRT.Capture.cs` : capture directe protégée et extraction de LatchTimerCapture.
- [x] 9 — Validation finale groupée
  - [x] Compléter `tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/SH7095/Sh7095.Tests.FRT.cs` et `Sh7095.Tests.Shared.cs` uniquement pour échéances clear-on-compare et transitions réentrantes non couvertes ; écrire les résultats ciblés Debug/Release ici.
  - [x] Créer `artifacts/sh7095-review-c1a960f/after-Debug/` et `after-Release/` ; écrire les quatre comparaisons avant/après, deux passages en ordre A/B/B/A de 600 images, min/moy/max et empreintes dans `results/` et ce document.
  - [x] Créer `artifacts/sh7095-review-c1a960f/instrumentation/Instrumentation.csproj` et `Program.cs` : compteurs temporaires sur copies d’assemblies seulement, événements FRT observables, appels NextFRT dans le cas clear-on-compare avec OVF inaccessible et sorties stables, tentatives de regroupement DMA et entrées du chemin complet ; écrire les comptages séparés dans `results/` et ce document.
  - [x] Créer `artifacts/sh7095-review-c1a960f/game/Profile.ps1` et les profils AMD avant/après des quatre configurations dans `profiles/`, filtrés sur les bornes QPC des 600 images ; écrire les temps CPU propres en ms et leurs limites dans `results/` et ce document.
- [x] Clôture
  - [x] Supprimer `artifacts/sh7095-review-c1a960f/game/`, `instrumentation/` et toutes les copies temporaires des bancs/assemblies après exploitation ; conserver résultats, profils et journaux utiles.
  - [x] Modifier ce document avec les actions effectivement réalisées, résultats, réserves et bilan final, puis vérifier le diff sans démarrer d’autre chantier.


Validation ciblée : 817 contrôles validés en Debug (816 dès le premier passage, puis le seul contrôle FRT corrigé après correction de son masque de test 0x80 → 0x02) ; 817/817 Release. Aucun résultat attendu modifié. Les 38 cas ajoutés couvrent les échéances clear-on-compare et les écritures/entrées réentrantes.

## Résultats — mesures avant/après

Même protocole que la revue précédente : Space Harrier, checkpoint conservé, 120 images de chauffe puis recharge et 30 images de chauffe, 600 images mesurées (30 fenêtres de 20), sans entrées ; JIT tieré/PGO désactivés. Regroupement FRT activé dans les deux versions. Deux passages par version en ordre A/B/B/A, processus distincts. Aucune instrumentation pendant les FPS.

| Configuration | Avant min / moyenne / max FPS | Après min / moyenne / max FPS | Gain moyen |
|---|---:|---:|---:|
| Debug interpréteur | 17,060 / 17,168 / 17,277 | 24,486 / 24,609 / 24,732 | +43,34 % |
| Debug dynarec x64 | 13,325 / 13,353 / 13,382 | 17,692 / 17,811 / 17,931 | +33,38 % |
| Release interpréteur | 91,499 / 92,443 / 93,387 | 133,822 / 135,273 / 136,723 | +46,33 % |
| Release dynarec x64 | 45,434 / 46,982 / 48,529 | 58,429 / 58,969 / 59,508 | +25,51 % |

Les moyennes portent sur deux passages, non sur une campagne statistique étendue ; les fenêtres et valeurs brutes restent dans `results/fps-*.json`, la synthèse exacte dans `results/fps-summary.csv`. Les quatre gains confirment la même direction. Le temps CPU processus fourni dans le CSV inclut toute la machine et le hachage du banc, pas seulement le SH7095.

Dans les seize passages : SHA-256 du flux des 600 images `6636E10A268D795A1CE4F797B2A5548841FEC92B84D537E4CD77467573E5660C`, état final `6914EDE9975E0BD9AA78510DC5F5E57CB02C50BAB3413C02E82090F9AFE1F434`, PCM `C7B82D265703EB11DCAC479A2326B613EACE64A5C700B05164F3778A00F34295`, cycles maître/esclave 470859556 / 470859552 identiques. Le PCM du banc est silencieux (0 échantillon non nul) : son identité ne démontre pas la fidélité d’un signal audio non silencieux.

## Comptages séparés sur copies instrumentées

Huit passages distincts des mesures FPS : avant/après dans les quatre configurations, mêmes 600 images. Les résultats sont identiques dans les quatre modes, empreintes et cycles compris. Compteurs cumulés sur les deux SH7095, remis à zéro après chauffe, relevés avant la sauvegarde finale. Les durées de ces passages instrumentés ne sont pas utilisées comme performances.

| Fonction / observation | Avant | Après | Réduction |
|---|---:|---:|---:|
| AdvanceCycles | 35 493 144 | 19 177 037 | 45,97 % |
| AdvanceCyclesCore | 21 697 263 | 160 915 | 99,26 % |
| SynchronizePeripherals | 29 279 073 | 482 346 | 98,35 % |
| SchedulePeripheralEvent | 29 438 963 | 643 261 | 97,81 % |
| AdvanceFreeRunningTimerSteps | 29 231 155 | 442 201 | 98,49 % |
| NextFreeRunningTimerEvent | 29 438 963 | 643 261 | 97,81 % |
| AdvanceLogicalDmaBatch | 28 957 642 | 0 | 100 % |
| AdvanceDmaCore | 0 | 0 | — |
| NextFRT, clear-on-A stable et OVF inaccessible | 28 809 499 | 13 797 | 99,95 % |
| Événements FRT observables | 160 516 | 160 516 | 0 % |

Le compteur spécifique relève les entrées NextFRT avec flags bas 0x0D, OCRA non nul, compteur inférieur à OCRA, horloge interne et sorties déjà à leur cible. Il établit la fréquence de ce cas, pas l’origine exclusive de chaque entrée Core ni un gain FPS individuel. Les événements observables comptent les nouveaux flags A/B/OVF et changements des sorties A/B (sans compter deux fois flag et sortie d’une même comparaison), ainsi que les captures effectives. La même méthode est appliquée aux deux versions.

Le checkpoint confirme ce cas sur le maître. Les tentatives DMA disparaissent sans supprimer un transfert actif : aucun transfert SH7095 actif dans cette scène. La couverture fonctionnelle DMA provient des contrôles ciblés, pas de ce benchmark.

Les compteurs existants du cœur confirment le backend x64 : 98 092 908 instructions natives et 18 072 546 entrées de blocs avant/après en Debug et Release ; zéro en interpréteur. Ce ne sont pas des compteurs matériels exhaustifs de toutes les instructions ISA.

## Profils temporels AMD — temps propres

Huit captures TBP séparées, sur les assemblies sans instrumentation, avec piles et métadonnées CLR/JIT : 109 à 299 fichiers JNC par capture après traduction. Filtrage QPC strict sur les bornes des 600 images, hors chauffe, création et sauvegarde finale. Les rapports CSV et sessions brutes restent dans `profiles/`, les temps propres des fonctions SH7095 isolées dans `results/cpu-self-summary.csv`. Les doublons des sections du rapport sont dédupliqués par nom de méthode, sans les sommer.

Valeurs avant → après, millisecondes propres sur 600 images :

| Fonction | Debug interpréteur | Debug dynarec x64 | Release interpréteur | Release dynarec x64 |
|---|---:|---:|---:|---:|
| AdvanceCycles | 20 → 26 | 21 → 22 | n/i → n/i | n/i → n/i |
| AdvanceCyclesCore | 1 281 → 16 | 1 203 → 20 | 153 → 3 | 199 → 3 |
| SynchronizePeripherals | 1 158 → 14 | 1 145 → 24 | 275 → 2 | 304 → 2 |
| AdvanceFreeRunningTimerSteps | 902 → 13 | 963 → 14 | 233 → 3 | 207 → 3 |
| NextFreeRunningTimerEvent | 739 → 3 | 794 → 7 | n/i → n/i | n/i → n/i |
| SchedulePeripheralEvent | 493 → 4 | 475 → 3 | 194 → 3 | 251 → 3 |
| AdvanceDma | 164 → 2 | 176 → 1 | n/i → n/i | n/i → n/i |
| AdvanceLogicalDmaBatch | 304 → 0 appel | 309 → 0 appel | 60 → 0 appel | 72 → 0 appel |
| AdvanceDmaCore | 0 appel → 0 appel | 0 appel → 0 appel | 0 appel → 0 appel | 0 appel → 0 appel |
| FrtDistance (nouvelle méthode) | — → 7 | — → n/i | — → 1 | — → n/i |

`n/i` signifie non isolé dans les échantillons, notamment avec inlining ; pas un coût nul. `0 appel` vient des compteurs séparés, non d’une absence d’échantillons. Le helper de protection des écritures ne possède pas de temps isolé dans ces captures ; son comportement est validé par les contrôles de réentrance.

Les temps CPU propres sont des estimations par échantillonnage, de granularité environ 1 ms. Les écarts de quelques millisecondes ne justifient pas de conclusion individuelle (notamment AdvanceCycles). Les gains FPS sans profileur restent la mesure de performance globale ; aucun gain individuel n’est attribué isolément aux différents changements. Les coûts inlinés sont attribués aux appelants. Les cache misses et erreurs de prédiction ne sont pas disponibles ici ; aucune modification Hyper-V/WSL supplémentaire n’a été effectuée. Le code natif anonyme n’est pas assimilé à un coût propre SH7095.

## Bilan

Les points 2 à 7 sont appliqués et validés sur le périmètre demandé : échéances FRT réellement observables avec clear-on-compare, chemin rapide des périodes répétées, garde des tentatives DMA et du WDT, protection des écritures et entrées FRT contre Reset/Load réentrant. SCI et SH-2 générique inchangés. Le regroupement FRT reste activé par défaut avec son réglage diagnostique.

Les nouveaux contrôles couvrent cinq échéances clear-on-compare (dont B après la première remise à zéro, overflow préalable, OCRA zéro et égalité compteur/OCRA), capture directe avec module arrêté, écritures internes/WDT/DMA/BSC remplacées pendant synchronisation, sous-écritures larges interrompues après callback, et entrées FRT remplacées pendant les deux synchronisations. Les contrôles existants d’intégration 32X et d’invalidation/cache demeurent validés.

Réserves conservées : MSTP4, PCM silencieux dans ce banc, absence de DMA SH7095 actif dans cette scène. Aucun autre moteur, unité ou chantier n’a été ajouté.

Les 32 résultats JSON (16 mesures FPS, 8 comptages, 8 profils) ont les mêmes empreintes et cycles ; les compteurs natifs confirment les backends attendus. Les dix dossiers temporaires de sources/projets/bin/obj et copies d’assemblies de ce lot sont supprimés. Résultats CSV/JSON, sessions AMD/JNC et journaux utiles conservés dans `artifacts/sh7095-review-c1a960f/`. Aucune instrumentation dans le code livré. Diff vérifié, aucune compilation relancée pour le nettoyage.

Référence reproductible : [protocole précédent](sh7095-revue-e9b60ea.md), ROM `Space Harrier (USA).32x` de la collection Cylum, checkpoint `artifacts/sh7095-review-5f02770/game.state` conservé, viewport natif 320 × 224 extrait selon son origine et le stride source de 4096 octets. Variables `DOTNET_TieredCompilation=0` et `DOTNET_TieredPGO=0`. Les bornes QPC, fenêtres de 20 images et temps CPU processus figurent dans chaque JSON ; les commandes AMD et leurs filtres temporels figurent dans les CSV et journaux des profils.


