# Analyse des surcoûts — Dreamcast

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `FD4DB29B631190CE9709F70F6DB5E4DC8AB2BBFA4EA40E2C5B198BD6798B2BC1`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.




## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.

## Mesure Debug Interpreter

179 images en 30.111 s, soit 5.945 FPS sous instrumentation. CPU processus : 30.625 s ; **171.089 ms CPU/image**.

Thread 46936 : 19912 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI.Arm7Di.ExecuteInstruction(unsigned int32,int32&,bool) | 29,61 % |
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 11,43 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Interpreter.Run() | 10,70 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4AddressSpace.Read16(unsigned int32) | 3,36 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Interpreter.CalculateInnerProduct(class RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Context,value class System.ReadOnlySpan`1<float32>,value class System.ReadOnlySpan`1<float32>,int32,value class RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4FpuCause&) | 2,80 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Context.get_FloatingRegisters() | 2,31 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Context.GeneralRegister(int32) | 2,30 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Context.get_Data() | 2,17 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Context.FloatingBits(int32) | 2,14 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4AddressSpace.Read(unsigned int32) | 1,73 % |
| RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI.Arm7Di.get_ArmNextPC() | 1,62 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Cycles.CountCycles(class RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4OpcodeDescriptor) | 1,59 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Context.get_Fpscr() | 1,41 % |
| RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI.Arm7Di.RunInterpreter(unsigned int32) | 1,38 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Context.get_NativeAddress() | 1,37 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame(class System.Action) | 99,94 % |
| DreamcastFpsReference.Frame(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore) | 99,94 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame() | 99,94 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.RunInternal() | 98,72 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.ExecuteDreamcastFrame(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator) | 98,72 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Render() | 98,72 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Run() | 98,72 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Interpreter.Run() | 98,72 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Execution.Run() | 98,72 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Interpreter.UpdateSystemInterrupts() | 47,96 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Scheduler.Tick(int32) | 47,57 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Scheduler.HandleCallback(int32) | 47,40 % |
| RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI.Arm7Di.RunSelected(unsigned int32) | 47,12 % |
| RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI.Arm7Di.Run(unsigned int32) | 47,12 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4DreamcastAudioClock.AicaUpdate(int32,int32,int32,int) | 47,12 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Releves locaux : Profiling/Surcouts/Interpreter/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : FD4DB29B631190CE9709F70F6DB5E4DC8AB2BBFA4EA40E2C5B198BD6798B2BC1. Aucune correction de production.

## Mesure Debug Dynarec

37 images en 30.846 s, soit 1.2 FPS sous instrumentation. CPU processus : 46.781 s ; **1264.358 ms CPU/image**.

Thread 5576 : 20054 echantillons dans la fenetre Go/Measured. Thread selectionne par le plus grand nombre de piles RML ; les autres threads sont comptes dans le JSON. Les parts sont des temps de thread echantillonnes, pas des nombres d appels ni des compteurs CPU materiels.

| Fonction exclusive | Part |
|---|---:|
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 73,43 % |
| System.Threading.Monitor.Enter_Slowpath(class System.Object) | 11,50 % |
| System.Buffer.MemmoveInternal(unsigned int8&,unsigned int8&,unsigned int) | 1,86 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit.Verify(class IrBlock) | 1,85 % |
| System.Array.Clone() | 1,43 % |
| System.Buffer.BulkMoveWithWriteBarrier(unsigned int8&,unsigned int8&,unsigned int) | 1,19 % |
| RetroMediaLab.Chips.Common.Dynarec.Windows+Unwind.Unregister(int) | 0,91 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+Instruction.GetHashCode() | 0,38 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit.Inputs(class IrBlock,value class Instruction,value class System.Span`1<value class Value>) | 0,37 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+Value.GetHashCode() | 0,32 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 0,27 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableFrontend.RefreshControlKey() | 0,24 % |
| System.Threading.PortableThreadPool+WorkerThread.MaybeAddWorkingWorker(class System.Threading.PortableThreadPool) | 0,22 % |
| Vortice.Direct3D11.ID3D11DeviceContext.Map(class Vortice.Direct3D11.ID3D11Resource,unsigned int32,value class Vortice.Direct3D11.MapMode,value class Vortice.Direct3D11.MapFlags,value class Vortice.Direct3D11.MappedSubresource&) | 0,19 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Interpreter.ExecuteOpcode(unsigned int16) | 0,16 % |

### Fonctions RML inclusives

| Fonction et descendants | Part |
|---|---:|
| DreamcastFpsReference.Frame(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore) | 100,00 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame(class System.Action) | 100,00 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.RunFrame() | 100,00 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Render() | 99,68 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore.ExecuteDreamcastFrame(class RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator) | 99,68 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Run() | 99,68 % |
| RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.RunInternal() | 99,68 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Execution.Run() | 99,68 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4RecompilerDriver.Run() | 99,68 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.Run(unsigned int64) | 99,49 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableFrontend.RunSlice() | 89,65 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&) | 81,48 % |
| RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.ObserveForCompilation(value class Key) | 11,07 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Scheduler.HandleCallback(int32) | 10,02 % |
| RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4Interpreter.UpdateSystemInterrupts() | 10,02 % |

Les parts inclusives se recouvrent. Les piles non resolues et le code natif peuvent limiter la precision ; la charge hote est non maitrisee. Les FPS sous instrumentation ne remplacent pas les references.

Piste dynarec : confronter les transitions du moteur et les helpers presents dans les piles aux acces memoire et au scheduler ; mesurer leur part avant toute correction.

Releves locaux : Profiling/Surcouts/Dynarec/PerfMon.json, Piles.MainThread.json, Profile.Summary.json et Cpu.nettrace. SHA Chips : FD4DB29B631190CE9709F70F6DB5E4DC8AB2BBFA4EA40E2C5B198BD6798B2BC1. Aucune correction de production.

## Comparaison mesuree

Interpreteur : 171,089 ms CPU/image ; dynarec : 1264,358 ms CPU/image ; ecart observe : 639,00 %. Valeurs sous instrumentation, sans attribution causale automatique au moteur.


### CPU par thread — Debug Interpreter

| Thread OS | Temps CPU (s) | Part du CPU processus observee |
|---|---:|---:|
| 46936 | 28,766 | 93,93 % |
| 32280 | 1,422 | 4,64 % |
| 34164 | 0,203 | 0,66 % |
| 38400 | 0,078 | 0,26 % |
| 29320 | 0,062 | 0,20 % |

Deltas observes pendant la fenetre ; les threads termines avant le releve final ne sont pas inclus. Les parts peuvent donc ne pas totaliser 100 %.

Le thread principal du classement de piles est aussi le plus consommateur CPU dans ces compteurs.

### CPU par thread — Debug Dynarec

| Thread OS | Temps CPU (s) | Part du CPU processus observee |
|---|---:|---:|
| 5576 | 28,844 | 61,66 % |
| 53132 | 3,328 | 7,11 % |
| 52476 | 3,328 | 7,11 % |
| 47688 | 2,953 | 6,31 % |
| 22932 | 2,906 | 6,21 % |

Deltas observes pendant la fenetre ; les threads termines avant le releve final ne sont pas inclus. Les parts peuvent donc ne pas totaliser 100 %.

Le thread principal du classement de piles est aussi le plus consommateur CPU dans ces compteurs.

### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 339,35 | 370,27 | 428,43 |
| CPU processus (%) | 78,10 | 101,05 | 108,38 |
| Defauts de page/s | 314,76 | 1199,77 | 2433,06 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 281,70 | 315,43 | 339,20 |
| CPU processus (%) | 4,63 | 147,59 | 182,61 |
| Defauts de page/s | 318,32 | 1937,17 | 8878,85 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Pistes AICA et compilation

En interpreteur, Arm7Di.ExecuteInstruction represente 29,61 % exclusifs du thread echantillonne, contre 10,70 % pour Sh4Interpreter.Run ; Read16 du SH4 represente aussi 3,36 %. Le CPU audio ARM7DI est donc un poste a examiner dans cette scene, avec ses appels et budgets fournis par AICA. Une optimisation du SH4 seul ne cible pas tous les postes mesures.

En dynarec, RunNative masque une grande partie du detail natif. Jit.Verify et les copies memoire apparaissent aussi dans les fonctions nommees. Piste : distinguer compilation/verification du travail des blocs chauds et examiner les petits budgets du CPU audio ; conserver les echeances audio et le PCM. Ces profils ne permettent pas de compter precisement les instructions ni callbacks.

### Couverture de trace — Debug Interpreter

19912 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

20054 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


## Défauts du lot Blocs 16

- SH-4 : le plafond frontend de bindings provoquait des invalidations d'octets pour une simple éviction, en concurrence avec la capacité réelle de l'arène. Le cache natif est maintenant géré par Common ; le frontend ne nettoie que ses métadonnées retirées.
- SH-4 : la réservation du suffixe et le calcul des sorties étaient répétés à chaque instruction. Une réservation à l'entrée est conservée, avec les contrôles de mode et la facturation existants.
- SH-4 : les opérandes F32 transitaient par un scratch pour changer leur vue I32/F32. Les banques FR/XF disposent désormais de vues F32 directes ; le réordonnancement des mots doubles reste explicite.
- SH-4 : la reprise d'un helper coupait le suffixe avant l'instruction suivante, et la validation de traduction confondait ensuite clé architecturale et ancienne clé de continuation. Les deux parcours ont été raccordés séparément.
- ARM7DI intégré à AICA : les grands switch interprétés sont répartis en méthodes de taille réduite ; les conditions ARM utilisent une table de données et la boucle conserve sa vue des registres.
- Common : ForwardLocals recalculait les mêmes intersections de champs lors des observations et invalidations. Ces intersections sont mémorisées pour la passe, avec les mêmes alias et effets.
- Publication flottante SH-4 : l'ajout générique autorisé ReadFloatingStatus/ClearFloatingStatus est appliqué aux trois backends. Le chemin arithmétique ordinaire publie désormais résultat et FPSCR en natif. Les résultats exceptionnels et exceptions activées conservent leur traitement protégé ; FIPR/FTRV utilisent encore leurs helpers spécialisés. Les 70 contrôles x64 et l'oracle architectural/vidéo de 50 frames sont conformes. Ce correctif seul ne résout pas la lenteur du dynarec.

Les chiffres des passages et les anciens/nouveaux codes du lot sont conservés dans Dreamcast.Corrections.md et, pour la correction générique de ForwardLocals, dans docs/chips/Common/Dynarec.Common.Problemes.Corrections.md. Les anciennes collectes ci-dessus décrivent leurs builds historiques.

## Inspection des boucles réelles du SH-4 Debug dynarec

Fenêtre instrumentée de 10.560756399999999 s après 10 s de chauffe, état et scène inchangés. Cette collecte ne publie aucune valeur FPS de référence. Les temps des helpers comprennent leur corps et leurs raccordements, pas tout le pont natif/géré ; le chronométrage ajoute son propre coût.

| Relevé | Valeur |
|---|---:|
| Appels du runtime | 957866 |
| Blocs natifs achevés | 7893070 |
| Instructions invitées de ces blocs | 57010553 |
| Captures | 2225 |
| Captures dont le bloc dépasse déjà le budget | 1546 |
| Clés retraduites déjà vues | 2 |
| Replis interprétés après budget | 883599 |
| Callbacks de validation du code | 0 |
| Temps dans Run (ms) | 8402.703799999997 |
| Temps de traduction frontend seul (ms) | 475.05709999999993 |
| Retours Budget | 928070 |

| Helper | Appels | Temps corps/raccordement (ms) |
|---|---:|---:|
| Write32 | 2863175 | 824.723 |
| FloatTransform | 383523 | 414.053 |
| Prefetch | 724399 | 147.294 |
| FloatInnerProduct | 264724 | 103.581 |
| Write64 | 34967 | 10.035 |
| Read32 | 1247 | 2.693 |
| FloatSineCosine | 7850 | 1.797 |
| SyncFpscr | 983 | 0.325 |
| SyncSr | 634 | 0.260 |
| UpdateInterrupts | 634 | 0.140 |
| Read8 | 110 | 0.108 |

Constats ciblés :

- Le chaînage existe : 7 893 070 blocs achevés pour 957 866 appels du runtime ; il ne s’agit pas d’un retour systématique après chaque bloc.
- RunSlice ne termine qu’une instruction froide après un refus de budget, puis son appelant réessaie immédiatement le runtime avec un budget encore minuscule. Ce chemin explique les appels/replis répétés constatés ; 1 546 captures sur 2 225 sont demandées alors que la réservation du bloc ne peut déjà plus être satisfaite. Une simple éviction n’explique pas ce relevé : seulement deux clés déjà vues sont retraduites pendant la fenêtre.
- Write32 compte 2 863 175 callbacks ; Prefetch en compte 724 399. Le routage actuel ne fournit aucun mapping natif des store queues, pourtant présentes dans les 64 premiers octets du contexte SH-4. L’ancien Sh4.X64Recompiler.Memory.cs au commit ae54dc7f9c écrit directement dans ce tampon pour les adresses E0–E3. Les nombres ci-dessus n’attribuent pas à eux seuls tous les Write32 aux store queues ; le défaut de routage est établi par les deux codes.
- Aucun callback de validation brute du code n’est observé. Les copies de code de ce parcours ne constituent donc pas la piste suivante.
- Le temps Run inclut compilation Common et exécution native ; la différence avec les temps des helpers ne peut pas être présentée comme du temps natif pur.

## Contrôle des deux chemins corrigés

Fenêtre instrumentée de 10.006027699999999 s, 62 frames après la chauffe ; comparer les appels par frame, car les deux fenêtres ne contiennent pas le même nombre de frames. Les durées des helpers sont perturbées par l’instrumentation et ne constituent pas une mesure FPS.

| Relevé | Avant | Après |
|---|---:|---:|
| Appels du runtime | 957866 | 542764 |
| Blocs natifs achevés | 7893070 | 22152729 |
| Instructions invitées de ces blocs | 57010553 | 160057750 |
| Captures | 2225 | 1595 |
| Captures déjà hors budget | 1546 | 20 |
| Clés retraduites déjà vues | 2 | 0 |
| Instructions froides après budget | 883599 | 3169431 |
| Appels runtime / frame | 43539.364 | 8754.258 |
| Callbacks Write32 / frame | 130144.318 | 887.468 |

| Helper après correction | Appels | Temps corps/raccordement (ms) |
|---|---:|---:|
| FloatTransform | 1073911 | 1112.599 |
| Prefetch | 2030068 | 400.164 |
| FloatInnerProduct | 737880 | 269.355 |
| Write32 | 55023 | 215.670 |
| Read32 | 3588 | 6.330 |
| FloatSineCosine | 20533 | 4.270 |
| SyncFpscr | 2752 | 0.809 |
| SyncSr | 1852 | 0.640 |
| UpdateInterrupts | 1852 | 0.366 |
| Read8 | 310 | 0.171 |

Constats : la boucle de demandes natives pendant le reliquat est supprimée ; le coût n’est plus payé après chaque instruction de ce reliquat. Les écritures SQ ne traversent plus C# ; les Write32 restants concernent les autres accès lents. La prélecture et les calculs vectoriels restent présents. Le nombre d’instructions invitées natives par frame est du même ordre dans les deux passages. Aucun pourcentage de gain FPS n’est déduit de ces compteurs. Les contrôles fonctionnels puis une mesure sans instrumentation restent nécessaires.

### Chemin supprimé et contrat partagé appliqué

Le refus systématique du bloc complet et le repli interprété associé au budget SH-4 sont supprimés. Common propose GuestCounter pour ce modèle : choix à la création/compilation, compte des cycles exécutés, aucune seconde soustraction du budget runtime dans les backends. Le SH-4 conserve son compteur signé et synchronise la machine entre blocs ; la dette de cycles est conservée. Les accès SQ de 32/64 bits non-MMU passent par leur mapping natif. Les deux essais sans bénéfice mesurable (effets mémoire réduits et regroupement des métadonnées des opérations entières) sont retirés. Les contrôles isolés, limites et résultats sont consolidés dans Dreamcast.Corrections.md. Le moteur reste à améliorer ; ce lot ne clôt pas l’audit.

### Session SH-4 entre tranches

La sortie Stop systématique à CycleCounter <= 0 est remplacée par une avance native de 448 cycles lorsque SchedulerNext permet de continuer et qu’aucune interruption n’est en attente. Le scheduler existant est appelé lorsque l’échéance est due, sans fermer la session Common. Les demandes de pause/arrêt/invalidation sont contrôlées avant le chaînage GuestCounter dans les trois backends. La dette de cycles et le compteur temporel du scheduler sont conservés ; la taille des blocs reste 16.

### Raccordement AICA par lots et accès partagés

ARM7DI et DSP utilisent GuestCounter : plus de réservation fictive du budget runtime. Le DSP conservait déjà une session pour ses 128 étapes ; ses huit blocs de 16 restent chaînés. La machine fournit désormais des lots de seize échantillons ; ARM7DI traite les échéances audio dans cette session et rend au propriétaire lors des interruptions nécessitant sa reprise. Les handlers de board rattrapent les échantillons échus avant accès aux registres ou RAM audio, sans polluer les instructions sans échange AICA. Les interruptions spontanées restent à examiner à la granularité du lot. Aucun gain global interpréteur ni gain FPS significatif du seul regroupement AICA n’est établi par les passages actuels.


### ARM7DI : accès RAM de données

Défaut vérifié par lecture : les transferts de données RAM étaient forcés dans les helpers C#, malgré un stockage hôte natif existant. Les transferts utilisent désormais les accès mémoire Common ; la lecture de RAM contiguë utilise une vue sans parcours de niveaux de pages, avec normalisation des miroirs et rotations ARM. Les registres restent des services matériels. Les écritures gardent les pages fines et la prise en compte du code observé. Les contrôles d’opcodes restent nécessaires tant que toutes les écritures partagées ne notifient pas une invalidation explicite. Validation locale effectuée ; coût global et gain FPS non mesurés pour cette correction.

### À examiner ultérieurement : chaînage SH-4 avec MMU complet

Hors de la recherche du problème massif de performances de Mortal Kombat Gold (Practice, Cyrax contre Baraka inactif, Church).

Avec `MmuMode` actif, `FinishNativeDestination()` force une sortie `Stop` après chaque bloc. La clé actuelle contient aussi le PC physique dans `Variant` ; supprimer uniquement le garde ne suffit donc pas. Une éventuelle amélioration devra revoir cette identité et la validité des traductions. Aucun gain n’est mesuré.

Éléments d’exclusion pour le test actuel : signature d’activation `SH-4 Kernel` absente de la sauvegarde brute version 860 ; relevé existant `Dreamcast.Blocs16.Debug.Dynarec.json` comportant un dernier appel SH-4 à 12 305 cycles exécutés, incompatible avec une sortie systématique après chacun des blocs de ce passage. Ces éléments ne constituent pas une trace exhaustive de tous les modes pendant toute l’exécution du jeu.
