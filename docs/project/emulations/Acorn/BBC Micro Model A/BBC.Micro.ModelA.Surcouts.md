# Analyse des surcoûts — BBC Micro Model A

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `9E391E8F8DDFE952FCFEC7B9ED754ECF93F07572B873DC58C438893684CE269C`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

1407 images en 30.01 s, soit 46.885 FPS sous instrumentation. CPU processus : 31.234 s ; **22.199 ms CPU/image**.

Thread 35068 : 19765 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.Tick() | 7,76 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services.Intel8271Drive.TickCore() | 6,15 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExecuteNmosPhase(bool) | 5,71 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.Tick() | 4,84 % |
| RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services.TeletextSaa5050.ClockHalfDots(int32) | 3,36 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Tick() | 2,70 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.PublishOutputs() | 2,64 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.PrepareTeletext(bool) | 2,53 % |
| RetroMediaLab.Chips.Video.Acorn.BbcMicro.VideoULA.Services.BbcVideoUla.ClockMasterPeriods(unsigned int32) | 2,49 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.Read(unsigned int16) | 2,03 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.StepNmos() | 1,98 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ReadNmosCycle(unsigned int16,unsigned int8&,bool) | 1,94 % |
| RetroMediaLab.Chips.IO.Acorn.SerialUla.BbcSerialUla.Services.BbcSerialUla.ClockInputs(bool,bool) | 1,88 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.AdvanceCharacter() | 1,84 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.RefreshCrtcSignals() | 1,76 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.RunFrame() | 99,92 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Step() | 98,07 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.StepNmos() | 97,00 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExecuteNmosPhase(bool) | 94,83 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ReadNmosCycle(unsigned int16,unsigned int8&,bool) | 76,82 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.Tick() | 72,50 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.Tick() | 69,81 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.Tick() | 40,17 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.Read(unsigned int16) | 9,75 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Disks.Tick() | 9,74 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.WriteNmosCycle(unsigned int16,unsigned int8) | 9,33 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services.Intel8271Drive.Tick() | 9,06 % |
| RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services.TeletextSaa5050.ClockHalfDots(int32) | 8,44 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Serial.Tick() | 8,12 % |
| RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services.Crtc6845.Tick() | 7,98 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : 9E391E8F8DDFE952FCFEC7B9ED754ECF93F07572B873DC58C438893684CE269C. Aucune correction de production.

## Mesure Debug Dynarec

424 images en 30.06 s, soit 14.105 FPS sous instrumentation. CPU processus : 38.797 s ; **91.502 ms CPU/image**.

Thread 51604 : 19696 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 90,58 % |
| System.Array.Clone() | 1,32 % |
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 1,28 % |
| RetroMediaLab.Chips.Common.Dynarec.Windows+Unwind.Unregister(int) | 1,10 % |
| System.Buffer.MemmoveInternal(unsigned int8&,unsigned int8&,unsigned int) | 0,98 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit.Verify(class IrBlock) | 0,66 % |
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.Video.UpdateRenderLine(value class System.ReadOnlySpan`1<unsigned int32>,int32,value class System.Span`1<unsigned int64>) | 0,35 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+Instruction.GetHashCode() | 0,23 % |
| System.Threading.PortableThreadPool+WorkerThread.MaybeAddWorkingWorker(class System.Threading.PortableThreadPool) | 0,20 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+Value.GetHashCode() | 0,20 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.ExportPortable6502() | 0,17 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CodeIdentity..ctor(value class FrontendContract,value class Target,value class CodeOptions,value class System.ReadOnlySpan`1<value class MemoryLayout>,class IrBlock) | 0,17 % |
| System.Runtime.InteropServices.NativeMemory.Free(void*) | 0,11 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Execute(value class ExecutionFrame*,value class Slot*,int32) | 0,11 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit.Inputs(class IrBlock,value class Instruction,value class System.Span`1<value class Value>) | 0,10 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services.BbcMicroMachine.RunFrame() | 99,96 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502.RunInstructionsWhile(class System.Func`1<bool>) | 99,46 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.RunWhile(class System.Func`1<bool>,bool) | 99,46 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 99,46 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 91,45 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.ObserveForCompilation(value class Key) | 5,86 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CodeIdentity..ctor(value class FrontendContract,value class Target,value class CodeOptions,value class System.ReadOnlySpan`1<value class MemoryLayout>,class IrBlock) | 2,30 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.Capture(value class Key) | 1,78 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend.CaptureInstructions(value class Key) | 1,78 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+CompilationQueue.Pump(class System.Action`1<class CompilationWork>) | 1,45 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.PublishCompilation(class CompilationWork) | 1,44 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+BindingRegistry.ReclaimCapacity(int32) | 1,36 % |
| RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502+PortableFrontend+PhaseEmitter.Compile(value class System.ReadOnlySpan`1<unsigned int8>) | 1,30 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit.Verify(class IrBlock) | 1,20 % |
| RetroMediaLab.Chips.Common.Dynarec.Native+SharedCodeCache`1[System.__Canon].TrimIdle() | 1,20 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste dynarec : confronter les transitions du moteur et les helpers presents dans les piles aux acces memoire et au scheduler ; mesurer leur part avant toute correction.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : 9E391E8F8DDFE952FCFEC7B9ED754ECF93F07572B873DC58C438893684CE269C. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 22,199 ms CPU/image ; dynarec : 91,502 ms CPU/image ; ecart observe : 312,18 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 28,01 | 29,31 | 30,45 |
| CPU processus (%) | 67,19 | 103,15 | 111,92 |
| Defauts de page/s | 1118,25 | 1775,22 | 2078,67 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 129,95 | 146,92 | 153,80 |
| CPU processus (%) | 92,30 | 127,62 | 163,06 |
| Defauts de page/s | 322,95 | 728,42 | 3624,21 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Couverture de trace — Debug Interpreter

19765 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

19696 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


## Historique consolidé avant MAJ 1

Résultats et observations issus de l’ancien fichier de corrections. Ils décrivent les versions et prototypes mentionnés, pas le build MAJ 1. Les anciens blocs de code de remplacement ont été retirés du fichier de corrections actif.

### Résultats constatés

| Configuration | Interpréteur (FPS) | Dynarec (FPS) | Écart dynarec/interpréteur | Entrées natives | Entrées / image CRTC |
|---|---:|---:|---:|---:|---:|
| Debug | 48.994 | 6.905 | -85.91 % | 8,182,449 | 39338.7 |
| DebugOptimized | 328.931 | 44.351 | -86.52 % | 52,862,907 | 39716.7 |
| Release | 308.140 | 42.231 | -86.29 % | 50,306,764 | 39705.4 |

Six passages effectués : 10 secondes réelles de chauffe, puis au moins 30 secondes réelles de mesure, un seul passage par configuration. Le compteur est celui du CRTC. L’état initial, son empreinte vidéo et le média sont identiques dans les six configurations. Les entrées natives sont des **entrées du moteur**, pas des instructions invitées. Les nombres d’images finales diffèrent puisque la durée réelle de mesure est fixe. Le résultat établit une sous-performance du mode dynarec sur ce scénario ; il ne quantifie pas isolément le coût de chaque fonction.

### État et validations de la correction

Pour valider ce remplacement : compiler AcornEmu et le banc dans les trois configurations, contrôler sur un nombre fixe de frames l’égalité des registres/RAM/CRTC/VIA/audio entre interpréteur et dynarec, préserver les tests existants de phases et de chargement direct, puis reprendre les six passages depuis le même état. Comparer les FPS et les entrées natives avec cette référence. Conserver les lignes de référence et ajouter une ligne de correction au tableau, sans les remplacer.

### 2. Fin de frame : préserver la frontière d’instruction

Comparaison directe des DLL Reference Debug initiales avec la première application de RunWhile : **12 frames différentes sur 16** en mode RealTime ; **16/16 strictement identiques** en mode Direct. À la première divergence, frame 1, la référence finit à 81 748 993 cycles, le pilote continu à 81 748 992 ; X et la phase d’instruction diffèrent également. Il ne faut donc pas déclarer la première application neutre fonctionnellement.

### Validation du raccordement ajusté

Comparaison directe avec les DLL Debug initiales de `Reference/Debug/`, dont l’empreinte Acorn est vérifiée identique à celle chargée par le banc de référence : **32/32 frames identiques**, sur 16 frames successives en mode RealTime et 16 en mode Direct. Les contextes complets sont comparés sans filtrage, y compris les phases CPU et les horloges ; les empreintes des images et du PCM sont identiques. La cassette est vide dans les deux séries. Le mode Direct garde volontairement l’ancienne boucle même cassette vide.
L’état Elite utilisé pour les FPS contient `Tape.Settings.Mode = 0`, soit RealTime ; avec le dynarec activé, il emprunte donc le nouveau raccordement. Le contrôle ne prouve pas tous les usages des autres modèles BBC ni toutes les interactions cassette ; il couvre le scénario mesuré et le maintien du chemin Direct vide.

### Résultat de l’application

La correction est écrite dans `BbcMicroMachine.cs` et compilée en Debug, DebugOptimized et Release sans erreur ni avertissement. La dernière itération du quota reste traitée par Step ; la comparaison contre les DLL Reference donne 32/32 contextes complets, images et PCM identiques sur le parcours contrôlé.
| Dynarec | Avant (FPS) | Après (FPS) | Écart observé |
|---|---:|---:|---:|
| Debug | 6,905 | 8,200 | +18,76 % |
| DebugOptimized | 44,351 | 55,696 | +25,58 % |
| Release | 42,231 | 49,440 | +17,07 % |


### Contrôle après corrections Common et 6502

Les 32 frames du scénario Elite restauré ont des contextes complets, empreintes vidéo et PCM identiques entre le build RunWhile Release conservé et les premières corrections Common/6502. Les modes cassette RealTime et Direct sont couverts (16 frames chacun). Les nouvelles captures ne remplacent ni les états ni les screenshots de référence.
Le premier passage Release a produit 49,536 FPS puis une exception de saturation d’arène à la fermeture. Ce passage n’est pas un résultat de performance validé ; le défaut et sa correction appartiennent au [Dynarec Common](../../../../chips/Common/Dynarec.Common.Problemes.Corrections.md#8-saturation-de-larène-native-pendant-le-contrôle-machine). Les nouvelles mesures reprennent après la correction de capacité. Le tableau FPS de référence reste inchangé.

### FPS des prototypes documentés — Release

| Prototype | FPS | Écart face à RunWhile (49,440 FPS) | Observation |
|---|---:|---:|---|
| Capacité et regroupement initial | 38.757 | -21.61 % | Régression : non retenu comme optimisation |
| Partage des kernels par PC d’entrée | 55.720 | +12.70 % | Fermeture réussie |
| Identité conservée dans le pont callbacks | 60.574 | +22.52 % | Fermeture réussie |
| Allocation des registres selon leur survie aux appels | 63.978 | +29.40 % | Fermeture réussie |

Dernier prototype : 1920 frames en 30.0105233 s ; 191105 entrées natives pendant la fenêtre. Bindings : 9520 → 10830 ; kernels de code partagé : 442 → 610 ; retraits pendant la mesure : 0. DLL Chips SHA-256 : `EAA8693B2276DED9B4DEA8880455B45E531199F051FFE39A4DEA15D16B0E6CA4`.
Ces passages successifs montrent des écarts observés, pas une attribution indépendante parfaite de chaque gain : la charge hôte concurrente autorisée n’est pas maîtrisée. Aucun FPS sous instrumentation n’est inclus. Debug/DebugOptimized ne sont pas poursuivis, conformément à la priorité suivante donnée au moteur commun. Le dynarec reste nettement plus lent que l’interpréteur historique ; le chantier n’est pas déclaré optimisé ni terminé.
Le prototype suivant, synchronisation d’état Common conditionnée aux écritures IR, atteint **77.912 FPS Release** (+57.59 % observés face à RunWhile). Fenêtre : 2338 frames en 30.0080741 s ; 0 retrait ; 634 kernels partagés pour 11046 bindings. SHA-256 Chips : `CBCAB33565B3CD80DE0CCFE0F75CDC5A5C59DD419B3E7782D0F1D0D981795E29`. Ce résultat porte uniquement sur le prototype documentaire ; aucun fichier Chips de production n’est modifié.
Le dernier passage déjà engagé avant l’arrêt des tests, partage de l’identité IR Common, termine à **81.129 FPS Release** (+64.09 % observés face à RunWhile). 655 identités IR sont retenues pour 11160 bindings. SHA-256 Chips : `930EB981B122D76435A6ECDAFB2963495C4BCCA97985971127C86E1AFF5932D5`. Aucun nouvel essai n’est lancé ; l’audit continue uniquement dans les documents.

### Document utilisateur — corrections du chemin natif Common

Résultat terminé : **10.759 FPS**, 323 frames CRTC en 30.0204456 s après 10 s de chauffe. Dynarec demandé et actif : vrai ; 17911 entrées natives pendant la fenêtre. Fermeture complète du processus : code de sortie 0, aucune exception.
| Debug dynarec — Elite | FPS | Écart observé |
|---|---:|---:|
| Référence `36107b1f9` | 6.905 | — |
| Raccordement RunWhile préexistant | 8.200 | — |
| RunWhile + document Execution.Corrections | 10.759 | +31.22 % vs RunWhile |

Bindings : 4919 → 7162 ; kernels partagés : 4919 → 7162 ; retraits : 0. Le code continue à se compiler pendant la fenêtre ; il ne s’agit pas d’une mesure intrinsèque exclusivement à chaud. La charge hôte n’est pas maîtrisée : l’écart est observé sur un passage, pas isolé par A/B/B/A. Le dynarec reste très inférieur aux 48,994 FPS interpréteur Debug historiques.
Résultat brut : `artifacts/Tests_Machines/Acorn/BBC Micro Model A/Results/Bbc.Micro.ModelA.ExecutionCorrections.Debug.Dynarec.json`. Chips Debug SHA-256 : `E42295AD2822CA24C2B85650CF88FF0F9BE48F9CB9799C8BB3F62D91DE0DC9A8`. Les builds sont conservés pour réutilisation. Aucun autre test ni compilation Release/DebugOptimized effectué dans cette passe ; aucune proposition supplémentaire de l’audit n’est intégrée.

### Ajout des corrections Common au document utilisateur

Premier passage Common Debug : **9,271 FPS**, contre 10,759 avec le document utilisateur seul (**−13,83 % observés**). 279 frames en 30,0927287 s ; 21 367 entrées natives, 399 retraits de bindings. Résultat terminé sans exception. L’écart doit être confirmé avant toute conclusion causale.
Contrôle à nombre fixe de frames : **32/32 identiques** à `Bbc.Micro.ModelA.Snapshot.Corrections.Before.json` : contexte machine complet, empreintes vidéo et PCM, frontière d’instruction ; 16 frames cassette RealTime et 16 Direct. Comparaison enregistrée dans `Bbc.Micro.ModelA.Common.Debug.Comparison.json`.

### Confirmation Debug avec les deux builds conservés

| Version | Passage 1 | Passage 2 | Minimum | Moyenne / médiane | Maximum |
|---|---:|---:|---:|---:|---:|
| A — document utilisateur | 10.759 | 10.473 | 10.473 | 10.616 | 10.759 |
| B — avec ajouts Common | 9.271 | 9.863 | 9.271 | 9.567 | 9.863 |

Valeurs en FPS. Écart observé : **-9.88 %**. Les deux passages B restent inférieurs aux deux A ; la charge hôte n’est pas maîtrisée et les premiers passages sont séparés par le travail de validation. Cela confirme une différence sur ces relevés sans isoler chaque correction. **Aucun gain de performance validé pour cette combinaison.**

### `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Constants/BbcMicroIoConstants.cs`

Validation Debug multi-instructions : **160/160 tests ciblés réussis**, incluant l’exécution native forcée, 24 échéances d’un bloc multi-instructions NMOS/CMOS, modification d’opcode et signaux. **32/32 frames BBC identiques** à la référence conservée : contextes complets, vidéo et PCM, modes RealTime et Direct. Compilation sans erreur ni avertissement. La mesure FPS suit avec le même état Elite.
La variante sans préparation redondante par cycle atteint **10,285 FPS Debug** (contre 8,814 avec frontières seules et 7,299 pour la première capture). Ce n’est pas encore un gain face au document utilisateur seul. Le build instrumenté sert uniquement au diagnostic : 45,7 % de recompilations et environ 78 % du temps moteur dans les corps gérés des callbacks.

### Raccordement des lectures natives

Validation : **32/32 états machine complets, vidéo et PCM identiques** à `Bbc.Micro.ModelA.Snapshot.Corrections.Before.json`. Les fichiers de scénario, ROM, état et capture existants sont réutilisés.

### Renouvellement de la référence — 19 décembre 2026

Ancienne référence `36107b1f9`, Elite, chauffe 10 s puis mesure 30 s : Debug interpréteur 48,994 FPS ; Debug dynarec 6,905 FPS ; DebugOptimized interpréteur 328,931 FPS ; DebugOptimized dynarec 44,351 FPS ; Release interpréteur 308,140 FPS ; Release dynarec 42,231 FPS.

### Référence renouvelée du worktree courant

| Configuration | Interpréteur (FPS) | Dynarec (FPS) |
|---|---:|---:|
| Debug | 53,299 | 16,206 |
| DebugOptimized | 318,795 | 73,374 |
| Release | 304,410 | 59,704 |

Constat de performance Debug : le dynarec actif reste environ 3,29 fois plus lent que l'interpréteur sur cette scène. Pistes à examiner après la campagne : écritures RAM et pile encore traitées par phases, regroupement des instructions entre événements observables et synchronisations d'état restantes. Ce sont des pistes, pas des corrections validées. Aucun nouveau défaut fonctionnel n'est établi par ce seul écart de FPS.
Constat DebugOptimized : 318,795 FPS interpréteur contre 73,374 FPS dynarec actif, soit environ 4,34 fois moins. Le relevé compte 62 409 retraits de bindings en 30 secondes ; ce volume motive une piste sur la pression de l'arène et les recompilations, en plus des callbacks déjà identifiés. Le nombre de retraits ne prouve pas à lui seul leur coût ; aucun profilage supplémentaire ni correction n'est engagé pendant cette relance.
Constat Release : 59,704 FPS dynarec actif contre 304,410 FPS interpréteur ; 50 335 retraits de bindings. Release dynarec est aussi inférieur au passage DebugOptimized (73,374 FPS). Pistes : variation de charge hôte, placement/code généré ou différences de configuration ; cette série unique ne permet pas de trancher. Les résultats restent publiés tels que mesurés. Aucun plantage ni échec d'acquisition pendant les six passages.
Builds conservés : `Reference/{Debug,DebugOptimized,Release}/Current/` du dossier BBC Micro Model A. État de départ et empreinte vidéo initiale identiques dans les six JSON de référence. Les anciennes références chiffrées restent consignées ci-dessus.

## MAJ 1 — FPS du commit ec1e26867

Elite depuis `States/Bbc.Micro.ModelA.Elite.json`, 32 Kio, ROM et média du référentiel ; 10 s de chauffe et 30 s de mesure, compteur CRTC. Builds courants dans `Current/<Configuration>/`, références conservées dans `Reference/<Configuration>/`. Un seul passage par case dans l’ordre du tableau. Charge hôte non maîtrisée : les écarts face aux valeurs historiques ne prouvent pas un gain causal isolé.

| Configuration | Moteur | Référence FPS | MAJ 1 FPS | Écart | Images | Durée (s) | Entrées natives |
|---|---|---:|---:|---:|---:|---:|---:|
| Debug | Interpreter | 53.299 | 49.843 | -6.48 % | 1496 | 30.0142787 | 0 |
| Debug | Dynarec | 16.206 | — | — | — | — | — |
| DebugOptimized | Interpreter | 318.795 | — | — | — | — | — |
| DebugOptimized | Dynarec | 73.374 | — | — | — | — | — |
| Release | Interpreter | 304.410 | — | — | — | — | — |
| Release | Dynarec | 59.704 | — | — | — | — | — |

MAJ 1 Debug interpréteur : empreintes de l’état initial, de la vidéo initiale, MOS, BASIC et média identiques au JSON de référence ; cassette RealTime, mémoire 32 Kio. Aucune entrée native, comme attendu. Fermeture du processus réussie.
