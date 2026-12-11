# **SH7095 — Audit du commit&#x20;**`2dbe614`

[Commit GitHub — Compléter la DIVU et corriger les protections et chemins critiques SH7095](https://github.com/overthetop78/Retro-Media-Lab/commit/2dbe614b295a41edac49b2a6f37007a7b8070379?utm_source=chatgpt.com)

## **1. Vérification des corrections précédentes**

Les modifications suivantes sont effectivement présentes dans le commit :

| Correction                                 | Intégration |
| ------------------------------------------ | ----------- |
| DIVU avec échéance                         | Présente    |
| Contexte version 15, 6 520 octets          | Présent     |
| Protection des registres DMA               | Présente    |
| Protection des destinations DMA interdites | Présente    |
| UBC désactivé : garde rapide               | Présente    |
| UBC : limitation des recalculs INTC        | Présente    |
| Cache : écritures directes 16/32 bits      | Présentes   |
| Cache : remplissage logique optimisé       | Présent     |
| BSC : regroupement du refresh logique      | Présent     |
| INTC : optimisation IRL                    | Présente    |
| INTC : conservation du masque `0x7F`       | Correcte    |
| Dynarec : protection de `CodeEpoch()`      | Présente    |

Le commit ne nécessite pas de reprendre ces modifications depuis zéro. Il reste cependant des défauts dans leur intégration et dans certains chemins antérieurs.

## **2. DIVU — Protection incomplète contre Reset/Load**

**Fichier :** `Services/DIVU/Sh7095.DIVU.Register.cs`

`ReadDivisionRegister()` ignore le résultat de `WaitForDivision()`, contrairement à `WriteDivisionRegister()`.

Une restauration ou un reset pendant l'attente peut donc produire une lecture appartenant au nouvel état de la puce depuis l'ancien cadre CPU.

Remplacer :

```
private uint ReadDivisionRegister(uint address)
{
    WaitForDivision();
    return Io32((int)(address & 511));
}
```

Par :

```
private uint ReadDivisionRegister(uint address)
{
    if (!WaitForDivision())
    {
        if (_executingCpu)
            AbortCpuTransition();

        return 0;
    }

    return Io32((int)(address & 511));
}
```

Appliquer la même protection dans `SynchronizeInternalRead()` pour les lectures DIVU 8/16 bits.

## **3. DIVU — Éviter la double synchronisation des écritures 16 bits**

**Fichiers :**

- `Services/DIVU/Sh7095.DIVU.Register.cs`
- `Services/Memory/Sh7095.Memory.Write.cs`

Le chemin 16 bits appelle `WaitForDivision()`, puis `WriteDivisionRegister()` qui appelle une seconde fois cette méthode.

Séparer l'attente et l'application de l'écriture :

```
private void WriteDivisionRegister(uint address, uint value)
{
    if (!WaitForDivision())
        return;

    ApplyDivisionRegister(address, value);
}

private void ApplyDivisionRegister(uint address, uint value)
{
    int offset = (int)(address & 511);

    if (offset == 0x108)
        value &= 3;

    if (offset == 0x10c)
        value &= 0x7f;

    SetIo32(offset, value);

    if (offset == 0x104)
        Divide(false);
    else if (offset == 0x114)
        Divide(true);
    else
        UpdateInterrupt();
}
```

Dans `Write16()`, après l'attente déjà effectuée, appeler `ApplyDivisionRegister()` au lieu de `WriteDivisionRegister()`.

## **4. DIVU — Code mort dans les écritures internes**

**Fichier :** `Services/Registers/Sh7095.Register.Write.cs`

La nouvelle garde interdit les écritures décomposées vers DIVU :

```
if (offset is >= 0x100 and <= 0x11f)
    return;
```

Ces deux lignes sont donc devenues inaccessibles :

```
if (offset == 0x107) Divide(false);
if (offset == 0x117) Divide(true);
```

Les supprimer.

## **5. FRT — Remplacer les divisions par des décalages**

**Fichier :** `Services/FRT/Sh7095.FRT.Timing.cs`

Le FRT utilise exclusivement des diviseurs puissances de deux : 8, 32 et 128.

Remplacer `AdvanceFreeRunningTimer()` par :

```
[System.Runtime.CompilerServices.MethodImpl(
    System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
private void AdvanceFreeRunningTimer(int cycles)
{
    if (TimerModuleStopped)
        return;

    int select = _io[C.FrtControlRegister] & 3;

    if (select == 3)
        return;

    int shift = 3 + (select << 1);

    long elapsed = (long)_frtRemainder + cycles;

    int steps = (int)(elapsed >> shift);

    _frtRemainder =
        (int)(elapsed & ((1 << shift) - 1));

    if (steps != 0)
        AdvanceFreeRunningTimerSteps(steps);
}
```

Cela supprime la division et le modulo variables, tout en évitant un débordement de l'accumulateur `int`.

Dans `NextFreeRunningTimerEvent()`, utiliser également :

```
int shift = 3 + (select << 1);
```

Puis remplacer le calcul final par :

```
next = Math.Min(
    next,
    Ticks + (ulong)((steps << shift) - _frtRemainder));
```

## **6. WDT — Regroupement des débordements déjà mémorisés**

**Fichier :** `Services/WDT/Sh7095.WDT.Timing.cs`

En mode interval timer, lorsque le flag OVF est déjà positionné, les débordements suivants ne modifient plus l'état observable tant que le logiciel ne l'efface pas.

Le scheduler continue pourtant de se réveiller à chaque débordement.

Remplacer `NextWatchdogEvent()` par :

```
[System.Runtime.CompilerServices.MethodImpl(
    System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
private ulong NextWatchdogEvent(ulong next)
{
    byte control = _io[C.WatchdogControlRegister];

    if ((control & 0x20) != 0)
    {
        bool intervalOverflowLatched =
            (control & 0xc0) == 0x80;

        if (intervalOverflowLatched)
        {
            next = Math.Min(
                next, Ticks + int.MaxValue);
        }
        else
        {
            int remaining =
                ((256 - _io[0x81])
                    << GetWatchdogShift(control))
                - _wdtRemainder;

            next = Math.Min(
                next, Ticks + (ulong)remaining);
        }
    }

    if (_watchdogReleaseAt != 0)
        next = Math.Min(next, _watchdogReleaseAt);

    return next;
}
```

Le compteur reste calculé lors des synchronisations. Les resets watchdog ne sont pas regroupés.

## **7. Cache — Purge associative**

**Fichier :** `Services/Cache/Sh7095.Cache.Purge.cs`

La méthode actuelle incrémente systématiquement `_fetchMapVersion`, même lorsqu'aucune ligne valide ne correspond.

Cela provoque des invalidations inutiles du dynarec.

Remplacer par :

```
private void Purge(uint address)
{
    int set = (int)((address >> 4) & 63);

    uint tag =
        (address & C.PhysicalAddressMask) >> 10;

    bool changed = false;

    for (int line = set; line < 256; line += 64)
    {
        if (_valid[line] == 0 || _tags[line] != tag)
            continue;

        _valid[line] = 0;
        changed = true;
    }

    if (changed)
        _fetchMapVersion++;
}
```

## **8. Cache — Écriture Address Array et invalidations**

**Fichier :** `Services/Cache/Sh7095.Cache.AddressArray.cs`

Une modification du LRU seul ne justifie pas une invalidation des instructions compilées.

Remplacer `WriteAddressArray()` par :

```
[System.Runtime.CompilerServices.MethodImpl(
    System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
private void WriteAddressArray(
    uint address, uint value = 0)
{
    int set = (int)((address >> 4) & 63);

    int line =
        ((_io[0x92] >> 6) << 6) + set;

    _lru[set] = (byte)((value >> 4) & 63);

    uint tag = (address >> 10) & 0x7ffff;
    byte valid = (byte)((address >> 2) & 1);

    if (_tags[line] == tag &&
        _valid[line] == valid)
        return;

    _tags[line] = tag;
    _valid[line] = valid;

    _fetchMapVersion++;
}
```

## **9. Dynarec — Accélération des boucles lorsque l'UBC est actif**

**Fichier :** `Services/Bus/Sh7095.Bus.Cpu.Timing.cs`

L'UBC doit observer les instructions réellement exécutées. Une accélération de boucle ne doit pas sauter une instruction susceptible de déclencher un breakpoint.

Ajouter cette garde dans `TryGetNativeIdleClocks()` :

```
if (owner.UbcEnabled)
{
    clocks = 0;
    return false;
}
```

Attention : cette garde protège la planification des boucles natives, mais ne suffit pas à elle seule. Les autres mécanismes d'accélération des boucles du SH-2 doivent également être neutralisés pendant l'observation UBC.

Ce raccordement est indispensable au SH7095, mais ne nécessite pas de refonte générale du dynarec.

## **10. Dynarec — Échéances du bus externe**

**Fichier :** `Services/Bus/Sh7095.Bus.Cpu.Timing.cs`

`CyclesUntilEvent` considère uniquement les périphériques internes, alors que `NextEventCycle` considère également le bus externe.

Ces deux propriétés doivent être cohérentes.

Remplacer `CyclesUntilEvent` par :

```
public int CyclesUntilEvent
{
    get
    {
        ulong remaining =
            owner._nextPeripheralEvent > owner.Ticks
                ? owner._nextPeripheralEvent - owner.Ticks
                : 0;

        int internalLimit =
            (int)Math.Min(int.MaxValue, remaining);

        return Math.Min(
            internalLimit,
            owner._external.CyclesUntilEvent);
    }
}
```

Cela évite qu'un mécanisme d'accélération dépasse une échéance annoncée par l'hôte.

## **11. État de préparation au dynarec**

| Fonctionnalité                  | État                               |
| ------------------------------- | ---------------------------------- |
| Compilation x64                 | Présente                           |
| Blocs multi-instructions        | Présents                           |
| Liaison des blocs natifs        | Présente                           |
| Lectures mémoire natives        | Présentes                          |
| Lectures du cache natives       | Présentes                          |
| Code automodifiant              | Pris en charge                     |
| Versions des lignes             | Présentes                          |
| Invalidation des mappings       | Présente                           |
| Interruptions                   | Raccordées                         |
| DIVU temporelle                 | Raccordée                          |
| DMA et échéances                | Raccordés                          |
| SLEEP et standby                | Raccordés                          |
| Reset/Load pendant l'exécution  | Protégés                           |
| UBC avant/après instruction     | Raccordé                           |
| UBC et accélération des boucles | À corriger                         |
| Bus physique                    | Chemin avec callbacks              |
| UBC actif                       | Instructions natives individuelles |

Le SH7095 possède déjà l'infrastructure nécessaire au dynarec. Il ne faut pas créer un second compilateur spécifique à cette puce.

En revanche, son utilisation optimale dépendra également des performances du cœur SH-2 générique, qui sera audité séparément.

## **12. Bilan des unités**

| Unité   | Corrections ou optimisations restantes identifiées          |
| ------- | ----------------------------------------------------------- |
| DIVU    | Réentrance, double synchronisation, code mort               |
| DMAC    | Vérification des protections sur les transferts progressifs |
| BSC     | Pas de nouvelle refonte justifiée                           |
| FRT     | Décalages et accumulateur                                   |
| WDT     | Regroupement des échéances                                  |
| SCI     | Pas de nouvelle correction établie                          |
| INTC    | Corrections précédentes intégrées                           |
| UBC     | Interaction avec les boucles accélérées                     |
| Cache   | Réduction des invalidations inutiles                        |
| Standby | Réserves matérielles précédentes                            |
| Context | Nouveau format intégré                                      |
| Dynarec | Cohérence des échéances et observation UBC                  |

**Conclusion : le SH7095 est suffisamment avancé pour fonctionner avec le dynarec existant, mais je ne le déclarerais pas encore définitivement terminé.**

Les corrections ci-dessus sont localisées. Aucune refonte majeure n'est justifiée à ce stade.

L'audit repose sur le diff du dernier commit, les fichiers sources relus et ceux examinés lors de la revue précédente. Je n'ai pas revérifié exhaustivement les 128 fichiers individuellement ni compilé les corrections proposées. Les réserves matérielles antérieures ne sont donc pas levées.

## **13. DIVU — Protection complète des lectures 8/16/32 bits**

**Fichiers :**

- `Services/Registers/Sh7095.Register.Read.cs`
- `Services/Memory/Sh7095.Memory.Read.cs`
- `Services/DIVU/Sh7095.DIVU.Register.cs`

Le résultat de `WaitForDivision()` doit être respecté pour toutes les tailles d'accès.

Remplacer `SynchronizeInternalRead()` par :

```
private bool SynchronizeInternalRead(int offset, int size)
{
    int end = offset + size - 1;
    uint generation = _signalGeneration;

    if (offset <= 0x11f && end >= 0x100)
        return WaitForDivision();

    if ((offset <= 5 && end >= 0) ||
        (offset <= 0x19 && end >= 0x10) ||
        (offset <= 0x83 && end >= 0x80) ||
        (offset <= 0x19f && end >= 0x180))
    {
        SynchronizePeripherals();
    }

    return generation == _signalGeneration;
}
```

Dans `Read8()`, `Read16()` et `Read32()`, remplacer les appels existants à `SynchronizeInternalRead()` par :

```
if (!SynchronizeInternalRead(offset, size))
{
    if (_cpuTransition != CpuTransition.None)
        AbortCpuTransition();

    return 0;
}
```

Remplacer `size` par respectivement `1`, `2` et `4`.

Cette protection évite de poursuivre une lecture après le remplacement du contexte de la puce.

## **14. Dynarec — Neutralisation des accélérations UBC**

**Fichiers :**

- `SH2/Sh2.Instructions.cs`
- `SH2/Sh2.NativeIdle.cs`
- `SH2/Sh2.NativeBlocks.cs`
- `SH2/Sh2.LiveNativeBlocks.cs`

Le contrôle central `IdleIterations()` contient déjà la condition `ObserveInstructions`. Les boucles ne sont donc pas effectivement regroupées lorsque l'UBC est actif.

En revanche, les chemins BRA et DT peuvent encore effectuer des lectures spéculatives avant d'atteindre cette garde.

Dans `BRA()` et `DT()`, ajouter `!ObserveInstructions` immédiatement après `AccelerateIdleLoops` :

```
if (AccelerateIdleLoops && !ObserveInstructions && ...)
```

Dans `NativeIdleDt()` et `NativeIdleBra()`, ajouter `ObserveInstructions` à la condition de sortie anticipée :

```
if (!AccelerateIdleLoops || ObserveInstructions || ...)
    return;
```

Dans `NativeIdlePlan()`, remplacer la garde initiale par :

```
if (!_useNativeInlineIdle ||
    !_deferClockUpdates ||
    ObserveInstructions ||
    _bus is not ISh2NativeIdleBus provider)
{
    return null;
}
```

Dans `Sh2.NativeBlocks.cs`, remplacer :

```
state[Sh2X64Context.IdleEnabled] =
    AccelerateIdleLoops ? 1u : 0u;
```

Par :

```
state[Sh2X64Context.IdleEnabled] =
    AccelerateIdleLoops && !ObserveInstructions ? 1u : 0u;
```

Dans `Sh2.LiveNativeBlocks.cs`, appliquer le même principe :

```
_liveReserved0 =
    AccelerateIdleLoops && !ObserveInstructions ? 1u : 0u;
```

Ne pas modifier la préférence publique `AccelerateIdleLoops`. L'accélération doit redevenir disponible automatiquement lorsque l'UBC est désactivé.

## **15. DMAC — Vérifier les adresses réellement utilisées pendant les transferts**

**Fichier :** `Services/DMAC/Sh7095.DMAC.Transfer.cs`

La protection `ForbiddenDmaChannel()` vérifie les registres lors de la sélection du canal. Il faut également protéger les adresses effectives utilisées pendant une transaction progressive.

Ajouter dans `StartDmaRead()`, immédiatement après la récupération de `t` :

```
uint address = InternalDmaSourceAddress;

if (IsForbiddenInternalDmaAddress(address))
{
    AbandonDma();
    SchedulePeripheralEvent();
    return;
}
```

Puis remplacer :

```
_dmaAccess = t.Source >= 0xfffffe00 &&
    IsInternalDmaAddress(InternalDmaSourceAddress)
```

Par :

```
_dmaAccess = IsInternalDmaAddress(address)
```

Conserver la suite de l'expression conditionnelle.

Dans `StartDmaWrite()`, ajouter après la récupération de `t` :

```
if (IsForbiddenInternalDmaAddress(t.Destination))
{
    AbandonDma();
    SchedulePeripheralEvent();
    return;
}
```

La protection reste silencieuse, conformément au comportement choisi précédemment pour les accès interdits. Ne pas inventer de flag AE supplémentaire.

## **16. DIVU — Gel de l'échéance pendant le standby**

**Fichier :** `Services/Timing/Sh7095.Timing.Synchronize.cs`

Le standby suspend la progression des périphériques, mais l'échéance absolue de la DIVU n'est pas décalée.

Ajouter dans le bloc `if (InStandby)` :

```
if (_divisionCompletesAt != 0)
    _divisionCompletesAt += (uint)cycles;
```

Le bloc devient :

```
if (InStandby)
{
    HoldPhysicalBusClocks(cycles);

    if (_divisionCompletesAt != 0)
        _divisionCompletesAt += (uint)cycles;

    AdvanceStandbyClocks(cycles);
    SchedulePeripheralEvent();
    return;
}
```

Dans `CanLoadDivisionState()`, supprimer alors l'autorisation des échéances dépassées pendant le standby :

```
return data[C.DivisionStateOffset + 16] <= 1 &&
    (deadline == 0 ||
        deadline > ticks &&
        deadline - ticks <=
            (overflow ? 6UL : 39UL));
```

Cette correction est cohérente avec le gel des unités déjà retenu dans l'architecture actuelle.

## **17. DMAC — Module standby MSTP4**

Le code empêche déjà le démarrage de nouveaux transferts lorsque MSTP4 est actif, mais pas la progression des transferts engagés.

Je confirme cette lacune dans le code. En revanche, la réaction exacte d'une transaction déjà engagée lors de l'écriture de MSTP4 n'est pas suffisamment établie pour fournir une correction fiable.

Conserver cette réserve plutôt que d'introduire un comportement arbitraire.

Les points 13 à 16 complètent la revue précédente. Les propositions restent non compilées ; le point 17 est une réserve documentaire, pas une demande de développement.

## Exécution — actions dans l’ordre du document
Chemins Services/ relatifs à `src/RetroMediaLab.Chips/CPU/Hitachi/SH7095/`.
- [x] Référence avant modification
  - [x] Créer `artifacts/sh7095-review-2dbe614/before-{Debug,Release}/RetroMediaLab.Chips.dll` à partir des assemblies actuelles pour les mesures finales.
- [x] 2 — DIVU Reset/Load
  - [x] Modifier `Services/DIVU/Sh7095.DIVU.Register.cs`, `Services/Registers/Sh7095.Register.Read.cs` et `Services/Memory/Sh7095.Memory.Read.cs` : abandonner la lecture si l’attente est supplantée, y compris 8/16 bits.
- [x] 3 — Écritures DIVU 16 bits
  - [x] Modifier `Services/DIVU/Sh7095.DIVU.Register.cs` et `Services/Memory/Sh7095.Memory.Write.cs` : séparer attente et application pour ne synchroniser qu’une fois.
- [x] 4 — Code mort
  - [x] Modifier `Services/Registers/Sh7095.Register.Write.cs` : supprimer les deux déclenchements DIVU devenus inaccessibles.
- [x] 5 — FRT
  - [x] Modifier `Services/FRT/Sh7095.FRT.Timing.cs` : décalages 3/5/7, accumulateur long et minimum avec l’échéance entrante.
- [x] 6 — WDT
  - [x] Modifier `Services/WDT/Sh7095.WDT.Timing.cs` : regrouper les débordements interval déjà mémorisés, conserver les échéances de reset et de relâchement.
- [x] 7 — Purge
  - [x] Modifier `Services/Cache/Sh7095.Cache.Purge.cs` : invalider le mapping seulement si une ligne valide correspond.
- [x] 8 — Address Array
  - [x] Modifier `Services/Cache/Sh7095.Cache.AddressArray.cs` : mise à jour LRU sans invalidation lorsque tag/valid restent identiques.
- [x] 9 — UBC et idle
  - [x] Modifier `Services/Bus/Sh7095.Bus.Cpu.Timing.cs` ; compléter uniquement les gardes d’observation dans `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Instructions.cs`, `Sh2.NativeBlocks.cs`, `Sh2.LiveNativeBlocks.cs`, `Sh2.LiveNativeContext.cs`, `Sh2.NativeIdle.cs` : empêcher tous les raccourcis d’idle pendant l’observation, sans refonte du dynarec.
- [x] 10 — Échéances hôte
  - [x] Modifier `Services/Bus/Sh7095.Bus.Cpu.Timing.cs` : minimum des limites interne et externe dans CyclesUntilEvent.
- [x] 13 — Lectures internes complètes
  - [x] Modifier `Services/Registers/Sh7095.Register.Read.cs` et `Services/Memory/Sh7095.Memory.Read.cs` : résultat booléen, intersections avec DIVU et vérification de génération pour toutes les synchronisations internes.
- [x] 14 — Gardes idle complètes
  - [x] Modifier uniquement les gardes dans `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Instructions.cs`, `Sh2.NativeIdle.cs`, `Sh2.NativeBlocks.cs`, `Sh2.LiveNativeBlocks.cs` et `Sh2.LiveNativeContext.cs` : pas de lectures spéculatives ni de flag idle actif pendant l’observation, sans modifier la préférence publique.
- [x] 15 — Adresses DMA progressives
  - [x] Modifier `Services/DMAC/Sh7095.DMAC.Transfer.cs` : vérifier les adresses effectives à chaque lecture/écriture et classer la source effective, sans AE ajouté.
- [x] 16 — DIVU en standby
  - [x] Modifier `Services/Timing/Sh7095.Timing.Synchronize.cs` et `Services/Context/Sh7095.Context.cs` : décaler l’échéance gelée et refuser les échéances dépassées à la restauration.
- [x] 17 — Réserve MSTP4
  - [x] Modifier ce document pour conserver la réserve, sans code matériel supplémentaire.
- [x] Validation groupée finale
  - [x] Compléter les tests SH7095 existants pour réentrance DIVU, accès 16 bits, FRT/WDT, invalidations cache et observation des boucles ; consigner les résultats Debug/Release ici.
  - [x] Actualiser uniquement `tests/RetroMediaLab.LocalEmulationTests/bin/{Debug,Release}/net10.0-windows10.0.19041.0/RetroMediaLab.Chips.dll` avec l’assembly courante et consigner les trois contrôles de sauvegarde 32X existants par configuration, sans recompiler les modules inchangés.
  - [x] Créer `artifacts/sh7095-review-2dbe614/runner/Bench.csproj` et `Program.cs` pour les coûts intrinsèques avant/après des chemins modifiés ; exécuter les mesures uniquement après le code, conserver les journaux et le protocole ici.
  - [x] Supprimer `runner/` et les copies before-Debug/before-Release, conserver les résultats, puis vérifier le diff et actualiser les cases réalisées.

Les tableaux des points 11/12 ne demandent pas une nouvelle refonte. Les réserves matérielles antérieures restent réservées. Aucun commit ni build global demandé.

Réserve point 17 : MSTP4 continue d’empêcher de nouveaux transferts. La réaction d’une transaction engagée reste non confirmée ; aucun comportement supplémentaire, flag AE ou état électrique n’a été inventé.


## Validation réalisée

- **771/771 Debug et 771/771 Release**, sur le même état du code, après intégration des points 2–10 et 13–16. Sélection : SH7095, puces Mega32X, cache natif SH-2, idle natif et mémoire mappée. Aucun nouveau fichier permanent de tests.
- **3/3 Debug et 3/3 Release** pour la sauvegarde/restauration machine 32X et le rejet de corruption avant mutation. Assemblies existantes réutilisées, seule la DLL Chips actualisée ; aucun rebuild des 24 modules.
- DIVU : Reset et Load pendant l’attente, trois tailles de lecture, aucun retour des données du nouvel état depuis la lecture interrompue ; anciennes validations de latence, résultats, écritures 16 bits et contexte conservées. Les déclenchements byte devenus inaccessibles ont été supprimés.
- FRT : trois préscalers internes, accumulation supérieure à int.MaxValue avec résidu non nul, compteur/flags/résidu exacts et respect d’une échéance entrante plus proche. Horloge externe et modules arrêtés couverts par les contrôles existants.
- WDT : OVF interval mémorisé sans réveils périodiques inutiles, compteur toujours matérialisé, acquittement qui réarme la prochaine échéance. Les tests de reset watchdog et de relâchement restent dans la sélection et passent.
- Cache : purge sans correspondance et purge répétée sans invalidation supplémentaire, modification du LRU sans changement de mapping, changement de tag/valid qui invalide toujours. Contrôles existants de code automodifiant conservés.
- UBC : BRA/DT réellement exécutés en interpréteur, x64 copié et x64 direct, sans lecture spéculative du mot suivant ; plan d’idle refusé pendant l’observation puis disponible après désactivation. La préférence publique AccelerateIdleLoops n’est pas modifiée.
- Bus : CyclesUntilEvent borné par la limite hôte. DMA : une lecture progressive franchissant la frontière vers les registres internes ne repart plus sur le bus externe ; aucune réaction AE ajoutée.
- Standby : délai DIVU restant conservé pendant 1 000 cycles de suspension, restauration valide et rejet d’une échéance dépassée. Format du contexte inchangé : version 15, 6 520 octets.

## Mesures intrinsèques avant/après

Protocole : A/B/B/A, processus séparés, même code de banc, JIT tiered désactivé ; une chauffe puis sept lots par passage, soit **14 échantillons par version**. Les DLL effectivement exécutées sont copiées explicitement et leur SHA-256 est inscrit dans les journaux.

Valeurs en **ns/opération**, min / médiane / max. Pour FRT, mesure du traitement arithmétique privé par délégué, 65 536 progressions par lot, avec un pas de préscaler (8/32/128 cycles) et un cas horloge externe inactive. Pour WDT mémorisé, 4 096 appels AdvanceCycles(64) par lot. Les autres cas ont 65 536 opérations ; le DMA vérifie également 65 536 lectures, 65 536 écritures, TCR=0 et TE=1. Les signatures des registres/compteurs et les cycles sont identiques entre A et B pour chaque cas. Les versions de mapping, dont la réduction est intentionnelle, sont vérifiées par les tests fonctionnels plutôt que comparées comme un état matériel.

### Debug

| Chemin | Avant (min / médiane / max) | Après (min / médiane / max) | Écart médian |
|---|---:|---:|---:|
| FRT-0 | 33.253 / 34.185 / 51.817 | 36.584 / 39.650 / 75.749 | +15.99 % |
| FRT-1 | 33.490 / 34.889 / 47.121 | 37.132 / 40.522 / 77.493 | +16.15 % |
| FRT-2 | 33.218 / 34.321 / 58.568 | 37.000 / 44.039 / 83.580 | +28.32 % |
| FRT-3 | 8.107 / 8.180 / 8.266 | 8.049 / 9.148 / 44.550 | +11.83 % |
| WDT-interval-latched | 48.389 / 48.999 / 65.649 | 15.088 / 15.296 / 18.994 | -68.78 % |
| WDT-inactive-deadline | 4.283 / 4.299 / 4.961 | 4.437 / 4.494 / 4.578 | +4.54 % |
| purge-no-match | 18.498 / 18.838 / 28.200 | 19.420 / 19.712 / 54.285 | +4.64 % |
| address-array-LRU | 16.632 / 18.524 / 20.311 | 17.743 / 18.254 / 51.155 | -1.46 % |
| address-array-tag-change | 17.458 / 19.430 / 23.671 | 17.940 / 18.692 / 19.968 | -3.80 % |
| DIVU-write16 | 127.713 / 142.894 / 190.611 | 104.541 / 127.119 / 171.500 | -11.04 % |
| DIVU-read1 | 41.127 / 46.577 / 60.707 | 45.898 / 51.093 / 88.269 | +9.69 % |
| DIVU-read2 | 54.774 / 59.739 / 87.013 | 56.642 / 72.094 / 107.899 | +20.68 % |
| DIVU-read4 | 66.037 / 67.646 / 99.194 | 67.264 / 71.232 / 114.201 | +5.30 % |
| relative-deadline | 7.309 / 7.405 / 14.336 | 12.987 / 13.127 / 19.008 | +77.25 % |
| DMA-progressive | 416.664 / 448.760 / 517.201 | 442.647 / 485.110 / 547.047 | +8.10 % |

### Release

| Chemin | Avant (min / médiane / max) | Après (min / médiane / max) | Écart médian |
|---|---:|---:|---:|
| FRT-0 | 7.759 / 7.915 / 16.264 | 8.188 / 8.190 / 8.580 | +3.47 % |
| FRT-1 | 7.761 / 8.088 / 12.392 | 8.188 / 8.212 / 10.268 | +1.53 % |
| FRT-2 | 7.759 / 7.847 / 10.649 | 8.188 / 8.211 / 17.911 | +4.64 % |
| FRT-3 | 3.447 / 3.447 / 3.511 | 3.448 / 3.522 / 4.315 | +2.19 % |
| WDT-interval-latched | 8.569 / 8.606 / 8.789 | 3.882 / 3.906 / 4.272 | -54.61 % |
| WDT-inactive-deadline | 2.155 / 2.155 / 2.252 | 1.938 / 1.939 / 2.051 | -10.02 % |
| purge-no-match | 4.309 / 4.310 / 4.642 | 4.524 / 4.756 / 7.477 | +10.36 % |
| address-array-LRU | 4.094 / 4.095 / 4.187 | 4.092 / 4.094 / 4.192 | -0.01 % |
| address-array-tag-change | 4.094 / 4.140 / 6.866 | 4.094 / 4.474 / 6.932 | +8.08 % |
| DIVU-write16 | 22.893 / 22.941 / 35.454 | 14.920 / 14.988 / 24.066 | -34.67 % |
| DIVU-read1 | 11.635 / 11.708 / 18.721 | 10.773 / 10.841 / 17.210 | -7.41 % |
| DIVU-read2 | 15.082 / 15.096 / 15.729 | 14.005 / 14.160 / 21.275 | -6.20 % |
| DIVU-read4 | 10.341 / 10.624 / 17.029 | 10.988 / 10.989 / 11.067 | +3.44 % |
| relative-deadline | 0.645 / 0.647 / 0.951 | 2.155 / 2.506 / 3.423 | +287.25 % |
| DMA-progressive | 52.986 / 54.367 / 72.896 | 52.783 / 53.151 / 71.762 | -2.24 % |

### Lecture des résultats et réserves

- Les gains démontrés concernent surtout le WDT interval déjà mémorisé et la suppression de la seconde attente des écritures DIVU 16 bits.
- **FRT : le remplacement demandé corrige le débordement de l’accumulateur, mais ne démontre pas de gain de vitesse.** Les médianes Debug augmentent de 16 à 28 % sur les trois horloges internes ; Release augmente de 1.53 à 4.64 %. Le correctif arithmétique est conservé, sans le présenter comme une accélération.
- La purge et l’Address Array évitent les invalidations inutiles vérifiées par les tests ; le coût local de l’appel ne baisse pas nécessairement. La purge sans correspondance augmente de 0.446 ns en Release (+10.36 %), le changement effectif de tag de 0.334 ns (+8.08 %). Aucun gain FPS n’est revendiqué.
- La cohérence de CyclesUntilEvent exige désormais la consultation de l’hôte : coût Release 0.647 → 2.506 ns. La protection de l’échéance est conservée.
- Le DMA progressif augmente de 8.10 % en Debug avec les vérifications effectives demandées ; Release est pratiquement neutre (-2.24 %). Les protections restent actives.
- Aucun profilage général, nouveau compilateur SH7095, simulation électrique supplémentaire ou optimisation d’une autre puce. La réserve MSTP4 du point 17 reste inchangée.

Journaux conservés : `artifacts/sh7095-review-2dbe614/validation-{Debug,Release}.log`, `state-32x-{Debug,Release}.log` et `cost-{Debug,Release}-{A1,B1,B2,A2}.log`. Les mesures ont été faites après toute la mise en place, pas après chaque ligne. Les sources du banc, ses sorties de compilation et les copies d’assemblies sont supprimées après exploitation ; le protocole et les échantillons restent conservés.
