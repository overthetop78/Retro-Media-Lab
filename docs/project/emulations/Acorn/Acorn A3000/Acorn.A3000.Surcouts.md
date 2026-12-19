# Analyse des surcoûts — Acorn A3000

## Protocole

Hôte : AMD Ryzen 7 5700X, 8 cœurs / 16 processeurs logiques ; Windows x64 10.0.26300.0 ; runtime .NET 10.0.16. Collectes Debug uniquement sur cet hôte.

Configuration Debug uniquement, interpréteur puis dynarec. Même scénario, même média et mêmes ROM que le référentiel FPS ; chauffe existante de 10 s avant collecte. Bibliothèque Chips du build conservé : `A3E76E661DE95C81790F814A7BD0A7A37F1F1AA4C74B4836CBB6C1CFF427D7D1`. Les résultats sous instrumentation ne remplacent pas les FPS de référence.

Outils : dotnet-trace/EventPipe pour les piles échantillonnées des threads gérés et PerfMon pour la consommation CPU et mémoire du processus. Les échantillons EventPipe représentent du temps de thread et ne constituent pas une mesure directe du temps CPU. La collecte commence après la chauffe ; préparation, attente du profileur et chargement du média sont exclus. Les pourcentages d'échantillons ne sont pas des nombres exacts d'appels. Les piles natives non résolues seront signalées.

## Debug interpréteur

Collecte terminée ; résultats ci-dessous.

## Debug dynarec

Collecte terminée ; résultats ci-dessous.

## Surcoûts et comparaison

Les résultats des deux moteurs figurent ci-dessous. Les pistes restent à valider avant toute modification.

## Limites

L’échantillonnage géré peut être biaisé par les points d’arrêt du runtime et ne remplace pas un profil CPU natif complet. Les frames résolues dans RunNative ne répartissent pas le coût entre code émis et callbacks. Toute piste doit être confrontée à une mesure ciblée avant une correction.

Charge hôte non maîtrisée. Les fenêtres réelles peuvent couvrir des nombres d'images et des progressions invitées différents. Les compilations survenant pendant la collecte seront distinguées autant que les piles le permettent.


## Mesure Debug Interpreter

443 images en 30.001 s ; 14.766 FPS sous instrumentation. CPU processus : 30.484 s, soit 68.813 ms/image.

EventPipe fournit des echantillons de temps de threads geres, pas des pourcentages CPU materiels. La trace comprend le court demarrage du profileur et son attente finale ; les attentes doivent etre distinguees des calculs. PerfMon est collecte pendant la boucle des images.

```text
Top 25 Functions (Exclusive)                                                  Inclusive           Exclusive           
1.  PortableThreadPool+IOCompletionPoller.Poll()                              50%                 50%                 
2.  WaitHandle.WaitOneNoCheck(int32,bool,class System.Object,value class W    25%                 25%                 
3.  RuntimeHelpers.CreateSpan(value class System.RuntimeFieldHandle)          13.2%               13.2%               
4.  Thread.Sleep(int32)                                                       3.54%               3.54%               
5.  ArchimedesVidc.PixelClock()                                               2.25%               0.8%                
6.  Arm26.Machine.AdvanceMasterTicks(int32)                               18.96%              0.71%               
7.  ArchimedesVidc.DrawPixel(int32,int32)                                     0.45%               0.36%               
8.  Wd1770Drive.Tick()                                                        0.75%               0.34%               
9.  Arm26.Machine.RefreshControlInputs()                                  0.85%               0.33%               
10. Arm26.Machine.AccessCycle(unsigned int32,bool,bool)                   17.62%              0.33%               
11. ArchimedesVidc.AdvanceMasterClocks(int32)                                 15.98%              0.28%               
12. CpuArm26.Step()                                                           21.36%              0.22%               
13. ArchimedesVidc.NextVideoColor()                                           0.33%               0.21%               
14. ArchimedesVidc.AdvanceSound(int32)                                        13.44%              0.2%                
15. ArchimedesIoc.Advance(int32)                                              0.19%               0.18%               
16. Arm26.Machine.StartDma()                                              0.44%               0.17%               
17. ArchimedesVidc.get_CursorRaster()                                         0.21%               0.15%               
18. Wd1770Drive.Advance(int32)                                                0.88%               0.13%               
19. ArchimedesMemc.Translate(unsigned int32,bool,bool,unsigned int32&)        0.19%               0.13%               
20. ArchimedesVidc.get_DisplayRaster()                                        0.18%               0.12%               
21. Wd1770Drive.get_Active()                                                  0.18%               0.12%               
22. Wd1770Drive.get_Irq()                                                     0.17%               0.11%               
23. ArchimedesIoc.SetFiq(unsigned int8,bool)                                  0.11%               0.11%               
24. Wd1770Drive.get_Chip()                                                    0.11%               0.11%               
25. Wd1770Drive.get_Drq()                                                     0.15%               0.1%                
```


### Interpreteur : fenetre de calcul isolee

Thread 39012, 19827 echantillons entre Go et Measured ; les autres threads d attente sont exclus. Parts de temps de thread echantillonne, sans assimilation a des nombres d appels.

| Fonction exclusive | Part |
|---|---:|
| `System.Runtime.CompilerServices.RuntimeHelpers.CreateSpan(value class System.RuntimeFieldHandle)` | 61,24 % |
| `RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.PixelClock()` | 3,75 % |
| `RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.AdvanceMasterTicks(int32)` | 3,33 % |
| `RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.DrawPixel(int32,int32)` | 1,67 % |
| `RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services.Wd1770Drive.Tick()` | 1,62 % |
| `RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.RefreshControlInputs()` | 1,58 % |
| `RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.AccessCycle(unsigned int32,bool,bool)` | 1,56 % |
| `RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.AdvanceMasterClocks(int32)` | 1,35 % |
| `RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services.CpuArm26.Step()` | 1,05 % |
| `RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.NextVideoColor()` | 0,98 % |
| `RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.AdvanceSound(int32)` | 0,94 % |
| `RetroMediaLab.Chips.IO.Acorn.Archimedes.IOC.Services.ArchimedesIoc.Advance(int32)` | 0,86 % |

Piste prioritaire : examiner les appels a RuntimeHelpers.CreateSpan dans les piles de ce thread et les donnees precalculees qui les provoquent. Leur presence mesuree est un poste de cout Debug ; aucune suppression ni modification fonctionnelle n est appliquee.

## Mesure Debug Dynarec

294 images en 30.063 s ; 9.78 FPS sous instrumentation. CPU processus : 30.938 s, soit 105.23 ms/image.

EventPipe fournit des echantillons de temps de threads geres, pas des pourcentages CPU materiels. La trace comprend le court demarrage du profileur et son attente finale ; les attentes doivent etre distinguees des calculs. PerfMon est collecte pendant la boucle des images.

```text
Top 25 Functions (Exclusive)                                                  Inclusive           Exclusive           
1.  LowLevelLifoSemaphore.WaitForSignal(int32)                                58.32%              58.32%              
2.  PortableThreadPool+IOCompletionPoller.Poll()                              20.71%              20.71%              
3.  WaitHandle.WaitOneNoCheck(int32,bool,class System.Object,value class W    10.35%              10.35%              
4.  Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsign    8.82%               8.55%               
5.  Thread.Sleep(int32)                                                       1.45%               1.45%               
6.  RuntimeHelpers.CreateSpan(value class System.RuntimeFieldHandle)          0.16%               0.16%               
7.  Buffer.MemmoveInternal(unsigned int8&,unsigned int8&,unsigned int)        0.07%               0.07%               
8.  Array.Clone()                                                             0.04%               0.03%               
9.  Jit.Verify(class IrBlock)                                                 0.04%               0.02%               
10. Buffer.BulkMoveWithWriteBarrier(unsigned int8&,unsigned int8&,unsigned    0.02%               0.02%               
11. LowLevelLifoSemaphore.Wait(int32,bool)                                    58.34%              0.02%               
12. Windows+Unwind.TryRegister(int,int,unsigned int32)                        0.02%               0.02%               
13. PathHelper.Normalize(class System.String)                                 0.01%               0.01%               
14. Monitor.Enter_Slowpath(class System.Object)                               0.01%               0.01%               
15. Arm26.Machine.AdvanceMasterTicks(int32)                               0.22%               0.01%               
16. Jit+CallbackBridge.Execute(value class ExecutionFrame*,value class Slo    0.27%               0.01%               
17. Jit+CallbackBridge.Dispatch(value class ExecutionFrame*,value class Sl    0.27%               0.01%               
18. ArchimedesVidc.PixelClock()                                               0.03%               0.01%               
19. Jit.RemoveIdentities(class IrBlock)                                       0.04%               0.01%               
20. ArchimedesVidc.DrawPixel(int32,int32)                                     0.01%               0.01%               
21. X64+Emitter.Prefix(value class Width,value class System.Nullable`1<val    0.01%               0.01%               
22. Jit.AnalyzeLiveness(class IrBlock)                                        0.01%               0.01%               
23. Arm26.Machine.RefreshControlInputs()                                  0.01%               0.01%               
24. Jit.Inputs(class IrBlock,value class Instruction,value class System.Sp    0.01%               0%                  
25. Wd1770Drive.Tick()                                                        0.01%               0%                  
```


### Dynarec : fenetre de calcul isolee

Thread 51220, 19838 echantillons entre Go et Measured.

| Frame la plus profonde resolue | Part des echantillons |
|---|---:|
| `RetroMediaLab.Chips.Common.Dynarec.Jit+ExecutionEngine.RunNative(class BlockBinding,unsigned int64,unsigned int64,value class NativeSession&,class BlockBinding&,int32&)` | 95,97 % |
| `System.Runtime.CompilerServices.RuntimeHelpers.CreateSpan(value class System.RuntimeFieldHandle)` | 1,76 % |
| `RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.AdvanceMasterTicks(int32)` | 0,14 % |
| `System.Threading.Monitor.Enter_Slowpath(class System.Object)` | 0,11 % |
| `RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Execute(value class ExecutionFrame*,value class Slot*,int32)` | 0,11 % |
| `System.Array.Clone()` | 0,09 % |
| `RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.PixelClock()` | 0,09 % |
| `RetroMediaLab.Chips.Common.Dynarec.Jit+CallbackBridge.Dispatch(value class ExecutionFrame*,value class Slot*,int32)` | 0,09 % |
| `RetroMediaLab.Chips.Common.Dynarec.Jit.Verify(class IrBlock)` | 0,08 % |
| `RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services.ArchimedesVidc.DrawPixel(int32,int32)` | 0,08 % |
| `RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Common.ARM26.Services.Arm26.Machine.RefreshControlInputs()` | 0,07 % |
| `System.Buffer.MemmoveInternal(unsigned int8&,unsigned int8&,unsigned int)` | 0,06 % |

Limite importante : RunNative est la frontiere geree du code compile. Ses 95,97 % ne prouvent pas que la methode C# consomme cette part ; EventPipe ne detaille pas correctement le code natif ni tous ses callbacks. Ne pas attribuer automatiquement ces echantillons au dispatcher commun.

## Comparaison mesuree

| Debug | FPS sous instrumentation | ms CPU/image |
|---|---:|---:|
| Interpreteur | 14,766 | 68,813 |
| Dynarec | 9,780 | 105,230 |

Ecart CPU/image observe : 52,92 %. Empreintes video et CPU initiales identiques. La charge hote et l instrumentation limitent la comparaison des FPS. Aucun changement de production.

Le chemin interpreteur revele AdvanceSound -> SampleSound -> get_LeftStereoWeights -> CreateSpan. Le getter LeftStereoWeights retourne un ReadOnlySpan a partir d une expression de collection dans src/RetroMediaLab.Chips/CPU/ARM/ARM250/Modules/VLSI/VIDC/Common/Constants/Vidc.Constants.cs ; les deux poids sont consultes dans Services/Vidc.Sound.cs. Piste : etudier le cout Debug de ces acces repetes sans changer les coefficients ni annoncer un gain avant mesure.

### Compteurs PerfMon — Debug Interpreter

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 45,41 | 46,22 | 46,60 |
| CPU processus (%) | 50,74 | 99,58 | 107,05 |
| Defauts de page/s | 93,92 | 100,13 | 120,06 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Compteurs PerfMon — Debug Dynarec

| Compteur | Minimum | Moyenne | Maximum |
|---|---:|---:|---:|
| Memoire privee (Mio) | 67,15 | 73,44 | 75,42 |
| CPU processus (%) | 93,02 | 102,55 | 114,07 |
| Defauts de page/s | 319,23 | 518,21 | 2170,36 |

Echantillonnage a environ 1 seconde ; 100 % CPU correspond a un coeur. La memoire privee n est pas le nombre d octets alloues par le GC. Les defauts de page incluent les defauts logiciels et ne prouvent pas des lectures disque.


### Couverture de trace — Debug Interpreter

19827 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


### Couverture de trace — Debug Dynarec

19838 evenements du thread dans la fenetre, 0 sans pile ; pertes annoncees pour toute la trace : 0. Intervalle demande : 1 ms.


## Correspondance avec le code actuel

Les symboles des relevés désignent le binaire profilé au commit de référence. Le montage à puces distinctes utilise `Memory/VLSI/MEMC/VL86C110/`, `IO/VLSI/IOC/VL86C410/` et `Video/VLSI/VIDC/VL86C310/`. La logique de chaque famille est dans son `Common` ; les raccordements entre composants sont dans AcornEmu. Les anciens noms de symboles désignent les profils historiques ; ils ne sont pas les références du code courant.