# **SH7095 — Audit architectural**

## **1. Emplacement architectural**

Le dossier actuel contient deux fichiers :

| Fichier             | Taille        |
| ------------------- | ------------- |
| `Sh7095.cs`         | 31 806 octets |
| `Sh7095.Context.cs` | 2 747 octets  |

**Le SH7095 doit rester dans Chips, mais pas dans Controllers.**

Il représente un microcontrôleur complet intégrant :

- Processeur SH-2.
- Cache de 4 Kio.
- DMAC — contrôleur DMA.
- INTC — contrôleur d'interruptions.
- DIVU — unité de division.
- FRT — timer libre.
- WDT — watchdog.
- SCI — interface série.
- BSC — contrôleur de bus.
- Gestion de la mémoire et des registres internes.

Le constructeur instancie directement le processeur :

```
Cpu = Sh2<CpuBus>.CreateNative(
    new CpuBus(this), external.GetType());
```

Ce n'est donc pas un simple contrôleur périphérique.

**Emplacement actuel :**

```
src/RetroMediaLab.Chips/Controllers/Hitachi/SH7095/
```

**Nouvel emplacement :**

```
src/RetroMediaLab.Chips/CPU/Hitachi/SH7095/
```

Le moteur d'exécution SH-2 générique reste dans `CPU/Hitachi/SH2/`. Le SH7095 constitue son intégration dans une puce complète.

## **2. Arborescence cible**

```
CPU/Hitachi/SH7095/
├── Constants/
│   ├── Sh7095.Constants.cs
│   ├── Sh7095.Bus.Constants.cs
│   ├── Sh7095.Cache.Constants.cs
│   ├── Sh7095.Context.Constants.cs
│   ├── Sh7095.DIVU.Constants.cs
│   ├── Sh7095.DMAC.Constants.cs
│   ├── Sh7095.FRT.Constants.cs
│   ├── Sh7095.INTC.Constants.cs
│   ├── Sh7095.Memory.Constants.cs
│   ├── Sh7095.Register.Constants.cs
│   ├── Sh7095.SCI.Constants.cs
│   └── Sh7095.WDT.Constants.cs
│
├── Enums/
│   └── Sh7095.Memory.Mode.cs
│
└── Services/
    ├── Sh7095.cs
    │
    ├── Bus/
    │   ├── Sh7095.Bus.cs
    │   ├── Sh7095.Bus.Cpu.cs
    │   ├── Sh7095.Bus.Cpu.Memory.cs
    │   ├── Sh7095.Bus.Cpu.Compilation.cs
    │   ├── Sh7095.Bus.Cpu.Timing.cs
    │   ├── Sh7095.Bus.Cpu.Interrupt.cs
    │   └── Sh7095.Bus.WaitStates.cs
    │
    ├── Cache/
    │   ├── Sh7095.Cache.cs
    │   ├── Sh7095.Cache.Control.cs
    │   ├── Sh7095.Cache.Lookup.cs
    │   ├── Sh7095.Cache.Load.cs
    │   ├── Sh7095.Cache.Update.cs
    │   ├── Sh7095.Cache.Purge.cs
    │   └── Sh7095.Cache.AddressArray.cs
    │
    ├── Compilation/
    │   ├── Sh7095.Compilation.cs
    │   ├── Sh7095.Compilation.Tracking.cs
    │   └── Sh7095.Compilation.Mapping.cs
    │
    ├── Context/
    │   ├── Sh7095.Context.cs
    │   ├── Sh7095.Context.Save.cs
    │   └── Sh7095.Context.Load.cs
    │
    ├── DIVU/
    │   └── Sh7095.DIVU.cs
    │
    ├── DMAC/
    │   ├── Sh7095.DMAC.cs
    │   ├── Sh7095.DMAC.Request.cs
    │   ├── Sh7095.DMAC.Transfer.cs
    │   └── Sh7095.DMAC.Timing.cs
    │
    ├── FRT/
    │   ├── Sh7095.FRT.cs
    │   ├── Sh7095.FRT.Capture.cs
    │   ├── Sh7095.FRT.Compare.cs
    │   └── Sh7095.FRT.Timing.cs
    │
    ├── INTC/
    │   ├── Sh7095.INTC.cs
    │   └── Sh7095.INTC.External.cs
    │
    ├── Memory/
    │   ├── Sh7095.Memory.cs
    │   ├── Sh7095.Memory.Read.cs
    │   ├── Sh7095.Memory.Write.cs
    │   └── Sh7095.Memory.Fetch.cs
    │
    ├── Registers/
    │   ├── Sh7095.Register.cs
    │   ├── Sh7095.Register.Read.cs
    │   └── Sh7095.Register.Write.cs
    │
    ├── Reset/
    │   └── Sh7095.Reset.cs
    │
    ├── SCI/
    │   ├── Sh7095.SCI.cs
    │   ├── Sh7095.SCI.Receive.cs
    │   ├── Sh7095.SCI.Transmit.cs
    │   └── Sh7095.SCI.Timing.cs
    │
    ├── Timing/
    │   ├── Sh7095.Timing.cs
    │   ├── Sh7095.Timing.Synchronize.cs
    │   └── Sh7095.Timing.Event.cs
    │
    └── WDT/
        ├── Sh7095.WDT.cs
        └── Sh7095.WDT.Timing.cs
```

Les acronymes correspondent aux unités matérielles du SH7095 et permettent de retrouver directement les sections correspondantes du manuel Hitachi.

## **3. Répartition exacte du code existant**

| Fichier cible                    | Méthodes ou responsabilités                                                                                           |
| -------------------------------- | --------------------------------------------------------------------------------------------------------------------- |
| `Sh7095.cs`                      | Constructeurs, propriété `Cpu`, `Execute`                                                                             |
| **Bus/**                         |                                                                                                                       |
| `Sh7095.Bus.cs`                  | `_external`, `_busSlave`                                                                                              |
| `Sh7095.Bus.Cpu.cs`              | Déclaration de la structure `CpuBus`                                                                                  |
| `Sh7095.Bus.Cpu.Memory.cs`       | Accès mémoire de `CpuBus`, `GetNativeReadCache`, `GetNativeReadMap`                                                   |
| `Sh7095.Bus.Cpu.Compilation.cs`  | `CodeVersion`, `CodeEpoch`, `MarkCode`, `FetchMapVersion`, `TryMapFetch`                                              |
| `Sh7095.Bus.Cpu.Timing.cs`       | `TryGetNativeIdleClocks`, `CyclesUntilEvent`, `NextEventCycle`, `IsTimedAccess`, `AdvanceCycles`, `DeferClockUpdates` |
| `Sh7095.Bus.Cpu.Interrupt.cs`    | `AcknowledgeInterrupt`                                                                                                |
| `Sh7095.Bus.WaitStates.cs`       | `WaitStates`, `MaximumWaitStates`                                                                                     |
| **Cache/**                       |                                                                                                                       |
| `Sh7095.Cache.cs`                | `_cache`, `_valid`, `_lru`, `_tags`                                                                                   |
| `Sh7095.Cache.Control.cs`        | Traitement du registre CCR extrait de `WriteInternalByte`                                                             |
| `Sh7095.Cache.Lookup.cs`         | `FindLine`                                                                                                            |
| `Sh7095.Cache.Load.cs`           | `LoadCacheLine`                                                                                                       |
| `Sh7095.Cache.Update.cs`         | `UpdateCached`                                                                                                        |
| `Sh7095.Cache.Purge.cs`          | `Purge`                                                                                                               |
| `Sh7095.Cache.AddressArray.cs`   | `ReadAddressArray`, écriture des tags extraite de `Write8`                                                            |
| **Compilation/**                 |                                                                                                                       |
| `Sh7095.Compilation.cs`          | `_codeVersions`, `_compiledCacheWords`, `_codeEpochCounter`, `_fetchMapVersion`, `CacheCodeEpoch`                     |
| `Sh7095.Compilation.Tracking.cs` | `ResetCodeTracking`, `MarkCode`, `MarkCacheWords`                                                                     |
| `Sh7095.Compilation.Mapping.cs`  | `TryMapFetch`, `GetNativeReadMap`, `_nativeReadPolicy`                                                                |
| **Context/**                     |                                                                                                                       |
| `Sh7095.Context.cs`              | `CanLoadContext`                                                                                                      |
| `Sh7095.Context.Save.cs`         | `SaveContext`                                                                                                         |
| `Sh7095.Context.Load.cs`         | `LoadContext`                                                                                                         |
| **DIVU/**                        |                                                                                                                       |
| `Sh7095.DIVU.cs`                 | `Divide`                                                                                                              |
| **DMAC/**                        |                                                                                                                       |
| `Sh7095.DMAC.cs`                 | `_inDma`, `_dmaBudget`, `DmaReady`                                                                                    |
| `Sh7095.DMAC.Request.cs`         | `_dreq`, `Dreq`, `SetDreq`                                                                                            |
| `Sh7095.DMAC.Transfer.cs`        | `TransferDma`                                                                                                         |
| `Sh7095.DMAC.Timing.cs`          | `RunDma`, échéance DMA                                                                                                |
| **FRT/**                         |                                                                                                                       |
| `Sh7095.FRT.cs`                  | `_frtRemainder`, `_ocra`, `_ocrb`                                                                                     |
| `Sh7095.FRT.Capture.cs`          | `CaptureTimerInput`                                                                                                   |
| `Sh7095.FRT.Compare.cs`          | Accès aux registres OCR A/B                                                                                           |
| `Sh7095.FRT.Timing.cs`           | Calcul du compteur, comparaisons, débordement, échéances et `UseCoalescedLatchedTimerEvents`                          |
| **INTC/**                        |                                                                                                                       |
| `Sh7095.INTC.cs`                 | `UpdateInterrupt`                                                                                                     |
| `Sh7095.INTC.External.cs`        | `_externalLevel`, `_externalVector`, `SetExternalInterrupt`                                                           |
| **Memory/**                      |                                                                                                                       |
| `Sh7095.Memory.cs`               | `MemoryMode`, `_memoryMode`                                                                                           |
| `Sh7095.Memory.Read.cs`          | `Read8`, `Read16`, `Read32`                                                                                           |
| `Sh7095.Memory.Write.cs`         | `Write8`, `Write16`, `Write32`                                                                                        |
| `Sh7095.Memory.Fetch.cs`         | Les deux surcharges de `Fetch16`                                                                                      |
| **Registers/**                   |                                                                                                                       |
| `Sh7095.Register.cs`             | `_io`, `Io32`, `SetIo32`                                                                                              |
| `Sh7095.Register.Read.cs`        | `ReadInternalByte`, `SynchronizeInternalRead`                                                                         |
| `Sh7095.Register.Write.cs`       | `WriteInternalByte`                                                                                                   |
| **Reset/**                       |                                                                                                                       |
| `Sh7095.Reset.cs`                | `Reset`                                                                                                               |
| **SCI/**                         |                                                                                                                       |
| `Sh7095.SCI.cs`                  | `_serialReady`, `SerialTransmitted`                                                                                   |
| `Sh7095.SCI.Receive.cs`          | `ReceiveSerial`                                                                                                       |
| `Sh7095.SCI.Transmit.cs`         | Déclenchement et fin de transmission                                                                                  |
| `Sh7095.SCI.Timing.cs`           | Calcul de l'échéance série                                                                                            |
| **Timing/**                      |                                                                                                                       |
| `Sh7095.Timing.cs`               | `Ticks`, `AdvanceCycles`, `_peripheralTicks`, `_nextPeripheralEvent`                                                  |
| `Sh7095.Timing.Synchronize.cs`   | `SynchronizePeripherals`                                                                                              |
| `Sh7095.Timing.Event.cs`         | `SchedulePeripheralEvent`                                                                                             |
| **WDT/**                         |                                                                                                                       |
| `Sh7095.WDT.cs`                  | `_wdtRemainder`, écritures protégées WTCSR/WTCNT                                                                      |
| `Sh7095.WDT.Timing.cs`           | Avancement du watchdog et calcul de son échéance                                                                      |

## **4. Particularités importantes**

- La structure `CpuBus` doit rester une `readonly partial struct` imbriquée dans `Sh7095`. Son découpage ne doit pas introduire de boxing ni modifier la spécialisation générique de `Sh2<CpuBus>`.
- Les politiques `Cached` et `DirectMapped` doivent rester distinctes. Elles ne constituent pas deux variantes physiques du SH7095, mais deux modes d'émulation.
- Les opérations de compilation native doivent rester séparées du fonctionnement matériel du cache.
- Le format de sauvegarde du contexte de **6 208 octets** doit être conservé à cette étape.
- Ne pas introduire de nouvelles allocations, indirections ou abstractions inutiles pendant la restructuration.

## **5. Réorganisation des tests**

Déplacer les tests existants :

```
tests/RetroMediaLab.Chips.Tests/
└── CPU/
    └── Hitachi/
        └── SH7095/
            ├── Sh7095.Tests.DMAC.cs
            ├── Sh7095.Tests.FRT.cs
            └── Sh7095.Tests.Shared.cs
```

Répartir `Sh7095TimerTests.cs`, qui contient actuellement aussi des tests DMA.

## **6. Verdict**

L'emplacement actuel dans `Controllers` est incorrect. Le SH7095 doit rejoindre les processeurs Hitachi dans `CPU`.

Le découpage proposé concerne exclusivement le code existant. Certaines unités matérielles, notamment le BSC, ne disposent pas encore d'une implémentation complète identifiable dans ces deux fichiers : inutile de créer des fichiers vides pour elles.

Les corrections matérielles et les optimisations seront traitées séparément, après validation de la restructuration.

Aucun fichier du dépôt n'a été modifié. Aucun nouveau contrôle du code ni test n'a été effectué depuis l'audit précédent.

**Je t'ai également préparé le fichier Markdown complet**, histoire que tu ne sois pas encore emmerdé par l'interface pour le copier dans Codex.

**SH7095-audit-architectural.md**

Audit complet, arborescence et répartition des méthodes

Télécharger le fichier Markdown
## Exécution

- [x] Référence avant modification.
  - [x] Créer `artifacts/sh7095-reorganisation/Bench.csproj` et `Program.cs` : mesures intrinsèques mémoire/cache, registres, synchronisation et DMA, empreinte du contexte ; conserver les résultats Debug/Release dans ce document.
- [x] Déplacement et découpage de production.
  - [x] Créer les fichiers de l’arborescence cible ci-dessus dans `src/RetroMediaLab.Chips/CPU/Hitachi/SH7095/`, avec les membres indiqués ; conserver les signatures publiques, CpuBus imbriqué readonly partial, le format de contexte et les opérations existantes.
  - [x] Modifier les références et namespaces SH7095 dans SegaEmu et les tests existants ; supprimer les deux anciens fichiers de `Controllers/Hitachi/SH7095/` après répartition complète.
- [x] Répartition des tests.
  - [x] Créer `tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/SH7095/Sh7095.Tests.DMAC.cs`, `.FRT.cs` et `.Shared.cs` avec les tests et fixtures existants ; supprimer `Controllers/Hitachi/Sh7095TimerTests.cs`.
- [x] Validation ciblée.
  - [x] Modifier ce document avec les résultats des tests SH7095, cache natif SH2 et intégration puce 32X concernés, compilations Debug/Release ciblées et mesures avant/après ; ne corriger que les défauts de restructuration établis.
  - [x] Supprimer `artifacts/sh7095-reorganisation/` et ses sources temporaires après conservation des résultats, puis consigner la clôture ici.

### Référence avant découpage

.NET 10 x64, tiered compilation désactivée, chauffe 20 000 appels, cinq passages de 100 000 opérations, médianes et min/max en ns/opération. Banc intrinsèque sans machine complète ni interface.

| Scénario | Debug min / médiane / max | Release min / médiane / max |
|---|---:|---:|
| Lecture cache | 39,555 / 40,185 / 44,676 | 8,403 / 8,434 / 10,097 |
| Écriture cache | 88,452 / 96,263 / 104,363 | 27,370 / 29,225 / 38,391 |
| Registres OCR | 131,676 / 143,231 / 163,278 | 35,611 / 35,689 / 39,978 |
| Avancement timer | 12,788 / 16,516 / 18,269 | 2,597 / 2,598 / 2,665 |
| Programmation/transfert DMA | 3972,496 / 4051,621 / 4142,375 | 424,478 / 444,810 / 457,878 |

Contexte sauvegardé puis restauré : 6208 octets identiques ; SHA256 `79505FEDE93A17212F47F773224A648B4CAAB09BAF4727450E419C054F611B75`. Mémoire externe : `3225711CA79A7C7F68684738DC08FABF51902E853DD39BE5502E3AC25CEAF765`. Somme `2124432704`, ticks `70720000`. Le cœur créé par le banc libère son cache natif dans finally.

### Ajustement de validation du découpage

Les premiers contrôles après découpage passent (111 Debug, 111 Release), avec contexte et mémoire identiques. Première médiane Release après : cache lecture 9,134 ns, écriture 28,219 ns, OCR 41,819 ns, timer 2,600 ns, DMA 514,152 ns. Les extractions OCR/timers ajoutent des frontières d’appels : le surcoût OCR/DMA doit être éliminé avant clôture, sans modifier les calculs.

- [x] Modifier les seuls nouveaux helpers extraits dans `Services/Cache/Sh7095.Cache.Control.cs`, `Sh7095.Cache.AddressArray.cs`, `Services/FRT/Sh7095.FRT.Compare.cs`, `Sh7095.FRT.Timing.cs`, `Services/WDT/Sh7095.WDT.cs`, `Sh7095.WDT.Timing.cs`, `Services/SCI/Sh7095.SCI.Transmit.cs` et `Sh7095.SCI.Timing.cs` : demander l’inlining au JIT pour supprimer le coût des frontières d’extraction ; conserver strictement les corps.


### Résultat final

Déplacement terminé : 49 fragments Services, 12 fichiers Constants, un enum. CpuBus reste readonly partial, imbriqué, avec son constructeur et ses interfaces génériques ; pas de boxing, de nouvelle allocation ni d’adaptateur. Les algorithmes et valeurs des constantes restent identiques. Les trois fichiers de tests demandés reprennent les méthodes et fixtures existantes. Aucun fichier BSC vide ajouté.

Après demandes d’inlining aux seuls helpers extraits :

| Scénario | Debug avant → après (ns/op) | Release avant → après (ns/op) |
|---|---:|---:|
| Lecture cache | 40,185 → 41,398 | 8,434 → 8,444 |
| Écriture cache | 96,263 → 94,910 | 29,225 → 26,637 |
| Registres OCR | 143,231 → 150,393 | 35,689 → 37,411 |
| Avancement timer | 16,516 → 15,499 | 2,598 → 2,812 |
| Programmation/transfert DMA | 4051,621 → 4128,090 | 444,810 → 438,506 |

Min/max finaux Debug : 38,851–46,734 ; 88,849–112,018 ; 136,474–152,552 ; 12,476–18,428 ; 4059,657–4239,352 ns/op, dans cet ordre. Release : 8,405–11,681 ; 26,461–34,183 ; 35,819–39,007 ; 2,811–2,947 ; 435,194–467,543 ns/op.

Écarts des médianes Debug : +3,02 %, −1,40 %, +5,00 %, −6,16 %, +1,89 %. Release : +0,12 %, −8,86 %, +4,83 %, +8,24 %, −1,42 %. Le timer Release garde +0,214 ns par appel de 128 cycles ; cet écart est signalé, sans lancer une nouvelle optimisation matérielle. Une répétition Release sans recompilation donne 8,435 / 26,888 / 35,974 / 2,813 / 513,031 ns : DMA très dispersé (441,629–854,843 ns), aucun gain DMA revendiqué. La répétition confirme le faible écart du timer ; les autres plages se recouvrent largement. Aucun gain global ni FPS machine revendiqué.

Contexte et mémoire finaux strictement identiques aux empreintes de référence, avant et après restauration ; contexte toujours de 6208 octets, même somme et mêmes ticks. Les allocations préexistantes de la sérialisation restent inchangées.

Validation finale : **111/111 tests Debug (328 ms), 111/111 Release (339 ms)**. Contrôles existants DMAC/sans polling, FRT et échéances/coalescence, cache natif SH2, idle/bus et intégration des puces 32X. SegaEmu compile Debug (26,41 s) et Release (19,32 s). LocalEmulationTests compile Debug (15,33 s), BuildProjectReferences=false, sans reconstruction de tous les modules. Aucun nouveau test permanent ni campagne générale.

Aucun ancien namespace SH7095 dans src/tests. Les dossiers/fichiers antérieurs sont supprimés. Les anciennes documentations historiques conservent leurs références de commit. Aucun algorithme, format de sauvegarde ou délai matériel modifié.

Le premier script de déplacement a rencontré un fichier non UTF-8 lors d’un parcours trop large ; il a été remplacé par la liste précise des références trouvées avec rg. Aucun changement de ce fichier étranger au lot. Tous les processus de script, compilation et mesure sont terminés avant nettoyage.

Banc et scripts temporaires supprimés après conservation des résultats. Aucun commit créé automatiquement.
