# Exécution de l’audit Yamaha AICA

Référence : cf139a79a. Source utilisateur reproduite intégralement ci-dessous. Aucun changement de portée, aucun moteur ARM7/SH-4 réaudité. Les comportements conditionnels nécessitent leur preuve avant modification. Aucun commit sans demande.

## Exécution dans l’ordre du §13

- [x] 1. Mesures initiales et états de référence.
  - [x] Créer docs/chips/Audio/Aica-audit.md avec l’audit original et le suivi ordonné.
  - [x] Modifier artifacts/emulation-cadence/MachineCadence.cs : remplacer l’import obsolète App.Services.Audio par AudioPresentation.Backends.WASAPI, où WasapiAudioOutput a été déplacé ; aucune modification de comportement du banc.
  - [x] Modifier artifacts/emulation-cadence/Cadence.csproj pour référencer explicitement AudioPresentation utilisé par son adaptateur WASAPI, puis restaurer les dépendances du seul banc.
  - [x] Écrire artifacts/emulation-cadence/session/sega/dreamcast/taxi-2/logs/aica-initial-*.log avec le banc existant : Debug normal, dynarecs SH-4/ARM7, DSP interprété puis natif, D3D11 WPF synchrone sans OIT, même état PAL et entrées, 50 appels de chauffe, 200 mesurés en dix fenêtres de 20. Conserver identités, PCM, images et cycles.
  - [x] Créer src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Aica.AuditPerformanceTemporary.cs, accès de mesure directs aux méthodes privées existantes, sans modifier leurs corps ; supprimer ce fichier au point 11 avec le test temporaire.
  - [x] Ajouter temporairement au projet de tests Chips le contrôle AicaAuditPerformanceTemporaryTests.cs et ses mesures déterministes de génération, filtre, DSP actif, compilation, Pack/Unpack ; écrire les journaux artifacts/aica-*.log et les résultats dans ce document. Prévoir sa suppression au point 11.
  - [x] Instrumenter temporairement TimeStep, StepAll, LowPassFilter et Step DSP pour un seul passage Taxi 2 de référence ; écrire temps cumulatifs, appels et canaux actifs dans le journal aica-initial-profile.log, puis rétablir les quatre corps originaux et retirer la sonde sans conserver de surcoût.
- [x] 2. Redécoupage sans modification algorithmique.
  - [x] Modifier les seuls fichiers AICA : répartir les méthodes existantes Channel dans ChannelRegisters/KeyOnOff/Pitch/Stream/Pcm/Filter/Attenuation et les partial Envelope/Lfo/Mixer, répartir Monitor/State, Lifecycle/Timing/Interrupts/InternalDma/Midi, Decoder/SampleFormat/Dynarec et les structures Contracts ; déplacer les fichiers dans les répertoires prescrits. Conserver les espaces de noms et les corps octet pour octet ; ne pas créer de nouvelles méthodes pour séparer des branches internes. Écrire la preuve des corps conservés dans artifacts/aica-structure-equivalence.log.
  - [x] Déplacer et répartir les fichiers AICA dans Constants, Contracts, Services/SoundGenerator et Services/Dsp selon §2, en conservant classes partial, ordre d’exécution, signatures, types et format binaire ; actualiser les références nécessaires uniquement.
  - [x] Modifier les seuls outils temporaires de mesure : chauffer et répéter les mesures filtre/Sample sur cinq fenêtres plus longues ; comparer une référence HEAD et le découpage en A/B/B/A, avec copie temporaire des seules sources AICA et des DLL nécessaires, restauration dans finally puis suppression de ces copies. Inclure un hash ordonné du mixage et le PCM de Sample. Aucun nouvel algorithme AICA.
  - [x] Ajouter au test temporaire une sélection de mesure filtre seule, puis enregistrer le désassemblage JIT Release de LowPassFilter avant/après, pour vérifier la cause des variations résiduelles sans modifier son algorithme.
  - [x] Écrire les résultats de compilation et de comparaison ciblée avant/après dans ce document ; aucun benchmark de jeu répété pour chaque déplacement.
- [x] 3. Sérialisation AEG/FEG.
  - [x] Créer tests/RetroMediaLab.Chips.Tests/SegaEmu/AicaStateTests.cs : round-trip FEG Attack avec historique non nul puis PCM, KYONB écrit sans KYONEX en Release, restauration phase/compteur LFO normal et aléatoire ; constater les défauts avant correction, sans test de FPS pour ces restaurations.
  - [x] Modifier SetFegState/SetAegState et Deserialize selon §5.1, préserver LFO selon §5.4 et ajouter les tests ciblés de reprise dans tests/RetroMediaLab.Chips.Tests/SegaEmu/AicaStateTests.cs.
- [x] 4. Divergences DSP.
  - [x] Consigner les décisions révisées : conserver MRD/MWT simultanés et MEMVAL, puis implémenter NOFL documenté dans les trois moteurs, sans changer l’ordre des accès existants.
  - [x] Déplacer le montage de test Context de AicaStateTests.cs vers tests/RetroMediaLab.Chips.Tests/SegaEmu/AicaTestContext.cs sans changement de fonctionnement ; créer AicaDspTests.cs pour les cinq valeurs NOFL en lecture/écriture et le maintien de NOFL=0 ; mesurer le résultat fonctionnel avant/après.
  - [x] Modifier AicaDspTests.cs pour distinguer MRD et MWT, écrire l’architecture effective dans le journal, puis exécuter les mêmes valeurs linéaires et compressées dans les processus x64 et x86. Pas de benchmark complet à cette étape, conformément à la précision utilisateur.
  - [x] Modifier Services/Dsp/AicaDsp.Interpreter.cs, X86.cs et X64.cs : conversion linéaire signée 16 vers 24 bits et troncature inverse lorsque NOFL=1, sans callback ; conserver le chemin compressé NOFL=0 et les conventions de registres de chaque backend.
- [x] 5. Invalidation et sélection du dynarec.
  - [x] Ajouter à AicaDspTests.cs le round-trip de deux programmes et paramètres de boucle différents, normal puis rollback ; constater le rollback périmé avant correction. Ajouter après correction les seuls cas de sélection X86/X64/Arm/Arm64 sans prétendre exécuter ARM64.
  - [x] Modifier Contracts/AicaDspState.cs et Services/Dsp/AicaDsp.Dynarec.cs/AicaDsp.cs : Dirty après restauration, sélection explicite d’architecture et garde identique lors de la compilation/exécution.
  - [x] Modifier uniquement les backends DSP X86.cs/X64.cs pour employer les mappings exécutables, rétablir les protections dans finally et refuser le code non compilé ; conserver les conventions d’appel et contrôler le déplacement des appels relatifs x86 en double mapping. Valider compilation puis exécution dans les deux processus, sans modifier Sh4VirtualMemory.
  - [x] Modifier restauration Dirty, sélection explicite X86/X64/interpréteur et protections locales JIT selon §4.4–4.6 ; ajouter uniquement leurs tests ciblés dans AicaDspTests.cs.
- [x] 6. Registres et comportements incertains.
  - [x] Compléter les tests AicaStateTests.cs existants (pas de nouveau fichier) pour AFSEL/LP, MIDI avant lecture et reset/callback, index CDDA, et les huit modes de timers ; préserver dans AicaTestContext.cs les raccordements et FIFO empruntés. Ne pas exécuter StepTimer(0) avant sa garde, car le débordement provoquerait des milliards d’itérations.
  - [x] Modifier Services/Aica.Timers.cs, AicaMemory.cs, SoundGenerator/Monitor.cs, State.cs et Mixer.cs pour les seuls points confirmés ; conserver encodage AEG, LEA, MEMVAL, AicaTick et politiques MIDI non documentées.
  - [x] Modifier uniquement les défauts confirmés des §5.2–5.6 et §6, documenter toute incertitude non résolue ; ajouter les contrôles registres/timers/MIDI/horloge concernés dans les tests AicaStateTests.cs existants.
- [x] 7. Séparation AICA/Holly/CDDA/VMU.
  - [x] Modifier Aica.Interrupts.cs/Lifecycle.cs et AicaInterface.State.cs pour publier le niveau main IRQ et le resynchroniser après reset/chargement ; créer Controllers/Sega/Holly/Holly.System.Bus.Aica.cs et raccorder ce niveau dans Init/Reset/Deserialize/Term de HollySystemBus, sans changer l’acquittement externe en lecture seule. Ajouter au fichier AicaStateTests.cs existant le contrôle de maintien/acquittement/restauration du niveau.
  - [x] Séparer les callbacks scheduler/maintenance SH-4 de l’incrément RTC dans AicaInterface.Rtc.cs et l’intégration Dreamcast, avec les mêmes identifiants/échéances sauvegardés ; ne pas créer un second événement périodique.
    - [x] Créer Services/AicaRtc.cs et AicaRtc.State.cs avec les registres/horloge/état existants, AdvanceSecond sans maintenance CPU et le même ordre de sérialisation ; conserver les wrappers de registre AicaInterface.
    - [x] Créer CPU/Hitachi/SH4/Sh4.DreamcastAudioClock.cs avec les deux callbacks/identifiants existants, tick 4535 conservé, maintenance SH-4 dans le callback seconde ; adapter Sh4.Scheduler.Contracts.cs et les appels Init/Reset/Term de Dreamcast.Emulator.cs, avec libération des deux callbacks dans finally.
    - [x] Modifier la façade existante Sh4Machine.cs avec InitializeAudioClock/ResetAudioClock/TerminateAudioClock et adapter les trois appels Dreamcast.Emulator.cs : le module ne peut pas accéder au helper interne Chips ; ne pas élargir InternalsVisibleTo ni exposer les champs du scheduler.
    - [x] Ajouter à AicaStateTests.cs le contrôle RTC d’une seconde et du round-trip, compiler uniquement Chips et Sega, et vérifier la stabilité des slots/échéances avec le test de scheduler existant pertinent.
  - [x] Déplacer le bloc G2 de AicaInterface.cs vers Controllers/Sega/Holly/Holly.G2.Dma.cs ; adapter ses seuls appelants et slots du scheduler, conserver les corps/durées/interruptions et valider les tests G2 existants.
  - [x] Déplacer le générateur et l’état VMU vers l’implémentation VMU, contrôler les appelants on/period avant correction séparée puis séparer le mixage du volume maître AICA.
    - [x] Créer Dreamcast.Maple.Vmu.Audio.cs par déplacement du beeper, de sa table, de ses 13 octets d’état et de ses versions historiques ; conserver initialement le comportement et la voix partagée existante, sans ajouter de voix ni de réglage UI.
    - [x] Déplacer AicaAudioOutput vers DreamcastAudioOutput dans l’intégration Sega et publier les échantillons matériels AICA par callback ; conserver le tampon 512, son état partiel et le calcul de gain. Mixer le VMU après le volume matériel AICA, avant le gain utilisateur. Déplacer le test existant de tampon partiel vers les tests machine qui référencent Sega, sans le dupliquer.
    - [x] Séparer les écritures/lectures d’état AICA en préfixe et suffixe de compatibilité, pour que DreamcastStateSerializer insère le même état VMU au même emplacement binaire ; aucun changement de version ni délégué de sérialisation machine dans la puce.
    - [x] Vérifier SetCondition (premier octet on, deuxième période) et reset (0,0), puis corriger seulement Update(period,on). Ajouter au fichier de tests machine existant le contrôle activation/fréquence/état et indépendance du volume maître ; comparer avant/après.
  - [x] Déplacer tampon/index/lecture CDDA vers GD-ROM, fournir les deux entrées externes par callback sans allocation, conserver EXTS/EFSDL/EFPAN/DSP et compatibilité de sérialisation ; valider la continuité entre secteurs avec les tests existants.
    - [x] Créer Controllers/Sega/GdRom/GdRomInterface.Audio.cs : déplacer sans changement le tampon, le curseur, la lecture et leur codec ; adapter les invalidations GD-ROM existantes et exposer leurs façades dans GdRomMedia.cs.
    - [x] Modifier AicaMachine.cs et AicaSoundGenerator.Mixer.cs/State.cs/.cs : recevoir deux entrées par delegate sans allocation, retirer le stockage CDDA et conserver EXTS/volume/pan/DSP ; raccorder et détacher le lecteur dans Dreamcast.Emulator.cs, garder reset dur et position binaire dans Dreamcast.State.Serializer.cs.
    - [x] Modifier les seuls tests CDDA existants Dreamcast.Memory.Tests.cs et AicaStateTests.cs pour le nouveau propriétaire ; conserver le rejet des index invalides et exécuter les cinq transitions machine existantes avant/après, puis consigner les résultats ici.
  - [x] Déplacer les responsabilités décrites au §3 dans leurs propriétaires existants, adapter raccordements et sérialisation sans perdre leur état ; valider uniquement IRQ, G2, continuité CDDA et VMU concernés.
- [x] 8. Optimisations du générateur.
  - [x] Modifier et mesurer séparément les candidats §8.1 à §8.5 dans cet ordre ; comparer PCM, états, RAM et IRQ, retirer chaque candidat sans bénéfice reproductible, consigner chiffres et décisions ici.
  - [x] 8.1 — Modifier Channel.StepAll dans AicaSoundGenerator.Mixer.cs : tester d’abord Enabled avant l’appel, puis le masque des canaux actifs avec Enable/Disable et reconstruction dans State.cs. Conserver l’ordre croissant et ne retirer le contrôle Step qu’après contrôle de ses appelants. Mesurer chaque variante séparément et retirer les régressions.
    - [x] Modifier le banc temporaire AicaAuditPerformanceTemporaryTests.cs pour sélectionner uniquement la génération, sauvegarder/restaurer le callback externe et enregistrer les références Debug/Release après les corrections matérielles.
    - [x] Modifier Channel.StepAll : ajouter le contrôle Enabled avant Step ; écrire les mesures et comparer les signatures de mixage/état dans les mêmes scénarios.
    - [x] Modifier Channel/KeyOnOff/State pour le masque dérivé si pertinent, mesurer ce candidat contre le précédent retenu et consigner conservation ou retrait.
  - [x] 8.2 — Cache des coefficients FEG, sans changement des calculs entiers.
    - [x] Modifier AicaSoundGenerator.Envelope.cs/Filter.cs : ajouter les champs dérivés prescrits, déplacer le calcul intact dans UpdateFilterCoefficients et ne recalculer que si FEG/Q changent ; invalider dans Channel.Init et DeserializeChannels (State.cs), sans sérialiser le cache.
    - [x] Ajouter au banc temporaire Aica.AuditPerformanceTemporary.cs une comparaison avec la formule précédente sur les valeurs FEG 0..8191, Q matériels, historiques et fractions déterministes ; appeler ce contrôle avant la mesure et supprimer avec le banc au point 11.
    - [x] Écrire les mesures Debug/Release dans artifacts/aica-generator-filter-cache-*.log, comparer aux références Enabled et les signatures, consigner conservation ou retrait ici ; réutiliser les contrôles de restauration FEG concernés.
  - [x] 8.3 — Avancement PCM sans événement intermédiaire.
    - [x] Modifier les deux sources temporaires de mesure : exposer UpdatePitch pour OCT=0/2/7 et mesurer huit canaux PCM8/16, mêmes boucles et phases, avant modification ; écrire artifacts/aica-stream-reference-*.log.
    - [x] Modifier AicaSoundGenerator.Stream.cs : appliquer uniquement le chemin rapide PCM8/16 sans LPSLNK ni franchissement LEA décrit au §8.3, conserver la boucle générale et les formats ADPCM/bruit.
    - [x] Écrire artifacts/aica-stream-fast-*.log et comparer coûts et signatures aux références ; réutiliser les contrôles PCM/ADPCM existants concernés, conserver ou retirer selon résultats.
    - [x] Modifier uniquement la garde du chemin rapide Stream.cs pour le réserver à advance > 1 si le cas OCT0 régresse : une seule position ne permet aucun regroupement ; mesurer cette variante sans modifier les autres conditions ni la boucle générale et comparer aux mêmes références.
  - [x] 8.4 — Sélection d’enveloppe AEG uniquement, sans multiplier les variantes de lecture.
    - [x] Écrire les références après 8.3 dans artifacts/aica-envelope-reference-*.log avec le banc générateur existant.
    - [x] Modifier Envelope.cs et SoundGenerator.cs : extraire uniquement le corps Attack dans StepAegAttack sans changer ses calculs ni transitions, raccorder le delegate Attack, mesurer les mêmes scénarios ; ne spécialiser les trois autres états que si ce candidat apporte un gain démontré.
    - [x] Comparer ensuite l’appel direct AegStep(Aeg.State) dans Mixer.cs avec le candidat retenu ; mesurer et conserver uniquement la voie bénéfique, documenter les résultats et le retrait des essais défavorables.
  - [x] 8.5 — Cache du seul bit VOFF.
    - [x] Modifier Channel.cs/Attenuation.cs/Mixer.cs : champ bool _volumeOff mis à jour par UpdateAttenuations et relu dans Step ; conserver les mises à jour de registres et reconstruction existante à la restauration ; aucune sérialisation de ce champ.
    - [x] Mesurer avec le même banc générateur contre les références 8.4 (même code après retrait des deux essais) et écrire artifacts/aica-volumeoff-*.log, comparer toutes les signatures puis consigner conservation ou retrait.
  - [x] 8.6 — Spécialisation des trois timers, point original non omis malgré le résumé initial limité à 8.5.
    - [x] Modifier le banc temporaire pour mesurer uniquement les trois StepTimer(1) à tous les diviseurs avec compteurs et phases finaux, écrire les références Debug/Release.
    - [x] Modifier Aica.Timers.cs/Timing.cs exactement selon §8.6 : StepOneSample, masque bits 6+id, boucle générale via StepOneSample, appels directs aux trois timers.
    - [x] Mesurer les deux builds, comparer phases/compteurs/pending et réutiliser les 24 cas existants AicaTimerOverflowsOnTheExactDividedSample ; conserver ou retirer selon résultats, écrire les chiffres ici.
- [x] 9. Optimisations de l’interpréteur DSP.
  - [x] Modifier et mesurer séparément les candidats §9.1 à §9.4 dans cet ordre ; comparer exhaustivement Pack et, si justifié, Unpack ; préserver les instructions nulles et retirer les candidats défavorables.
  - [x] 9.1 — Prédécodage, avec instructions nulles préservées.
    - [x] Modifier AicaAuditPerformanceTemporaryTests.cs pour sélectionner le DSP seul, enregistrer les références Debug/Release, sans relancer les canaux.
    - [x] Modifier AicaDspInstruction.cs/Decoder.cs/Interpreter.cs/.cs : IsZero décodé, tableau 128, reconstruction sur Dirty actif et champs décodés dans la boucle ; préserver le traitement arithmétique zéro et les valeurs locales MEMVAL.
    - [x] Écrire les mesures après dans artifacts/aica-dsp-predecode-*.log, comparer les états et conserver ou retirer le candidat ; exécuter les tests DSP existants directement concernés par programme/invalidation et transferts.
  - [x] 9.2 — Locaux stables de l’interpréteur DSP.
    - [x] Modifier RunInterpreterStep dans AicaDsp.Interpreter.cs : capturer data, ram, ramMask, mdec, rbl et rbp à l’entrée, remplacer leurs lectures répétées pendant les 128 instructions, écrire MDEC au même instant final ; aucune modification des callbacks ni de la durée invitée.
    - [x] Écrire artifacts/aica-dsp-locals-*.log, comparer coûts et états à predecode ; conserver ou retirer selon résultats, sans relancer les canaux.
  - [x] 9.3 — Pack par LeadingZeroCount.
    - [x] Modifier AicaDsp.SampleFormat.cs avec la fonction exacte du §9.3 ; ajouter using System.Numerics, conserver la saturation d’exposant à 12 et le décalage maximum 11.
    - [x] Modifier le seul banc temporaire pour comparer la formule précédente et Pack sur les 16777216 valeurs signées 24 bits, avant les mesures ; écrire les journaux Debug/Release, comparer coûts et états DSP, retirer si sans bénéfice.
  - [x] 9.4 — Décider la table Unpack uniquement selon la condition de coût significatif du §9.4, inscrire la décision et ses mesures ici ; aucune table automatique.
- [x] 10. Optimisations des dynarecs DSP.
  - [x] Modifier et mesurer séparément les candidats §10.1 à §10.4 ; préserver ABI/effets de bord, aucune nouvelle IR complexe sans bénéfice établi, aucun dynarec pour les canaux.
  - [x] 10.1 — Conversions entières émises dans les deux dynarecs.
    - [x] Modifier AicaDsp.X64.cs et X86.cs : EmitPack/EmitUnpack locaux avec EAX/ECX/EDX, BSR encodé via Append déjà disponible, traitement explicite zéro, maintien des registres vivants ; remplacer uniquement les appels de conversion compressée, préserver NOFL et l’ordre mémoire propre à chaque backend.
    - [x] Renforcer les tests MRD/MWT existants dans AicaDspTests.cs avec les limites d’exposant/mantisse et signes, sans nouveau fichier ; exécuter effectivement x64 et x86 et vérifier restauration/invalidation concernées.
    - [x] Écrire les mesures Debug/Release artifacts/aica-dsp-inline-*.log, comparer état, transferts et coût aux références Pack ; conserver ou retirer selon résultats, sans changer l’allocateur mémoire commun.
  - [x] 10.2 — FRC_REG conservé dans RSI en x64 seulement.
    - [x] Modifier AicaDsp.X64.cs : initialiser RSI à zéro, lire/écrire FRC dans RSI, publier la valeur finale ; préserver RSI sur Windows et garder alignement ABI et emplacements de pile, aucune modification x86.
    - [x] Modifier le test existant AicaDspMemoryCallsPreserveSamplesAndAddressInputs pour exercer FRCL=0/3 et un usage de FRC après les opérations mémoire ; comparer toujours effets/MEMS/MIXS/RAM/cycles avec l’interpréteur, et contrôler le FRC final natif.
    - [x] Mesurer Debug/Release contre inline, écrire artifacts/aica-dsp-frc-*.log, conserver ou retirer selon résultats ; aucune campagne graphique.
  - [x] 10.3 — Consigner l’analyse des MAC inutilisés et la condition de priorité secondaire dans ce document ; ne pas créer d’IR ni supprimer un effet mémoire.
  - [x] 10.4 — Invalidations uniquement lorsque la valeur change.
    - [x] Modifier le banc temporaire : mesurer les écritures identiques anneau/MPRO suivies de Step natif et compter les invalidations, écrire les références Debug/Release, mêmes données et nombre de pas.
    - [x] Modifier AicaMemory.Registers.cs : comparer RBL/RBP avant Dirty ; comparer la valeur brute antérieure MPRO avant WriteProg, en conservant tous les bits participant à Stopped/IsZero et les écritures matérielles.
    - [x] Ajouter au fichier AicaDspTests.cs le seul contrôle écriture identique/modifiée et restauration toujours Dirty ; mesurer après, conserver ou retirer selon résultats, consigner ici.
  - [x] 10.5 — Confirmer ici l’absence de nouveau dynarec de canaux et de modification ARM7 conformément au point original.
- [x] 11. Validation finale.
  - [x] Écrire ici les comparatifs finaux ciblés et les résultats des tests prescrits ; conserver tous les journaux.
    - [x] Écrire les journaux finaux de génération/DSP avec le banc temporaire existant et exécuter les seuls AicaStateTests, AicaDspTests, DreamcastMemoryTests.Aica/Cdda en Debug et Release ; comparer chiffres/signatures à la référence correspondant aux corrections, pas confondre signatures anciennes de formats différents.
    - [x] Compiler Sega et les tests machine ciblés dans les deux builds, valider leurs seuls cas AICA/G2/CDDA/VMU/RTC concernés ; lancer Taxi 2 Debug pour DSP interprété puis natif avec le protocole initial et consigner FPS/PCM/image/cycles, sans autre backend ni jeu.
    - [x] Compiler uniquement App en Release sans ses références si nécessaire à la compilation de LocalEmulationTests : les tests préexistants référencent AudioPresentationOptionsModel/OptionsAudioSection, présents dans les sources mais absents de l’ancienne DLL App Release. Aucun changement de source UI ni compilation des 24 modules ; construire uniquement les dépendances effectivement manquantes Audio.Contracts/AudioPresentation.
    - [x] Modifier le finally extérieur de DreamcastEmulator.Term : assurer aussi le détachement du callback CDDA et la désinscription idempotente des deux événements audio après arrêt du runner, même si Init/UnloadGame/une terminaison antérieure échoue. Cette action applique la règle explicite de libération des ressources déplacées, sans modifier les timings ni d’autres composants ; le passage machine suivant exerce la terminaison normale.
  - [x] Retirer dans AicaStateTests.cs la partie du nouveau test timer qui double les 24 cas AicaTimerOverflowsOnTheExactDividedSample déjà présents ; garder uniquement la régression StepTimer(0), puis utiliser les tests existants pour les futurs changements de timer. Ne pas supprimer leurs journaux historiques.
  - [x] Supprimer uniquement AicaAuditPerformanceTemporaryTests.cs et ses sources temporaires éventuelles, conserver les références de jeu et les journaux ; reconstruire les seules assemblies de tests affectées sans relancer leurs suites.

Les actions complexes seront détaillées en sous-tâches concrètes avant leur exécution, sans changer l’ordre ni les exigences originales.

## Audit original utilisateur

# **Audit technique — Yamaha AICA**

Dépôt : [Retro-Media-Lab C# — Yamaha AICA](https://github.com/overthetop78/Retro-Media-Lab/tree/cf139a79ad3e6fcd31bc6691cef8ed620e58a048/src/RetroMediaLab.Chips/Audio/Yamaha/AICA?utm_source=chatgpt.com)

Branche `osd-support`, révision consultée `cf139a79`.

## **1. Emplacement dans Chips**

Le classement dans `Chips/Audio/Yamaha/AICA` est correct. En revanche, le contenu du dossier mélange actuellement plusieurs responsabilités qui ne relèvent pas toutes du circuit Yamaha.

| Composant                                   | Emplacement approprié |
| ------------------------------------------- | --------------------- |
| Générateur audio 64 canaux                  | AICA                  |
| Décodeur PCM et ADPCM                       | AICA                  |
| Enveloppes AEG et FEG                       | AICA                  |
| Filtre passe-bas                            | AICA                  |
| LFO et générateur de bruit                  | AICA                  |
| DSP et ses dynarecs                         | AICA                  |
| Registres matériels                         | AICA                  |
| Timers et interruptions internes            | AICA                  |
| DMA interne AICA                            | AICA                  |
| Interface avec l'ARM7DI                     | AICA                  |
| Implémentation du CPU ARM7DI                | Chips/CPU/ARM         |
| Interface RAM audio                         | AICA                  |
| Entrées audio externes                      | AICA                  |
| Lecture des secteurs CDDA                   | Intégration GD-ROM    |
| DMA externe G2                              | Holly                 |
| Générateur sonore du VMU                    | VMU                   |
| Scheduler spécifique au SH-4                | Intégration Dreamcast |
| Profilage et maintenance du dynarec SH-4    | SH-4                  |
| Volume utilisateur                          | Infrastructure audio  |
| Mise en tampon des échantillons pour l'hôte | Infrastructure audio  |

Il faut notamment distinguer le **DMA interne du Yamaha AICA** du **DMA externe piloté par Holly**. Ce sont deux mécanismes différents qui ne doivent pas être fusionnés.

## **2. Découpage des fichiers**

L'implémentation comporte actuellement 25 fichiers. Le découpage est déjà commencé, mais plusieurs fichiers regroupent encore trop de responsabilités.

Les deux principaux concernés sont :

- `AicaSoundGenerator.Channel.cs` : environ 28 Ko, regroupant les registres, le décodage PCM, le pitch, les boucles, le filtrage, les enveloppes et le mixage.
- `AicaInterface.cs` : environ 19 Ko, regroupant les accès mémoire, le RTC, le DMA externe, la sérialisation et l'intégration Dreamcast.

### **2.1. Arborescence proposée**

**Audio/Yamaha/AICA/**

**Constants/**

AicaConstants.cs

AicaRegisterAddresses.cs

AicaSoundGenerator.Tables.cs

**Contracts/**

AicaRegisters.cs

AicaChannelRegisters.cs

AicaDspRegisters.cs

AicaInterruptRegisters.cs

AicaDspState.cs

AicaDspInstruction.cs

AicaChannelState.cs

AicaArmInterfaceState.cs

**Services/**

Aica.cs

Aica.Lifecycle.cs

Aica.Timing.cs

Aica.Interrupts.cs

Aica.Timers.cs

Aica.InternalDma.cs

Aica.Midi.cs

Aica.State.cs

AicaMemory.cs

AicaMemory.Registers.cs

AicaMemory.DspRegisters.cs

AicaArmMemory.cs

AicaArmMemory.Interrupts.cs

AicaRtc.cs

AicaRtc.State.cs

**Services/SoundGenerator/**

AicaSoundGenerator.cs

AicaSoundGenerator.Channel.cs

AicaSoundGenerator.ChannelRegisters.cs

AicaSoundGenerator.KeyOnOff.cs

AicaSoundGenerator.Pitch.cs

AicaSoundGenerator.Stream.cs

AicaSoundGenerator.Pcm.cs

AicaSoundGenerator.Adpcm.cs

AicaSoundGenerator.Noise.cs

AicaSoundGenerator.Envelope.cs

AicaSoundGenerator.Filter.cs

AicaSoundGenerator.Lfo.cs

AicaSoundGenerator.Attenuation.cs

AicaSoundGenerator.Mixer.cs

AicaSoundGenerator.Monitor.cs

AicaSoundGenerator.State.cs

**Services/Dsp/**

AicaDsp.cs

AicaDsp.Decoder.cs

AicaDsp.SampleFormat.cs

AicaDsp.Interpreter.cs

AicaDsp.Dynarec.cs

AicaDsp.X86.cs

AicaDsp.X64.cs

AicaDsp.State.cs

Cette arborescence est une proposition de découpage logique. Il ne faut pas créer de nouvelles classes intermédiaires pour chaque fichier : les classes `partial` existantes sont parfaitement adaptées. Les petits fichiers étroitement liés peuvent rester regroupés si leur séparation n'améliore pas la lisibilité.

### **2.2. Répartition précise des méthodes**

| Fichier proposé                          | Éléments à déplacer                                             |
| ---------------------------------------- | --------------------------------------------------------------- |
| `Aica.Lifecycle.cs`                      | `Init`, `Reset`, `Term`                                         |
| `Aica.Timing.cs`                         | `TimeStep`                                                      |
| `Aica.Interrupts.cs`                     | `GetLevel`, `UpdateArmInterrupts`, `UpdateSh4Interrupts`        |
| `Aica.Timers.cs`                         | `AicaTimer`, gestion des trois timers                           |
| `Aica.InternalDma.cs`                    | `AicaInternalDma`, `_internalDmaActive`                         |
| `Aica.Midi.cs`                           | `MidiSend`, `MidiSendBuffer`, réception MIDI                    |
| `AicaSoundGenerator.KeyOnOff.cs`         | `KeyOn`, `KeyOff`, `Enable`, `Disable`                          |
| `AicaSoundGenerator.ChannelRegisters.cs` | `RegWrite`, `UpdateSa`, `UpdateLoop`                            |
| `AicaSoundGenerator.Pitch.cs`            | `UpdatePitch`, `UpdateRate`                                     |
| `AicaSoundGenerator.Stream.cs`           | `StreamStep`, `UpdateStreamStep`, `StepDecodeSample`            |
| `AicaSoundGenerator.Pcm.cs`              | Lecture PCM8/PCM16, interpolation                               |
| `AicaSoundGenerator.Filter.cs`           | `LowPassFilter`                                                 |
| `AicaSoundGenerator.Envelope.cs`         | AEG, FEG, `EffectiveEnvelopeRate`, `UpdateAeg`, `UpdateFeg`     |
| `AicaSoundGenerator.Lfo.cs`              | LFO et `UpdateLfo`                                              |
| `AicaSoundGenerator.Attenuation.cs`      | `UpdateAttenuations`, `UpdateDspMix`, `VolumePan`               |
| `AicaSoundGenerator.Monitor.cs`          | Lecture des états matériels dans `ReadCommonReg`                |
| `AicaSoundGenerator.State.cs`            | `Serialize`, `Deserialize`                                      |
| `AicaDsp.Decoder.cs`                     | `DecodeInstruction`                                             |
| `AicaDsp.SampleFormat.cs`                | `Pack`, `Unpack`                                                |
| `AicaDsp.Dynarec.cs`                     | Sélection des backends, initialisation, compilation et dispatch |
| `AicaDsp.State.cs`                       | Sérialisation du DSP                                            |

Le premier redécoupage doit être purement structurel : conserver l'ordre d'exécution, les types, les pointeurs, la représentation mémoire et le format des sauvegardes.

Aucun gain de performances ne doit être attendu d'une simple séparation de fichiers `partial`.

## **3. Corrections d'organisation matérielle**

### **3.1. Sortir les dépendances au SH-4 et à Holly**

**Fichiers concernés :** `Aica.cs`, `AicaInterface.cs`, `AicaMemory.cs`.

L'AICA accède directement à des éléments spécifiques à la Dreamcast :

```
Sh4DreamcastRuntime.Scheduler
HollySystemBus.SB_ISTEXT
HollyInterruptController.RaiseInterrupt(...)
HollyInterruptController.CancelInterrupt(...)
```

L'AICA doit produire un signal d'interruption ; c'est la machine qui doit décider comment ce signal est raccordé à son contrôleur d'interruptions.

Dans `Aica.Interrupts.cs`, remplacer progressivement le raccordement direct par une sortie logique :

```
internal static Action<bool>? MainInterruptChanged;
private static bool _mainInterruptAsserted;

private static bool UpdateSh4Interrupts()
{
    bool pending = (MCIEB->Full & MCIPD->Full) != 0;

    if (_mainInterruptAsserted != pending)
    {
        _mainInterruptAsserted = pending;
        MainInterruptChanged?.Invoke(pending);
    }

    return pending;
}
```

Raccorder ensuite cette sortie au contrôleur Holly dans l'intégration Dreamcast.

**Attention :** ce remplacement nécessite de vérifier si Holly peut acquitter indépendamment son interruption alors que le signal AICA reste actif. Si tel est le cas, il faudra également resynchroniser le niveau à cet acquittement. Ne pas introduire une interruption uniquement sur front si le fonctionnement matériel est par niveau.

Conserver impérativement :

- La priorité des interruptions ARM7.
- Le comportement des registres SCIEB, SCIPD, SCIRE, MCIEB, MCIPD et MCIRE.
- La synchronisation de `Arm7Di.AvoidRaceCondition()`.
- Les mécanismes de restauration des interruptions.

### **3.2. Séparer le RTC de la maintenance SH-4**

Dans `AicaInterface.cs`, la méthode `DreamcastSecond()` contient :

```
_realTimeClock++;

#if DC_PROFILER
Sh4DreamcastProfiler.Periodical();
#endif

#if !SH4_DYNAREC_NONE
Sh4RecompilerDriver.Current.BlockManager.PeriodicalOneSecond();
#endif
```

La maintenance du cache dynarec SH-4 n'a rien à faire dans l'émulation du RTC.

Créer dans `AicaRtc.cs` :

```
internal static void AdvanceSecond()
{
    _realTimeClock++;
}
```

Déplacer les deux appels propres au SH-4 dans le callback périodique de la machine.

Ne pas créer une deuxième horloge périodique inutile : conserver le même événement du scheduler pour les traitements devant intervenir simultanément.

### **3.3. Séparer le DMA externe**

Déplacer les méthodes suivantes de `AicaInterface.cs` vers la gestion DMA G2 de Holly :

```
DmaEndScheduled
CheckStag
CheckStar
CheckStarOverrun
WriteDmaStart
```

Ces méthodes manipulent les registres `SB_ADLEN`, `SB_ADEN`, `SB_ADSTAR`, `SB_ADSTAG`, `SB_ADST` et `SB_ADSUSP`.

Ces registres appartiennent au bus système, pas au Yamaha AICA.

En revanche, conserver `AicaInternalDma()` dans AICA : cette méthode traite les registres propres au circuit (`DEXE`, `DGATE`, `DDIR`, `DMEA`, `DRGA`, `DLG`).

Ne modifier ni les durées des transferts ni les interruptions de fin de DMA pendant ce déplacement.

### **3.4. Sortir le VMU Beeper**

**Fichiers concernés :**

- `AicaSoundGenerator.VmuBeeper.cs`
- `AicaSoundGenerator.Mixer.cs`
- `AicaSoundGenerator.cs`
- `AicaMachine.cs`
- `AicaConfiguration.cs`

Le VMU possède son propre générateur sonore. Dans le code actuel, son signal est ajouté avant le traitement du volume maître et du mode mono de l'AICA.

Déplacer l'intégralité de `VmuBeeper` dans l'implémentation du VMU. Conserver initialement sa table d'onde, son accumulateur de phase et son atténuation.

Une erreur supplémentaire est présente :

```
internal static void VmuBeep(int on, int period)
    => Beep.Update(on, period);
```

Or la méthode appelée est déclarée ainsi :

```
internal void Update(int period, int on)
```

Les arguments sont inversés.

La correction locale, sous réserve de confirmer l'ordre des paramètres chez les appelants, est :

```
internal static void VmuBeep(int on, int period)
    => Beep.Update(period, on);
```

Cette correction doit être isolée du déplacement structurel.

Le mixage final du VMU doit être effectué dans l'intégration audio de la machine, indépendamment du volume maître matériel de l'AICA.

Ne pas perdre l'état du générateur VMU lors du déplacement de la sérialisation.

### **3.5. Séparer la lecture CDDA des entrées audio externes**

Dans `AicaSoundGenerator.Mixer.cs`, les éléments suivants relèvent du lecteur de disques :

```
CddaSector
_cddaIndex
InvalidateCddaSector()
ReadCddaSample(...)
```

L'AICA doit recevoir deux échantillons externes, puis appliquer le volume et le panoramique matériels des entrées correspondantes.

Une interface possible, sans allocation par échantillon :

```
internal delegate void ExternalAudioReader(
    out int left,
    out int right);

internal static ExternalAudioReader? ReadExternalAudio;
```

Dans `Sample()` :

```
int externalLeft = 0;
int externalRight = 0;

ReadExternalAudio?.Invoke(
    out externalLeft,
    out externalRight);
```

Conserver dans l'AICA :

- `EXTS[0]` et `EXTS[1]`.
- Les niveaux `EFSDL`.
- Le panoramique `EFPAN`.
- L'alimentation du DSP par les entrées externes.

Les 64 canaux, les entrées externes et les 16 sorties du DSP sont bien des éléments matériels du circuit.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://iamsh4.github.io\&sz=32)

Dreamcast audio & the Manatee driver



## **4. Corrections du DSP**

C'est la partie la plus sensible de l'audit. Plusieurs différences existent entre l'interpréteur et les dynarecs x86/x64, indépendamment de la fidélité au véritable matériel.

### **4.1. Ordre des lectures et écritures DSP différent en x86**

**Priorité haute — divergence confirmée dans le code.**

Dans `AicaDsp.Interpreter.cs`, lorsque MRD et MWT sont simultanément actifs, la lecture précède l'écriture :

```
if (readMemory)
    memoryValues[(step + 2) & 3] =
        Unpack(*(ushort*)(AicaInterface.Ram +
            (address & AicaInterface.RamMask)));

if (writeMemory)
    *(ushort*)(AicaInterface.Ram +
        (address & AicaInterface.RamMask)) =
            Pack(shifted);
```

Le dynarec x64 respecte également cet ordre.

En revanche, dans `AicaDsp.X86.cs`, `X86DspAssembler.Compile()` traite MWT avant MRD.

| Moteur       | Ordre actuel       |
| ------------ | ------------------ |
| Interpréteur | Lecture → écriture |
| Dynarec x64  | Lecture → écriture |
| Dynarec x86  | Écriture → lecture |

Lorsque les deux opérations ciblent la même adresse, les résultats peuvent diverger.

Dans le bloc x86 concernant les accès mémoire des instructions impaires, utiliser la structure suivante :

```
if ((step & 1) != 0 && (op.MRD || op.MWT))
{
    bool preserveShifted =
        op.MWT ||
        (op.ADRL && op.SHIFT == 3) ||
        op.EWT;

    if (preserveShifted)
        _emitter.Push(Rcx);

    const X64Register address = y;

    if (op.MRD)
    {
        CalculateAddress(address, op);
        Move(Rcx, (uint)AicaInterface.Ram);

        _emitter.LoadExtendIndexed(
            Rcx, address, 1, 0,
            Rcx, Word, Dword, signed: false);

        Call(UnpackEntry);

        Store(
            &_dsp->MEMVAL[(step + 2) & 3],
            Rax);
    }

    if (op.MWT)
    {
        _emitter.Pop(Rcx);
        _emitter.Push(Rcx);

        Call(PackEntry);

        CalculateAddress(address, op);
        Move(Rcx, (uint)AicaInterface.Ram);

        _emitter.StoreIndexed(
            Rax, Rcx, address, 0, 0, Word);
    }

    if (preserveShifted)
        _emitter.Pop(Rcx);
}
```

Ce remplacement doit également respecter l'alignement de pile de l'ABI utilisée lors des appels natifs. Sur les plateformes imposant un alignement de 16 octets, préférer un emplacement de pile fixe au couple `Push`/`Pop`.

**Résultat attendu :** les trois moteurs lisent la même valeur et produisent le même état DSP dans un microprogramme combinant MRD et MWT.

L'ordre commun doit ensuite être confirmé par une référence matérielle ; deux implémentations concordantes ne constituent pas à elles seules une preuve du comportement physique.

### **4.2. MEMVAL : divergence entre interpréteur et dynarecs**

**Priorité haute.**

Dans `AicaDsp.Interpreter.cs` :

```
Span<int> memoryValues = stackalloc int[4];
memoryValues.Clear();
```

Les quatre valeurs intermédiaires sont réinitialisées à chaque échantillon.

Les dynarecs utilisent au contraire :

```
_dsp->MEMVAL
```

Ces valeurs persistent dans `DspState` entre deux exécutions du microprogramme.

Cette différence peut affecter les premières instructions d'un échantillon lorsqu'elles exploitent une lecture mémoire effectuée précédemment.

Il faut déterminer à partir du fonctionnement du pipeline DSP si ces valeurs traversent la frontière des 128 instructions.

Si leur persistance est confirmée, remplacer dans l'interpréteur :

```
Span<int> memoryValues = stackalloc int[4];
memoryValues.Clear();
```

par :

```
Span<int> memoryValues =
    new Span<int>(state->MEMVAL, 4);
```

Ne plus effacer ces valeurs à chaque échantillon.

Si leur remise à zéro est confirmée au contraire, corriger les deux dynarecs pour les initialiser comme l'interpréteur.

Ce changement est lié à la sérialisation du DSP : tout état persistant doit être sauvegardé.

### **4.3. Instruction NOFL ignorée**

**Fichiers concernés :**

- `AicaDsp.cs`
- `AicaDsp.Interpreter.cs`
- `AicaDsp.X86.cs`
- `AicaDsp.X64.cs`

Le décodeur reconnaît le bit NOFL :

```
decoded.NOFL =
    (instruction[3] & 0x8000) != 0;
```

Mais aucun des trois moteurs ne l'utilise dans les accès mémoire. Les lectures passent systématiquement par `Unpack()` et les écritures par `Pack()`.

Il faut vérifier la signification effective de NOFL sur l'AICA, en particulier sa différence éventuelle avec le Yamaha SCSP. Ne pas transposer automatiquement le comportement du SCSP.

Si le mode entier est confirmé sur l'AICA, le principe de correction dans l'interpréteur serait :

```
bool noFloat =
    (instruction[3] & 0x8000) != 0;

ushort* memory =
    (ushort*)(AicaInterface.Ram +
        (address & AicaInterface.RamMask));

if (readMemory)
{
    ushort raw = *memory;

    memoryValues[(step + 2) & 3] = noFloat
        ? unchecked((short)raw) << 8
        : Unpack(raw);
}

if (writeMemory)
{
    *memory = noFloat
        ? unchecked((ushort)(shifted >> 8))
        : Pack(shifted);
}
```

Les dynarecs pourraient alors générer directement les décalages et extensions de signe lorsque NOFL est actif, sans appeler les fonctions de conversion.

**Ne pas appliquer ce code sans confirmation du comportement propre à l'AICA.** L'absence de prise en charge est certaine ; le fait qu'elle soit matériellement incorrecte reste à établir.

### **4.4. Invalidation du dynarec après restauration rollback**

Dans `AicaDsp.Contracts.cs`, `DspState.Deserialize()` contient :

```
if (!rollback)
    Dirty = true;
```

Le rollback restaure pourtant notamment :

```
RBP = reader.ReadUInt32();
RBL = reader.ReadUInt32();
MDEC_CT = reader.ReadUInt32();
```

Or les dynarecs incorporent directement RBP et RBL dans le code machine généré :

```
Binary(X64Arithmetic.And, address, _dsp->RBL);
Binary(X64Arithmetic.Add, address, _dsp->RBP);
```

Le microprogramme MPRO est également restauré via les registres de l'AICA.

Un rollback peut donc restaurer un état matériel différent de celui utilisé pour générer le code machine encore présent en mémoire.

**Correction minimale sûre :**

```
Dirty = true;
```

Cette invalidation doit être effectuée également après restauration rollback, sauf si un mécanisme existant garantit explicitement que le code compilé correspond encore au programme restauré.

Une optimisation ultérieure pourrait comparer les paramètres de compilation et MPRO avec leur dernière version compilée afin d'éviter une recompilation inutile.

Ne pas comparer le microprogramme à chaque échantillon : uniquement lors des restaurations ou des écritures susceptibles d'invalider le code.

### **4.5. Sélection incorrecte du backend sur les architectures non x86**

Dans `AicaDsp.cs` :

```
if (RuntimeInformation.ProcessArchitecture
    == Architecture.X86)
{
    InitializeX86();
}
else
{
    InitializeX64();
}
```

Toutes les architectures différentes de x86 sont considérées comme x64, y compris ARM64.

Cette sélection est répétée dans `RecInit()`, `RecTerm()`, `Recompile()` et `RunDynarecStep()`.

Ajouter une identification explicite :

```
private enum DspBackend
{
    Interpreter,
    X86,
    X64
}

private static readonly DspBackend NativeBackend =
    RuntimeInformation.ProcessArchitecture switch
    {
        Architecture.X86 => DspBackend.X86,
        Architecture.X64 => DspBackend.X64,
        _ => DspBackend.Interpreter
    };
```

Puis sélectionner le backend dans chaque méthode.

Par exemple :

```
private static void RecInit()
{
    switch (NativeBackend)
    {
        case DspBackend.X86:
            InitializeX86();
            break;

        case DspBackend.X64:
            InitializeX64();
            break;
    }
}
```

Et dans `Step()` :

```
if (UseDynarec &&
    NativeBackend != DspBackend.Interpreter)
{
    RunDynarecStep();
    return;
}

RunInterpreterStep();
```

Appliquer la même condition lors de la recompilation.

Ne pas développer un dynarec ARM64 dans le cadre de cette correction : il s'agit simplement d'empêcher l'exécution d'un backend incompatible.

### **4.6. Mémoire exécutable et protection W^X**

Dans `AicaDsp.X64.cs`, le compilateur manipule :

```
_x64CodeBuffer
_x64ExecutableOffset
```

L'offset exécutable est pris en compte pour les appels générés, mais pas dans :

```
internal static void RunStepX64()
    => ((delegate* unmanaged<void>)_x64CodeBuffer)();
```

Il faut vérifier le contrat exact de `Sh4VirtualMemory.PrepareJitBlock()` lorsque `SH4_NO_RWX_PAGES` est activé.

Si `_x64ExecutableOffset` représente bien l'écart entre les mappings inscriptible et exécutable, utiliser :

```
internal static void RunStepX64()
{
    nuint executableAddress = unchecked(
        _x64CodeBuffer +
        (nuint)_x64ExecutableOffset);

    ((delegate* unmanaged<void>)
        executableAddress)();
}
```

Dans `RecompileX64()`, restaurer les protections mémoire dans un `finally` :

```
Sh4VirtualMemory.SetJitExecutable(
    _x64CodeBuffer, X64CodeBufferSize, false);

try
{
    var assembler = new X64DspAssembler(
        _x64CodeBuffer, X64CodeBufferSize);

    assembler.Compile((DspState*)StateAddress);
}
finally
{
    Sh4VirtualMemory.SetJitExecutable(
        _x64CodeBuffer, X64CodeBufferSize, true);
}
```

Conserver le traitement des exceptions et interdire l'exécution d'un programme dont la compilation a échoué.

Le backend x86 doit être contrôlé également : `RecompileX86()` n'applique actuellement pas les mêmes opérations de protection mémoire.

Ne pas modifier globalement `Sh4VirtualMemory` pour résoudre ce problème local.

## **5. Corrections du générateur sonore**

### **5.1. Restauration incorrecte de l'enveloppe FEG**

Défaut confirmé

**Fichiers :** `AicaSoundGenerator.cs` et `AicaSoundGenerator.Channel.cs`.

Dans `Deserialize()` :

```
channel.Feg.Value = reader.ReadUInt32();
channel.Feg.State = (EgState)reader.ReadInt32();
channel.Feg.Previous1 = reader.ReadInt32();
channel.Feg.Previous2 = reader.ReadInt32();
```

Puis :

```
channel.SetFegState(channel.Feg.State);
```

Or `SetFegState()` réinitialise plusieurs valeurs lorsque l'enveloppe est en phase Attack :

```
if (state == EgState.Attack)
{
    Feg.SetValue(Ccd->FLV0);
    Feg.Previous1 = 0;
    Feg.Previous2 = 0;
    Feg.Fraction = 0;
}
```

Une sauvegarde effectuée pendant cette phase perd donc une partie de l'état du filtre lors de sa restauration.

Modifier `SetFegState()` :

```
internal void SetFegState(
    EgState state,
    bool initialize = true)
{
    _stepFeg = FegStepLut[(int)state];
    Feg.State = state;

    if (initialize && state == EgState.Attack)
    {
        Feg.SetValue(Ccd->FLV0);
        Feg.Previous1 = 0;
        Feg.Previous2 = 0;
        Feg.Fraction = 0;
    }
}
```

Dans `Deserialize()` :

```
channel.SetFegState(
    channel.Feg.State,
    initialize: false);
```

Appliquer le même principe à `SetAegState()`, qui modifie actuellement KYONB lors d'une restauration en phase Release.

**Résultat attendu :** restauration exacte de l'enveloppe, de l'historique du filtre et des échantillons audio suivants.

### **5.2. Écriture du registre IMXL sur 8 bits**

Dans `AicaSoundGenerator.Channel.cs`, `RegWrite()` contient :

```
case 0x20:
    UpdateDspMix();
    UpdateAttenuations();
    break;
```

Le registre contient ISEL et IMXL, tous deux situés dans l'octet inférieur. L'absence de `case 0x21` est donc cohérente.

En revanche, la gestion générale des écritures 8 et 16 bits doit être conservée lors du découpage. Il ne faut pas systématiquement ajouter les adresses des octets supérieurs sous prétexte d'uniformiser les registres.

### **5.3. Progression d'un canal après sa désactivation**

**Fichier :** `AicaSoundGenerator.Channel.cs`, méthode `StreamStep()`.

Lorsqu'un canal non bouclé atteint sa fin :

```
address = 0;
Disable();
```

Mais la boucle :

```
while (position.Ip > 0)
```

continue éventuellement à avancer, modifier CA et décoder des données audio, alors que le canal vient d'être désactivé.

Cela peut arriver à une fréquence de lecture supérieure à 44,1 kHz, lorsque plusieurs positions sont franchies pendant un échantillon.

Étudier le remplacement suivant dans les deux branches de fin de lecture :

```
Loop.Looped = 1;
Disable();
return;
```

Il faut confirmer le comportement attendu du registre CA et du décodeur ADPCM à la fin du canal avant d'appliquer ce changement.

Le test doit utiliser un canal non bouclé avec un pas supérieur à une position, atteignant LEA au milieu d'un échantillon.

**Ne pas modifier** le comportement des canaux bouclés ni des flux ADPCM longs.

### **5.4. Réinitialisation du LFO lors de la restauration**

Dans `UpdateLfo(bool derivedState)` :

```
if (Lfo.AlfoType == LfoType.Random &&
    Lfo.PlfoType == LfoType.Random)
{
    Lfo.SetStartValue(1);
    Lfo.Counter = 1;
}
```

Le compteur sauvegardé est écrasé même lorsque `derivedState` est vrai.

Pour respecter le principe de restauration des états dérivés :

```
if (Lfo.AlfoType == LfoType.Random &&
    Lfo.PlfoType == LfoType.Random)
{
    Lfo.SetStartValue(1);

    if (!derivedState)
        Lfo.Counter = 1;
}
```

Le gain matériel est probablement nul pour les états valides de ce mode, puisque son compteur est normalement égal à un. Il s'agit avant tout d'une correction de cohérence de la restauration.

### **5.5. Moniteur d'enveloppe FEG non implémenté**

Dans `AicaSoundGenerator.cs`, `ReadCommonReg()` :

```
if (common->AFSEL == 1)
    Trace.TraceWarning(
        "FEG monitor (AFSEL=1) not supported");
```

La lecture retourne ensuite systématiquement les informations de l'AEG.

Le registre AFSEL est donc reconnu mais son comportement n'est pas implémenté.

Le principe du remplacement est :

```
if (common->AFSEL != 0)
{
    common->EG = channel.Feg.GetValue();
    common->SGC = (uint)channel.Feg.State;
}
else
{
    int aeg = channel.Aeg.GetValue();

    common->EG = aeg > 0x3bf
        ? 0x1fffu
        : unchecked((uint)aeg);

    common->SGC = (uint)channel.Aeg.State;
}
```

Vérifier auparavant l'encodage exact du niveau FEG dans le registre EG, la signification de SGC lorsque AFSEL est actif et les éventuelles transformations matérielles.

Conserver le comportement actuel du bit LP et son acquittement à la lecture.

### **5.6. DSP désactivé : approximation du mixage**

Dans `Channel.Step()` :

```
if (left + right == 0 &&
    !AicaConfiguration.DspEnabled)
{
    left = right = dsp >> 4;
}
```

Ce comportement redirige artificiellement vers les sorties directes un signal normalement destiné au DSP.

C'est une approximation destinée à conserver du son lorsque les effets DSP sont désactivés.

Il existe également une ambiguïté dans le test :

```
left + right == 0
```

Deux valeurs opposées peuvent s'annuler sans que les deux sorties soient réellement silencieuses.

Le remplacement logique est :

```
if (left == 0 &&
    right == 0 &&
    !AicaConfiguration.DspEnabled)
{
    left = right = dsp >> 4;
}
```

Ce n'est toutefois pas une correction de fidélité matérielle : le fallback lui-même reste une approximation.

Conserver cette fonctionnalité pour les utilisateurs qui désactivent le DSP, mais documenter clairement son rôle.

## **6. Corrections des registres, timers et initialisation**

### **6.1. StepTimer(0) peut effectuer un nombre énorme d'itérations**

**Fichier :** `Aica.Contracts.cs`, classe `AicaTimer`.

La méthode utilise :

```
do
{
    // Avancement
}
while (--samples != 0);
```

Avec `samples == 0`, le compteur non signé déborde.

Correction minimale :

```
internal void StepTimer(uint samples)
{
    if (samples == 0)
        return;

    do
    {
        // Corps actuel conservé.
    }
    while (--samples != 0);
}
```

Actuellement, `Aica.TimeStep()` appelle exclusivement cette méthode avec un échantillon. Ce défaut n'est donc pas nécessairement rencontré pendant une émulation normale.

### **6.2. Écriture RAM immédiatement effacée**

**Fichier :** `AicaMemory.cs`, méthode `InitMem()`.

```
RegisterBytes.Clear();
AicaInterface.Ram[AicaInterface.RamSize - 1] = 1;
AicaInterface.RamRegion.Zero();
_midiReceiver = null;
```

L'écriture de la valeur `1` est immédiatement annulée par l'effacement de la RAM.

Si cette écriture est destinée à initialiser une valeur matérielle, elle est mal placée. Si elle sert à toucher une page mémoire avant son effacement, son utilité doit être vérifiée dans `RamRegion`.

Ne pas simplement l'inverser : cela modifierait l'état initial visible par l'ARM7.

Si aucun besoin d'allocation ou d'initialisation spécifique ne la justifie, supprimer uniquement :

```
AicaInterface.Ram[AicaInterface.RamSize - 1] = 1;
```

### **6.3. MIDI non entièrement réinitialisé**

`InitMem()` efface les registres et détache `_midiReceiver`, mais `Aica.MidiSendBuffer` est un objet statique qui n'est pas explicitement vidé dans les chemins d'initialisation examinés.

Ajouter à l'initialisation matérielle :

```
Aica.MidiSendBuffer.Clear();
```

La connexion du récepteur MIDI et le contenu du FIFO doivent être traités séparément :

- Le contenu du FIFO constitue un état émulé.
- Le callback `_midiReceiver` constitue un raccordement externe.

Vérifier que le callback doit effectivement être détaché pendant un hard reset. Dans le cas contraire, réserver cette déconnexion à la terminaison.

### **6.4. Comportement des accès mémoire MIDI**

Dans `ReadCommonReg()`, la lecture d'un octet MIDI dépile une valeur mais positionne ensuite systématiquement :

```
common->MIEMP = 0;
common->MIFUL = 1;
```

Même lorsqu'il ne reste aucune donnée dans la file.

Les indicateurs MIFUL, MIEMP et MIOVF nécessitent une comparaison avec les caractéristiques réelles du FIFO MIDI AICA.

Ne pas inventer une capacité de FIFO à partir de la capacité de `Queue<byte>` : cette collection .NET ne représente actuellement aucune limite matérielle explicite.

### **6.5. Fréquence d'échantillonnage et scheduler**

Dans `Aica.cs` :

```
private const int AicaTick = 4535;
```

Pour un SH-4 cadencé à 200 MHz et un échantillonnage nominal de 44 100 Hz :

\\[ \frac{200\\,000\\,000}{44\\,100} =4535{,}147392\ldots \\]

Une période constante de 4535 cycles correspond à environ 44 101,43 Hz.

L'écart représente approximativement **117 ms par heure**, si aucun mécanisme du scheduler ne compense déjà cette différence.

Une solution entière, sans calcul flottant :

```
private const int SampleRate = 44_100;
private const int MainClock = 200_000_000;

private const int BaseCycles =
    MainClock / SampleRate;

private const int Remainder =
    MainClock % SampleRate;

private static int _samplePhase;

private static int NextSampleInterval()
{
    int cycles = BaseCycles;

    _samplePhase += Remainder;

    if (_samplePhase >= SampleRate)
    {
        _samplePhase -= SampleRate;
        cycles++;
    }

    return cycles;
}
```

La séquence alternera entre 4535 et 4536 cycles.

Cependant, `AicaUpdate()` appelle `Arm7Di.Run(1)` et non directement `TimeStep()`. Il faut donc vérifier la coordination ARM7/scheduler avant d'intégrer cette correction.

Si cette solution est retenue, `_samplePhase` devra être sauvegardée et restaurée.

**Ne pas corriger isolément AicaTick au risque de désynchroniser l'ARM7, les timers ou la génération audio.**

## **7. Sauvegarde et restauration**

La sérialisation actuelle couvre déjà une partie importante de l'état matériel. Il ne faut pas la réécrire intégralement.

| État                        | Situation actuelle            | Modification                         |
| --------------------------- | ----------------------------- | ------------------------------------ |
| Registres AICA              | Sauvegardés                   | Conserver                            |
| RAM audio                   | Sauvegardée hors rollback     | Conserver                            |
| ARM7                        | Registres et état sauvegardés | Vérifier les états dérivés           |
| DSP TEMP, MEMS, MIXS        | Sauvegardés                   | Conserver                            |
| DSP RBP, RBL, MDEC_CT       | Sauvegardés                   | Conserver                            |
| DSP MEMVAL                  | Non sauvegardé                | Selon comportement matériel confirmé |
| Code machine DSP            | Non sauvegardé                | Correct, doit être régénéré          |
| Timers                      | CStep et MStep sauvegardés    | Conserver                            |
| Canaux PCM/ADPCM            | Sauvegardés                   | Conserver                            |
| AEG et FEG                  | Sauvegardés                   | Corriger la restauration             |
| Historique du filtre        | Sauvegardé                    | Ne pas réinitialiser                 |
| LFO                         | Sauvegardé                    | Corriger la reconstruction           |
| MIDI                        | File sauvegardée              | Conserver                            |
| VMU                         | Sauvegardé dans AICA          | Déplacer avec compatibilité          |
| CDDA                        | Sauvegardé dans AICA          | Déplacer avec compatibilité          |
| Phase d'horloge rationnelle | Non présente                  | Ajouter uniquement si nécessaire     |

### **7.1. Validation de l'index CDDA**

Dans `AicaSoundGenerator.Deserialize()` :

```
_cddaIndex = reader.ReadUInt32();
```

Cet index représente une position dans un tableau stéréo contenant 1176 valeurs.

Ajouter :

```
uint index = reader.ReadUInt32();

if (index > CddaSize || (index & 1) != 0)
{
    throw new InvalidDataException(
        "Invalid AICA CDDA sample index.");
}

_cddaIndex = index;
```

La valeur `CddaSize` est valide : elle indique qu'un nouveau secteur doit être chargé.

Conserver cette validation après le déplacement de la gestion CDDA.

### **7.2. Données dérivées et pointeurs**

Ne pas sérialiser :

- Les delegates `_stepAeg`, `_stepFeg`, `_stepStream`.
- Les pointeurs `Ccd` et `VolMix.DspOut`.
- Les tables statiques.
- Les adresses de code machine.
- Les coefficients de filtre mis éventuellement en cache.

Ces éléments doivent être reconstruits à partir des états matériels restaurés, sans modifier la phase des générateurs.

## **8. Optimisations du générateur sonore**

### **8.1. Éviter les appels sur les canaux inactifs**

**Priorité haute — optimisation simple.**

Dans `AicaSoundGenerator.Channel.cs` :

```
internal static void StepAll(
    ref int mixLeft,
    ref int mixRight)
{
    foreach (Channel channel in Channels)
        channel.Step(ref mixLeft, ref mixRight);
}
```

Chaque échantillon appelle `Step()` sur les 64 canaux, y compris ceux qui sont désactivés.

À 44 100 Hz, cela représente **2 822 400 appels potentiels par seconde**.

Première optimisation à tester :

```
internal static void StepAll(
    ref int mixLeft,
    ref int mixRight)
{
    foreach (Channel channel in Channels)
    {
        if (channel.Enabled)
            channel.Step(ref mixLeft, ref mixRight);
    }
}
```

Si elle apporte un bénéfice, retirer le contrôle redondant de `Step()` uniquement après avoir vérifié ses autres appelants.

Une optimisation plus avancée consiste à conserver un masque des canaux actifs :

```
private static ulong _activeChannels;
```

Dans `Enable()` :

```
private void Enable()
{
    Enabled = true;
    _activeChannels |= 1UL << ChannelNumber;
}
```

Dans `Disable()` :

```
internal void Disable()
{
    Enabled = false;
    _activeChannels &= ~(1UL << ChannelNumber);

    SetAegState(EgState.Release);
    Aeg.SetValue(0x3ff);
    Ca = 0;
}
```

Dans `StepAll()` :

```
internal static void StepAll(
    ref int mixLeft,
    ref int mixRight)
{
    ulong active = _activeChannels;

    while (active != 0)
    {
        int index =
            BitOperations.TrailingZeroCount(active);

        active &= active - 1;

        Channels[index].Step(
            ref mixLeft, ref mixRight);
    }
}
```

Ajouter `using System.Numerics;`.

Reconstruire le masque lors de la désérialisation. Ne pas le sauvegarder : il est entièrement dérivé de `Enabled`.

L'ordre croissant des canaux doit être conservé.

| Nombre de canaux actifs | Appels actuels | Appels avec masque |
| ----------------------- | -------------- | ------------------ |
| 4                       | 64             | 4                  |
| 8                       | 64             | 8                  |
| 16                      | 64             | 16                 |
| 32                      | 64             | 32                 |
| 64                      | 64             | 64                 |

Ces chiffres représentent la réduction du nombre d'appels, pas un gain de performances mesuré.

### **8.2. Mettre en cache les coefficients du filtre**

**Priorité haute.**

Dans `LowPassFilter()`, les coefficients sont recalculés à chaque échantillon :

```
uint value = Feg.GetValue();
int exponent = (int)(value >> 9);
uint mantissa = (value & 0x1ff) | 0x200;
```

Suivent plusieurs multiplications, divisions et décalages sur 64 bits.

Pourtant, les coefficients dépendent essentiellement de deux valeurs :

- Le niveau entier du FEG.
- Le facteur de résonance Q.

Lorsque ces valeurs ne changent pas, les coefficients restent identiques.

Ajouter dans `FegEnvelope` :

```
internal bool CoefficientsValid;
internal uint CachedValue;
internal int CachedQ;

internal long A0;
internal long B1;
internal long B2;
internal int Exponent;
```

Extraire le calcul :

```
private void UpdateFilterCoefficients(uint value)
{
    const int bits = 30;

    int exponent = (int)(value >> 9);
    uint mantissa = (value & 0x1ff) | 0x200;

    ulong a0 =
        ((ulong)mantissa << 30)
        >> ((15 - exponent) * 2);

    a0 *= (mantissa - 1) / 8;
    a0 >>= 47 - bits;

    long f =
        ((long)mantissa << exponent)
        << (bits - 25);

    f += Feg.Q * f / 4096;

    Feg.A0 = (long)a0;

    Feg.B1 =
        128L * 1024 * (1 << (bits - 16))
        - (f + Feg.A0);

    Feg.B2 =
        64L * 1024 * (1 << (bits - 16)) - f;

    Feg.Exponent = exponent;
    Feg.CachedValue = value;
    Feg.CachedQ = Feg.Q;
    Feg.CoefficientsValid = true;
}
```

Remplacer `LowPassFilter()` par :

```
private int LowPassFilter(int sample)
{
    if (!Feg.Active)
        return sample;

    const int bits = 30;
    uint value = Feg.GetValue();

    if (!Feg.CoefficientsValid ||
        Feg.CachedValue != value ||
        Feg.CachedQ != Feg.Q)
    {
        UpdateFilterCoefficients(value);
    }

    if (Feg.Exponent == 0)
        Feg.Fraction = 0;

    long mac =
        -Feg.A0 * sample
        + Feg.B1 * Feg.Previous1
        - Feg.B2 * Feg.Previous2
        - Feg.Fraction;

    sample = (int)(mac >> bits);

    Feg.Fraction =
        (int)(((long)sample << bits) - mac);

    Feg.Previous2 = Feg.Previous1;

    sample = Math.Clamp(
        sample,
        -512 * 1024,
        512 * 1024 - 1);

    Feg.Previous1 = sample;

    return sample;
}
```

Invalider le cache lors de l'initialisation et de la restauration.

**Résultat attendu :** PCM strictement identique, réduction du coût du filtre lorsque ses paramètres sont stables.

Ne pas modifier les coefficients, leur précision entière, l'ordre des arrondis ou le mécanisme de conservation de l'erreur fractionnaire.

### **8.3. Optimiser l'avancement PCM à haute fréquence**

**Priorité moyenne à haute.**

Dans `StreamStep()`, chaque position intermédiaire est parcourue, même en PCM8 et PCM16.

Pour ces formats, `StepDecodeSample()` quitte immédiatement la méthode lorsqu'il ne s'agit pas de la dernière position :

```
if (!last &&
    (format is PcmType.Pcm16
        or PcmType.Pcm8
        or PcmType.Noise))
{
    return;
}
```

Cela montre que la boucle effectue parfois plusieurs itérations uniquement pour avancer CA.

Une optimisation prudente consiste à traiter directement les positions qui ne franchissent aucun événement matériel.

Après avoir calculé `position.Ip`, ajouter un chemin rapide :

```
uint advance = position.Ip;

if (advance == 0)
    return;

if ((format == PcmType.Pcm16 ||
     format == PcmType.Pcm8) &&
    !loopLink &&
    Loop.Lea >= Loop.Lsa &&
    Ca < Loop.Lea &&
    advance < Loop.Lea - Ca)
{
    Ca += advance;

    StepDecodeSample(format, true, Ca);
    return;
}
```

Conserver la boucle existante comme chemin général.

Ce premier chemin rapide évite volontairement :

- Les franchissements de LEA.
- Les boucles particulières.
- LPSLNK.
- L'ADPCM.
- Le générateur de bruit.

L'ADPCM nécessite la progression de son état de quantification et ne doit pas être optimisé de cette manière.

### **8.4. Delegates d'enveloppes et de lecture**

Le code utilise actuellement plusieurs delegates par canal :

```
_stepAeg(this);
_stepFeg(this);
_stepStream(this);
Lfo.Step();
```

Les tables de delegates permettent de sélectionner les modes lors des écritures de registres. Toutefois, les méthodes appelées contiennent encore des `switch` et des conditions.

Par exemple :

```
Channel.AegStepLut[(int)EgState.Attack] =
    static channel =>
        channel.AegStep(EgState.Attack);
```

Puis :

```
internal void AegStep(EgState state)
{
    switch (state)
    {
        // ...
    }
}
```

Deux mécanismes de sélection se superposent.

Tester une implémentation où chaque état dispose d'une méthode spécialisée :

```
private void StepAegAttack()
{
    if (Aeg.AttackRate == 0)
        return;

    Aeg.Value = unchecked((int)(
        (ulong)Aeg.Value -
        ((((ulong)Aeg.Value << AegAttackShift)
          / Aeg.AttackRate) + 1)));

    if (Aeg.GetValue() <= 0)
    {
        if (Ccd->LPSLNK == 0)
            SetAegState(EgState.Decay1);

        Aeg.SetValue(0);
    }
}
```

Et :

```
Channel.AegStepLut[(int)EgState.Attack] =
    static channel => channel.StepAegAttack();
```

Appliquer le même principe aux trois autres états uniquement si le gain est mesurable.

Comparer également avec une version utilisant directement :

```
AegStep(Aeg.State);
```

Un simple `switch` peut être plus performant qu'un appel indirect, particulièrement lorsque le JIT peut optimiser la méthode.

Ne pas multiplier les variantes de toutes les fonctions sans profilage préalable.

### **8.5. Cache des paramètres matériels de canal**

Dans `Channel.Step()` :

```
if (Ccd->VOFF == 1)
```

Cette propriété relit et décode un registre à chaque échantillon.

Le registre est déjà surveillé par `RegWrite()` et `UpdateAttenuations()`.

Ajouter éventuellement :

```
private bool _volumeOff;
```

Dans `UpdateAttenuations()` :

```
_volumeOff = Ccd->VOFF != 0;

uint total = _volumeOff
    ? 0
    : Ccd->TL;
```

Dans `Step()` :

```
if (_volumeOff)
{
    offsetAttenuation = 0;
}
else
{
    // Calcul actuel.
}
```

Reconstruire cette valeur lors de la restauration. Ne pas la sérialiser.

Même principe envisageable pour LPSLNK et certaines valeurs d'enveloppe.

Le bénéfice individuel sera probablement faible. Ne pas mettre en cache systématiquement tous les registres.

### **8.6. Simplifier la progression des timers**

Actuellement :

```
foreach (AicaTimer timer in Timers)
    timer.StepTimer(1);
```

La méthode générale reçoit un nombre d'échantillons, mais l'appel courant n'en transmet qu'un.

Créer une méthode spécialisée :

```
internal void StepOneSample()
{
    if (--CStep != 0)
        return;

    CStep = (int)MStep;

    _data->Count =
        unchecked((byte)(_data->Count + 1));

    if (_data->Count != 0)
        return;

    uint bit = 1u << (6 + (int)_id);

    AicaMemory.SCIPD->Full |= bit;
    AicaMemory.MCIPD->Full |= bit;
}
```

Puis :

```
internal void StepTimer(uint samples)
{
    while (samples != 0)
    {
        StepOneSample();
        samples--;
    }
}
```

Dans `Aica.TimeStep()` :

```
Timers[0].StepOneSample();
Timers[1].StepOneSample();
Timers[2].StepOneSample();
```

Le remplacement des trois branches TimerA/B/C par un masque est compatible avec les positions de bits définies dans `AicaInterruptInfo`.

Cette optimisation doit conserver l'instant exact des débordements.

## **9. Optimisation de l'interpréteur DSP**

### **9.1. Prédécodage du microprogramme**

**Priorité haute si le DSP interprété représente un coût important.**

L'interpréteur décode actuellement chaque instruction à chaque échantillon.

Cela représente jusqu'à :

\\[ 128 \times 44\\,100 = 5\\,644\\,800 \\]

décodages d'instructions par seconde lorsque le DSP est actif.

Or `DecodeInstruction()` existe déjà et le DSP dispose d'un mécanisme d'invalidation `State.Dirty`.

Ajouter dans `AicaDsp.Interpreter.cs` :

```
private static readonly Instruction[] DecodedProgram =
    new Instruction[128];

private static void DecodeProgram()
{
    uint* program = AicaMemory.DspData->MPRO;

    for (int step = 0; step < 128; step++)
    {
        DecodeInstruction(
            program + step * 4,
            out DecodedProgram[step]);
    }
}
```

Dans `AicaDsp.Step()`, lorsque le programme est invalidé et que le DSP est actif :

```
DecodeProgram();
```

Puis, dans l'interpréteur :

```
ref readonly Instruction op =
    ref DecodedProgram[step];
```

Utiliser directement les propriétés décodées :

```
if (op.IWT)
{
    state->MEMS[op.IWA] =
        memoryValues[step & 3];
}
```

Supprimer les opérations de masquage et de décalage devenues redondantes.

Pour conserver le chemin spécialisé des instructions entièrement nulles, ajouter un indicateur `IsZero` au descripteur décodé ou une représentation équivalente.

Ne surtout pas transformer une instruction nulle en NOP : le chemin actuel réalise encore une opération sur l'accumulateur.

### **9.2. Mettre en cache les pointeurs et paramètres stables**

Dans `RunInterpreterStep()`, les accès répétés à :

```
AicaMemory.DspData
AicaInterface.Ram
AicaInterface.RamMask
```

peuvent être remplacés par des variables locales, si ces valeurs ne sont pas susceptibles de changer pendant l'exécution d'un microprogramme.

```
DspState* state = (DspState*)StateAddress;
AicaDspData* data = AicaMemory.DspData;

byte* ram = AicaInterface.Ram;
uint ramMask = AicaInterface.RamMask;
uint mdec = state->MDEC_CT;
uint rbl = state->RBL;
uint rbp = state->RBP;
```

Puis :

```
uint* instruction = data->MPRO + step * 4;
```

Et :

```
ushort* memory =
    (ushort*)(ram + (address & ramMask));
```

Cette optimisation est particulièrement intéressante en Debug normal, où les appels et propriétés peuvent être moins facilement éliminés.

### **9.3. Optimiser Pack()**

Dans `AicaDsp.cs`, `Pack()` recherche l'exposant par une boucle :

```
int exponent = 0;

for (int k = 0; k < 12; k++)
{
    if ((temporary & 0x800000) != 0)
        break;

    temporary <<= 1;
    exponent += 1;
}
```

Cette boucle peut être remplacée par un comptage des zéros de poids fort :

```
internal static ushort Pack(int value)
{
    int sign = (value >> 23) & 1;

    uint temporary =
        unchecked((uint)(value ^ (value << 1)))
        & 0xffffff;

    int exponent = Math.Min(
        BitOperations.LeadingZeroCount(temporary) - 8,
        12);

    value <<= Math.Min(exponent, 11);

    return (ushort)(
        ((value >> 11) & 0x7ff)
        | (sign << 15)
        | (exponent << 11));
}
```

Ajouter `using System.Numerics;`.

Cette transformation conserve la recherche de l'exposant limitée à 12.

La comparaison exhaustive sur les 16 777 216 valeurs signées de 24 bits est pertinente ici : elle est finie, ciblée et permet de garantir l'identité des deux fonctions sur leur domaine matériel.

Inutile de lancer un jeu pour valider cette seule transformation avant d'avoir effectué la comparaison mathématique.

### **9.4. Optimiser Unpack() par une table**

Une valeur compressée occupe 16 bits. Une table complète contient donc 65 536 entiers, soit 256 Kio.

```
private static readonly int[] UnpackTable =
    CreateUnpackTable();

private static int[] CreateUnpackTable()
{
    var table = new int[65536];

    for (int i = 0; i < table.Length; i++)
        table[i] = UnpackScalar((ushort)i);

    return table;
}

internal static int Unpack(ushort value)
    => UnpackTable[value];
```

`UnpackScalar()` correspond à l'implémentation actuelle, inchangée.

Cependant, le coût des accès mémoire et du cache CPU peut dépasser celui des quelques opérations arithmétiques actuelles.

**À tester uniquement si Unpack représente un coût significatif.** La table ne doit pas être retenue automatiquement.

## **10. Optimisations du dynarec DSP**

Le dynarec DSP est pertinent par nature : le microprogramme possède 128 instructions et reste généralement stable sur plusieurs échantillons. Sa recompilation permet de supprimer une grande partie du décodage et des branchements.

L'architecture actuelle possède déjà deux backends spécialisés. Il ne faut pas les remplacer par un moteur générique d'interprétation.

### **10.1. Éliminer les callbacks natifs Pack et Unpack**

**Priorité haute pour les microprogrammes utilisant intensivement la RAM.**

Les dynarecs émettent actuellement des appels :

```
GenerateCall(UnpackEntry);
GenerateCall(PackEntry);
```

Ces appels repassent par des méthodes C# marquées `UnmanagedCallersOnly`.

Ils impliquent potentiellement :

- Un changement de contexte d'appel natif/managé.
- Des sauvegardes de registres.
- Des accès supplémentaires à la pile.
- Des contraintes d'alignement ABI.

Après optimisation des versions scalaires de Pack et Unpack, générer directement les instructions correspondantes dans les backends.

Ajouter dans `AicaDsp.X64.cs` :

```
EmitPack
EmitUnpack
```

Et les équivalents dans `AicaDsp.X86.cs`.

Pour Pack, utiliser une recherche efficace de l'exposant, avec traitement explicite du cas zéro. Une instruction LZCNT nécessite la vérification de sa disponibilité ; BSR constitue une autre possibilité.

Pour Unpack, reproduire :

```
Extraction du signe
Extraction de l'exposant
Extraction de la mantisse
Reconstruction du bit implicite
Extension de signe sur 24 bits
Décalage arithmétique
```

Ne pas introduire d'opérations flottantes : les conversions actuelles utilisent une représentation entière spécifique au DSP.

La génération exacte du code machine dépend des capacités de `X64Emitter`. Il faut vérifier ses primitives avant d'écrire ces deux méthodes.

### **10.2. Réduire les accès mémoire à FRC_REG**

Dans `AicaDsp.X64.cs` :

```
_emitter.Load(
    Rbx,
    DspOperand(&_dsp->FRC_REG),
    y,
    Dword);
```

Et lors de FRCL :

```
_emitter.Store(
    Rcx,
    Rbx,
    DspOperand(&_dsp->FRC_REG),
    Dword);
```

Le registre fractionnaire est stocké en mémoire alors qu'il est fréquemment utilisé dans le microprogramme.

Étudier sa conservation dans un registre hôte disponible ou libéré par l'élimination des callbacks Pack/Unpack.

Contraintes :

- Respecter les registres non volatils.
- Conserver la compatibilité des ABI Windows et Linux.
- Préserver les valeurs nécessaires aux instructions suivantes.
- Ne pas augmenter le nombre de sauvegardes de registres au-delà du bénéfice obtenu.

Ne pas appliquer cette optimisation au backend x86 de manière identique : la pression sur les registres y est beaucoup plus importante.

### **10.3. Supprimer les calculs DSP dont le résultat est inutilisé**

Le dynarec réalise déjà certaines optimisations, notamment le calcul conditionnel de SHIFTED.

Il est possible d'aller plus loin en analysant la durée de vie de l'accumulateur :

- Est-il lu par l'instruction suivante via BSEL ?
- Est-il utilisé par TWT, FRCL, MWT, ADRL ou EWT ?
- Est-il écrasé avant toute utilisation ?

Un calcul de multiplication-accumulation dont le résultat n'est jamais consommé pourrait être supprimé.

Cette optimisation exige une analyse des dépendances sur les 128 instructions. Elle doit conserver séparément les effets de bord, notamment YRL, IWT et les opérations mémoire.

**Priorité secondaire.** Ne pas développer une représentation intermédiaire complexe avant d'avoir mesuré les optimisations plus simples.

### **10.4. Éviter les invalidations DSP redondantes**

Dans `AicaMemory.cs`, les écritures à `0x2804` et `0x2805` recalculent systématiquement :

```
AicaDsp.State.RBL = ...;
AicaDsp.State.RBP = ...;
AicaDsp.State.Dirty = true;
```

Remplacer par :

```
uint rbl =
    (8192u << (int)CommonData->RBL) - 1;

uint rbp =
    (CommonData->RBP * 2048u)
    & AicaInterface.RamMask;

ref var state = ref AicaDsp.State;

if (state.RBL != rbl || state.RBP != rbp)
{
    state.RBL = rbl;
    state.RBP = rbp;
    state.Dirty = true;
}
```

Dans les écritures MPRO, appliquer un principe similaire : ne pas invalider le dynarec lorsque les bits effectivement utilisés par le microprogramme n'ont pas changé.

Conserver impérativement l'invalidation après une restauration susceptible de modifier le programme ou ses paramètres.

### **10.5. Faut-il développer un dynarec pour les canaux audio ?**

**Non.**

Les générateurs PCM, ADPCM, les enveloppes et le LFO ne sont pas des processeurs exécutant un programme arbitraire.

Une spécialisation des chemins de traitement et une optimisation des méthodes C# sont mieux adaptées.

| Composant        | Moteur recommandé                  |
| ---------------- | ---------------------------------- |
| ARM7DI           | Interpréteur et dynarec existants  |
| DSP programmable | Interpréteur et dynarecs existants |
| PCM              | Traitement spécialisé              |
| ADPCM            | Décodeur entier spécialisé         |
| AEG/FEG          | Machines à états                   |
| LFO              | Calcul spécialisé                  |
| Timers           | Compteurs                          |
| DMA              | Transfert mémoire                  |

Ne pas modifier les moteurs ARM7 eux-mêmes pendant cet audit AICA, sauf si un défaut de raccordement avec le circuit est identifié.

## **11. Récapitulatif des optimisations**

| Optimisation                            | Priorité | Bénéfice attendu                      |
| --------------------------------------- | -------- | ------------------------------------- |
| Masque des canaux actifs                | Haute    | Important selon les canaux utilisés   |
| Cache des coefficients FEG              | Haute    | Réduction du coût du filtre           |
| Prédécodage DSP                         | Haute    | Réduction du coût de l'interpréteur   |
| Cache des pointeurs DSP                 | Haute    | Particulièrement intéressant en Debug |
| Pack avec LeadingZeroCount              | Haute    | Suppression de la boucle              |
| Pack/Unpack natifs dans le dynarec      | Haute    | Suppression des callbacks             |
| Invalidation DSP conditionnelle         | Haute    | Moins de recompilations               |
| Avancement rapide PCM                   | Moyenne  | Dépend du pitch                       |
| Spécialisation des enveloppes           | Moyenne  | À mesurer                             |
| Cache des paramètres de canal           | Moyenne  | Faible individuellement               |
| Timers spécialisés                      | Moyenne  | Faible à modéré                       |
| Registre fractionnaire en registre hôte | Moyenne  | Dépend des microprogrammes            |
| Table Unpack                            | Basse    | Incertain                             |
| Analyse des calculs DSP inutilisés      | Basse    | Dépend des microprogrammes            |

Aucun pourcentage de gain ne peut être annoncé sérieusement avant mesure.

## **12. Tests et validation**

### **12.1. Mesures initiales**

Avant toute modification, utiliser Taxi 2 sur Dreamcast, avec les mêmes paramètres et la même séquence d'émulation pour chaque comparaison.

Mesurer séparément :

| Mesure                              | Unité              |
| ----------------------------------- | ------------------ |
| Temps total AICA                    | ms/image           |
| Génération des 64 canaux            | µs/échantillon     |
| Filtrage FEG                        | ns ou µs/appel     |
| Interpréteur DSP                    | µs/échantillon     |
| Dynarec DSP                         | µs/échantillon     |
| Compilation DSP                     | µs ou ms           |
| Pack/Unpack                         | ns/appel           |
| Cadence Dreamcast                   | FPS                |
| Nombre de canaux actifs             | Moyenne et maximum |
| Nombre d'instructions DSP exécutées | Nombre             |
| Nombre de recompilations DSP        | Nombre             |

Ne pas mesurer une optimisation du DSP avec un jeu ou une séquence n'exécutant aucun microprogramme DSP actif.

Dans ce cas, utiliser un microprogramme déterministe comportant des accès mémoire, du calcul et des effets.

### **12.2. Tests nécessaires pour chaque correction**

| Correction             | Test ciblé                                          |
| ---------------------- | --------------------------------------------------- |
| MRD/MWT x86            | Lecture et écriture simultanées                     |
| MEMVAL                 | Pipeline traversant deux échantillons               |
| NOFL, si confirmé      | Conversion entière et compressée                    |
| Rollback DSP           | Restaurer deux programmes différents                |
| Backend natif          | Sélection compatible avec l'architecture            |
| Protection mémoire JIT | Compilation puis exécution                          |
| FEG                    | Sauvegarde en phase Attack et reprise               |
| AEG                    | Restauration sans modification parasite de KYONB    |
| LFO                    | Restauration de phase et compteur                   |
| Fin de canal PCM       | Franchissement de LEA à pitch élevé                 |
| ADPCM                  | Boucles et continuité de quantification             |
| MIDI                   | FIFO, lecture, reset et interruptions               |
| Timers                 | Débordements pour les huit modes                    |
| Horloge                | Nombre exact d'échantillons et synchronisation ARM7 |
| DMA interne            | Directions, effacement et interruptions             |
| DMA externe déplacé    | Transfert G2 et interruption Holly                  |
| CDDA déplacé           | Continuité audio entre deux secteurs                |
| VMU déplacé            | Fréquence, activation et indépendance audio         |
| Pack optimisé          | Comparaison exhaustive des entrées 24 bits          |
| Unpack optimisé        | Comparaison exhaustive des entrées 16 bits          |

Pour chaque optimisation pure, comparer exactement :

- Le PCM produit.
- Les registres matériels finaux.
- L'état des canaux et du DSP.
- Les modifications de RAM audio.
- Les interruptions et leurs échéances.

Une correction matérielle démontrée peut modifier légitimement ces résultats. Une optimisation pure ne doit pas le faire.

### **12.3. Tests inutiles à éviter**

Il n'est pas nécessaire de :

- Relancer l'ensemble des tests RML après chaque modification.
- Tester toutes les consoles Dreamcast, NAOMI et Atomiswave après chaque optimisation locale.
- Relancer Taxi 2 pour chaque simple déplacement de méthode.
- Mesurer les backends graphiques D3D11, OpenGL et Vulkan séparément.
- Réauditer le SH-4 ou l'ARM7 pendant une optimisation du DSP.
- Relancer les comparaisons exhaustives Pack/Unpack si ces fonctions n'ont pas changé.
- Tester plusieurs jeux pour démontrer une optimisation arithmétique dont l'équivalence est déjà prouvée.
- Conserver des programmes temporaires de mesure devenus inutiles.

Le redécoupage structurel peut être validé par une compilation et une comparaison ciblée avant/après, une fois l'ensemble du déplacement effectué.

### **12.4. Présentation obligatoire des résultats après chaque mesure**

Chaque résultat doit être écrit directement dans la discussion, immédiatement après le test, avec au minimum :

| Mesure                        | Avant     | Après       | Écart                  |
| ----------------------------- | --------- | ----------- | ---------------------- |
| Temps AICA                    | À mesurer | À mesurer   | %                      |
| Temps de la fonction modifiée | À mesurer | À mesurer   | %                      |
| FPS                           | À mesurer | À mesurer   | %                      |
| PCM                           | Référence | Comparaison | Identique ou différent |
| État matériel                 | Référence | Comparaison | Identique ou différent |

Pour les tests fonctionnels sans objectif de performance, indiquer les résultats attendus et obtenus avant et après correction. Il n'est pas nécessaire d'inventer une mesure FPS pour un test de sérialisation ou de registre.

Toute optimisation entraînant une régression doit être retirée ou corrigée avant de passer à la suivante.

## **13. Ordre des travaux**

1. Mesures initiales et capture des états de référence.
2. Redécoupage des fichiers sans modification algorithmique.
3. Correction des défauts de sérialisation AEG/FEG.
4. Correction des divergences DSP interpréteur/x86/x64.
5. Correction de l'invalidation du dynarec.
6. Vérification des registres et comportements matériels incertains.
7. Séparation des responsabilités AICA, Holly, CDDA et VMU.
8. Optimisation du générateur sonore.
9. Optimisation de l'interpréteur DSP.
10. Optimisation des dynarecs DSP.
11. Validation finale ciblée et comparaison avec les mesures initiales.

## **14. Sources de référence**

| Source                                                                                                                                                                       | Utilité                                             |
| ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------- |
| [RML — AICA](https://github.com/overthetop78/Retro-Media-Lab/tree/cf139a79ad3e6fcd31bc6691cef8ed620e58a048/src/RetroMediaLab.Chips/Audio/Yamaha/AICA?utm_source=chatgpt.com) | Implémentation auditée                              |
| [Flycast — AICA](https://github.com/flyinghead/flycast/tree/master/core/hw/aica?utm_source=chatgpt.com)                                                                      | Comparaison des moteurs DSP et du générateur sonore |
| [Flycast — ARM7](https://github.com/flyinghead/flycast/tree/master/core/hw/arm7?utm_source=chatgpt.com)                                                                      | Raccordement ARM7 et interruptions                  |
| [Dreamcast audio hardware](https://iamsh4.github.io/dc-manatee/hardware.html?utm_source=chatgpt.com)                                                                         | Architecture audio et registres                     |

Les documents matériels Sega/Yamaha et les mesures réalisées sur une véritable Dreamcast doivent rester prioritaires sur les comportements d'autres émulateurs.

## **Conclusion**

L'implémentation AICA est relativement avancée, mais elle présente plusieurs défauts concrets, notamment dans la restauration du FEG, la cohérence des moteurs DSP et l'invalidation du code recompilé.

Les optimisations qui me paraissent les plus intéressantes sont **le masque des canaux actifs, le cache des coefficients du filtre, le prédécodage du DSP et la suppression des callbacks Pack/Unpack dans les dynarecs**.

Les 25 fichiers AICA ont été examinés statiquement. En revanche, la comparaison exhaustive avec les sources originales de Flycast et la documentation matérielle Yamaha n'a pas été achevée. Les propositions de code n'ont pas été compilées ni mesurées. Les comportements matériels explicitement signalés comme incertains doivent donc être confirmés avant modification.

## Référence initiale machine — 5 décembre 2026

Taxi 2 PAL, même savestate early-race-pal, séquence taxi2-continue, Debug normal, SH-4/ARM7 dynarec, D3D11 WPF synchrone sans OIT, 50 appels de chauffe puis 200 mesurés en dix fenêtres de 20.

| DSP | FPS min / moyen / max | PCM / image / cycles |
|---|---:|---|
| Interpréteur | 21,17 / 22,29 / 22,86 | Identiques entre ces deux passages |
| Dynarec | 18,80 / 23,23 / 26,32 | Identiques entre ces deux passages |

Cycles mesurés : 799 999 872 ; 200 images et VBlank, 176 640 trames audio. Ce n’est pas un gain avant/après : aucune modification AICA effectuée. Le DSP actif doit également être mesuré sur microprogramme déterministe ; une concordance PCM d’un jeu ne prouve pas sa couverture. Journaux aica-initial-interpreter/dynarec conservés. Le banc a nécessité uniquement la mise à jour de son import WASAPI et de sa référence AudioPresentation, devenus obsolètes après l’extraction audio.

## Compléments utilisateur reçus le 5 décembre 2026

Ces précisions priment sur les propositions antérieures contradictoires, au point correspondant, sans anticipation. MEMVAL, MRD/MWT simultanés, frontière LEA et AicaTick restent inchangés. Le nouvel OCT ADPCM sera traité après les tâches déjà en cours. Aucun changement AEG monitor proposé n’est appliqué sans preuve supplémentaire.

- [x] 12. Complément OCT ADPCM, après le lot original.
  - [x] Modifier Services/SoundGenerator/AicaSoundGenerator.Pitch.cs et ChannelRegisters.cs selon le complément : limiter l’interprétation des octaves positives ADPCM à +1, actualiser lors des changements PCMS/SSCTL sans modifier OCT ; ajouter les cas PCM/ADPCM OCT -1/0/1/2/7 et mesurer avant/après.
    - [x] Modifier AicaStateTests.cs : ajouter les cas PCM16/8/ADPCM/ADPCMStream pour OCT -1/0/1/2/7, FNS0/1023, changement PCMS puis SSCTL à OCT constant et préservation du registre ; exécuter avant correction pour constater les divergences.
    - [x] Modifier Pitch.cs avec le code exact du complément (Math.Min(octave,1) pour ADPCM positif seulement) et ChannelRegisters.cs pour UpdatePitch aux offsets0/1 ; aucune modification des décodeurs.
    - [x] Exécuter uniquement ces tests et les tests ADPCM/PCM machine concernés dans les deux builds, écrire les résultats avant/après ; relever Taxi 2 dans la même configuration Debug que le dernier passage pour documenter l’effet sans réclamer un PCM différent si cette scène ne sollicite pas OCT ADPCM >1.
    - [x] Écrire le bilan et vérifier les cases du lot original et du complément ; ne pas créer de nouveau banc temporaire, conserver journaux et états, ne pas commencer une autre puce ; préparer la pause demandée.
      - [x] Modifier AicaDspTests.cs : compiler/exécuter un programme de 128 instructions combinant les émissions les plus longues, pour vérifier la capacité du cache après l’inlining ; réutiliser le même test dans les processus x64/x86. Si la taille dépasse réellement le cache, modifier seulement les deux capacités DSP en conséquence et consigner les octets nécessaires, sans toucher à la mémoire virtuelle commune.
      - [x] Écrire le bilan final et les réserves dans docs/chips/Audio/Aica-audit.md, contrôler les cases et le diff, puis demander la pause de l’objectif sans nouvelle tâche.




### Révision matérielle

## **Révision de l'audit AICA à partir des sources matérielles**

### **1. Architecture : confirmation par la documentation Sega**

La documentation officielle *Dreamcast Hardware Specification Outline*, révision du 19 août 1999, sections 4.4 à 4.10, confirme les caractéristiques suivantes :

| Élément                  | Matériel réel    | Verdict pour RML          |
| ------------------------ | ---------------- | ------------------------- |
| Processeur ARM7DI        | Intégré          | Correct                   |
| Canaux audio             | 64               | Correct                   |
| PCM                      | 8 et 16 bits     | Correct                   |
| ADPCM                    | 4 bits           | Correct                   |
| DSP                      | 128 étapes       | Correct                   |
| Horloge ARM7DI           | 22,5792 MHz      | Correct                   |
| Fréquence audio          | 44 100 Hz        | Fréquence cible correcte  |
| RAM audio Dreamcast      | 2 Mio            | Correct                   |
| Capacité maximale RAM    | 8 Mio            | Correct dans son principe |
| RTC                      | Intégré à l'AICA | À conserver dans AICA     |
| MIDI                     | Intégré          | À conserver dans AICA     |
| Registre VREG vidéo      | Intégré          | À conserver dans AICA     |
| Entrées audio numériques | Intégrées        | À conserver dans AICA     |
| DAC analogique           | Externe          | Hors AICA                 |

[image](https://www.google.com/s2/favicons?domain=https://segaretro.org\&sz=32)

segaretro.org+1

Cette documentation confirme également que le DMA G2 externe relève de la gestion du bus système, même lorsqu'il est destiné à transférer des données vers la RAM audio.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://segaretro.org\&sz=32)

segaretro.org



### **2. Corrections à retenir avec certitude**

Ces corrections reposent sur des incohérences logicielles identifiables, indépendamment des approximations matérielles de Flycast.

| Fichier                 | Correction                                                               | Certitude |
| ----------------------- | ------------------------------------------------------------------------ | --------- |
| `AicaSoundGenerator.cs` | Préserver l'état FEG lors de la restauration                             | Élevée    |
| `AicaDsp.Contracts.cs`  | Invalider le code compilé si le rollback restaure un programme différent | Élevée    |
| `AicaDsp.cs`            | Ne pas sélectionner le backend x64 sur ARM64                             | Élevée    |
| `Aica.Contracts.cs`     | Empêcher le débordement de `StepTimer(0)`                                | Certaine  |
| `AicaSoundGenerator.cs` | Valider les indices CDDA désérialisés                                    | Certaine  |

### **3. Optimisations dont l'équivalence est démontrable**

Les optimisations suivantes peuvent être étudiées sans modifier volontairement le comportement matériel :

- Masque des canaux actifs, en conservant leur ordre de traitement.
- Cache des coefficients FEG, sans modifier les calculs entiers.
- Prédécodage des instructions DSP.
- Mise en cache locale des pointeurs DSP.
- Remplacement de la boucle de `Pack()` par `LeadingZeroCount`.
- Avancement groupé PCM entre deux événements matériels.
- Suppression des invalidations DSP redondantes.
- Spécialisation des timers.

Les propositions de code correspondantes dans l'audit précédent restent pertinentes, sous réserve de validation différentielle avant/après.

### **4. Points pour lesquels je n'ai pas encore suffisamment de preuves**

| Point                        | État de la vérification                                              |
| ---------------------------- | -------------------------------------------------------------------- |
| NOFL                         | Comportement matériel non établi                                     |
| MEMVAL                       | Persistance réelle du pipeline non établie                           |
| MRD/MWT simultanés           | Priorité matérielle non établie                                      |
| AFSEL                        | Encodage exact du moniteur FEG non établi                            |
| FIFO MIDI                    | Capacité et indicateurs à confirmer                                  |
| Fin de lecture à pitch élevé | Comportement exact de CA à confirmer                                 |
| VMU                          | Raccordement audio physique à vérifier                               |
| Synchronisation ARM7/AICA    | Horloges nominales confirmées, mécanisme d'intégration à approfondir |

J'ai identifié le manuel original *AICA Sound-block User's Manual* (`AICA_E.pdf`) dans les archives de documentation Dreamcast, mais je n'ai pas encore pu en exploiter intégralement le contenu.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://github.com\&sz=32)

GitHub



**L'audit n'est donc pas encore suffisamment abouti pour être considéré comme définitif.** Je préfère ne pas valider une correction matérielle sans preuve plutôt que provoquer une nouvelle régression de ton émulateur.
### Manuel Yamaha et décisions révisées

J'ai retrouvé le **manuel matériel original Yamaha AICA FQ8005, version 1.00**, dans son intégralité (53 pages).

[Consulter le manuel Yamaha AICA](https://manuals.plus/m/d260f79355dbff7664bdab58c9b8c9bc4b04fa272fdfc7c933ea28a47a167836.pdf?utm_source=chatgpt.com)

Il permet effectivement de démontrer plusieurs erreurs héritées de Flycast, notamment NOFL, AFSEL et la gestion du FIFO MIDI.

## **1. NOFL : correction matériellement justifiée**

Confirmé par Yamaha

**Manuel : page 36 du PDF.**

NOFL permet effectivement de désactiver la conversion du format compressé lors des accès mémoire du DSP.

MAME implémente cette fonctionnalité, contrairement à Flycast et RML.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://manuals.plus\&sz=32)

manuals.plus+1



### `AicaDsp.Interpreter.cs`

Remplacer les opérations mémoire actuelles par :

```
bool noFloat = (instruction[3] & 0x8000) != 0;

ushort* memory = (ushort*)(
    AicaInterface.Ram +
    (address & AicaInterface.RamMask));

if (readMemory)
{
    ushort raw = *memory;

    memoryValues[(step + 2) & 3] = noFloat
        ? unchecked((short)raw) << 8
        : Unpack(raw);
}

if (writeMemory)
{
    *memory = noFloat
        ? unchecked((ushort)(shifted >> 8))
        : Pack(shifted);
}
```

### `AicaDsp.X64.cs`

Dans `X64DspAssembler.Compile()`, pour MRD, ajouter un chemin sans conversion compressée :

```
if (op.NOFL)
{
    _emitter.LoadExtendIndexed(
        Rcx, address, 1, 0,
        Rax, Word, Dword, signed: true);

    Shift(X64Shift.Left, Rax, 8);
}
else
{
    _emitter.LoadExtendIndexed(
        Rcx, address, 1, 0,
        callArg0, Word, Dword, signed: false);

    GenerateCall(UnpackEntry);
}
```

Conserver ensuite l'écriture de RAX dans MEMVAL.

Pour MWT, lorsque NOFL est actif, remplacer l'appel à `PackEntry` par une copie de SHIFTED suivie d'un décalage arithmétique de huit bits.

### `AicaDsp.X86.cs`

Appliquer le même traitement dans `X86DspAssembler.Compile()`, en conservant l'allocation des registres propre à x86.

Le chemin NOFL ne nécessite aucun callback natif.

### **Validation ciblée**

| Mot RAM  | Résultat linéaire attendu |
| -------- | ------------------------- |
| `0x0000` | 0                         |
| `0x0001` | 256                       |
| `0x7FFF` | 8 388 352                 |
| `0x8000` | −8 388 608                |
| `0xFFFF` | −256                      |

Vérifier la lecture et l'écriture dans les trois moteurs, puis vérifier que le mode NOFL=0 reste strictement identique.

La fonctionnalité est documentée ; la conversion proposée est cohérente avec MAME. Elle reste à valider sur les trois moteurs avant intégration définitive.

## **2. AFSEL : moniteur FEG manquant**

Confirmé par Yamaha

**Manuel : page 15 du PDF.**

Le registre AFSEL sélectionne bien l'enveloppe observée. Le registre EG représente une valeur sur 13 bits et SGC indique l'état de cette enveloppe.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://manuals.plus\&sz=32)

manuals.plus



### `AicaSoundGenerator.cs`**&#x20;—&#x20;**`ReadCommonReg()`

Remplacer :

```
if (common->AFSEL == 1)
    Trace.TraceWarning(
        "FEG monitor (AFSEL=1) not supported");
```

Et séparer les deux modes :

```
if (common->AFSEL != 0)
{
    common->EG = channel.Feg.GetValue();
    common->SGC = (uint)channel.Feg.State;
}
else
{
    int aeg = channel.Aeg.GetValue();

    common->EG = aeg > 0x3bf
        ? 0x1fffu
        : unchecked((uint)aeg);

    common->SGC = (uint)channel.Aeg.State;
}
```

Le chemin AEG est volontairement conservé à l'identique dans cette première correction.

**Une autre anomalie apparaît dans le manuel :** les trois bits inférieurs d'EG devraient être nuls en mode AEG. Le code actuel ne respecte pas systématiquement cette représentation.

La représentation théorique serait :

```
common->EG = (uint)(
    Math.Clamp(channel.Aeg.GetValue(), 0, 0x3ff)
    << 3);
```

Mais il ne faut pas remplacer immédiatement le comportement AEG actuel, notamment sa saturation particulière, sans vérifier les éventuelles différences entre la documentation et le silicium commercialisé.

Tester AFSEL=1 indépendamment, puis traiter l'encodage AEG dans une correction distincte.

## **3. FIFO MIDI : implémentation incorrecte**

Confirmé par Yamaha

**Manuel : pages 14 et 15 du PDF.**

Le FIFO MIDI d'entrée possède une capacité de **quatre octets**. Les indicateurs MIFUL et MIOVF décrivent son état avant la lecture de MIBUF.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://manuals.plus\&sz=32)

manuals.plus+1



Dans RML, `MidiSendBuffer` est une file non limitée et MIFUL est positionné dès qu'une donnée est disponible.

### `Aica.cs`

Ajouter :

```
private const int MidiInputFifoCapacity = 4;
```

Dans `MidiSend()`, détecter réellement le débordement :

```
if (MidiSendBuffer.Count >= MidiInputFifoCapacity)
{
    CommonData->MIOVF = 1;
    return;
}

MidiSendBuffer.Enqueue(data);
```

Conserver ensuite les traitements actuels des interruptions.

Le rejet du nouvel octet en cas de débordement est une politique proposée : le manuel consulté ne précise pas si le circuit écrase plutôt l'octet le plus ancien. Ce détail nécessite encore une vérification matérielle.

### `AicaSoundGenerator.cs`**&#x20;—&#x20;**`ReadCommonReg()`

Calculer MIFUL avant de retirer l'octet :

```
int count = Aica.MidiSendBuffer.Count;

common->MIFUL = count == 4 ? 1u : 0u;
common->MIEMP = count == 0 ? 1u : 0u;

if (count != 0 &&
    (!isByte || register == 0x2808))
{
    common->MIBUF =
        Aica.MidiSendBuffer.Dequeue();
}
```

Ne plus effacer systématiquement MIOVF sans avoir établi ses conditions d'acquittement.

La capacité du FIFO et la signification de MIFUL sont certaines. En revanche, la politique exacte de débordement, MIEMP et l'acquittement des interruptions restent à approfondir avant de remplacer intégralement la gestion MIDI.

## **4. Nouvelle anomalie : limitation du pitch ADPCM**

Confirmé par Yamaha

**Manuel : pages 11, 25 et 52 du PDF.**

Le PCM accepte les octaves −8 à +7. L'ADPCM limite le champ OCT à +1 pour les valeurs positives supérieures.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://manuals.plus\&sz=32)

manuals.plus+1



Or `UpdatePitch()` ne distingue pas actuellement les formats.

### `AicaSoundGenerator.Channel.cs`

Remplacer `UpdatePitch()` par :

```
internal void UpdatePitch()
{
    int octave = (int)Ccd->OCT;
    uint rate = 1024 | Ccd->FNS;

    if ((octave & 8) != 0)
    {
        rate >>= 16 - octave;
    }
    else
    {
        bool adpcm = Ccd->SSCTL == 0 &&
            Ccd->PCMS is 2 or 3;

        if (adpcm)
            octave = Math.Min(octave, 1);

        rate <<= octave;
    }

    UpdateRate = rate;
}
```

Appeler également `UpdatePitch()` lors d'un changement du format PCMS ou SSCTL dans `RegWrite()`, aux adresses `0x00` et `0x01`.

Ne pas modifier le registre OCT lui-même : c'est son interprétation par le générateur audio qui est limitée.

| OCT | PCM, FNS=0 | ADPCM, FNS=0 |
| --- | ---------- | ------------ |
| −1  | 512        | 512          |
| 0   | 1024       | 1024         |
| +1  | 2048       | 2048         |
| +2  | 4096       | 2048         |
| +7  | 131072     | 2048         |

Les valeurs représentent le pas de lecture en virgule fixe avec 10 bits fractionnaires.

Cette correction traduit la limitation documentée d'OCT. La gestion éventuelle d'une saturation supplémentaire après application de FNS et PLFO n'est pas établie par ce seul passage du manuel.

## **5. MEMVAL : pipeline mémoire du DSP**

**Manuel : pages 37 et 38.**

Le chronogramme matériel indique le fonctionnement suivant :

Le délai de lecture de deux étapes utilisé dans RML est donc cohérent avec le chronogramme Yamaha.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://manuals.plus\&sz=32)

manuals.plus



La remise à zéro de MEMVAL à chaque échantillon dans l'interpréteur reste suspecte : une lecture déclenchée à l'étape 127 pourrait alimenter une écriture à l'étape 1 du cycle suivant.

Cependant, le manuel ne précise pas explicitement le comportement à cette frontière.

**Décision :** conserver provisoirement le comportement existant. Ne pas modifier le pipeline ni sa sérialisation sans établir le résultat réel de cette séquence.

## **6. MRD et MWT simultanés**

Le manuel indique une priorité de lecture sur écriture pour certains registres internes, notamment TEMP et INPUTS.

Cela ne démontre pas formellement que la même règle s'applique aux demandes MRD et MWT simultanées en RAM externe.

| Implémentation             | Ordre     |
| -------------------------- | --------- |
| RML / Flycast interpréteur | MRD → MWT |
| RML / Flycast x64          | MRD → MWT |
| RML / Flycast x86          | MWT → MRD |
| MAME                       | MRD → MWT |

**Décision :** la divergence x86 est confirmée, mais la priorité physique exacte reste indéterminée. Ne pas imposer ma correction x86 précédente en l'état.

## **7. Fin de lecture et boucles PCM/ADPCM**

Le manuel, page 20, décrit une lecture incluant LEA et avertit que les boucles courtes peuvent mal fonctionner à pitch élevé.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://manuals.plus\&sz=32)

manuals.plus



L'implémentation RML traite actuellement LEA comme une frontière provoquant le rebouclage ou la désactivation.

Il existe donc une différence apparente avec la documentation, mais la gestion de l'interpolation complique la comparaison.

**Ne pas modifier :**

```
if (address >= lea)
```

en :

```
if (address > lea)
```

sans preuve supplémentaire. Cela pourrait modifier la durée des boucles et provoquer des clics audio.

Retirer également ma proposition précédente de `return` immédiat après `Disable()` tant que l'état final de CA n'est pas établi.

## **8. VMU : séparation matériellement justifiée**

La documentation Sega du VMU comprend un manuel sonore dédié décrivant son buzzer et sa commande PWM.

Le buzzer appartient bien au VMU et non à l'AICA.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://retrotechwiki.com\&sz=32)

RetroTechCollection+1



La séparation architecturale est donc justifiée.

Cependant, pour ne pas modifier inutilement le rendu sonore actuel :

- Déplacer le générateur et son état dans le VMU.
- Conserver initialement son algorithme et sa fréquence de génération.
- Séparer ensuite son mixage de celui de l'AICA.
- Ne pas inverser arbitrairement les paramètres `on` et `period` sans examiner tous les appelants.

## **9. Synchronisation ARM7/AICA**

Les fréquences matérielles sont confirmées :

| Composant               | Fréquence   |
| ----------------------- | ----------- |
| SH-4                    | 200 MHz     |
| ARM7DI                  | 22,5792 MHz |
| Contrôleur mémoire AICA | 67,7376 MHz |
| Bus G2                  | 25 MHz      |
| Échantillonnage         | 44,1 kHz    |

Le rapport ARM7/audio est exactement de **512 cycles d'horloge par échantillon**. Cela ne signifie toutefois pas que l'ARM7 peut exécuter 512 instructions par échantillon : les accès à la mémoire partagée introduisent des attentes.

Le changement de `AicaTick` doit rester indépendant de cet audit tant que le fonctionnement conjoint du scheduler, de l'ARM7 et du bus mémoire n'a pas été vérifié.

## **10. Verdict révisé**

| Modification                    | Décision                                |
| ------------------------------- | --------------------------------------- |
| NOFL                            | Fonctionnalité matérielle à implémenter |
| AFSEL / FEG                     | Fonctionnalité matérielle à implémenter |
| Encodage du moniteur AEG        | Divergence documentée, à isoler         |
| FIFO MIDI de quatre octets      | Correction justifiée                    |
| Limitation OCT en ADPCM         | Correction justifiée                    |
| Restauration FEG                | Correction logicielle justifiée         |
| Invalidation DSP après rollback | Correction à retenir                    |
| Déplacement VMU                 | Justifié architecturalement             |
| MEMVAL entre deux échantillons  | Conserver provisoirement                |
| MRD/MWT simultanés              | Priorité matérielle non démontrée       |
| Fin de lecture à pitch élevé    | Conserver provisoirement                |
| AicaTick                        | Conserver provisoirement                |

Cette lecture du manuel a permis d'identifier de véritables fonctionnalités matérielles manquantes, y compris dans Flycast.

Les corrections documentées peuvent désormais être intégrées individuellement avec des tests ciblés avant/après. Je n'ai toutefois trouvé aucun relevé matériel suffisamment précis pour trancher les derniers cas limites du pipeline DSP. Je ne recommande donc pas de modifier ces comportements sur la seule base d'une hypothèse.

## Références intrinsèques avant travaux

Même charge déterministe dans les deux builds, JIT tiered désactivé pour stabiliser Release. Médiane de cinq fenêtres de 8192 échantillons pour les canaux, après 2048 de chauffe. Canaux 0/8/64, PCM16/PCM8/ADPCM, filtre actif ou inactif. Les objets de test sont recréés entre les fenêtres : le reset matériel ne réinitialise pas tous les états privés, ce qui avait invalidé le premier montage de test. Un deuxième essai a identifié l’absence du raccordement MuteAudio dans le montage isolé ; le test utilise désormais BindMachine avec restauration des delegates dans finally. Aucun comportement de production corrigé à ces occasions. Journaux des essais invalides conservés et exclus des références.

### Debug

```text
CHANNEL active=0 format=0 filter=False ns_sample=196.313 state=8AD6DDA086044FFBA3D05DC51E04B003A226D4C67B3E256C534C1B719B39BEA4
CHANNEL active=0 format=0 filter=True ns_sample=195.544 state=8AD6DDA086044FFBA3D05DC51E04B003A226D4C67B3E256C534C1B719B39BEA4
CHANNEL active=0 format=1 filter=False ns_sample=198.560 state=8AD6DDA086044FFBA3D05DC51E04B003A226D4C67B3E256C534C1B719B39BEA4
CHANNEL active=0 format=1 filter=True ns_sample=198.486 state=8AD6DDA086044FFBA3D05DC51E04B003A226D4C67B3E256C534C1B719B39BEA4
CHANNEL active=0 format=2 filter=False ns_sample=198.096 state=8AD6DDA086044FFBA3D05DC51E04B003A226D4C67B3E256C534C1B719B39BEA4
CHANNEL active=0 format=2 filter=True ns_sample=196.533 state=8AD6DDA086044FFBA3D05DC51E04B003A226D4C67B3E256C534C1B719B39BEA4
CHANNEL active=8 format=0 filter=False ns_sample=1294.165 state=1D75DD589E040E91E42B8A7CDAED8FC25D598C0FD0268C597E7ABF3D30D9425A
CHANNEL active=8 format=0 filter=True ns_sample=1530.627 state=29E289DA022E8D3A357C0374F2332A91769B25C54AD04C9114CBD1D863F53F36
CHANNEL active=8 format=1 filter=False ns_sample=1293.420 state=C665702559C77142DC5558013427D257AE111DD0B5A115C0DC0FD066DF8FDFDF
CHANNEL active=8 format=1 filter=True ns_sample=1515.100 state=4CB8DA195627D38A728F32D0955B8BB3E084841188B1E75FBAD9EA61BDDE02FB
CHANNEL active=8 format=2 filter=False ns_sample=1533.911 state=A44E2276BCD3B1E7A9F7B79CBEDBAD6E3AB27FD60B6B360CBDE486B7375FEA87
CHANNEL active=8 format=2 filter=True ns_sample=1773.987 state=B83441B68BABF2944D8BF681ADE5844E7DC1A66C679621C480DFDC6EFC73BD6B
CHANNEL active=64 format=0 filter=False ns_sample=8654.980 state=59F23486767B2DAA2CE46468140C94C7BE9B752C95A984BF9A9EFF90E3DE5E16
CHANNEL active=64 format=0 filter=True ns_sample=11105.249 state=33623DE3DFA588C1136B7D0440C69D631832988D393B10BA455F8607C97B187F
CHANNEL active=64 format=1 filter=False ns_sample=9257.935 state=99DB9564EF309417F0187C0148761922AB49C47EA3B5DA6CBC97C89482621740
CHANNEL active=64 format=1 filter=True ns_sample=11232.520 state=162F809F9F2994DAFD5B57F14FD0761407C3A8A6D10542539ED3D66C2E8057D1
CHANNEL active=64 format=2 filter=False ns_sample=11110.986 state=65F1FA76780D2895C442066C63D7E5FCBFBD37C027EB4D046C241192F3052F4F
CHANNEL active=64 format=2 filter=True ns_sample=13495.312 state=0C856FBE4DB262FA9B03B94430B2D7A101A0F1C1F997B02BB3480F0D8EEC79FA
AICA mode=1 ns_sample=31.607 state=9B7D012978125F18FD4B61FACA7FC7D43679E5BE6AD85CBE3B0822E4F82D42F6
AICA mode=2 ns_sample=2051.303 state=9194020F8C2E4178EA516A9AAE811B42EB6589C2ADA570DD39C68604869CE9AA
DSP native=False ns_sample=10346.768 first_step_us=895.800 instructions=128 state=5E6377396F84D805FDBE536CB9F63749592D3B9572F592EA155F21B996716D8A
DSP native=True ns_sample=1972.974 first_step_us=6690.100 instructions=128 state=177B40F34F701D71D78E2B20D1E71F0EB3AC5A769A0A2D103CD7FF549F17080D
FORMAT pack_ns=11.648 unpack_ns=9.464 checksum=31948
```

### Release

```text
CHANNEL active=0 format=0 filter=False ns_sample=130.554 state=8AD6DDA086044FFBA3D05DC51E04B003A226D4C67B3E256C534C1B719B39BEA4
CHANNEL active=0 format=0 filter=True ns_sample=130.908 state=8AD6DDA086044FFBA3D05DC51E04B003A226D4C67B3E256C534C1B719B39BEA4
CHANNEL active=0 format=1 filter=False ns_sample=130.139 state=8AD6DDA086044FFBA3D05DC51E04B003A226D4C67B3E256C534C1B719B39BEA4
CHANNEL active=0 format=1 filter=True ns_sample=130.237 state=8AD6DDA086044FFBA3D05DC51E04B003A226D4C67B3E256C534C1B719B39BEA4
CHANNEL active=0 format=2 filter=False ns_sample=130.090 state=8AD6DDA086044FFBA3D05DC51E04B003A226D4C67B3E256C534C1B719B39BEA4
CHANNEL active=0 format=2 filter=True ns_sample=130.090 state=8AD6DDA086044FFBA3D05DC51E04B003A226D4C67B3E256C534C1B719B39BEA4
CHANNEL active=8 format=0 filter=False ns_sample=255.994 state=1D75DD589E040E91E42B8A7CDAED8FC25D598C0FD0268C597E7ABF3D30D9425A
CHANNEL active=8 format=0 filter=True ns_sample=285.364 state=29E289DA022E8D3A357C0374F2332A91769B25C54AD04C9114CBD1D863F53F36
CHANNEL active=8 format=1 filter=False ns_sample=258.081 state=C665702559C77142DC5558013427D257AE111DD0B5A115C0DC0FD066DF8FDFDF
CHANNEL active=8 format=1 filter=True ns_sample=287.585 state=4CB8DA195627D38A728F32D0955B8BB3E084841188B1E75FBAD9EA61BDDE02FB
CHANNEL active=8 format=2 filter=False ns_sample=311.792 state=A44E2276BCD3B1E7A9F7B79CBEDBAD6E3AB27FD60B6B360CBDE486B7375FEA87
CHANNEL active=8 format=2 filter=True ns_sample=340.247 state=B83441B68BABF2944D8BF681ADE5844E7DC1A66C679621C480DFDC6EFC73BD6B
CHANNEL active=64 format=0 filter=False ns_sample=1370.984 state=59F23486767B2DAA2CE46468140C94C7BE9B752C95A984BF9A9EFF90E3DE5E16
CHANNEL active=64 format=0 filter=True ns_sample=1485.828 state=33623DE3DFA588C1136B7D0440C69D631832988D393B10BA455F8607C97B187F
CHANNEL active=64 format=1 filter=False ns_sample=1275.366 state=99DB9564EF309417F0187C0148761922AB49C47EA3B5DA6CBC97C89482621740
CHANNEL active=64 format=1 filter=True ns_sample=1554.761 state=162F809F9F2994DAFD5B57F14FD0761407C3A8A6D10542539ED3D66C2E8057D1
CHANNEL active=64 format=2 filter=False ns_sample=1683.813 state=65F1FA76780D2895C442066C63D7E5FCBFBD37C027EB4D046C241192F3052F4F
CHANNEL active=64 format=2 filter=True ns_sample=1855.396 state=0C856FBE4DB262FA9B03B94430B2D7A101A0F1C1F997B02BB3480F0D8EEC79FA
AICA mode=1 ns_sample=5.853 state=9B7D012978125F18FD4B61FACA7FC7D43679E5BE6AD85CBE3B0822E4F82D42F6
AICA mode=2 ns_sample=399.316 state=9194020F8C2E4178EA516A9AAE811B42EB6589C2ADA570DD39C68604869CE9AA
DSP native=False ns_sample=1564.014 first_step_us=1811.600 instructions=128 state=5E6377396F84D805FDBE536CB9F63749592D3B9572F592EA155F21B996716D8A
DSP native=True ns_sample=588.986 first_step_us=17377.500 instructions=128 state=177B40F34F701D71D78E2B20D1E71F0EB3AC5A769A0A2D103CD7FF549F17080D
FORMAT pack_ns=1.892 unpack_ns=2.073 checksum=31948
```

Les signatures de ces fenêtres répétées sont identiques et concordent entre builds. Les deux moteurs DSP sont mesurés successivement : leurs signatures entre moteurs ne constituent donc pas ici un test différentiel (états initiaux distincts). first_step_us comprend la détection du programme et le premier échantillon, ainsi que la compilation en natif ; ne pas le présenter comme une durée de compilation seule. mode=1 mesure le filtre avec son appel de mesure ; mode=2 mesure Sample complet, DSP désactivé, huit canaux PCM16 filtrés, sans média CDDA ni VMU actif. Ce coût n’est pas assimilé à celui d’une image Dreamcast.


## Profil initial Taxi 2 — fenêtre mesurée seulement

200 appels, même état/entrées et configuration que la référence. Les portées temporaires Stopwatch sont inclusives et perturbent les durées ; leurs FPS ne servent pas à conclure un gain. Pas de compilation DSP pendant cette fenêtre (cache chaud). Deux canaux actifs en moyenne et au maximum ; aucun filtre FEG actif : les charges synthétiques filtrées sont donc nécessaires pour vérifier cette optimisation. DSP actif : 176 406 échantillons, 22 579 968 étapes, zéro recompilation.

| Portée | Total sur 200 images | Par image |
|---|---:|---:|
| TimeStep AICA | 510,359 ms | 2,552 ms |
| Sample / mixage complet | 457,143 ms | 2,286 ms |
| StepAll canaux | 160,183 ms | 0,801 ms |
| Step DSP natif | 91,388 ms | 0,457 ms |
| FEG actif | 0 appel | Non utilisé dans cette scène |

Les temps sont imbriqués : ne pas les additionner. 176 406 appels Sample sur 200 images à 50 Hz ; l’écart à 176 400 reflète la cadence existante et n’est pas corrigé ici (AicaTick conservé selon complément). Instrumentation et modification temporaire du banc entièrement retirées avant le découpage. Les quatre sources instrumentées ont été rétablies octet pour octet, ainsi que Program.cs ; seuls les imports/références WASAPI nécessaires au banc restent actualisés.


## Découpage structurel — comparaison A/B/B/A

Espaces de noms et API conservés. Les branches PCM/ADPCM/bruit du décodeur et les branches DSP des registres restent dans leurs méthodes existantes : les séparer aurait ajouté des appels dans le chemin critique. Aucun fichier vide ni nouvelle classe intermédiaire. Les groupes ChannelMixer/EnvelopeUpdates/LfoUpdates sont réunis avec leurs partial correspondants. La comparaison indépendante à HEAD vérifie 217 corps/signatures de membres, identiques après normalisation des blancs.

| Build | Chemin | Avant ns/échantillon | Après ns/échantillon | Écart de temps |
|---|---|---:|---:|---:|
| Debug | CHANNEL active=0 format=0 filter=False | 221.906 | 221.014 | -0.40 % |
| Debug | CHANNEL active=0 format=0 filter=True | 207.184 | 212.139 | +2.39 % |
| Debug | CHANNEL active=0 format=1 filter=False | 206.452 | 208.496 | +0.99 % |
| Debug | CHANNEL active=0 format=1 filter=True | 205.201 | 225.409 | +9.85 % |
| Debug | CHANNEL active=0 format=2 filter=False | 205.078 | 206.531 | +0.71 % |
| Debug | CHANNEL active=0 format=2 filter=True | 206.433 | 205.286 | -0.56 % |
| Debug | CHANNEL active=8 format=0 filter=False | 1342.120 | 1315.253 | -2.00 % |
| Debug | CHANNEL active=8 format=0 filter=True | 1698.322 | 1546.985 | -8.91 % |
| Debug | CHANNEL active=8 format=1 filter=False | 1354.388 | 1397.583 | +3.19 % |
| Debug | CHANNEL active=8 format=1 filter=True | 1653.454 | 1571.472 | -4.96 % |
| Debug | CHANNEL active=8 format=2 filter=False | 1577.527 | 1596.277 | +1.19 % |
| Debug | CHANNEL active=8 format=2 filter=True | 1829.480 | 1886.096 | +3.09 % |
| Debug | CHANNEL active=64 format=0 filter=False | 9434.155 | 8888.495 | -5.78 % |
| Debug | CHANNEL active=64 format=0 filter=True | 11052.655 | 11707.880 | +5.93 % |
| Debug | CHANNEL active=64 format=1 filter=False | 10763.061 | 9767.669 | -9.25 % |
| Debug | CHANNEL active=64 format=1 filter=True | 11418.146 | 11749.500 | +2.90 % |
| Debug | CHANNEL active=64 format=2 filter=False | 11491.754 | 11185.754 | -2.66 % |
| Debug | CHANNEL active=64 format=2 filter=True | 13168.970 | 13480.432 | +2.37 % |
| Debug | AICA mode=1 | 29.348 | 28.808 | -1.84 % |
| Debug | AICA mode=2 | 1804.695 | 1821.258 | +0.92 % |
| Debug | DSP native=False | 10623.125 | 9812.370 | -7.63 % |
| Debug | DSP native=True | 1967.499 | 1882.762 | -4.31 % |
| Release | CHANNEL active=0 format=0 filter=False | 132.111 | 148.957 | +12.75 % |
| Release | CHANNEL active=0 format=0 filter=True | 138.556 | 137.921 | -0.46 % |
| Release | CHANNEL active=0 format=1 filter=False | 135.498 | 130.939 | -3.36 % |
| Release | CHANNEL active=0 format=1 filter=True | 146.808 | 144.195 | -1.78 % |
| Release | CHANNEL active=0 format=2 filter=False | 133.306 | 152.307 | +14.25 % |
| Release | CHANNEL active=0 format=2 filter=True | 130.939 | 131.512 | +0.44 % |
| Release | CHANNEL active=8 format=0 filter=False | 257.196 | 258.985 | +0.70 % |
| Release | CHANNEL active=8 format=0 filter=True | 289.197 | 288.391 | -0.28 % |
| Release | CHANNEL active=8 format=1 filter=False | 261.511 | 259.064 | -0.94 % |
| Release | CHANNEL active=8 format=1 filter=True | 290.881 | 294.202 | +1.14 % |
| Release | CHANNEL active=8 format=2 filter=False | 310.303 | 334.674 | +7.85 % |
| Release | CHANNEL active=8 format=2 filter=True | 342.987 | 497.339 | +45.00 % |
| Release | CHANNEL active=64 format=0 filter=False | 1235.961 | 1308.996 | +5.91 % |
| Release | CHANNEL active=64 format=0 filter=True | 1504.370 | 1598.456 | +6.25 % |
| Release | CHANNEL active=64 format=1 filter=False | 1250.317 | 1321.326 | +5.68 % |
| Release | CHANNEL active=64 format=1 filter=True | 1554.053 | 1503.345 | -3.26 % |
| Release | CHANNEL active=64 format=2 filter=False | 1666.882 | 1660.028 | -0.41 % |
| Release | CHANNEL active=64 format=2 filter=True | 1873.609 | 1931.555 | +3.09 % |
| Release | AICA mode=1 | 5.052 | 5.883 | +16.46 % |
| Release | AICA mode=2 | 323.823 | 340.286 | +5.08 % |
| Release | DSP native=False | 1668.211 | 1688.882 | +1.24 % |
| Release | DSP native=True | 625.131 | 659.618 | +5.52 % |

Les signatures ordonnées de mixage, le PCM de Sample et les états des 22 scénarios concordent dans les quatre passages des deux builds. Pas de gain attribué au découpage. Les premières mesures filtre/Sample sans chauffe dédiée sont remplacées par ce protocole, pas mélangées aux valeurs stabilisées. Le filtre Release isolé reste variable : 5,052 vers 5,883 ns (+16,46 %, B1=5,264 et B2=6,502). Le contrôle supplémentaire sur un million d’appels donne 5,041 vers 7,226 ns ; le désassemblage de LowPassFilter est pourtant strictement identique (285 octets, mêmes instructions FullOpts). Aucun appel ni calcul n’est ajouté dans le filtre ; aucune nouvelle optimisation ou valeur arbitraire introduite pour masquer cette variation. Sur huit canaux PCM16 filtrés, Release mesure 289,197 vers 288,391 ns (-0,28 %). La petite différence absolue du filtre isolé est conservée comme réserve mesurée, conformément à l’acceptation utilisateur d’une meilleure organisation avec faible perte ; aucune absence globale de régression ni amélioration structurelle des FPS n’est affirmée. Journaux et désassemblages conservés.


## Point 3 — restauration des enveloppes et du LFO

SetAegState/SetFegState conservent leur initialisation normale par défaut. Deserialize choisit initialize:false : seuls les delegates et l’état dérivé sont reconstruits, sans réinitialiser FEG Attack ni acquitter KYONB. UpdateLfo(true) ne réécrit plus le compteur du mode aléatoire. Aucun changement de format ni de calcul de filtre/enveloppe.

| Test Debug | Avant | Après |
|---|---|---|
| FEG Attack, valeur/historique/fraction puis PCM | Round-trip échoué, FEG réinitialisé | État complet identique, PCM non nul identique sur 4096 échantillons, état final identique |
| AEG Release, KYONB écrit sans KYONEX | 0x4000 devient 0 | 0x4000 conservé, état sérialisé identique |
| LFO normal, phase 53 / compteur 23 | Passe | Passe |
| LFO aléatoire, phase 53 / compteur 1 | Round-trip échoué sur un état FEG hérité du scénario précédent | Round-trip passe, phase et compteur conservés |

Le compteur aléatoire valide vaut déjà 1 ; ne pas prétendre avoir démontré un gain matériel sur ce compteur. Les quatre cas passent après correction. Logs aica-state-before/after.log conservés. Tests fonctionnels de restauration, pas une preuve de performance ; aucun benchmark FPS ajouté.


## Point 4 — décision matérielle révisée

Le [manuel Yamaha FQ8005 v1.00, page PDF 36](https://manuals.plus/m/d260f79355dbff7664bdab58c9b8c9bc4b04fa272fdfc7c933ea28a47a167836.pdf) confirme NOFL comme accès linéaire sans conversion compressée, sur étapes impaires. Les compléments utilisateur révoquent la proposition initiale d’imposer MRD avant MWT en x86 et de rendre MEMVAL persistant : ces deux comportements restent inchangés. Aucun changement de sérialisation MEMVAL.


## Point 4 — résultats NOFL

Avant correction, NOFL=1 lisait 4 194 304 au lieu de 0 pour le mot 0x0000, en interpréteur et en natif x64 ; les deux cas NOFL=0 passaient déjà. Après correction, MRD et MWT sont deux tests indépendants, pour interpréteur et dynarec, chacun en NOFL=0/1, avec les mots 0000/0001/7fff/8000/ffff. NOFL=1 lit respectivement 0/256/8388352/-8388608/-256 ; MWT tronque les huit bits faibles du mot 24 bits. NOFL=0 conserve Pack/Unpack existants, sans nouvelle conversion ni changement d’ordre.

| Validation Debug | Avant | Après |
|---|---|---|
| Processus x64 | NOFL=1 échoue dans les deux moteurs ; NOFL=0 passe | 8/8 cas MRD/MWT indépendants passent, 5 valeurs chacun |
| Processus x86 | Non exécuté avant correction | 8/8 mêmes cas passent réellement en processus X86, pointeurs 4 octets |

Architecture écrite dans chaque journal, pas déduite du système hôte. Commande x86 : dotnet test --no-build --no-restore avec RunConfiguration.TargetPlatform=x86 ; runtime x86 10 installé utilisé. Aucun benchmark complet relancé à cette étape selon la demande utilisateur. Tests permanents limités aux régressions identifiées ; montages et mesures ponctuelles restent temporaires. Journaux aica-nofl-before et aica-nofl-after-x64/x86 conservés.


## Point 5 — invalidation, architecture et code exécutable

| Contrôle | Avant | Après |
|---|---|---|
| Restauration normale de deux programmes/RBP/RBL distincts | Passe | Passe en x64 et x86 |
| Même restauration en rollback | Dirty reste faux, test échoué | Dirty vrai, ancien programme et paramètres recompilés, MEMS attendu rétabli dans les deux architectures |
| Sélection ARM/ARM64 | Branche else choisissait x64 (constat source) | Sélecteur testé : interpréteur ; X86/X64 conservent leurs backends |
| Entrée native avant compilation | Pointeur exécuté sans garde (constat source) | Exception avant tout appel de code non compilé, test x64/x86 |
| Double mapping RW/RX | Entrée x64 utilisait la vue RW ; x86 ne prenait pas l’offset (constats source) | Compilation puis MRD/MWT réussis dans les deux processus, offsets réellement non nuls |

7 cas ciblés de restauration/sélection/garde passent dans chaque processus. Les 9 cas de transferts et mapping passent ensuite avec SH4_NO_RWX_PAGES dans chaque processus. Les trois fonctionnalités NOFL/compressé/MRD-MWT sont donc également exécutées avec de vraies vues distinctes. Les libérations DSP reçoivent désormais les vraies vues writable et executable ; les déplacements relatifs des appels x86 tiennent compte de l’offset. Sh4VirtualMemory n’est pas modifié.

Les protections sont rétablies par finally pour toute exception, et le drapeau code prêt n’est publié qu’après réussite complète. La voie d’exception de compilation a été contrôlée dans le code ; aucun défaut artificiel ni injection de panne ajouté au générateur. L’exécution ARM64, POSIX et UWP n’est pas revendiquée sur cette machine Windows x64 ; seule la sélection ARM64 est vérifiée. Le build normal Debug a été rétabli après la variante conditionnelle, sans relancer les suites. Journaux rollback-before, dynarec-state-after-x64/x86, jit-dualmap-x64/x86 et default-configuration-restored conservés.


## Point 6 — registres, timers et réserves matérielles

| Contrôle Debug | Avant | Après |
|---|---|---|
| AFSEL=1, FEG=0xabc / état Decay2 | Renvoie AEG=0x123 | Renvoie FEG=0xabc, SGC=2 ; LP bas/haut et AEG historique vérifiés |
| MIDI un octet / quatre octets avant lecture | MIFUL=1 dès le premier octet | MIFUL=0 puis 1 quand plein ; lecture du statut ne dépile pas, lecture des données dépile une fois |
| Reset MIDI et raccordement externe | Deux octets subsistent ; callback détaché par InitMem (constat source) | FIFO vide, RAM effacée, callback actif après reset puis détaché à TermMem |
| Index CDDA 1 / 1178 | Acceptés, absence d’exception | InvalidDataException dans les deux cas |
| Timer, avancement nul | Débordement démontré par le do/while ; exécution volontairement évitée | Phase et registres inchangés |
| Timers A/B/C, huit diviseurs | Aucun nouveau résultat avant correctif | 24 combinaisons : deux incréments amènent 254 à 0, pending ARM et main exacts |

13 cas ciblés passent après correction ; cinq cas nouveaux exécutables échouaient auparavant pour les défauts attendus. Logs registers-before/after conservés. Pas de mesure FPS pour ces contrôles de registre/sérialisation. La RAM utilise NativeMemory.AlignedAlloc puis NativeMemory.Clear : l’écriture 1 immédiatement effacée ne participe pas à son allocation et a été supprimée sans changement de contenu initial. Le fallback audio DSP désactivé reste une compatibilité documentée ; son test logique vérifie maintenant les deux sorties nulles, sans supprimer cette fonctionnalité.

Réserves explicites : la capacité matérielle MIDI de quatre octets sert à calculer MIFUL avant lecture. La file d’entrée historique n’est pas bornée tant que la politique d’overrun n’est pas établie : aucun choix arbitraire entre rejet du nouvel octet et écrasement de l’ancien. MIOVF n’est plus effacé à chaque lecture sans condition documentée ; son déclenchement/acquittement complet ainsi que MIEMP restent à préciser. Ne pas présenter ces modifications comme une émulation complète du FIFO. Pas de changement d’AEG monitor, LEA, fin de lecture à pitch élevé, AicaTick ou des horloges ARM7.


## Point 7.1 — signal d’interruption principal

AICA publie le niveau MCIPD & MCIEB ; seul Holly traduit ce niveau en SpuIrq. Les écritures CPU à SB_ISTEXT sont déjà ignorées (registre externe en lecture seule), donc aucune nouvelle sémantique W1C. Reset/chargement forcent la resynchronisation du niveau même s’il n’a pas changé ; la notification ordinaire reste sur changement de niveau. Le raccordement est détaché dans finally à la terminaison Holly.

Le contrôle ciblé passe : deux octets MIDI ne produisent qu’une assertion, la tentative d’acquittement SB_ISTEXT ne retire pas le niveau, une vue hôte effacée est réaffirmée par resynchronisation, puis MCIRE désasserté retire la ligne. Le premier montage n’avait pas fourni de mémoire de contexte au contrôleur SH-4 réel et échouait dans ce contexte absent ; le test lie maintenant un Sh4ContextData local par l’API existante, sans exécuter de CPU, et restaure adresse/pending dans finally. Aucun contournement ajouté à Holly ou SH-4. Journaux irq-level-fixture-failed et irq-level-after conservés.


## Point 7.2 — RTC et horloges de la machine

AicaRtc conserve les registres, l’horloge et ses deux uint sérialisés au même emplacement. AdvanceSecond n’effectue qu’un incrément. Le helper interne Sh4DreamcastAudioClock possède les deux inscriptions existantes et la maintenance CPU ; la façade publique Sh4Machine les raccorde depuis DreamcastEmulator (le module ne peut pas appeler le helper interne directement). Pas d’élargissement d’InternalsVisibleTo.

L’ordre d’inscription RTC puis sample est conservé ; tick audio 4535 et seconde 200 000 000 cycles inchangés. Reset demande les mêmes deux échéances sans avancement CPU intermédiaire. Les deux callbacks sont désinscrits à la terminaison, y compris si l’autre échoue ; l’ancien TermRtc n’avait aucun appelant et son inscription pouvait subsister. Les slots sauvegardés pointent vers ces mêmes deux événements, aucun nouvel événement ajouté.

Contrôle RTC : 0x1234ffff devient 0x12350000, verrou d’écriture et huit octets de sérialisation/restauration exacts. Le test existant SchedulerPreservesWrappedDeadlineAndPerSlotStateFormat passe également. Chips et Sega Debug compilent ; aucun autre module construit, aucun benchmark de jeu à cette sous-étape. Logs clock-tests, clock-chips-build et clock-sega-build.


## Point 7.3 — DMA G2 déplacé vers Holly

Le bloc de handlers G2 et son callback sont maintenant dans HollyG2Dma, avec les mêmes calculs d’adresses, polling, durées et interruptions. AICA conserve exclusivement AicaInternalDma (DEXE/DGATE/DDIR/DMEA/DRGA/DLG). Le slot du scheduler référence le nouveau propriétaire, pas un événement supplémentaire.

Huit tests machine existants réussissent : deux directions de transfert AICA, deux moteurs SH-4 pour la fin différée et ses échéances, trois canaux externes G2 sans périphérique, et le RTC réel de la machine. Les assertions portent sur les données, pointeurs finaux, suspension/polling, interruption Holly et délai avant/après achèvement ; pas seulement sur une compilation. Aucun nouveau banc G2 ajouté. Avant déplacement, les corps correspondaient aux handlers source existants ; aucune exécution G2 séparée avant ce déplacement n’est inventée. Log g2-clock-integration.log et compilation Chips ciblée conservés.


## Point 7.4 — générateur VMU et sortie audio machine

Le générateur et ses 13 octets sérialisés appartiennent désormais à DreamcastMapleVmu. DreamcastStateSerializer conserve leur position entre le préfixe et le suffixe AICA, sans nouvelle version. La voix partagée, sa table et son atténuation sont conservées. DreamcastAudioOutput possède le tampon partiel et mélange le VMU après le volume matériel AICA, avant le gain de sortie.

Les quatre cas existants de reprise du tampon (0, 1, 511, 512) passent après déplacement vers les tests machine, sans duplication. Avant correction des arguments, SetTone(8,64) laissait le générateur inactif (attendu 1, obtenu 0). Après appel Update(period,on), le test ciblé passe : pas de phase 5930, séquence de sortie de référence, reprise exacte de 64 échantillons, mixage stéréo avec signal AICA nul et extinction après relâchement. Aucun algorithme de génération remplacé. Journaux aica-vmu-before-argument-fix.log et aica-vmu-after-argument-fix.log conservés. Compilations ciblées Chips/Sega réussies ; aucune campagne FPS ni suite NOFL relancée pour cette correction.


## Point 7.5 — entrées externes et lecteur CDDA

Le tampon 2352 octets, le curseur et la lecture sont déplacés vers GdRomInterface.Audio.cs. Les sept invalidations du lecteur appellent directement leur propriétaire. DreamcastEmulator raccorde ReadAudioSample et détache le callback dans finally. Le reset dur efface le même tampon ; le reset doux garde le curseur. L’ordre binaire machine reste canaux AICA / VMU / tampon et curseur CDDA / MIDI. Aucun changement de version.

Avant/après : les cinq transitions du test machine existant passent (5/5 puis 5/5) ; les quatre statuts du lecteur et les deux index invalides passent après déplacement (6/6). EXTS, EFSDL/EFPAN et traitement DSP restent dans AICA. Aucun nouveau test CDDA redondant ajouté. Une erreur d’import GdRom lors de la compilation Sega a été corrigée dans le fichier modifié ; Chips/Sega compilent ensuite.

Contrôle machine après l’ensemble des séparations : Taxi 2 PAL50, Debug normal, dynarecs SH-4/ARM7/DSP, D3D11 WPF synchrone sans OIT, même sauvegarde/entrées, chauffe50 puis200, dix fenêtres20. Avant : 18,80 / 23,23 / 26,32 FPS ; après : 21,75 / 23,34 / 24,51 FPS (moyenne +0,47 %, aucun gain revendiqué sur un passage). PCM et PNG strictement identiques, 799999872 cycles, 200 VBlank/images et 176640 trames audio identiques. Journaux aica-cdda-before/after, components-after et aica-separation-dynarec conservés.


## Point 8.1 — contrôle des canaux actifs

Mesures locales en ns/échantillon, cinq fenêtres, médiane, mêmes données et chauffe. Les premiers journaux console normal n’exposaient pas les valeurs ITestOutputHelper ; seuls les journaux *-measured.log détaillés ci-dessous fondent les résultats. Les mesures détaillées sont exécutées séquentiellement, sans concurrence Debug/Release. Les 20 signatures (mixage ordonné, PCM et état) restent identiques entre référence, contrôle Enabled et masque.

| Build | Scénario | Référence | Enabled | Écart coût | Masque essayé |
|---|---|---:|---:|---:|---:|
| Debug | CHANNEL active=0 format=0 filter=False | 195.776 | 109.766 | -43.93 % | 3.491 |
| Debug | CHANNEL active=0 format=0 filter=True | 195.081 | 109.058 | -44.10 % | 3.491 |
| Debug | CHANNEL active=0 format=1 filter=False | 195.813 | 108.960 | -44.36 % | 3.491 |
| Debug | CHANNEL active=0 format=1 filter=True | 196.411 | 108.801 | -44.61 % | 3.491 |
| Debug | CHANNEL active=0 format=2 filter=False | 207.251 | 108.765 | -47.52 % | 3.491 |
| Debug | CHANNEL active=0 format=2 filter=True | 212.976 | 109.436 | -48.62 % | 3.491 |
| Debug | CHANNEL active=8 format=0 filter=False | 1508.191 | 1269.006 | -15.86 % | 1252.673 |
| Debug | CHANNEL active=8 format=0 filter=True | 1997.485 | 1462.939 | -26.76 % | 1544.629 |
| Debug | CHANNEL active=8 format=1 filter=False | 1380.139 | 1207.446 | -12.51 % | 1249.402 |
| Debug | CHANNEL active=8 format=1 filter=True | 1646.899 | 1413.843 | -14.15 % | 1510.669 |
| Debug | CHANNEL active=8 format=2 filter=False | 1698.535 | 1457.764 | -14.18 % | 1472.058 |
| Debug | CHANNEL active=8 format=2 filter=True | 1866.736 | 1682.837 | -9.85 % | 1871.362 |
| Debug | CHANNEL active=64 format=0 filter=False | 9212.805 | 8766.211 | -4.85 % | 9465.540 |
| Debug | CHANNEL active=64 format=0 filter=True | 10953.687 | 10785.693 | -1.53 % | 11636.841 |
| Debug | CHANNEL active=64 format=1 filter=False | 9059.473 | 8905.212 | -1.70 % | 9808.240 |
| Debug | CHANNEL active=64 format=1 filter=True | 11113.391 | 10622.424 | -4.42 % | 11980.017 |
| Debug | CHANNEL active=64 format=2 filter=False | 11116.931 | 11370.886 | +2.28 % | 11563.196 |
| Debug | CHANNEL active=64 format=2 filter=True | 13375.330 | 12742.566 | -4.73 % | 13135.376 |
| Debug | AICA mode=1 | 33.520 | 30.876 | -7.89 % | 33.033 |
| Debug | AICA mode=2 | 1789.587 | 1658.825 | -7.31 % | 1562.371 |
| Release | CHANNEL active=0 format=0 filter=False | 131.580 | 46.338 | -64.78 % | 1.953 |
| Release | CHANNEL active=0 format=0 filter=True | 132.166 | 46.460 | -64.85 % | 1.941 |
| Release | CHANNEL active=0 format=1 filter=False | 131.836 | 46.472 | -64.75 % | 1.941 |
| Release | CHANNEL active=0 format=1 filter=True | 131.116 | 97.107 | -25.94 % | 1.941 |
| Release | CHANNEL active=0 format=2 filter=False | 163.538 | 47.046 | -71.23 % | 1.941 |
| Release | CHANNEL active=0 format=2 filter=True | 135.364 | 61.707 | -54.41 % | 1.941 |
| Release | CHANNEL active=8 format=0 filter=False | 262.354 | 187.305 | -28.61 % | 156.396 |
| Release | CHANNEL active=8 format=0 filter=True | 298.218 | 214.478 | -28.08 % | 188.379 |
| Release | CHANNEL active=8 format=1 filter=False | 262.561 | 187.927 | -28.43 % | 156.750 |
| Release | CHANNEL active=8 format=1 filter=True | 297.083 | 226.746 | -23.68 % | 187.317 |
| Release | CHANNEL active=8 format=2 filter=False | 316.211 | 283.850 | -10.23 % | 207.690 |
| Release | CHANNEL active=8 format=2 filter=True | 350.562 | 275.745 | -21.34 % | 254.126 |
| Release | CHANNEL active=64 format=0 filter=False | 1374.780 | 1400.562 | +1.88 % | 1337.830 |
| Release | CHANNEL active=64 format=0 filter=True | 1531.567 | 1630.273 | +6.44 % | 1632.495 |
| Release | CHANNEL active=64 format=1 filter=False | 1282.983 | 1607.996 | +25.33 % | 1335.730 |
| Release | CHANNEL active=64 format=1 filter=True | 1593.555 | 1597.571 | +0.25 % | 1661.694 |
| Release | CHANNEL active=64 format=2 filter=False | 1632.239 | 1750.793 | +7.26 % | 1934.180 |
| Release | CHANNEL active=64 format=2 filter=True | 1897.241 | 2078.845 | +9.57 % | 2149.731 |
| Release | AICA mode=1 | 5.075 | 6.108 | +20.35 % | 5.106 |
| Release | AICA mode=2 | 329.128 | 258.391 | -21.49 % | 222.613 |

Masque retiré : le cas Debug 64 canaux PCM16 sans filtre ralentit dans les deux passages, Enabled 8766,211 contre masque 9465,540 ns (+7,98 %), puis 8825,244 contre 9079,919 (+2,89 %). Ses gains dans les cas peu chargés ne justifient pas de conserver cette régression confirmée ; aucune voie hybride ajoutée. Les champs et écritures du masque ont été retirés. Seul Enabled avant Step est conservé. Pas d’attribution de gain FPS à cette mesure intrinsèque.


## Point 8.2 — cache des coefficients FEG

Le calcul entier a été déplacé intact dans UpdateFilterCoefficients ; la fraction est toujours remise à zéro à chaque échantillon lorsque l’exposant est nul. Le cache dépend du niveau FEG entier et de Q, est invalidé à Init/restauration et n’est pas sérialisé. Le contrôle temporaire compare résultat, deux historiques et fraction avec la formule antérieure sur tous les FEG 0..8191, tous les Q de QTable et deux échantillons successifs, en Debug et Release. Les vingt signatures restent identiques. Les trois contrôles existants FEG/LFO de restauration passent après modification.

| Build | Scénario | Avant ns | Après ns | Écart coût |
|---|---|---:|---:|---:|
| Debug | CHANNEL active=0 format=0 filter=False | 109.766 | 109.106 | -0.60 % |
| Debug | CHANNEL active=0 format=0 filter=True | 109.058 | 119.031 | +9.14 % |
| Debug | CHANNEL active=0 format=1 filter=False | 108.960 | 108.374 | -0.54 % |
| Debug | CHANNEL active=0 format=1 filter=True | 108.801 | 112.756 | +3.64 % |
| Debug | CHANNEL active=0 format=2 filter=False | 108.765 | 136.475 | +25.48 % |
| Debug | CHANNEL active=0 format=2 filter=True | 109.436 | 109.216 | -0.20 % |
| Debug | CHANNEL active=8 format=0 filter=False | 1269.006 | 1249.207 | -1.56 % |
| Debug | CHANNEL active=8 format=0 filter=True | 1462.939 | 1519.360 | +3.86 % |
| Debug | CHANNEL active=8 format=1 filter=False | 1207.446 | 1240.015 | +2.70 % |
| Debug | CHANNEL active=8 format=1 filter=True | 1413.843 | 1427.148 | +0.94 % |
| Debug | CHANNEL active=8 format=2 filter=False | 1457.764 | 1515.039 | +3.93 % |
| Debug | CHANNEL active=8 format=2 filter=True | 1682.837 | 1737.781 | +3.26 % |
| Debug | CHANNEL active=64 format=0 filter=False | 8766.211 | 9175.500 | +4.67 % |
| Debug | CHANNEL active=64 format=0 filter=True | 10785.693 | 10992.139 | +1.91 % |
| Debug | CHANNEL active=64 format=1 filter=False | 8905.212 | 9883.521 | +10.99 % |
| Debug | CHANNEL active=64 format=1 filter=True | 10622.424 | 10837.231 | +2.02 % |
| Debug | CHANNEL active=64 format=2 filter=False | 11370.886 | 11231.177 | -1.23 % |
| Debug | CHANNEL active=64 format=2 filter=True | 12742.566 | 12921.179 | +1.40 % |
| Debug | AICA mode=1 | 30.876 | 17.947 | -41.87 % |
| Debug | AICA mode=2 | 1658.825 | 1676.640 | +1.07 % |
| Release | CHANNEL active=0 format=0 filter=False | 46.338 | 33.569 | -27.56 % |
| Release | CHANNEL active=0 format=0 filter=True | 46.460 | 33.521 | -27.85 % |
| Release | CHANNEL active=0 format=1 filter=False | 46.472 | 32.971 | -29.05 % |
| Release | CHANNEL active=0 format=1 filter=True | 97.107 | 34.619 | -64.35 % |
| Release | CHANNEL active=0 format=2 filter=False | 47.046 | 34.094 | -27.53 % |
| Release | CHANNEL active=0 format=2 filter=True | 61.707 | 33.411 | -45.86 % |
| Release | CHANNEL active=8 format=0 filter=False | 187.305 | 179.443 | -4.20 % |
| Release | CHANNEL active=8 format=0 filter=True | 214.478 | 206.348 | -3.79 % |
| Release | CHANNEL active=8 format=1 filter=False | 187.927 | 179.333 | -4.57 % |
| Release | CHANNEL active=8 format=1 filter=True | 226.746 | 205.457 | -9.39 % |
| Release | CHANNEL active=8 format=2 filter=False | 283.850 | 234.387 | -17.43 % |
| Release | CHANNEL active=8 format=2 filter=True | 275.745 | 252.673 | -8.37 % |
| Release | CHANNEL active=64 format=0 filter=False | 1400.562 | 1235.608 | -11.78 % |
| Release | CHANNEL active=64 format=0 filter=True | 1630.273 | 1584.155 | -2.83 % |
| Release | CHANNEL active=64 format=1 filter=False | 1607.996 | 1369.641 | -14.82 % |
| Release | CHANNEL active=64 format=1 filter=True | 1597.571 | 1527.039 | -4.41 % |
| Release | CHANNEL active=64 format=2 filter=False | 1750.793 | 1828.613 | +4.44 % |
| Release | CHANNEL active=64 format=2 filter=True | 2078.845 | 1870.068 | -10.04 % |
| Release | AICA mode=1 | 6.108 | 3.627 | -40.62 % |
| Release | AICA mode=2 | 258.391 | 243.999 | -5.57 % |

Cache conservé : réduction reproductible du travail du filtre stable et exactitude exhaustive du calcul dans le domaine testé. Le coût de Sample Debug est 1676,640 ns contre 1675,285 dans la référence répétée (variation +0,08 %) ; le tableau montre aussi les écarts bruts du premier passage sans les masquer. Aucun gain FPS déduit. Journaux filter-cache et filter-cache-restore conservés.


## Point 8.3 — regroupement des positions PCM

Les six signatures de mixage/état sont identiques en Debug et Release pour PCM16/8 et OCT 0/2/7. Le chemin général reste utilisé pour LPSLNK, ADPCM, bruit, limites et boucles. La première variante regroupait aussi une position unique et ralentissait OCT0 Debug de 5,75/7,63 %. La garde advance > 1 évite ce regroupement sans travail économisé ; aucune règle matérielle changée.

| Build | Scénario | Avant ns | Variante finale ns | Écart coût |
|---|---|---:|---:|---:|
| Debug | STREAM format=0 octave=0 | 1222.815 | 1271.631 | +3.99 % |
| Debug | STREAM format=0 octave=2 | 1562.830 | 1164.868 | -25.46 % |
| Debug | STREAM format=0 octave=7 | 16149.353 | 1361.670 | -91.57 % |
| Debug | STREAM format=1 octave=0 | 1223.328 | 1270.276 | +3.84 % |
| Debug | STREAM format=1 octave=2 | 1566.968 | 1159.827 | -25.98 % |
| Debug | STREAM format=1 octave=7 | 16661.816 | 1397.131 | -91.61 % |
| Release | STREAM format=0 octave=0 | 193.213 | 198.279 | +2.62 % |
| Release | STREAM format=0 octave=2 | 283.008 | 185.010 | -34.63 % |
| Release | STREAM format=0 octave=7 | 3919.177 | 196.899 | -94.98 % |
| Release | STREAM format=1 octave=0 | 191.296 | 192.859 | +0.82 % |
| Release | STREAM format=1 octave=2 | 285.889 | 184.509 | -35.46 % |
| Release | STREAM format=1 octave=7 | 3950.757 | 198.669 | -94.97 % |

Candidat conservé pour le regroupement démontré aux OCT2/7, avec réserve explicite sur OCT0 : écart brut +3,84/3,99 % Debug et +0,82/2,62 % Release. Ce petit coût ne doit pas être présenté comme un gain universel ni une absence de régression. Cinq tests machine PCM8/16, boucle/pan, pitch LFO et décodeur ADPCM à pitch élevé passent sur la première variante ; la garde finale restreint uniquement l’activation du fast path, sans toucher la boucle déjà couverte. Journaux stream-reference/fast/batched et stream-integration conservés. Une invocation initiale sans reconstruction de Chips ne voyait pas le nouveau helper temporaire ; corrigée avant toute mesure, aucun résultat de cet échec utilisé.


## Point 8.4 — essais AEG retirés

Les vingt signatures restent identiques. La spécialisation Attack ne démontre pas de gain cohérent en Debug ; les trois autres états n’ont donc pas été spécialisés. L’appel direct AegStep(Aeg.State) est également retiré. Aucun changement FEG/stream ajouté dans ce point, aucun delegate supprimé. Les corps AegStep et la table d’origine sont rétablis.

| Build | Scénario | Référence ns | Attack ns | Direct ns |
|---|---|---:|---:|---:|
| Debug | CHANNEL active=0 format=0 filter=False | 107.446 | 109.351 (+1.77 %) | 107.300 (-0.14 %) |
| Debug | CHANNEL active=0 format=0 filter=True | 106.812 | 108.691 (+1.76 %) | 106.592 (-0.21 %) |
| Debug | CHANNEL active=0 format=1 filter=False | 106.812 | 107.996 (+1.11 %) | 106.470 (-0.32 %) |
| Debug | CHANNEL active=0 format=1 filter=True | 107.141 | 108.997 (+1.73 %) | 109.460 (+2.16 %) |
| Debug | CHANNEL active=0 format=2 filter=False | 106.860 | 108.386 (+1.43 %) | 106.372 (-0.46 %) |
| Debug | CHANNEL active=0 format=2 filter=True | 106.824 | 108.362 (+1.44 %) | 106.848 (+0.02 %) |
| Debug | CHANNEL active=8 format=0 filter=False | 1258.716 | 1262.744 (+0.32 %) | 1281.580 (+1.82 %) |
| Debug | CHANNEL active=8 format=0 filter=True | 1618.262 | 1530.701 (-5.41 %) | 1584.021 (-2.12 %) |
| Debug | CHANNEL active=8 format=1 filter=False | 1252.539 | 1448.572 (+15.65 %) | 1265.491 (+1.03 %) |
| Debug | CHANNEL active=8 format=1 filter=True | 1401.221 | 1500.256 (+7.07 %) | 1544.165 (+10.20 %) |
| Debug | CHANNEL active=8 format=2 filter=False | 1686.218 | 1590.784 (-5.66 %) | 1754.993 (+4.08 %) |
| Debug | CHANNEL active=8 format=2 filter=True | 1700.342 | 1709.106 (+0.52 %) | 1704.395 (+0.24 %) |
| Debug | CHANNEL active=64 format=0 filter=False | 9784.290 | 9882.605 (+1.00 %) | 9624.524 (-1.63 %) |
| Debug | CHANNEL active=64 format=0 filter=True | 11234.448 | 11532.422 (+2.65 %) | 11408.191 (+1.55 %) |
| Debug | CHANNEL active=64 format=1 filter=False | 9465.491 | 9998.291 (+5.63 %) | 11719.775 (+23.82 %) |
| Debug | CHANNEL active=64 format=1 filter=True | 10977.844 | 11199.585 (+2.02 %) | 12372.327 (+12.70 %) |
| Debug | CHANNEL active=64 format=2 filter=False | 11441.846 | 12266.858 (+7.21 %) | 12792.310 (+11.80 %) |
| Debug | CHANNEL active=64 format=2 filter=True | 12993.030 | 12740.466 (-1.94 %) | 13698.108 (+5.43 %) |
| Debug | AICA mode=1 | 17.772 | 18.142 (+2.08 %) | 18.098 (+1.83 %) |
| Debug | AICA mode=2 | 1627.464 | 1714.925 (+5.37 %) | 1843.279 (+13.26 %) |
| Release | CHANNEL active=0 format=0 filter=False | 46.338 | 32.983 (-28.82 %) | 46.338 (+0.00 %) |
| Release | CHANNEL active=0 format=0 filter=True | 46.326 | 32.971 (-28.83 %) | 46.326 (+0.00 %) |
| Release | CHANNEL active=0 format=1 filter=False | 46.326 | 32.971 (-28.83 %) | 72.021 (+55.47 %) |
| Release | CHANNEL active=0 format=1 filter=True | 68.860 | 32.971 (-52.12 %) | 63.660 (-7.55 %) |
| Release | CHANNEL active=0 format=2 filter=False | 46.326 | 32.971 (-28.83 %) | 46.326 (+0.00 %) |
| Release | CHANNEL active=0 format=2 filter=True | 46.326 | 32.971 (-28.83 %) | 46.326 (+0.00 %) |
| Release | CHANNEL active=8 format=0 filter=False | 186.670 | 177.673 (-4.82 %) | 195.911 (+4.95 %) |
| Release | CHANNEL active=8 format=0 filter=True | 216.748 | 203.198 (-6.25 %) | 218.079 (+0.61 %) |
| Release | CHANNEL active=8 format=1 filter=False | 198.193 | 321.301 (+62.12 %) | 195.886 (-1.16 %) |
| Release | CHANNEL active=8 format=1 filter=True | 218.164 | 205.933 (-5.61 %) | 225.427 (+3.33 %) |
| Release | CHANNEL active=8 format=2 filter=False | 245.630 | 233.972 (-4.75 %) | 244.836 (-0.32 %) |
| Release | CHANNEL active=8 format=2 filter=True | 268.225 | 251.501 (-6.24 %) | 271.130 (+1.08 %) |
| Release | CHANNEL active=64 format=0 filter=False | 1303.516 | 1291.223 (-0.94 %) | 1290.002 (-1.04 %) |
| Release | CHANNEL active=64 format=0 filter=True | 1469.592 | 1447.546 (-1.50 %) | 1443.774 (-1.76 %) |
| Release | CHANNEL active=64 format=1 filter=False | 1286.621 | 1295.447 (+0.69 %) | 1315.125 (+2.22 %) |
| Release | CHANNEL active=64 format=1 filter=True | 1500.806 | 1462.463 (-2.55 %) | 1584.351 (+5.57 %) |
| Release | CHANNEL active=64 format=2 filter=False | 1642.383 | 1638.745 (-0.22 %) | 1668.628 (+1.60 %) |
| Release | CHANNEL active=64 format=2 filter=True | 1814.258 | 1821.960 (+0.42 %) | 1992.419 (+9.82 %) |
| Release | AICA mode=1 | 3.907 | 3.596 (-7.96 %) | 3.582 (-8.32 %) |
| Release | AICA mode=2 | 242.378 | 229.222 (-5.43 %) | 247.842 (+2.25 %) |


## Point 8.5 — cache VOFF retiré

Aucun bénéfice cohérent, donc le bool dérivé et ses raccordements sont retirés. Les vingt signatures restent identiques. Aucun cache supplémentaire de registre ajouté.

| Build | Scénario | Avant ns | VOFF essayé ns | Écart coût |
|---|---|---:|---:|---:|
| Debug | CHANNEL active=0 format=0 filter=False | 107.446 | 107.373 | -0.07 % |
| Debug | CHANNEL active=0 format=0 filter=True | 106.812 | 106.726 | -0.08 % |
| Debug | CHANNEL active=0 format=1 filter=False | 106.812 | 106.775 | -0.03 % |
| Debug | CHANNEL active=0 format=1 filter=True | 107.141 | 109.155 | +1.88 % |
| Debug | CHANNEL active=0 format=2 filter=False | 106.860 | 106.982 | +0.11 % |
| Debug | CHANNEL active=0 format=2 filter=True | 106.824 | 106.982 | +0.15 % |
| Debug | CHANNEL active=8 format=0 filter=False | 1258.716 | 1284.973 | +2.09 % |
| Debug | CHANNEL active=8 format=0 filter=True | 1618.262 | 1417.358 | -12.41 % |
| Debug | CHANNEL active=8 format=1 filter=False | 1252.539 | 1268.665 | +1.29 % |
| Debug | CHANNEL active=8 format=1 filter=True | 1401.221 | 1418.823 | +1.26 % |
| Debug | CHANNEL active=8 format=2 filter=False | 1686.218 | 1669.043 | -1.02 % |
| Debug | CHANNEL active=8 format=2 filter=True | 1700.342 | 1682.007 | -1.08 % |
| Debug | CHANNEL active=64 format=0 filter=False | 9784.290 | 9563.013 | -2.26 % |
| Debug | CHANNEL active=64 format=0 filter=True | 11234.448 | 10599.280 | -5.65 % |
| Debug | CHANNEL active=64 format=1 filter=False | 9465.491 | 9821.228 | +3.76 % |
| Debug | CHANNEL active=64 format=1 filter=True | 10977.844 | 11340.466 | +3.30 % |
| Debug | CHANNEL active=64 format=2 filter=False | 11441.846 | 11724.243 | +2.47 % |
| Debug | CHANNEL active=64 format=2 filter=True | 12993.030 | 13503.149 | +3.93 % |
| Debug | AICA mode=1 | 17.772 | 17.764 | -0.05 % |
| Debug | AICA mode=2 | 1627.464 | 1686.954 | +3.66 % |
| Release | CHANNEL active=0 format=0 filter=False | 46.338 | 53.076 | +14.54 % |
| Release | CHANNEL active=0 format=0 filter=True | 46.326 | 46.338 | +0.03 % |
| Release | CHANNEL active=0 format=1 filter=False | 46.326 | 46.326 | +0.00 % |
| Release | CHANNEL active=0 format=1 filter=True | 68.860 | 46.326 | -32.72 % |
| Release | CHANNEL active=0 format=2 filter=False | 46.326 | 46.326 | +0.00 % |
| Release | CHANNEL active=0 format=2 filter=True | 46.326 | 46.326 | +0.00 % |
| Release | CHANNEL active=8 format=0 filter=False | 186.670 | 184.937 | -0.93 % |
| Release | CHANNEL active=8 format=0 filter=True | 216.748 | 216.260 | -0.23 % |
| Release | CHANNEL active=8 format=1 filter=False | 198.193 | 196.790 | -0.71 % |
| Release | CHANNEL active=8 format=1 filter=True | 218.164 | 243.005 | +11.39 % |
| Release | CHANNEL active=8 format=2 filter=False | 245.630 | 244.482 | -0.47 % |
| Release | CHANNEL active=8 format=2 filter=True | 268.225 | 276.453 | +3.07 % |
| Release | CHANNEL active=64 format=0 filter=False | 1303.516 | 1339.014 | +2.72 % |
| Release | CHANNEL active=64 format=0 filter=True | 1469.592 | 1488.867 | +1.31 % |
| Release | CHANNEL active=64 format=1 filter=False | 1286.621 | 1297.241 | +0.83 % |
| Release | CHANNEL active=64 format=1 filter=True | 1500.806 | 1534.485 | +2.24 % |
| Release | CHANNEL active=64 format=2 filter=False | 1642.383 | 1773.645 | +7.99 % |
| Release | CHANNEL active=64 format=2 filter=True | 1814.258 | 1922.095 | +5.94 % |
| Release | AICA mode=1 | 3.907 | 3.577 | -8.45 % |
| Release | AICA mode=2 | 242.378 | 250.249 | +3.25 % |


## Point 8.6 — timers spécialisés

StepOneSample conserve exactement le prédiviseur, le compteur 8 bits et les bits pending 6/7/8. TimeStep appelle les trois timers directement ; la méthode générale garde le comportement zéro et s’appuie sur la même opération. Les 24 cas existants alternent maintenant l’entrée spécialisée et l’entrée générale sans changer les attentes. Les 8 anciens nouveaux cas passent aussi (leurs parties redondantes seront retirées au nettoyage prévu). Total exécuté : 32, pas 32 comportements distincts revendiqués.

| Build | Diviseur mode | Avant ns/3 timers | Après ns/3 timers | Écart coût |
|---|---|---:|---:|---:|
| Debug | TIMER mode=0 | 42.204 | 31.445 | -25.49 % |
| Debug | TIMER mode=1 | 29.682 | 20.312 | -31.57 % |
| Debug | TIMER mode=2 | 22.546 | 15.231 | -32.44 % |
| Debug | TIMER mode=3 | 19.206 | 11.208 | -41.64 % |
| Debug | TIMER mode=4 | 16.590 | 10.004 | -39.70 % |
| Debug | TIMER mode=5 | 15.150 | 8.937 | -41.01 % |
| Debug | TIMER mode=6 | 14.429 | 8.407 | -41.74 % |
| Debug | TIMER mode=7 | 14.073 | 8.147 | -42.11 % |
| Release | TIMER mode=0 | 6.166 | 5.775 | -6.34 % |
| Release | TIMER mode=1 | 5.200 | 4.082 | -21.50 % |
| Release | TIMER mode=2 | 4.971 | 3.865 | -22.25 % |
| Release | TIMER mode=3 | 4.910 | 3.861 | -21.36 % |
| Release | TIMER mode=4 | 4.824 | 4.108 | -14.84 % |
| Release | TIMER mode=5 | 4.963 | 4.024 | -18.92 % |
| Release | TIMER mode=6 | 4.876 | 3.867 | -20.69 % |
| Release | TIMER mode=7 | 4.825 | 4.534 | -6.03 % |

Les huit signatures de phases/registres/pending concordent entre versions dans les deux builds. Candidat conservé ; journaux timers-reference/specialized/functional conservés. Aucun changement de fréquence du scheduler ou de timing ARM7.


## Point 9.1 — prédécodage DSP

Les 128 instructions sont décodées lors de Dirty actif, y compris si le backend natif est sélectionné, pour que le retour vers l’interpréteur dispose toujours du programme courant. IsZero reprend le test des quatre mots entiers, sans supprimer son calcul d’accumulateur. MEMVAL reste local et réinitialisé comme précédemment. Aucun format d’état modifié.

| Build | Moteur | Avant ns | Après ns | Écart coût |
|---|---|---:|---:|---:|
| Debug | native=False | 11327.527 | 8648.282 | -23.65 % |
| Debug | native=True | 1817.178 | 1951.608 | +7.40 % |
| Release | native=False | 1676.630 | 1499.756 | -10.55 % |
| Release | native=True | 715.952 | 632.837 | -11.61 % |

Signatures finales identiques pour chaque moteur avant/après. Le gain est attribué au seul interpréteur ; les variations du natif, dont le code d’exécution n’a pas changé, ne démontrent ni gain ni régression liée au prédécodage. Les tests existants de changement de programme, entrée native, MRD/MWT linéaire/compressé, paramètres d’adresse et restauration passent (voir predecode-functional). Aucun benchmark de jeu à cette étape.


## Point 9.2 — pointeurs et paramètres locaux

Data, RAM, masque, MDEC, RBL et RBP sont capturés avant les 128 instructions. Aucun de ces propriétaires ne change pendant ce microprogramme synchrone. MDEC est toujours décrémenté dans l’état après les 128 étapes ; aucune écriture anticipée ni changement de visibilité intercomposant. Les signatures finales sont identiques.

| Build | Interpréteur avant ns | Après ns | Écart coût |
|---|---:|---:|---:|
| Debug | 8648.282 | 5668.222 | -34.46 % |
| Release | 1499.756 | 1117.810 | -25.47 % |

Candidat conservé. Aucun changement de code natif dans ce point. Journaux dsp-locals conservés.


## Point 9.3 — Pack par comptage des zéros

Comparaison exhaustive réussie sur les 16777216 valeurs signées 24 bits dans les deux builds. Signatures DSP interprété/natif identiques à leur référence. Exposant limité à 12, décalage à 11 ; aucun changement de format compressé.

| Build | Mesure | Avant ns | Après ns | Écart coût |
|---|---|---:|---:|---:|
| Debug | DSP native=False | 5668.222 | 5048.230 | -10.94 % |
| Debug | DSP native=True | 1932.718 | 1256.787 | -34.97 % |
| Debug | Pack | 12.199 | 12.328 | +1.06 % |
| Release | DSP native=False | 1117.810 | 1054.984 | -5.62 % |
| Release | DSP native=True | 644.907 | 456.320 | -29.24 % |
| Release | Pack | 2.170 | 1.943 | -10.46 % |

La séquence isolée Pack emploie des valeurs positives variées et ne montre pas de gain Debug ; le microprogramme DSP utilise aussi des valeurs nulles et petits modules pour lesquels la boucle précédente parcourait douze positions. Ne pas attribuer à toutes les données le gain du scénario DSP. Les résultats complets restent dans les journaux dsp-pack, avec le contrôle exhaustif explicite.

## Point 9.4 — table Unpack non ajoutée

La condition du point original est un coût significatif établi. La mesure scalaire est 6,964 ns Debug et 1,673 ns Release ; le microprogramme courant contient 32 MRD, donc le coût scalaire reste minoritaire face aux 5048/1055 ns du DSP interprété. Aucun profil n’établit ici que 256 Kio de table soient justifiés ; ne pas créer cette allocation par défaut. La suppression des transitions natives/managées est traitée au 10.1, sans table ni modification de l’algorithme Unpack. Décision conditionnelle documentée, pas une table déclarée testée.


## Point 10.1 — conversions natives dans x86 et x64

EmitPack et EmitUnpack utilisent seulement EAX/ECX/EDX. BSR est émis par Append existant, avec traitement ZF explicite de zéro et bornage 12/11 ; aucune dépendance LZCNT ajoutée. Pack préserve son exposant par un push/pop équilibré sans appel. Unpack reste entièrement entier, y compris les exposants 12..15 et l’extension 24 bits. Les registres DSP vivants ne sont pas touchés ; l’ordre MWT/MRD x86 n’est pas changé. Aucun changement de X64Emitter ou Sh4VirtualMemory commun.

Les 15 cas DSP passent en processus x64 puis réellement x86 (architecture imprimée). MRD couvre les deux signes, 16 exposants et quatre limites de mantisse ; MWT couvre limites et voisins des puissances de deux 24 bits, valeurs zéro/négatives et cas initiaux. NOFL, restauration normale/rollback, backend, garde et mapping restent couverts. Une ambiguïté C# Move(Rdx,0) a été corrigée en 0u avant exécution.

| Build | Moteur | Avant ns | Après ns | Écart coût |
|---|---|---:|---:|---:|
| Debug | native=False | 5048.230 | 5142.059 | +1.86 % |
| Debug | native=True | 1256.787 | 343.301 | -72.68 % |
| Release | native=False | 1054.984 | 1050.851 | -0.39 % |
| Release | native=True | 456.320 | 319.482 | -29.99 % |

Signatures finales identiques par moteur. Conversions natives conservées, aucune affirmation de gain intrinsèque sur l’interpréteur inchangé. Journaux inline-x64/x86-functional et inline-Debug/Release conservés.


## Point 10.2 — cache FRC x64 retiré

Les deux cas FRCL/SHIFT 0 et 3 passent avec comparaison des effets/MEMS/MIXS/RAM/MDEC contre l’interpréteur, et FRC natif final exact (512/8). RSI avait été sauvegardé sur Windows avec pile réajustée à 48 octets pour conserver l’alignement ; aucune modification x86. Le coût natif Debug passe de 343,301 à 373,248 ns (+8,72 %), Release de 319,482 à 315,366 ns (-1,29 %). Aucun bénéfice cohérent, donc le cache RSI et ses changements de prologue/épilogue sont retirés. Les contrôles FRC renforcés sont conservés comme non-régression utile ; aucune nouvelle abstraction.

## Point 10.3 — pas d’analyse intermédiaire complexe ajoutée

Dans le microprogramme déterministe mesuré, EWT consomme SHIFTED à chaque instruction ; supprimer les MAC précédents changerait ces effets observables. Seul le résultat final écrasé au prochain échantillon peut être inutilisé (au plus une MAC sur 128 ici). Après suppression des callbacks, ce scénario coûte environ 320 ns ; aucun profil n’établit un coût dominant de ces seuls calculs morts. La priorité secondaire et l’interdiction d’introduire prématurément une IR complexe du point original sont respectées : pas de représentation intermédiaire ni de suppression spéculative d’effets mémoire/YRL/IWT.


## Complément de validation 10.1 — Unpack exhaustif

Le test MRD existant configure une fois le programme puis vérifie les 65536 mots compressés, sans recompiler à chaque valeur. Il passe en interpréteur et natif dans les processus x64 et x86. Les cas NOFL conservent leurs limites ciblées. Journaux dsp-unpack-exhaustive-x64/x86. Aucun test de fichier externe créé.

## Point 10.4 — invalidations conditionnelles

Le test avant échoue sur une écriture identique (Dirty attendu faux, obtenu vrai). Après : écriture identique anneau/MPRO ne salit pas le cache ; une valeur différente le salit, même le bit 0 MPRO qui participe au test Stopped/IsZero. Restauration normale/rollback invalide toujours. Trois cas ciblés passent.

Tous les bits bruts MPRO restent comparés : même les bits absents des champs arithmétiques participent actuellement au test global de programme nul. Les masquer ici changerait Stopped/MDEC dans ce cas ; aucune approximation matérielle introduite sous couvert de cache. L’écriture du registre a toujours lieu.

| Build | Écriture identique puis Step | Avant ns | Après ns | Invalidations avant/après | Écart coût |
|---|---|---:|---:|---:|---:|
| Debug | mode=0 | 504280.469 | 404.688 | 640/0 | -99.92 % |
| Debug | mode=1 | 493716.406 | 353.906 | 640/0 | -99.93 % |
| Release | mode=0 | 81842.188 | 322.656 | 640/0 | -99.61 % |
| Release | mode=1 | 87375.000 | 387.500 | 640/0 | -99.56 % |

Les signatures incluent ici état DSP, registres et les 2 Mio de RAM audio complets : identiques. Ce scénario provoque volontairement des écritures répétées et n’est pas assimilé à un gain de jeu ; le profil initial Taxi 2 ne montrait aucune recompilation durant sa fenêtre. Les journaux invalidation-before/after-functional, reference/after Debug/Release sont conservés.

## Point 10.5 — pas de nouveau moteur

Aucun dynarec de canaux PCM/ADPCM/enveloppes/LFO et aucune réécriture ARM7 ajoutés. Les deux backends DSP spécialisés existants sont conservés. Les sources communes de mémoire virtuelle SH-4 et X64Emitter n’ont pas été modifiées.


## Point 11 — validation finale du lot original

68 tests de puces ciblés passent en Debug et en Release. Les 42 tests machine ciblés passent également dans chaque build : canaux PCM/ADPCM, enveloppes/LFO, ARM7/IRQ, DSP, timers, DMA G2, RTC, entrées CDDA, VMU et tampon partiel. Pas de suite générale RML ni de campagne multi-jeux. Les deux tests MRD/MWT et leurs limites sont réellement passés en x86 et x64 ; Unpack a été comparé aux 65536 mots sur les deux architectures.

La compilation Release des tests machine référençait d’anciennes DLL : Audio.Contracts était absent, puis AudioPresentation Windows absent, puis App Release ne contenait pas les deux types audio présents dans ses sources actuelles. Seuls ces prérequis effectivement manquants et Sega ont été construits ; App sans BuildProjectReferences, aucun autre module recompilé. Aucun test désactivé et aucune source UI changée. Le finally externe de Term assure maintenant le détachement CDDA et la désinscription idempotente des événements audio même après une initialisation ou terminaison partielle ; le parcours Taxi 2 a exercé la sortie normale.

### Coût intrinsèque final

| Build | DSP | Référence initiale ns | Final ns | Écart coût |
|---|---|---:|---:|---:|
| Debug | native=False | 10346.768 | 4728.348 | -54.30 % |
| Debug | native=True | 1972.974 | 345.822 | -82.47 % |
| Release | native=False | 1564.014 | 1040.247 | -33.49 % |
| Release | native=True | 588.986 | 347.000 | -41.09 % |

Les signatures DSP finales concordent exactement avec l’état initial correspondant au banc complet. Ne pas les mélanger avec les signatures du banc DSP seul (états initiaux distincts). Le premier pas natif, incluant détection/compilation/JIT et exécution, passe de 6690,1 à 7523,5 µs Debug et de 17377,5 à 26280,0 µs Release ; cette hausse de démarrage est conservée explicitement face au gain de régime établi. Ce chiffre n’est pas un temps de compilation pur.

Sur le banc de génération complet corrigé (même sortie brute), Sample Debug passe de 1789,587 à 1587,132 ns, Release de 329,128 à 242,576 ns. Les vingt signatures canaux/filtre/PCM correspondent à leur référence après extraction CDDA/VMU. Le surcoût OCT0 observé au premier essai 8.3 n’est pas confirmé sur ce contrôle final : PCM16 Debug 1249,207 → 1221,899 ns ; PCM8 1240,015 → 1199,866 ; Release 179,443 → 179,736 et 179,333 → 181,055 (écarts +0,16/+0,96 %). Le regroupement garde donc ses gains aux pitches élevés sans régression significative confirmée à OCT0 ; les écarts bruts initiaux restent conservés.

### Machine entière, même référence initiale

| DSP Debug | Avant FPS min/moy/max | Final FPS min/moy/max | Écart moyenne |
|---|---|---|---:|
| Interpréteur | 21,17 / 22,29 / 22,86 | 19,69 / 22,60 / 23,80 | +1,39 % |
| Dynarec | 18,80 / 23,23 / 26,32 | 19,86 / 24,00 / 25,97 | +3,31 % |

Même état PAL50, entrées, chauffe50, 200 appels mesurés, dix fenêtres20, SH-4/ARM7 dynarec, Direct3D11 WPF synchrone sans OIT. Les deux sorties finales ont le même PCM 0A3784E044A8157A37C7FE1D0F24654855613B88649A5FC9F28A62B780A8359B et PNG B7167F26D98C91A4B47CD6ADF6B5A5DE9D9E958E1B9CD9705CF04549B9B69E5A que leurs références ; cycles799999872, VBlank/images200, trames audio176640 identiques. Les variations FPS seules ne dépassent pas la dispersion historique : pas de gain global démontré sur ces seuls passages. Tous les journaux finaux sont conservés.


### Nettoyage du point 11

Les deux sources Aica.AuditPerformanceTemporary.cs et AicaAuditPerformanceTemporaryTests.cs sont supprimées. Aucun helper de mesure ne subsiste dans les sources AICA/tests. Les deux assemblies de tests ciblées recompilent en Debug et Release après retrait, sans relancer les suites. Les journaux, états jouables, entrées et preuves de mesure sont conservés. Le test ajouté du timer ne garde que StepTimer(0), les 24 débordements préexistants restant la référence ; aucune assertion de débordement préexistante supprimée.


## Point 12 — complément OCT ADPCM livré

Avant : les deux cas PCM passent, les deux ADPCM échouent dès OCT2 (attendu2048, obtenu4096 à FNS0) ; le changement de format à OCT7/FNS777 garde230528 au lieu de3602. Après : les cinq tests passent en Debug et Release. Chaque format est contrôlé à OCT -1/0/1/2/7 et FNS0/1023 ; OCT brut est vérifié inchangé. Les écritures PCMS aux offsets0/1 et le passage SSCTL bruit/ADPCM recalculent la fréquence sans réécrire OCT. Aucune modification du décodeur, du prédicteur, des boucles ou de la phase.

Les cinq contrôles machine ADPCM/PCM existants passent dans chaque build après correction. Même Taxi 2 Debug dynarec/D3D11 WPF/PAL50 : avant complément 19,86 / 24,00 / 25,97 FPS ; après 21,22 / 24,01 / 25,26 (+0,04 % sur la moyenne, aucun gain attribué). PCM/PNG,799999872 cycles,200 VBlank/images et176640 trames audio sont strictement identiques à la référence. Cette scène ne démontre donc pas une modification audio audible de la limitation OCT ; les tests de registres démontrent les cas corrigés directement. Journaux adpcm-oct-before/after-Debug/Release, adpcm-oct-machine et adpcm-final-dynarec conservés.

### Vérification finale de capacité native

L’inlining agrandit le code généré : le nouveau test non-régression d’un programme de128 instructions combinant mémoire compressée et effets de bord échouait réellement, avec40159 octets nécessaires en x64 et41536 en x86 contre32768 disponibles. Les deux constantes privées DSP passent à65536, prochaine capacité puissance de deux suffisante pour ces émissions ; ni allocateur, ni protections, ni mécanisme de mapping commun ne changent. La garde de taille reste active et indique maintenant taille requise/capacité. Après correction, ce programme compile et s’exécute dans les processus x64 et x86 ; le même contrôle passe aussi en Release. Les caches sont libérés par le fixture existant dans finally. Le test utile reste dans AicaDspTests.cs, sans nouveau fichier ni média externe.

### État de livraison

Les points1 à11 du lot original et le complément12 sont traités. Les candidats retirés sont documentés : masque actif, spécialisation/appel direct AEG, cache VOFF, cache FRC. Pas de table Unpack, d’IR DSP complexe ni de dynarec de canaux ajouté faute de justification selon leurs conditions. Les incertitudes matérielles explicitement différées restent séparées : politique MIDI d’overrun/acquittement, MEMVAL, MRD/MWT simultanés, frontière LEA et horloge rationnelle. Les changements explicitement interdits ne sont pas appliqués.

Sources temporaires supprimées ; tests utiles, journaux et références jouables conservés. Aucun agent local/secondaire utilisé, aucun commit ni push effectué. Aucun nouveau chantier commencé. Pause de l’objectif demandée après cette livraison conformément à la consigne utilisateur.


## Nettoyage demandé après 40c0303c1

- [x] A. Nettoyage uniquement, points 1 à 3.
  - [x] Modifier Services/Dsp/AicaDsp.Dynarec.cs, X64.cs et X86.cs : après contrôle des références, supprimer seulement PackEntry/UnpackEntry et les quatre wrappers, GenerateCall et Call. Conserver Pack/Unpack et EmitPack/EmitUnpack.
  - [x] Modifier les imports du seul dossier AICA : retirer les imports inutilisés en conservant les branches conditionnelles, dont Sh4HostRuntime sous CLIP_WARN dans Mixer.cs.
  - [x] Modifier SoundGenerator/Mixer.cs : fusionner les deux déclarations partial successives ; retirer uniquement les lignes vides superflues du découpage.
  - [x] Écrire les résultats des compilations ciblées Chips Debug/Release et du contrôle des références ici ; aucune mesure de performances ni campagne de tests pour ce nettoyage.
- [x] B. Raccordement architectural distinct, point 4.
  - [x] Modifier temporairement les deux fichiers DreamcastBootTests existants : journaliser le PCM des deux cas PCM et vérifier mute/fast-forward contre une exécution audible identique (état matériel égal, tampon figé et absence de sortie) ; enregistrer avant/après puis supprimer ces seuls ajouts temporaires après validation, sans nouveau fichier permanent.
  - [x] Modifier AicaInterface.Contracts.cs et la façade/l’initialisation machine concernées pour fournir explicitement taille et masque RAM, sans lecture Sh4DreamcastRuntime dans ces propriétés ; adapter les appelants existants nécessaires, y compris le changement de plateforme après Init via SetPlatform et les fixtures RAM 2/8 Mio/4 Kio avec restauration dans finally.
  - [x] Modifier Mixer.cs et la sortie DreamcastAudioOutput existante pour déplacer mute/fast-forward vers la sortie externe, avec comportement LIBRETRO conservé ; ne pas changer les calculs, la progression matérielle ni le tampon lorsque la publication est inhibée.
  - [x] Réutiliser les contrôles existants RAM/sortie/mute/fast-forward et comparer le PCM avant/après ; adapter seulement les tests existants nécessaires, aucun nouveau fichier permanent ni campagne générale.
- [x] C. Livraison limitée.
  - [x] Inscrire ici le bilan exact et les validations du nettoyage et du raccordement séparément ; le maintien provisoire MIDI est remplacé par la demande complémentaire ci-dessous, à traiter après B.


- [x] D. Complément FIFO MIDI demandé pendant B, après B/C.
  - [x] Modifier Services/Aica.Midi.cs et SoundGenerator/Monitor.cs avec le code fourni : capacité4, rejeter le nouvel octet à plein, MIOVF persistant jusqu’au reset, état avant lecture, aucune nouvelle politique IRQ.
  - [x] Modifier SoundGenerator/State.cs : lire intégralement la file sérialisée mais ne retenir que les quatre premiers octets et signaler le débordement ; conserver le format binaire.
  - [x] Modifier les seuls tests MIDI existants dans AicaStateTests.cs pour réception1/4/5, statut seul, ordre, nouvelle réception, reset et restauration (y compris ancienne file >4 avec sentinelle d’alignement) ; exécuter uniquement ces contrôles, aucun benchmark FPS.
  - [x] Écrire ici les résultats et distinguer capacité/détection établies du rejet et de l’acquittement au reset provisoires.

### Nettoyage A — preuves

Les symboles supprimés n’avaient plus d’appelants. Pack/Unpack et les émissions natives restent présents. Les imports superflus sont retirés dans tout AICA, et la double déclaration de Mixer fusionnée. L’import SH4 requis par CLIP_WARN reste conditionnel dans Mixer. Chips compile avec CLIP_WARN, puis en Debug et Release normaux. Une suppression trop large de Runtime.CompilerServices avait retiré l’import InlineArray de DspRegisters ; il a été rétabli avant ces compilations réussies. Aucun test ou benchmark exécuté pour ce nettoyage. Le correcteur IDE0005 ne produisait aucun changement sur le workspace chargé ; les suppressions finales ont été contrôlées directement par fichier et compilation, sans reformater les corps.


### Raccordement B — preuves séparées du nettoyage

RAM : ConfigureRam reçoit taille/masque depuis SetPlatform avant les mappings et l’initialisation, ainsi qu’au changement ultérieur Dreamcast/NAOMI/Atomiswave/SystemSP. Les quatre propriétés de AicaInterface.Contracts ne lisent plus Sh4DreamcastRuntime ; pas de valeur RAM par défaut inventée ni de repli implicite. Les fixtures isolées fournissent explicitement leurs géométries et restaurent les anciennes dans finally. Dix-huit cas ciblés passent : DMA borné2/8 Mio, accès ARM7 avec4 Kio, adresses DSP et reprise PCM. Aucun algorithme ARM7 ou DSP modifié.

Mute/fast-forward : le retour est maintenant dans ReceiveAicaSample, avant lecture du VMU/gain/écriture du tampon. LIBRETRO continue de ne couper que sur mute. La puce poursuit canaux, entrées externes, DSP et interruptions ; aucun flag de présentation ne lui est demandé. Les calculs mono/volume final sont maintenant effectués même quand l’hôte ignore la sortie, sans modification de l’état matériel.

Neuf contrôles avant et après passent : les deux cas PCM8/16, quatre reprises du tampon partiel et trois combinaisons mute/fast-forward. Les empreintes PCM audibles et états de canaux/timers/pending sont strictement identiques avant/après ; chaque combinaison inhibée produit0 trame et garde le tampon vide. Les ajouts temporaires à DreamcastBootTests (cas, constructeur/logger) sont supprimés après comparaison ; aucun nouveau fichier permanent. La première compilation du contrôle tentait d’accéder directement aux types internes Chips depuis LocalEmulationTests ; le contrôle a été corrigé pour utiliser la réflexion existante sans élargir InternalsVisibleTo ni l’API de production. Journaux output-extraction-before/after et ram-extraction-after conservés. Aucun benchmark FPS.

Signatures des contrôles avant/après :

- AICA_GATE mute=False fast=True PCM=B1F20E753BA9297C53880F091B8F8B0826744127ED11E55B8F7C7C33E32190DF HW=B7D7CA2EBB42141BE4B6D7DEF02414648EF8F05D25707B1BF5355C17FD7BB90C gatedFrames=0
- AICA_GATE mute=True fast=False PCM=B1F20E753BA9297C53880F091B8F8B0826744127ED11E55B8F7C7C33E32190DF HW=B7D7CA2EBB42141BE4B6D7DEF02414648EF8F05D25707B1BF5355C17FD7BB90C gatedFrames=0
- AICA_GATE mute=True fast=True PCM=B1F20E753BA9297C53880F091B8F8B0826744127ED11E55B8F7C7C33E32190DF HW=B7D7CA2EBB42141BE4B6D7DEF02414648EF8F05D25707B1BF5355C17FD7BB90C gatedFrames=0
- AICA_PCM pcm8=False SHA256=82145F841C07B37506C55F5D49100A8B720C0A48509CC393C392DC6E89813C42
- AICA_PCM pcm8=True SHA256=419625CED06AFDD0BE98CA44B60D94CF82E32ED3580526E2B2A84AF36344F1E2


### Complément D — FIFO MIDI borné

Cette demande remplace la réserve historique qui conservait une file illimitée. MidiSend et les deux cas de lecture suivent le code utilisateur : capacité4, statut avant consommation, statut seul sans consommation, rejet du nouvel octet à plein, MIOVF non effacé par lecture. Les appels IRQ existants sont conservés pour une réception acceptée ; aucune IRQ supplémentaire n’est générée lors du rejet.

Avant : les deux contrôles étendus échouent sur MIFUL/MIOVF attendus1 et obtenus0. Après : les deux contrôles passent. Ils couvrent réception1/4/5, conservation des quatre premiers octets, ordre de vidage, MIEMP avant/après dernière lecture, nouvelle réception, maintien MIOVF, restauration normale données/registre, reset et callback externe conservé. Le chargement d’une ancienne file de6 octets en conserve4, signale le débordement et lit correctement la sentinelle suivante (alignement exact). Le contrôle préexistant du niveau d’interruption passe également. Le format binaire de sauvegarde ne change pas.

Réserve matérielle explicite : capacité4 et détection du débordement sont établies selon les références fournies. Le rejet du cinquième octet et la persistance de MIOVF jusqu’au reset sont des choix d’émulation provisoires, non confirmés sur le silicium. Aucun acquittement matériel supplémentaire inventé.

Journaux midi-bounded-before/after/irq conservés. Chips compile en Release après cette correction ; le nettoyage avait déjà compilé Debug/Release et CLIP_WARN. Les projets Sega et tests concernés ont aussi compilé dans les deux builds après le raccordement. Aucun nouveau fichier de tests permanent, aucune campagne générale, aucun benchmark FPS. Aucun algorithme DSP, ARM7, PCM ou ADPCM modifié. Pas de commit ni de push pour ce lot.
