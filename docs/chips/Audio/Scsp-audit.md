# Exécution de l’audit Yamaha SCSP — YMF292

Référence de départ : 541ba0d0d. Les compléments à venir seront ajoutés à la suite ; seuls les comportements confirmés sont modifiés. Les trois moteurs sont conservés. Aucun agent local ou secondaire, aucun commit sans demande.

## Exécution ordonnée

- [x] 1. Références avant modification (§9).
  - [x] Créer docs/chips/Audio/Scsp-audit.md avec l’audit fourni intégral et ce suivi.
  - [x] Créer uniquement le contrôle temporaire nécessaire dans le projet Chips.Tests existant : séquence de registres/PCM déterministe identique Legacy/Pipeline/Scsp2, 1/8/32 slots, DSP128 instructions actif mesuré séparément ; écrire temps Debug/Release, PCM/états/IRQ dans artifacts/scsp-*.log. Prévoir la suppression des sources temporaires à la clôture, conserver les journaux.
  - [x] Écrire ici les références et les conditions du contrôle machine Saturn déterministe existant ; ne pas assimiler le débit de la puce aux FPS de la machine.
    - [x] Créer tests/RetroMediaLab.LocalEmulationTests/ScspMachineMeasurementTemporaryTests.cs : utiliser SaturnMachine existant, Sega Rally PAL local, sans threads, démarrage HLE identique, 5 images de chauffe et 20 images mesurées pour chaque moteur ; conserver les résultats Debug/Release dans artifacts/scsp-machine-*.log. Supprimer cette source temporaire à la clôture et conserver les journaux.
- [x] 2. Renommage et découpage (§1–3), sans modification algorithmique.
  - [x] Déplacer et renommer les quatre fichiers SCSP selon Constants/Contracts/Services et Legacy/Pipeline/Scsp2/Dsp prescrits ; modifier les seuls consommateurs identifiés, conserver les trois moteurs, leurs algorithmes et les formats d’état existants.
  - [x] Écrire les compilations ciblées et comparaison des corps/PCM/états et coûts avant/après ; corriger uniquement une régression introduite par le découpage.
  - [x] Créer temporairement tests/RetroMediaLab.Chips.Tests/SegaEmu/ScspReferenceTemporary/{SaturnScsp.cs,SaturnScsp2.cs,SaturnScspDsp.cs,SaturnScspDspInstruction.cs} depuis HEAD et ajouter le contrôle A/B/B/A Legacy32 au banc temporaire : mêmes appels et même processus, vérifier PCM puis coût Debug ; supprimer les quatre copies après contrôle, conserver le journal.
  - [x] Supprimer tests/RetroMediaLab.Chips.Tests/SegaEmu/ScspMeasurementTemporaryTests.cs et tests/RetroMediaLab.LocalEmulationTests/ScspMachineMeasurementTemporaryTests.cs après les comparaisons du découpage ; conserver les journaux et les protocoles.
Les étapes 1–2 ci-dessus restent validées. Le complément §20 remplace l’ordre des étapes non exécutées ; le contenu des audits originaux est conservé intégralement ci-dessous. Les propositions numériques et comportements matériels encore réservés ne sont pas assimilés à des faits confirmés.

- [x] 3. Blocage multithread (§5.2, §20/3).
  - [x] Modifier Services/Scsp.Registers.cs, WriteByteDirect : remplacer uniquement l’appel récursif WriteWord(address, word) par WriteWordDirect(address & ~1u, word).
  - [x] Ajouter dans tests/RetroMediaLab.Chips.Tests/SegaEmu/ScspHardwareTests.cs un contrôle autonome de l’écriture DSP8 multithread, avec attente bornée et Dispose/attente du travail dans finally ; consigner le résultat ici.
- [x] 4. Masques d’interruptions (§5.4, §20/4).
  - [x] Modifier Services/Scsp.Interrupts.cs : croiser id, mask, enable et pending dans chacun des deux tests SCSP2 ; ne pas anticiper la politique de priorité du §16.
  - [x] Ajouter au même ScspHardwareTests.cs les deux cas pending d’une autre source / source correspondante pour sound et main ; consigner les résultats.
- [x] 4 bis. Suppression des en-têtes demandée par l’utilisateur.
  - [x] Modifier tous les fichiers C# de src/RetroMediaLab.Chips/Audio/Yamaha/SCSP : retirer uniquement les lignes d’en-tête Copyright, Translated from et SPDX-License-Identifier, conserver les commentaires techniques et le code ; vérifier le diff sans nouvelle compilation.
- [x] 5. Direction DMA (§11, §20/5).
  - [x] Modifier Services/Scsp.Dma.cs, ExecuteScsp2Dma : inverser uniquement le test DDIR comme prescrit, conserver branches, timing et bornes.
  - [x] Modifier Services/SoundGenerator/Scsp2/Scsp.Scsp2.Registers.cs, WriteScsp2CommonWord case 16 : enregistrer le mot de commande avant ExecuteScsp2Dma et return après l’appel ; le finally DMA peut ainsi effacer DEXE sans être écrasé par la sauvegarde tardive du mot. Nécessaire au critère explicite de fin DEXE du §11, défaut reproduit après la seule inversion DDIR ; aucun changement de timing/bornes.
  - [x] Ajouter au même fichier de tests les quatre couples DDIR/DGATE, avec RAM et registre distincts, DEXE et pending de fin ; consigner les résultats avant/après.
- [x] 6. Niveaux audio nuls (§12.1, §20/6).
  - [x] Modifier Services/SoundGenerator/Pipeline/Scsp.Pipeline.Mixer.cs : remplacer GetSdlShift par ApplySendLevel(sample, level) et adapter uniquement DISDL, IMXL, EFSDL ; zéro doit produire zéro pour les deux signes.
  - [x] Ajouter au même fichier de tests les niveaux 0 à 7 et le silence des entrées externes ; vérifier les trois usages du helper dans GenerateSample.
  - [x] Créer tests/RetroMediaLab.Chips.Tests/SegaEmu/ScspSendLevelMeasurementTemporaryTests.cs : mesurer GenerateSample Pipeline, entrées externes négatives et niveaux nuls, chauffe 1 s et cinq fenêtres de 8192 appels, Debug puis Release avant/après ; écrire les journaux artifacts/scsp-send-*.log.
  - [x] Supprimer ce fichier temporaire après comparaison ; consigner les temps et le changement de PCM attendu ici.
- [x] 7. Panoramique (§12.2, §20/7).
  - [x] Compléter docs/chips/Audio/Scsp-audit.md avec les calculs exacts PanLCalc/PanRCalc de MiSTer, le commit consulté, la comparaison des arrondis avec Mednafen et les mesures matérielles publiques retrouvées ou manquantes ; ne modifier aucun code de panoramique pendant cette recherche.
  - [x] Créer temporairement %TEMP%/rml-scsp-c5b659a2-ea05-459c-b6a6-eb3f60c2ac5d.png depuis la capture publique du commentaire MiSTer #230/2294971843, examiner les noms/résultats de tests visibles, puis supprimer cette copie temporaire dans finally ; consigner uniquement sa portée et son lien source ici.
  - [x] Compléter docs/chips/Audio/Scsp-audit.md avec l’examen ciblé des tests matériels SCSP locaux, des captures Celeriyacon publiées et de leurs données éventuelles de panoramique ; distinguer un test d’état interne d’une mesure de sortie du mixeur.
  - [x] Créer tests/RetroMediaLab.Chips.Tests/SegaEmu/ScspPanMeasurementTemporaryTests.cs : mesurer le Pipeline avec deux entrées externes actives, EFSDL=7, EFPAN=5/21, chauffe 1 s puis cinq fenêtres de 8192 appels, Debug et Release avant/après ; conserver les journaux artifacts/scsp-pan-*.log.
  - [x] Modifier Services/SoundGenerator/Pipeline/Scsp.Pipeline.Mixer.cs : remplacer GetPanning par MixPan(sample, level, pan, ref left, ref right), calculer les gains Q14 selon SDL_PAN_ToVolume de Mednafen (niveau nul, décalage pair, réduction du quart pour impair, silence F), puis multiplier l’échantillon avant le décalage final de 14 bits ; remplacer les usages DISDL/DIPAN et EFSDL/EFPAN, conserver ApplySendLevel pour IMXL. Conformité matérielle exacte non affirmée.
  - [x] Ajouter à tests/RetroMediaLab.Chips.Tests/SegaEmu/ScspHardwareTests.cs la référence indépendante des 16 gains Mednafen et vérifier les 32 positions, les 8 niveaux et les signes, par le helper et par les sorties publiques des deux entrées externes.
  - [x] Supprimer ScspPanMeasurementTemporaryTests.cs après comparaison ; documenter les mesures et la réserve matérielle dans ce document ; cocher le point seulement après validation.
- [x] 8. MIDI (§14, §26, §20/8).
  - [x] Modifier Services/Scsp.Midi.cs : retirer les pending MIDI_IN à la dernière consommation dans les deux lecteurs et MIDI_OUT après acceptation, sans réécrire les FIFO ni modifier MIOVF.
  - [x] Modifier Services/Scsp.Midi.cs : centraliser uniquement l’effacement MIDI main/sound et le recalcul via l’arbitrage existant ; niveau M68000=0 si aucune source activée ne reste, sinon réévaluer les sources restantes. Ne pas généraliser l’arbitrage maximal proposé au §16 : Mednafen et le RTL MiSTer divergent sur cette priorité, la réserve matérielle est conservée.
  - [x] Modifier Services/Scsp.Lifecycle.cs, Reset : remettre le niveau IRQ M68000 à zéro après effacement des pending/niveaux ; ne pas créer de mécanisme de restauration absent du SCSP actuel.
  - [x] Ajouter à ScspHardwareTests.cs les contrôles MIDI_IN des trois moteurs (dernier octet, autres sources conservées, ordre/rejet du cinquième), MIDI_OUT après acceptation, maintien des quatre octets et reset ; observer le niveau CPU existant sans modifier le M68000. Exécuter uniquement ces contrôles, sans benchmark.
  - [x] Écrire ici les résultats et le constat du raccordement main : SendMainInterrupt est un événement qui peut déclencher une DMA SCU, pas une API de niveau ; n’émettre aucun faux événement ni acquittement SCU lors de l’effacement MIDI.
- [x] 9. Timers (§13, §25, §20/9).
  - [x] Écrire ici les références matérielles et le découpage exact des changements Timer, registres, prédiviseur, sampleCounter et échéances M68000 avant toute modification ; ne pas remplacer arbitrairement FF00 ni imposer Math.Max(1,...).
  - [x] Créer tests/RetroMediaLab.Chips.Tests/SegaEmu/ScspTimerMeasurementTemporaryTests.cs : mesurer UpdateTimers par lots de 1 et 3 échantillons, Debug/Release, même chauffe et cinq fenêtres ; conserver les journaux artifacts/scsp-timer-*.log puis supprimer cette source après comparaison.
  - [x] Ajouter à ScspHardwareTests.cs les contrôles de rechargement différé et phase (8 prédiviseurs), passage FF/00 sans acquittement implicite, écriture de contrôle sans rechargement, invariance du découpage, reset et ordonnanceur SCSP2 avant la première frontière ; ajouter un programme M68000 en RAM pour observer la livraison de l’IRQ à sa frontière.
  - [x] Modifier Contracts/ScspTimerState.cs : Timer.Counter devient byte, ajouter Reload initialisé à -1 et un compteur commun d’échantillons `_timerSampleCounter` ; modifier Services/Scsp.Lifecycle.cs, Reset : compteur global et Counter=0, Reload=-1, suivant Mednafen.
  - [x] Modifier Services/Scsp.Registers.cs et Services/SoundGenerator/Scsp2/Scsp.Scsp2.Registers.cs : écrire Reload sur l’octet bas/mot et Control sur l’octet haut/mot ; une écriture haute seule ne recharge pas le compteur, préserver le cache des registres.
  - [x] Modifier Services/Scsp.Timers.cs : remplacer les deux accumulateurs FF00 par StepTimer prescrit au §25, appelé pour les trois timers à chaque date `_timerSampleCounter`, puis incrémenter cette date ; conserver le comportement existant distinct de l’IRQ par échantillon, hors correction des timers.
  - [x] Modifier Services/SoundGenerator/Scsp2/Scsp.Scsp2.cs, ExecuteScspCycles : borner chaque tranche à `256 - _scspSampleTimer` cycles M68000, frontière réelle suivante ; exécuter le CPU avant le pas timer correspondant. Supprimer TimerCyclesLeft devenu sans objet, sans Math.Max(1,...), sans modifier le scheduler général Saturn ou le CPU.
  - [x] Compléter ce document avec les résultats ciblés, les mesures avant/après et les limites matérielles ; supprimer seulement ScspTimerMeasurementTemporaryTests.cs, conserver les journaux et cocher après réalisation complète.

- [x] 10. Accès DSP (§5.1, §20/10).
  - [x] Écrire ici les tailles d’accès établies et leurs références avant modification ; adapter Services/Scsp.Registers.cs seulement selon cette vérification, conserver les bornes hôtes.
  - [x] Ajouter les seuls contrôles byte/word/long correspondant aux accès autorisés, consigner les résultats.
    - [x] Modifier tests/RetroMediaLab.Chips.Tests/SegaEmu/ScspHardwareTests.cs : contrôler COEF, les 32 MADRS et MPRO par octets, mots et paires de mots sur chacun des trois moteurs ; exécuter ces seuls cas avant/après.
    - [x] Modifier Services/Scsp.Registers.cs : fusionner les octets DSP via ReadWord/WriteWordDirect pour les trois moteurs, décomposer les accès longs DSP en deux mots et indexer les 32 MADRS sur 0x3F sans miroir ; conserver alignements et zones non DSP existants.
- [x] 11. Intégration (§4, §5.6–5.7, §20/11).
  - [x] Corriger la progression matérielle SCSP2 (§5.6).
    - [x] Modifier ScspHardwareTests.cs : comparer le nombre d’échantillons générés, les tampons et la phase timer pour la même exécution avec sorties disponibles ou saturées, dans les deux réglages FrameAccurate ; conserver les résultats avant/après.
    - [x] Modifier Services/SoundGenerator/Scsp2/Scsp.Scsp2.cs, ExecuteScspCycles : utiliser dans les deux modes le chemin existant piloté par sampleCount ; supprimer uniquement la branche qui génère GetAudioSpace échantillons, conserver la file et sa politique de débordement actuelles.
    - [x] Modifier ce document avec les résultats ciblés ; laisser le point 11 ouvert jusqu’aux déplacements CDDA/MPEG/sortie/threads encore demandés.

  - [x] Écrire ici les fichiers/membres exacts des propriétaires CD/MPEG/audio/machine à déplacer et les validations avant intervention ; conserver les entrées physiques et l’interface M68000 dans SCSP, aucun nouveau fonctionnement.
  - [x] Extraire les tampons d’entrée CDDA/MPEG (§4, §5.7).
    - [x] Créer tests/RetroMediaLab.Chips.Tests/SegaEmu/ScspExternalAudioTemporaryTests.cs : enregistrer PCM et coût de consommation CDDA pour les trois moteurs avant extraction, puis réutiliser le même calcul après raccordement ; conserver artifacts/scsp-external-*.log, supprimer cette source après validation.
    - [x] Créer src/RetroMediaLab.Chips/Controllers/Sega/CD/SaturnCdAudio.cs : déplacer les deux tampons, leurs index et le délai SCSP2, ReceiveCdda/Clear/ReceiveMpeg et la lecture PCM sans mixage ; préserver les politiques existantes. Pour MPEG, copier circulairement toutes les données et conserver les octets les plus récents dans la capacité existante, conformément à l’écrasement circulaire déjà pratiqué ; aucune commande de lecteur dans SCSP.
    - [x] Modifier SCSP/Contracts/ScspConnections.cs : remplacer les deux commandes CD par deux callbacks d’entrée physique (échantillon et bloc), optionnels et silencieux sans source. Modifier Scsp.cs, Scsp.Timing.cs, Scsp.Lifecycle.cs, Scsp.Scsp2.cs, Scsp.Legacy.Mixer.cs et Scsp.Scsp2.Mixer.cs : retirer les buffers/commandes CD, emprunter les entrées et conserver leur mixage matériel dans la puce.
    - [x] Modifier SegaEmu/Machines/Saturn/SaturnMachine.cs : posséder SaturnCdAudio, raccorder réception/effacement/entrées SCSP, synchroniser le consommateur avant effacement et réinitialisation SCSP2 ; déplacer le point d’entrée MPEG dans cette intégration. Modifier SegaEmu/Services/ManagedCore.cs et ScspHardwareTests.cs pour le constructeur des connexions sans commandes CD.
    - [x] Modifier SaturnCdAudio.cs, ScspConnections.cs et Scsp.cs pour retirer la copie intermédiaire dont le coût est mesuré : emprunter au plus deux ReadOnlySpan<byte> contigus par bloc, puis décoder/additionner uniquement dans SCSP ; garder les mêmes empreintes et remesurer le contrôle existant. Dans SaturnMachine.cs, centraliser ResetScsp pour que le reset SMPC efface lui aussi l’entrée SCSP2 après synchronisation, comme avant déplacement.
    - [x] Modifier SaturnCdAudio.cs/ScspConnections.cs/Scsp.cs : publier l’index consommé seulement après le mixage des spans empruntés, via ReleaseExternalBlock dans finally ; préserver la protection producteur/consommateur SCSP2. Gérer également un échantillon stéréo traversant la coupure de deux spans et le secteur CDDA reçu après un fragment MPEG, sans dépassement hôte.
    - [x] Modifier ScspHardwareTests.cs : vérifier ordre PCM, franchissement et débordement circulaire MPEG, délai CDDA SCSP2 et effacement, sans fichiers externes ; consigner les résultats et supprimer le contrôle temporaire après comparaison.
  - [x] Extraire la sortie, le PAL/NTSC et le thread vers l’intégration Saturn.
    - [x] Créer temporairement ScspHostMeasurementTemporaryTests.cs dans Chips.Tests/SegaEmu : contrôler trois moteurs, PCM CDDA déterministe, 882 échantillons par frame PAL, mêmes appels matériels, cinq fenêtres après chauffe ; conserver artifacts/scsp-host-before-*.log. Déplacer ensuite ce contrôle dans LocalEmulationTests pour le nouveau propriétaire et supprimer la source temporaire après comparaison.
    - [x] Créer SegaEmu/Machines/Saturn/SaturnScspHost.cs : déplacer les buffers de sortie, fractions de cadence PAL/NTSC, Execute/ExecuteNewScsp, collecte Pipeline et le thread/file SCSP2 sans changer les algorithmes ni les capacités. Le propriétaire crée Scsp et arrête/joint le thread dans finally avant Dispose du cœur ; propager les erreurs du worker.
    - [x] Modifier SCSP/ScspConnections.cs, Scsp.cs, Scsp.Timing.cs, Scsp.Scsp2.cs, Scsp.Lifecycle.cs, Scsp.Registers.cs, Scsp.SoundCpu.cs, Scsp.Interrupts.cs, Scsp.Legacy.Mixer.cs et Scsp.Scsp2.Mixer.cs : retirer cadence vidéo, sortie hôte et thread ; exposer uniquement les pas CPU/timers et générateurs matériels nécessaires au propriétaire, conserver l’interface M68000 et les entrées physiques. MainInterrupt notifie l’hôte sans logique de thread interne.
    - [x] Modifier SCSP/Services/SoundGenerator/Pipeline/Scsp.Pipeline.Slots.cs, ResetNewScsp : déplacer uniquement la remise à zéro de _legacyNewOutputPosition vers SaturnScspHost.Reset ; conserver la remise à zéro matérielle de _legacyNewCycles dans la puce.
    - [x] Modifier SaturnMachine.cs et ManagedCore.cs : construire/posséder SaturnScspHost, router écritures main-CPU, démarrage/arrêt/synchronisation/reset, format vidéo et sortie via lui, libérer ce propriétaire à la place du cœur emprunté. Conserver les lectures et la RAM matérielle via Scsp.
    - [x] Modifier ScspHardwareTests.cs pour le contrat matériel réduit ; déplacer uniquement les six contrôles devenus contrôles d’hôte (progression et écriture multithread) dans LocalEmulationTests/Emulation/SaturnScspHostTests.cs. Ajouter à ce même fichier une comparaison synchrone/threadée PAL et une vérification d’arrêt après défaillance du worker, sans média externe ; réutiliser les contrôles matériels directement affectés.
    - [x] Modifier ManagedCore.cs sous USE_SCSP2 : supprimer l’ancien rappel Scsp.SetFrameAccurate déjà effectué par le propriétaire dans SaturnMachine ; compiler Sega Debug avec YAB_USE_SCSP2=true. Modifier Scsp.cs pour placer l’unique tampon de quatre octets de raccord de frame hors de la boucle bornée à deux segments ; contrôler les quatre frontières déjà prévues, sans nouveau test.
    - [x] Modifier le seul ScspHostMeasurementTemporaryTests.cs déplacé : ajouter un contrôle Release A/B/B/A du chemin SCSP2, chargé depuis le binaire Chips.Tests Release conservé avant extraction, face au propriétaire courant ; mêmes entrées/callbacks, une seconde de chauffe, dix séries et 1 000 frames par passage. Décharger AssemblyLoadContext et libérer les deux cœurs dans finally ; conserver artifacts/scsp-host-scsp2-abba-Release.log puis supprimer la source temporaire. Nécessaire pour vérifier l’écart brut Release, sans nouvelle modification de production spéculative.
    - [x] Modifier SaturnScspHostTests.cs : ajouter les deux cas main IRQ (synchrone/threadé) pour vérifier la notification immédiate ou son report unique sur le thread machine après extraction de RequestMainInterrupt ; exécuter uniquement ces deux cas. Vérifier également l’identité textuelle de ChangeVideoFormat avec la référence du découpage, sans nouveau benchmark.
    - [x] Compléter ce document avec PCM/compteurs/coûts avant/après, compiler seulement Chips/Sega et les assemblages de tests requis, supprimer le contrôle temporaire après usage en conservant ses journaux.
  - [x] Modifier uniquement les fichiers listés ; garantir progression matérielle indépendante du tampon hôte, copie circulaire MPEG sûre et propriété des threads/ressources, puis consigner les validations.
- [x] 12. Interpréteur DSP (§6, §17, §29).
  - [x] Valider et conserver le pipeline existant (§29/1).
    - [x] Modifier ScspHardwareTests.cs : contrôler une lecture MRD NOFL et une écriture MWT programmées à l’instruction 127 puis terminées à l’échantillon suivant avec MPRO devenu nul ; contrôler qu’un reset annule les opérations en attente et les instructions décodées. Conserver les résultats, sans remplacer le modèle SCSP par AICA.
  - [x] Mesurer puis introduire le prédécodage (§6.1).
    - [x] Créer temporairement Chips.Tests/SegaEmu/ScspDspMeasurementTemporaryTests.cs : même programme déterministe de 128 instructions et même scénario Pipeline avant/après, Debug/Release, états/RAM/PCM comparés à la DLL de référence encore dans LocalEmulationTests Release ; conserver artifacts/scsp-dsp-*.log puis supprimer ce seul contrôle après validation.
    - [x] Modifier Contracts/ScspDspInstruction.cs : remplacer les propriétés qui redécodent All par les mêmes champs décodés une fois (valeurs maximales tenant dans un octet), en conservant positions et masques ; modifier ScspDsp.cs, ScspDsp.Registers.cs et ScspDsp.State.cs pour le tableau de 128 instructions, mise à jour SetMpro seulement en cas de changement et effacement au Reset. Aucune sérialisation du cache ; aucun mécanisme de savestate SCSP à inventer en l’absence de chemin existant.
    - [x] Modifier ScspDsp.Interpreter.cs : emprunter l’instruction décodée par référence readonly, conserver intégralement le calcul et l’ordre des opérations différées ; vérifier les mêmes cas fonctionnels et comparer les mesures avant de poursuivre.
  - [x] Supprimer les seules indirections internes (§6.2).
    - [x] Modifier ScspDsp.cs, ScspDsp.Registers.cs et ScspDsp.Interpreter.cs : rendre internal les méthodes appelées par Scsp ; modifier Scsp.Registers.cs/Pipeline.Mixer.cs pour les appels directs à _dsp, supprimer uniquement ScspDspInterface et son raccordement devenus sans consommateurs. Adapter les contrôles du même fichier ScspHardwareTests.cs aux méthodes directes et mesurer cette étape indépendamment.
    - [x] Compléter ce document avec état persistant conservé, comparaison différentielle complète des tableaux/scalaires/RAM, résultats avant/après et suppression de la source temporaire ; ne conserver que les optimisations dont les mesures justifient le maintien.

  - [x] Écrire les actions exactes de prédécodage, appels directs et état persistant après examen du code actuel et des références ; préserver notamment les opérations différées avec microprogramme nul.
  - [x] Modifier seulement les fichiers listés ; comparer interprétation avant/après, mémoire, état et coût, conserver seulement les optimisations démontrées.
- [ ] 13. PCM/FM (§23–24, §27–28).
  - [x] Modifier Contracts/ScspSlotRegisters.cs et Services/SoundGenerator/Pipeline/Scsp.Pipeline.Registers.cs/Mixer.cs lors de cette phase seulement : précalculer les gains de volume/panoramique aux écritures des registres, comme Mednafen ; préserver les résultats Q14 du point 7 et mesurer avant/après, aucune anticipation pendant le MIDI.
    - [x] Créer temporairement Chips.Tests/SegaEmu/ScspPanCacheMeasurementTemporaryTests.cs : mesurer GenerateSample Pipeline avec envois nuls puis 32 paires de réglages actifs, mêmes entrées externes et programme DSP nul exécuté normalement ; cinq fenêtres de 8 192 appels après une seconde de chauffe, Debug/Release, PCM et état des slots comparés avant/après ; conserver artifacts/scsp-pan-cache-*.log.
    - [x] Modifier Contracts/ScspSlotRegisters.cs : ajouter DirectGainLeft/Right et EffectGainLeft/Right, caches Q14 dérivés initialement nuls. Modifier Pipeline/Scsp.Pipeline.Registers.cs : recalculer la seule paire concernée sur les octets 22/23 et les deux sur le mot 11. Modifier Pipeline/Scsp.Pipeline.Mixer.cs : déplacer le calcul exact du point 7 dans CalculatePanGains ; MixPan ne multiplie que les coefficients mémorisés, sans toucher IMXL ni les arrondis.
    - [x] Modifier ScspHardwareTests.cs : adapter le contrôle existant des 32 positions aux coefficients précalculés, conserver le contrôle des deux sorties externes ; ajouter les écritures octet/mot et reset des caches sur les slots 0 et 31, avec référence Mednafen indépendante. Exécuter uniquement ces contrôles et les deux mesures concernées.
    - [x] Modifier ScspSlotRegisters.cs, Pipeline.Mixer.cs/Registers.cs/Slots.cs pour isoler les quatre coefficients dans un tableau dérivé SlotPanGains[32], sans agrandir SlotRegs ni déplacer son état matériel. Cette seconde variante vérifie le surcoût observé après agrandissement de SlotRegs ; remettre l’agencement initial des slots, réinitialiser seulement ce tableau au ResetNewScsp et adapter le contrôle existant des caches à ce propriétaire. Remesurer uniquement les mêmes deux scénarios, sans attribuer d’avance la baisse à l’agencement.
    - [x] Modifier Pipeline.Mixer.cs pour remettre les deux additions/multiplications Q14 directement dans les deux boucles de GenerateSample et supprimer le helper MixPan devenu trivial : éliminer son appel par route en Debug sans changer le calcul. Adapter All32PanSettings à la vérification des coefficients et reporter les sept valeurs signées existantes sur le contrôle des vraies sorties externes ; garder les mêmes références/arrondis et les mêmes mesures. Si ce dernier candidat ne démontre aucun intérêt, retirer l’optimisation expérimentale au lieu de multiplier les variantes.
    - [x] Compléter ce document avec PCM/états/coûts avant/après, conserver seulement le cache si ses mesures et sa fidélité le justifient ; supprimer ScspPanCacheMeasurementTemporaryTests.cs après validation, sans supprimer les journaux.

  - [x] Corriger les deux défauts minimaux explicitement fournis (§23.1–23.2).
    - [x] Compléter ce document avec les actions minimales et leur référence avant modification : Op1/Op5, branche profondeur zéro seulement ; Op4, soustraction saturée seulement. Ne pas modifier la progression LFO ni traiter EGHOLD/LPSLNK dans cette étape.
    - [x] Modifier Chips.Tests/SegaEmu/ScspHardwareTests.cs : vérifier PLFO/ALFO nuls sur les quatre formes et 256 phases, conserver les calculs des profondeurs 1–7, comparer l’avancement LFO à profondeur nulle/non nulle ; vérifier attaque aux atténuations 0, 1 et 256, sans changer les attendus pour faire passer l’ancien défaut.
    - [x] Créer temporairement Chips.Tests/SegaEmu/ScspLfoAttackMeasurementTemporaryTests.cs : lier hors mesure les opérateurs privés réels par delegates compilés, sans reflection dans les boucles ; mesurer PLFO/ALFO profondeur 0 et 3, attaque initiale 0 et 256, mêmes champs initialisés par pas, une seconde de chauffe et cinq fenêtres, Debug/Release. Conserver artifacts/scsp-lfo-attack-*.log puis supprimer la source après validation.
    - [x] Modifier uniquement Pipeline/Scsp.Pipeline.cs : appliquer les deux ternaires de profondeur nulle proposés au §23.1 ; remplacer la seule soustraction Op4 par Math.Max(0, attenuation - decrement) comme au §23.2, conserver la transition existante à Decay1 et les autres étapes.
    - [x] Compléter ce document avec les échecs reproduits, résultats après correction, coûts avant/après et différences de signal légitimes ; supprimer la source temporaire en conservant ses journaux.
  - [x] Ajouter le quatrième générateur Mednafen — choix utilisateur explicite du 5 décembre 2026 ; arrêter les corrections du Pipeline Yabause.
    - [x] Compléter ce document avec la décision, les sources figées et le raccordement DSP à vérifier, avant création du moteur.
    - [x] Créer Services/SoundGenerator/Accurate/Scsp.Accurate.cs, Scsp.Accurate.Registers.cs, Scsp.Accurate.Envelope.cs, Scsp.Accurate.Lfo.cs et Scsp.Accurate.Sample.cs : porter Slot, Reset, RecalcShortWaveMask, RW des slots, SDL_PAN_ToVolume, RunEG, GetALFO/GetPLFO/RunLFO et les deux passes de RunSample de la source locale Mednafen, sans nouvelle approximation ni optimisation.
    - [x] Modifier Services/Dsp/ScspDsp.Registers.cs : ajouter uniquement l’accumulation de MIXS déjà formaté sur 20 bits pour le quatrième moteur ; conserver SetMix et les comportements des trois anciens. Ajouter les contrôles de délai MIXS/EFREG et des bits bas dans ScspHardwareTests.cs.
    - [x] Modifier Scsp.Lifecycle.cs, Scsp.Registers.cs, Scsp.Monitor.cs et Pipeline.Mixer.cs/Scsp.Timing.cs pour sélectionner le quatrième générateur sans changer les trois autres ; créer Contracts/ScspEngine.cs avec les quatre valeurs et conserver les constructeurs existants comme adaptateurs.
    - [x] Modifier SaturnScspHost.cs, SaturnMachine.cs, ManagedCore.cs et OptionConstants.cs pour sélectionner les quatre moteurs à l’exécution, préserver le défaut existant et sécuriser la restitution SCSP2 suivant le choix runtime ; ajouter uniquement le sélecteur aux options existantes et traiter ses libellés dans toutes les langues via Argos, noms des moteurs dans la base commune.
    - [x] Créer temporairement artifacts/scsp-mednafen-reference/reference.cpp à partir des fonctions originales non modifiées et les seuls raccords de compilation ; produire des traces PCM/état de référence. Ajouter les vérifications ciblées de reset, bits/registers, PCM8/16, quatre boucles, FM/pile 64 entrées, bruit/LFO, enveloppes, volume et DSP au fichier de tests existant ; supprimer le code/exécutable temporaires après validation et conserver sources de référence/version, traces et journaux utiles.
    - [x] Comparer les quatre moteurs et la référence sur les mêmes séquences en Debug/Release, puis le raccordement Saturn existant sur média local avec les mêmes entrées ; inscrire fidélité, réserves, compatibilité, PCM, compteurs, timings et coûts dans ce document. Ne supprimer aucun ancien moteur et ne lancer aucune optimisation du nouveau avant cette validation.
  - [ ] Détailler ici les actions ordonnées sur profondeurs LFO nulles et saturation de l’attaque, puis les actions coordonnées modulation/interpolation/bruit/volumes/enveloppes avec leurs références validées ; conserver les trois moteurs, ne pas lancer une réécriture générale sur une recommandation provisoire.
  - [ ] Modifier uniquement les fichiers ainsi listés, en préservant phases et état ; ajouter seulement les contrôles utiles et consigner résultats/couts avant/après.
- [ ] 14. Dynarecs DSP (§29).
  - [ ] Écrire les étapes et états natifs exacts après stabilisation de l’interpréteur, avant toute création de fichiers ; ne pas copier l’algorithme AICA.
  - [ ] Créer et valider successivement x64 puis x86 selon cette liste détaillée, conversions natives et comparaison différentielle incluses.
- [ ] 15. Clôture.
  - [ ] Compléter ce document avec les changements réellement validés, mesures et réserves ; supprimer uniquement les contrôles temporaires explicitement listés, conserver leurs journaux, sans campagne globale.

## Références locales mesurées le 5 décembre 2026

Aucune source de production modifiée. Contrôle temporaire : `tests/RetroMediaLab.Chips.Tests/SegaEmu/ScspMeasurementTemporaryTests.cs`.

Protocole : .NET 10 x64, Debug normal puis Release, sans threads SCSP2 ; onde PCM16 déterministe de 4 096 valeurs, boucle, mêmes écritures de registres pour 1/8/32 slots ; chauffe d’au moins une seconde par scénario, reset puis rejeu fixe de 32 lots, cinq fenêtres de 64 × 256 échantillons. Les délégués privés sont liés une seule fois avant mesure. Le DSP séparé exécute 128 instructions actives avec mélange, multiplication, écriture TEMP et sorties d’effet ; cinq fenêtres de 8 192 échantillons après 1 024 appels de chauffe.

Un premier essai du banc était silencieux : le scénario omettait l’initialisation explicite des registres de fréquence et LFO après reset. Seul le scénario a été corrigé. Les premiers relevés Release étaient affectés par la compilation progressive du JIT ; les journaux initiaux sont conservés, mais la référence de comparaison est celle avec chauffe. Le reset et le rejeu fixe après chauffe évitent de comparer des phases différentes.

Temps minimum / moyen / maximum, en **µs par échantillon stéréo** :

| Chemin | Slots | Debug | Release |
| --- | ---: | ---: | ---: |
| Legacy | 1 | 0,033411 / 0,033914 / 0,034338 | 0,003662 / 0,003688 / 0,003772 |
| Legacy | 8 | 0,267767 / 0,278303 / 0,316876 | 0,035486 / 0,036694 / 0,037805 |
| Legacy | 32 | 1,144727 / 1,254293 / 1,309662 | 0,113617 / 0,113807 / 0,114398 |
| Pipeline | 1 | 19,113751 / 19,505199 / 19,919879 | 1,429510 / 1,440656 / 1,457770 |
| Pipeline | 8 | 20,124219 / 20,714116 / 21,331427 | 1,521234 / 1,567043 / 1,611267 |
| Pipeline | 32 | 22,212000 / 22,949811 / 23,857660 | 1,740637 / 2,039255 / 2,167963 |
| Scsp2 | 1 | 0,029541 / 0,030150 / 0,031573 | 0,002747 / 0,002748 / 0,002753 |
| Scsp2 | 8 | 0,219470 / 0,226344 / 0,234497 | 0,016656 / 0,017925 / 0,022577 |
| Scsp2 | 32 | 0,879687 / 0,891652 / 0,907806 | 0,064478 / 0,065151 / 0,067413 |

DSP128 : Debug **19,280408 / 21,466250 / 24,204102** ; Release **1,290161 / 1,379373 / 1,513464 µs/échantillon**. Sortie effet 0 : `FFFF8000` dans les deux builds.

Les empreintes PCM finales sont identiques entre Debug et Release pour chaque scénario ; aucune IRQ n’est activée dans cette référence. Ces vérifications ne constituent pas une validation des interruptions ni de l’intégralité de l’état interne.

| Slots | Legacy et Scsp2 | Pipeline |
| ---: | --- | --- |
| 1 | `297F82C81C61FF45` | `D5A150495FED4ADD` |
| 8 | `8A62DE2AFCC5AB25` | `84957F6C46DBC0FD` |
| 32 | `3453667C06F02225` | `B8357D801DA9A705` |

Journaux conservés : `artifacts/scsp-baseline-Debug-warm.log`, `artifacts/scsp-baseline-Release-warm.log` et premiers passages `artifacts/scsp-baseline-Debug.log`, `artifacts/scsp-baseline-Release.log`.

### Référence Saturn initiale

Le banc existant de cadence ne permet pas de choisir les trois moteurs : un contrôle temporaire dans LocalEmulationTests utilise donc directement le constructeur SaturnMachine existant, sans modifier la production. Support : `G:/Retro/CDROM/Sega/Saturn/Sega Rally Championship (Europe) (Made in EU)/Sega Rally Championship (Europe) (Made in EU).cue`. Région Europe, PAL50, BIOS HLE, pas de threads, mêmes entrées absentes, 5 images de chauffe et 20 mesurées. **Il s’agit du démarrage, pas d’une scène jouable ni d’une référence de débit stabilisée.** Le contrôle avant/après doit rejouer exactement cette même séquence ; aucune conclusion de gain faible ne sera tirée de ce seul passage.

| Moteur | Debug ms/image min / moy / max | Debug FPS | Release ms/image min / moy / max | Release FPS |
| --- | ---: | ---: | ---: | ---: |
| Legacy | 45,665 / 48,706 / 52,475 | 20,531 | 6,507 / 6,934 / 7,553 | 144,224 |
| Pipeline | 63,207 / 69,926 / 78,725 | 14,301 | 7,949 / 21,916 / 75,431 | 45,630 |
| Scsp2 | 44,379 / 51,235 / 58,028 | 19,518 | 33,923 / 37,190 / 43,440 | 26,889 |

PCM identique entre builds : Legacy/Pipeline `CE083321E9DD1E6D` pour 22 050 échantillons ; Scsp2 `32AD97BBCFB10F5F` pour 22 049 échantillons. Ces empreintes de démarrage ne prouvent pas que les trois moteurs produisent un audio matériellement identique. Journaux : `artifacts/scsp-machine-Debug.log`, `artifacts/scsp-machine-Release.log`.

Le contrôle local a aussi été complété par les empreintes des registres des slots, après mesure, dans `artifacts/scsp-baseline-Debug-final.log` et `artifacts/scsp-baseline-Release-final.log`. Elles complètent le PCM sans prétendre couvrir tout l’état interne, les IRQ actives ou les sauvegardes. Registres 1/8/32 slots : `5E1944918308A19F`, `B102D4A5051E4025`, `6ED0432DAC4A7F25`.

### Découpage à exécuter

Déplacer les membres existants, sans extraction de nouvelles méthodes ni modification des expressions. Conserver les espaces de noms pour ne pas modifier inutilement les API. Les types privés d’état restent privés et imbriqués dans des parties de la même classe ; les fichiers Contracts ne créent aucune interface supplémentaire. Ne pas créer de State.cs ou de constantes d’adresses fictives en l’absence de mécanisme existant correspondant. Remplacer les quatre noms de types prescrits dans leurs seuls consommateurs C#, tests temporaires compris. Préserver l’ordre des initialisateurs dans chaque famille ; comparer les textes des membres avant/après, hors renommage et ajout du mot-clé partial.

### Résultat du renommage et du découpage (§1–3)

Les quatre noms prescrits sont remplacés. Les trois seuls consommateurs de production sont mis à jour : SaturnMemory, SaturnMachine et ManagedCore. Les trois moteurs sont conservés dans Legacy/Pipeline/Scsp2 ; le DSP, ses états, ses conversions et ses registres sont séparés. Aucun nouveau calcul, appel ou mécanisme d’état n’a été ajouté. Comparaison syntaxique avec HEAD : **369 membres strictement identiques après les seuls renommages**, sans compter les commentaires/espaces. Les fichiers d’état inexistants, constantes d’adresses et méthodes de modulation autonomes n’ont pas été inventés pour remplir l’arborescence proposée.

Compilations ciblées Chips et Sega : Debug et Release réussies, zéro erreur. Les avertissements hors SCSP sont conservés. Journaux `artifacts/scsp-split-build-Debug.log`, `artifacts/scsp-split-sega-Debug.log`, `artifacts/scsp-split-build-Release.log`.

Comparaisons locales, temps moyens en µs/échantillon. Les pourcentages concernent le **temps** : positif = plus lent. Passages indépendants, non alternés ; ne pas les présenter comme des gains ou régressions causaux.

| Chemin | Slots | Debug avant → après | Écart temps | Release avant → après | Écart temps |
| --- | ---: | ---: | ---: | ---: | ---: |
| Legacy | 1 | 0.067218 → 0.054229 | -19.32 % | 0.003829 → 0.005427 | +41.73 % |
| Legacy | 8 | 0.302642 → 0.403217 | +33.23 % | 0.052896 → 0.049156 | -7.07 % |
| Legacy | 32 | 1.146097 → 1.602432 | +39.82 % | 0.159982 → 0.122979 | -23.13 % |
| Pipeline | 1 | 20.582920 → 22.182318 | +7.77 % | 1.709810 → 1.670095 | -2.32 % |
| Pipeline | 8 | 21.903093 → 22.118615 | +0.98 % | 1.777721 → 1.601448 | -9.92 % |
| Pipeline | 32 | 24.015320 → 25.405707 | +5.79 % | 2.298613 → 1.938622 | -15.66 % |
| Scsp2 | 1 | 0.030802 → 0.028597 | -7.16 % | 0.002184 → 0.003984 | +82.42 % |
| Scsp2 | 8 | 0.236088 → 0.222383 | -5.81 % | 0.029685 → 0.025258 | -14.91 % |
| Scsp2 | 32 | 0.952150 → 0.999552 | +4.98 % | 0.087861 → 0.068752 | -21.75 % |

Les neuf empreintes PCM et les neuf empreintes des registres de slots sont identiques avant/après, dans les deux builds. Sortie DSP128 `FFFF8000` inchangée. Temps DSP Debug 18,238618 → 18,414897 µs (+0,97 %) ; Release 1,576724 → 1,411392 µs (−10,49 %), sans conclusion causale sur ces passages isolés.

Le ralentissement apparent de Legacy Debug a motivé **un seul contrôle ciblé A/B/B/A**, avec les quatre sources originales de HEAD compilées temporairement dans le projet de tests. Même processus, mêmes registres/onde/32 slots, chauffe fixe de 4 096 lots par version, dix séries A/B/B/A de 64 × 256 échantillons ; méthodes liées par les mêmes délégués dans les deux versions. PCM strictement identique. Résultats :

| Legacy32 | Avant | Après | Écart de temps |
| --- | ---: | ---: | ---: |
| Debug | 1,201506 | 1,161708 µs/échantillon | −3,31 % |
| Release | 0,128057 | 0,116668 µs/échantillon | −8,89 % |

Le contrôle ne reproduit donc pas la baisse apparente. Ce découpage n’est pas présenté comme une nouvelle optimisation. Journaux : `artifacts/scsp-split-legacy32-abba-Debug.log`, `artifacts/scsp-split-legacy32-abba-Release.log`.

Rejeu Saturn, même protocole court de démarrage :

| Moteur | Debug FPS avant → après | Écart | Release FPS avant → après | Écart |
| --- | ---: | ---: | ---: | ---: |
| Legacy | 20,531 → 19,377 | −5,62 % | 144,224 → 98,326 | −31,83 % |
| Pipeline | 14,301 → 14,028 | −1,91 % | 45,630 → 38,899 | −14,75 % |
| Scsp2 | 19,518 → 18,963 | −2,84 % | 26,889 → 23,153 | −13,89 % |

PCM et nombre d’échantillons du démarrage strictement identiques avant/après et entre builds. **Ces baisses brutes restent visibles ; le protocole de démarrage court, notamment sous compilation progressive Release, ne démontre ni leur cause ni une absence de régression de la machine complète.** Le contrôle alterné local ci-dessus n’identifie aucune régression du chemin Legacy32. Aucune modification du scheduler, des CPU, de l’intégration ou d’un autre composant n’est faite pour compenser ces valeurs. Journaux machine avant/après conservés.

Les six sources temporaires (deux contrôles et quatre copies de référence) sont supprimées après validation. Aucun test permanent ajouté, aucune compilation générale des modules.

**Limite de ce lot :** §1–3 réalisés. Les déplacements d’intégration, corrections matérielles et optimisations suivantes restent ouverts ; l’audit original précise qu’il n’est pas définitif et qu’il ne faut pas lancer l’ensemble des modifications sur cette seule analyse. Aucun dynarec SCSP n’est inventé en attendant les compléments annoncés.

## Audit original fourni

# **Audit Yamaha SCSP — YMF292**

Dépôt : [Retro-Media-Lab C# — SCSP](https://github.com/overthetop78/Retro-Media-Lab/tree/541ba0d0d241f1de60025111f5abfeb3c6f57b96/src/RetroMediaLab.Chips/Audio/Yamaha/SCSP?utm_source=chatgpt.com), branche `osd-support`, révision `541ba0d`.

## **1. Emplacement et nomenclature**

Le classement dans `Chips/Audio/Yamaha/SCSP` est correct.

En revanche, la nomenclature actuelle utilise systématiquement le préfixe `Saturn`. Le SCSP est un composant Yamaha également utilisé dans d'autres systèmes Sega, notamment le Model 2 et le Model 3.

Il est préférable de le dissocier du nom de la console.

| Nom actuel                 | Nom proposé          |
| -------------------------- | -------------------- |
| `SaturnScsp`               | `Scsp`               |
| `SaturnScspDsp`            | `ScspDsp`            |
| `SaturnScspDspInstruction` | `ScspDspInstruction` |
| `SaturnScspDspInterface`   | `ScspDspInterface`   |

Conserver le dossier `SCSP`.

## **2. Organisation actuelle**

La situation est nettement moins propre que celle de l'AICA avant son audit.

Nombre de lignes par fichier

SaturnScsp.cs

**4 206**

SaturnScsp2.cs

**2 572**

SaturnScspDsp.cs

**268**

SaturnScspDspInstruction.cs

**48**

Le fichier principal atteint **146 Ko**, et le second **106 Ko**.

Plus problématique encore : il existe trois chemins de génération sonore dans la même classe, issus de différentes implémentations de Yabause :

- Le moteur historique (`Legacy`).
- Le moteur `NewScsp`.
- Le moteur `Scsp2`.

Le DSP dispose d'un interpréteur séparé, dont le cœur actuel est issu de Mednafen.

Il ne faut pas fusionner ou supprimer arbitrairement ces moteurs. Il faut d'abord déterminer leurs différences de fidélité, leurs fonctionnalités respectives et leurs performances.

## **3. Découpage proposé**

Il faut conserver les trois moteurs existants dans un premier temps, mais les séparer clairement. Le code commun au circuit ne doit pas être dupliqué entre les moteurs.

```
Yamaha/SCSP/
├── Constants/
│   ├── ScspConstants.cs
│   ├── ScspRegisterAddresses.cs
│   └── ScspTables.cs
├── Contracts/
│   ├── ScspRegisters.cs
│   ├── ScspSlotRegisters.cs
│   ├── ScspSlotState.cs
│   ├── ScspTimerState.cs
│   ├── ScspDspState.cs
│   ├── ScspDspInstruction.cs
│   └── ScspConnections.cs
└── Services/
    ├── Scsp.cs
    ├── Scsp.Lifecycle.cs
    ├── Scsp.Registers.cs
    ├── Scsp.Memory.cs
    ├── Scsp.Interrupts.cs
    ├── Scsp.Timers.cs
    ├── Scsp.Dma.cs
    ├── Scsp.Midi.cs
    ├── Scsp.Monitor.cs
    ├── Scsp.SoundCpu.cs
    ├── Scsp.Timing.cs
    ├── Scsp.State.cs
    ├── Dsp/
    │   ├── ScspDsp.cs
    │   ├── ScspDsp.Interpreter.cs
    │   ├── ScspDsp.Decoder.cs
    │   ├── ScspDsp.Registers.cs
    │   ├── ScspDsp.SampleFormat.cs
    │   └── ScspDsp.State.cs
    └── SoundGenerator/
        ├── Legacy/
        │   ├── Scsp.Legacy.cs
        │   ├── Scsp.Legacy.Registers.cs
        │   ├── Scsp.Legacy.Slots.cs
        │   ├── Scsp.Legacy.Envelope.cs
        │   ├── Scsp.Legacy.Pitch.cs
        │   ├── Scsp.Legacy.Lfo.cs
        │   ├── Scsp.Legacy.Mixer.cs
        │   └── Scsp.Legacy.Tables.cs
        ├── Pipeline/
        │   ├── Scsp.Pipeline.cs
        │   ├── Scsp.Pipeline.Registers.cs
        │   ├── Scsp.Pipeline.Slots.cs
        │   ├── Scsp.Pipeline.Envelope.cs
        │   ├── Scsp.Pipeline.Lfo.cs
        │   ├── Scsp.Pipeline.Modulation.cs
        │   └── Scsp.Pipeline.Mixer.cs
        └── Scsp2/
            ├── Scsp.Scsp2.cs
            ├── Scsp.Scsp2.Registers.cs
            ├── Scsp.Scsp2.Slots.cs
            ├── Scsp.Scsp2.Envelope.cs
            ├── Scsp.Scsp2.Pitch.cs
            ├── Scsp.Scsp2.Mixer.cs
            ├── Scsp.Scsp2.Generators.cs
            └── Scsp.Scsp2.Tables.cs
```

Les fichiers `State.cs` correspondent à une responsabilité à isoler ou à implémenter après vérification des mécanismes de sauvegarde existants.

### **Répartition des méthodes**

| Fichier                    | Méthodes actuelles à déplacer                                                                                |
| -------------------------- | ------------------------------------------------------------------------------------------------------------ |
| `Scsp.Interrupts.cs`       | `TriggerSoundInterrupt`, `CheckSoundInterrupts`, `CheckMainInterrupts`, `MainInterrupt`, `SoundInterrupt`    |
| `Scsp.Timers.cs`           | `UpdateTimers`, `UpdateLegacyTimer`, `UpdateNewTimer`, `TimerCyclesLeft`                                     |
| `Scsp.Dma.cs`              | `CompleteLegacyDma`, `ExecuteScsp2Dma`                                                                       |
| `Scsp.Midi.cs`             | `SendMidiInput`, `SendMidiOutput`, `ReadMidiInput`, `ReadMidiOutput`, `ReadScsp2MidiInput`                   |
| `Scsp.Registers.cs`        | `ReadByte`, `ReadWord`, `ReadLong`, `WriteByte`, `WriteWord`, `WriteLong`                                    |
| `Scsp.Memory.cs`           | `SoundRamRead*`, `SoundRamWrite*`                                                                            |
| `Scsp.SoundCpu.cs`         | `SoundCpuRead*`, `SoundCpuWrite*`, `StartSoundCpu`, `StopSoundCpu`, `ExecuteSoundCpu`, `UpdateSoundCpuFetch` |
| `Scsp.Monitor.cs`          | `UpdateMonitor`                                                                                              |
| `Scsp.Pipeline.cs`         | `Op1` à `Op7`, orchestration du pipeline                                                                     |
| `Scsp.Pipeline.Mixer.cs`   | `GenerateSample`                                                                                             |
| `Scsp.Legacy.Mixer.cs`     | `UpdateLegacySamples` et `MixLegacySlot*`                                                                    |
| `Scsp.Scsp2.Generators.cs` | Les 25 variantes `Generate*`                                                                                 |
| `ScspDsp.Interpreter.cs`   | `ExecuteInstruction`, `Execute`                                                                              |
| `ScspDsp.SampleFormat.cs`  | `FloatToInt`, `IntToFloat`                                                                                   |
| `ScspDsp.Registers.cs`     | Accès aux registres DSP                                                                                      |

Le premier découpage doit conserver strictement les trois comportements existants.

## **4. Éléments qui ne devraient pas appartenir au SCSP**

Comme pour l'AICA, la puce contient des responsabilités propres à son intégration dans la console.

| Élément actuel            | Destination appropriée       |
| ------------------------- | ---------------------------- |
| Tampons de secteurs CDDA  | Lecteur CD de la Saturn      |
| Réception audio MPEG      | Intégration du décodeur MPEG |
| `SetCdAudioPlaying`       | Contrôleur CD                |
| `SetCdTiming`             | Contrôleur CD                |
| `GetAudioSpace`           | Infrastructure audio         |
| `UpdateAudio`             | Infrastructure audio         |
| Gestion PAL/NTSC          | Intégration Saturn           |
| Gestion des threads SCSP2 | Scheduler de la machine      |
| Entrées audio externes    | À conserver dans SCSP        |
| Interface avec le M68000  | À conserver dans SCSP        |
| Implémentation du M68000  | À conserver dans Chips/CPU   |

Ne pas déplacer le mixage matériel des entrées externes avec les tampons CDDA.

## **5. Défauts logiciels identifiés**

### **5.1. Écritures DSP sur 8 et 32 bits incohérentes**

**Fichier :** `SaturnScsp.cs`.

Les écritures 16 bits dans COEF, MADRS et MPRO modifient effectivement le DSP.

En revanche, dans `WriteByteDirect()`, les moteurs autres que SCSP2 utilisent :

```
T1WriteByte(
    _registerRam,
    0x700 + ((address & 0x3FF) ^ 3),
    data);
return;
```

Ces écritures modifient un tampon de registres, mais pas les données utilisées par le DSP.

Le même problème existe dans `WriteLong()` :

```
if (!_useScsp2 && address >= 0x440)
{
    if (address is >= 0x700 and < 0xEE4)
        BitConverter.TryWriteBytes(
            _registerRam.AsSpan(
                0x700 + (int)(address & 0x3FF)),
            data);

    return;
}
```

Les lectures suivantes utilisent pourtant les véritables registres DSP.

**Il existe donc une incohérence entre les différents chemins d'accès aux registres.**

Pour les registres DSP dont l'accès sur 8 bits est autorisé, utiliser un chemin commun :

```
uint alignedAddress = address & ~1u;
int shift = (int)((address & 1) ^ 1) << 3;

ushort current = ReadWord(alignedAddress);

ushort updated = (ushort)(
    (current & ~(0xFF << shift)) |
    (data << shift));

WriteWordDirect(alignedAddress, updated);
```

Pour les écritures longues autorisées :

```
WriteWordDirect(address, (ushort)(data >> 16));
WriteWordDirect(address + 2, (ushort)data);
```

Il faut confirmer la taille des accès autorisés par le bus matériel avant de généraliser ces corrections.

### **5.2. Risque de blocage du thread SCSP2**

Dans `WriteByteDirect()`, le chemin DSP de SCSP2 termine par :

```
WriteWord(address, word);
```

Or `WriteWord()` appelle `QueueScsp2Write()`.

Lorsque `WriteByteDirect()` est déjà exécuté par le thread SCSP2, celui-ci peut soumettre une commande à sa propre file et attendre qu'il la traite lui-même.

C'est une erreur de réentrance susceptible de provoquer un blocage.

Remplacer :

```
WriteWord(address, word);
```

par :

```
WriteWordDirect(address & ~1u, word);
```

**Résultat attendu :** aucune attente du thread SCSP2 sur sa propre file d'écriture.

Tester uniquement une écriture DSP sur 8 bits avec le mode multithread activé.

### **5.3. Boucle infinie potentielle du scheduler SCSP2**

Dans `SaturnScsp2.cs` :

```
private static uint TimerCyclesLeft(Timer timer)
    => unchecked((0xFF00u - timer.Counter)
        << timer.Control);
```

Après reset, les timers sont initialisés à `0xFF00`.

Dans `ExecuteScspCycles()`, un timer activé peut donc produire une tranche de zéro cycle.

```
cyclesLeft -= sliceCycles;
```

Si la tranche reste nulle, la boucle ne progresse plus.

Il faut définir précisément le traitement d'une échéance de timer déjà atteinte : traiter l'événement à la date courante avant de recalculer la prochaine tranche.

Ne pas contourner le problème avec un `Math.Max(1, sliceCycles)` qui introduirait artificiellement un décalage temporel.

### **5.4. Interruptions SCSP2 : mauvais masque**

Dans `CheckSoundInterrupts()` :

```
if ((id & mask & _soundInterruptEnable) != 0
    && _soundInterruptPending != 0)
{
    SoundInterrupt(id);
}
```

La condition vérifie qu'une interruption quelconque est en attente, au lieu de vérifier que l'interruption `id` est précisément en attente.

Même défaut dans `CheckMainInterrupts()`.

Remplacer respectivement par :

```
if ((id & mask &
     _soundInterruptEnable &
     _soundInterruptPending) != 0)
{
    SoundInterrupt(id);
}
```

Et :

```
if ((id & mask &
     _mainInterruptEnable &
     _mainInterruptPending) != 0)
{
    MainInterrupt(id);
}
```

**Résultat attendu :** l'activation d'une interruption B ne doit pas créer artificiellement son état pending lorsque seule l'interruption A est en attente.

### **5.5. Le DSP n'est pas exécuté par tous les moteurs**

| Moteur             | Exécution du DSP dans le chemin examiné |
| ------------------ | --------------------------------------- |
| Pipeline / NewScsp | Oui                                     |
| Legacy             | Non                                     |
| SCSP2              | Non                                     |

Dans `UpdateLegacySamples()`, le code remplace même les volumes directs par les niveaux d'effets lorsque les sorties directes sont silencieuses.

Cela constitue une approximation, pas une véritable exécution des effets DSP.

Le moteur Pipeline est donc le seul des trois chemins examinés qui dispose actuellement d'un raccordement complet au DSP.

Il faut privilégier la fidélité de ce moteur avant d'envisager la suppression des deux autres.

### **5.6. Progression sonore dépendante du tampon de sortie**

Dans `ExecuteScspCycles()`, lorsque `_scspFrameAccurate` est faux :

```
else if ((audioFree = _registers.GetAudioSpace()) > 0)
{
    audioFree = Math.Min(
        audioFree, ScspSoundBufferSize);

    GenerateScsp2Audio(...);
}
```

Le nombre d'échantillons générés dépend de la place disponible dans le tampon audio de l'hôte et non des cycles matériels réellement écoulés.

Cela peut rendre l'évolution des enveloppes, des phases et des LFO dépendante de la consommation audio du PC.

Il faut découpler la progression matérielle de la disponibilité de la sortie audio.

Le nombre d'échantillons matériels doit être déterminé par `sampleCount`. Le tampon hôte doit uniquement déterminer combien d'échantillons peuvent être publiés.

### **5.7. Dépassement possible du tampon MPEG**

Dans `ReceiveMpeg()` :

```
samples.CopyTo(
    _cdda.AsSpan(_cddaNextIn));
```

La copie est effectuée avant le traitement de la fin du tampon circulaire.

Si les données dépassent la place restante, `CopyTo()` peut lever une exception.

Utiliser une copie en deux segments lorsque la fin du tampon est franchie, en définissant explicitement la politique de débordement.

Cette correction doit idéalement être effectuée lors du déplacement du tampon CDDA/MPEG hors du SCSP.

## **6. Interpréteur DSP**

Le SCSP dispose actuellement d'un interpréteur exécutant les 128 instructions de son microprogramme.

Contrairement à l'AICA, il conserve déjà plusieurs éléments du pipeline dans son état DSP :

```
Inputs
Shifted
YReg
FrcReg
AdrsReg
MrdValue
NeedRead
NeedWrite
IoAddr
WriteData
```

Il ne faut pas remplacer ce fonctionnement par celui de l'AICA : le pipeline et le format des instructions présentent des différences importantes.

### **6.1. Prédécodage des instructions**

L'optimisation effectuée sur l'AICA est également pertinente ici.

Actuellement :

```
var instruction =
    new SaturnScspDspInstruction(
        dsp.Mpro[addressIndex]);
```

Chaque propriété de cette structure effectue ensuite un masquage et un décalage.

À 44,1 kHz, cela représente jusqu'à 5 644 800 instructions DSP traitées par seconde.

Créer une structure contenant les champs déjà décodés et un tableau de 128 instructions.

Dans `SetMpro()` :

```
private void SetMpro(ulong input, uint address)
{
    if (_dsp.Mpro[address] == input)
        return;

    _dsp.Mpro[address] = input;
    _decodedProgram[address] = Decode(input);
}
```

Lors de l'exécution :

```
ref readonly var instruction =
    ref _decodedProgram[addressIndex];
```

Ne pas sérialiser le tableau décodé. Le reconstruire lors de la restauration et de la réinitialisation.

### **6.2. Supprimer l'indirection par delegates interne**

`SaturnScspDspInterface` contient treize delegates, alors que le DSP appartient directement à la classe SCSP.

Par exemple :

```
Dsp.SetMix(...);
Dsp.SetRblRbp(...);
Dsp.SetExternalInputs(...);
Dsp.Execute();
```

Une fois les consommateurs externes identifiés, mesurer une version utilisant directement les méthodes de `_dsp`.

```
_dsp.SetMix(...);
_dsp.SetRblRbp(...);
_dsp.SetExternalInputs(...);
_dsp.Execute();
```

Rendre les méthodes nécessaires `internal` plutôt que créer une nouvelle abstraction.

L'intérêt principal est la réduction des appels indirects, particulièrement en Debug.

### **6.3. Conversions DSP**

Les fonctions `FloatToInt()` et `IntToFloat()` utilisent déjà des opérations entières et `BitOperations.LeadingZeroCount()`.

Il ne faut pas les remplacer par les fonctions AICA : leur représentation des résultats peut différer.

Aucune optimisation de ces fonctions n'est justifiée sans mesure préalable.

## **7. Dynarec DSP**

**Le SCSP ne possède actuellement aucun dynarec DSP dans RML.**

Sa création est pertinente, contrairement à un dynarec pour les générateurs PCM.

Arborescence supplémentaire envisageable :

```
Dsp/
├── ScspDsp.Dynarec.cs
├── ScspDsp.X86.cs
└── ScspDsp.X64.cs
```

L'architecture mise en place pour l'AICA peut servir de référence technique pour :

- Les caches exécutables.
- La gestion RW/RX.
- La sélection du backend.
- L'invalidation du programme.
- L'émission native des conversions.
- La restauration des états.

En revanche, les algorithmes DSP doivent être ceux du SCSP.

Les opérations mémoire différées et les états `NeedRead`, `NeedWrite` et `MrdValue` doivent notamment être préservés entre les instructions et les échantillons.

Il ne faut pas commencer l'écriture du dynarec avant d'avoir établi une référence interprétée fiable.

## **8. Optimisations supplémentaires**

| Optimisation                                   | Priorité  |
| ---------------------------------------------- | --------- |
| Prédécodage DSP                                | Haute     |
| Suppression des delegates DSP internes         | Haute     |
| Dynarecs DSP x86/x64                           | Haute     |
| Optimisation des sept opérations du pipeline   | Haute     |
| Cache des paramètres dérivés des slots         | Moyenne   |
| Réduction des lectures répétées de registres   | Moyenne   |
| Optimisation des accès RAM PCM                 | Moyenne   |
| Optimisation de la synchronisation multithread | Moyenne   |
| Mutualisation des 25 générateurs SCSP2         | À mesurer |
| Mutualisation des générateurs Legacy           | À mesurer |

Les fonctions génératrices très répétitives ne doivent pas être fusionnées simplement pour réduire le nombre de lignes : leur spécialisation peut avoir un intérêt réel pour les performances.

## **9. Mesures et validation**

Avant toute modification, mesurer les trois moteurs sur une même séquence Saturn déterministe, puis mesurer indépendamment le DSP.

| Mesure                                  | Unité          |
| --------------------------------------- | -------------- |
| Génération PCM                          | µs/échantillon |
| Génération avec 1, 8 et 32 slots actifs | µs/échantillon |
| Pipeline complet                        | µs/échantillon |
| DSP interprété                          | µs/échantillon |
| DSP dynarec, lorsqu'il sera créé        | µs/échantillon |
| Compilation du DSP                      | µs ou ms       |
| Temps SCSP par image                    | ms             |
| Cadence Saturn                          | FPS            |

Pour chaque correction ou optimisation, publier immédiatement les résultats avant/après en Debug normal et Release lorsque pertinent.

Réutiliser les tests existants. Ne créer des bancs temporaires que lorsqu'aucun contrôle existant ne convient, puis supprimer leurs sources.

Inutile de relancer toutes les machines RML, de tester la Dreamcast ou de comparer les backends graphiques.

## **État de cet audit**

**Le SCSP nécessite un chantier sensiblement plus important que l'AICA.** Il contient trois moteurs concurrents, plusieurs incohérences d'intégration et aucun dynarec DSP.

J'ai identifié des défauts logiciels concrets à partir du dépôt. Cependant, je n'ai pas encore terminé la comparaison avec le manuel matériel Yamaha SCSP, les sources Yabause, Mednafen et MAME, ni l'examen exhaustif des milliers de lignes des générateurs spécialisés.

Je ne considère donc pas encore cet audit comme définitif, notamment concernant les corrections matérielles et le code du futur dynarec. Il ne faut pas lancer l'ensemble des modifications sur la seule base de cette première analyse.


## Complément utilisateur 1 — 5 décembre 2026

## **10. Vérification avec la documentation matérielle Sega**

Le [Saturn SCSP User's Manual — ST-077-R2-052594](https://antime.kapsi.fi/sega/files/ST-077-R2-052594.pdf?utm_source=chatgpt.com) confirme plusieurs fonctionnalités qui ne sont pas correctement représentées dans tous les moteurs actuels.

| Fonction matérielle    | Caractéristique                     |
| ---------------------- | ----------------------------------- |
| Canaux PCM/FM          | 32                                  |
| PCM                    | 8 et 16 bits                        |
| DSP                    | 128 étapes                          |
| Entrées DSP            | 16                                  |
| Sorties DSP            | 16                                  |
| Entrées audio externes | 2                                   |
| Timers                 | 3 compteurs 8 bits avec prédiviseur |
| DMA interne            | Transferts entre registres et RAM   |
| Interface CPU audio    | MC68EC000 externe                   |
| MIDI                   | Entrée et sortie                    |
| Interface DAC          | Stéréo 16/18 bits                   |

[image](https://www.google.com/s2/favicons?domain=https://antime.kapsi.fi\&sz=32)

antime.kapsi.fi+1

Contrairement à l'ARM7DI de l'AICA, le M68000 du SCSP est un processeur externe. L'interface matérielle reste dans SCSP, mais le pilotage temporel du CPU relève du système sonore de la machine.

## **11. DMA : direction inversée dans SCSP2**

**Défaut matériel confirmé.**

Le manuel Sega, page 102, tableau 4.39, définit sans ambiguïté le sens du transfert.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://antime.kapsi.fi\&sz=32)

antime.kapsi.fi+1



| DDIR | Direction matérielle | Legacy/Pipeline | SCSP2   |
| ---- | -------------------- | --------------- | ------- |
| 0    | RAM → registres      | Correct         | Inversé |
| 1    | Registres → RAM      | Correct         | Inversé |

Dans `CompleteLegacyDma()` :

```
bool registersToRam =
    (_dmaFlags & 0x20) != 0;
```

Le sens est correct.

Dans `ExecuteScsp2Dma()`, le même bit déclenche actuellement les écritures vers les registres.

### **Correction**

**Fichier actuel :** `SaturnScsp2.cs`, méthode `ExecuteScsp2Dma()`.

Remplacer :

```
if ((_dmaFlags & 0x20) != 0)
```

par :

```
if ((_dmaFlags & 0x20) == 0)
```

Les corps respectifs des deux branches restent inchangés.

Cela corrige également la destination de l'effacement DGATE.

### **Validation ciblée**

Utiliser des données distinctes en RAM et dans un registre ordinaire, puis vérifier :

| DDIR | DGATE | Résultat attendu        |
| ---- | ----- | ----------------------- |
| 0    | 0     | Copie RAM vers registre |
| 1    | 0     | Copie registre vers RAM |
| 0    | 1     | Effacement du registre  |
| 1    | 1     | Effacement de la RAM    |

Contrôler également DEXE et les interruptions de fin de DMA.

Ne pas modifier simultanément le timing DMA, les masques d'adresses ou les comportements hors limites. Le manuel indique que les transferts invalides ne sont pas garantis.

## **12. Mixage : erreurs matérielles dans le moteur Pipeline**

Le manuel Sega fournit les tables précises pour DISDL, IMXL, EFSDL, DIPAN et EFPAN. Elles démontrent plusieurs anomalies dans `GenerateSample()`, `GetSdlShift()` et `GetPanning()`.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://www.infochunk.com\&sz=32)

infochunk.com



### **12.1. Niveau zéro produisant encore un signal négatif**

Dans `GetSdlShift()` :

```
if (sdl == 0)
    return 16;
```

Appliqué à un échantillon signé négatif :

```
-32768 >> 16
```

le résultat est `-1`, et non zéro.

Or DISDL=0, IMXL=0 et EFSDL=0 doivent supprimer complètement le signal correspondant.

Remplacer cette méthode par :

```
private static int ApplySendLevel(
    int sample,
    int level)
{
    return level == 0
        ? 0
        : sample >> (7 - level);
}
```

Dans `GenerateSample()`, remplacer les trois usages :

```
int direct = ApplySendLevel(
    slot.State.Output,
    slot.Regs.Disdl);

int dspInput = ApplySendLevel(
    slot.State.Output,
    slot.Regs.Imxl);

int effect = ApplySendLevel(
    (short)_dsp.GetEffectOut(i),
    _slots[i].Regs.Efsdl);
```

Ici, `slot` désigne `_slots[lastStep]`. Conserver les types nécessaires à l'accumulation DSP.

### **12.2. Panoramique incorrect**

Le moteur Pipeline utilise directement les quatre bits de panoramique comme nombre de décalages binaires.

Cela correspond à environ 6 dB par unité, alors que le SCSP utilise des pas nominaux de 3 dB.

| DIPAN | Atténuation matérielle | Code actuel         |
| ----- | ---------------------- | ------------------- |
| 0     | 0 dB                   | 0 dB                |
| 1     | −3 dB                  | −6 dB               |
| 2     | −6 dB                  | −12 dB              |
| 4     | −12 dB                 | −24 dB              |
| 8     | −24 dB                 | −48 dB              |
| 15    | Silence                | Décalage de 15 bits |

**Correction nécessaire.**

Une approximation entière conforme à la courbe documentée peut être utilisée :

```
private static int ApplyPanAttenuation(
    int sample,
    int attenuation)
{
    if (attenuation == 15)
        return 0;

    if ((attenuation & 1) != 0)
    {
        sample = (int)(
            ((long)sample * 23170) >> 15);
    }

    return sample >> (attenuation >> 1);
}
```

Le coefficient 23170 représente approximativement \\(1/\sqrt{2}\\) en virgule fixe Q15.

Puis :

```
private static void MixPan(
    int sample,
    int pan,
    ref int left,
    ref int right)
{
    int attenuated = ApplyPanAttenuation(
        sample, pan & 0xF);

    if ((pan & 0x10) != 0)
    {
        left += sample;
        right += attenuated;
    }
    else
    {
        left += attenuated;
        right += sample;
    }
}
```

La direction du panoramique est préservée.

**Réserve :** la courbe d'atténuation est confirmée par le manuel ; le coefficient entier et ses arrondis sont une proposition numérique. Ils doivent être confrontés aux mesures du matériel ou à une implémentation dont les coefficients ont été vérifiés.

Ne pas prétendre à une équivalence bit à bit avec le silicium à partir des seules valeurs en décibels.

## **13. Timers : ne pas reproduire le fonctionnement de l'AICA**

Le manuel SCSP confirme les huit prédiviseurs et une interruption lorsque le compteur atteint `0xFF`. Les travaux de Mednafen mentionnent également des corrections des timings relatifs des timers à partir d'essais sur une véritable Saturn.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://www.infochunk.com\&sz=32)

infochunk.com+1



Dans RML, les timers utilisent actuellement un compteur fractionnaire et soustraient `0xFF00` lorsque cette limite est atteinte.

Il faut distinguer :

- Le déclenchement de l'interruption.
- Le passage du compteur par `0xFF`.
- Son retour à zéro.
- La phase du prédiviseur.
- L'acquittement de l'interruption.

Le seuil de déclenchement ne suffit pas à définir le modulo du compteur.

Ne pas remplacer directement `0xFF00` par `0x10000` dans toutes les méthodes : cela modifierait aussi le moment du déclenchement.

Le défaut de tranche nulle identifié précédemment dans SCSP2 reste à corriger, mais il faut le traiter conjointement avec la représentation exacte de ces événements.

## **14. MIDI : les deux FIFO sont déjà limités**

Contrairement à l'AICA avant correction, le SCSP dispose déjà de deux tableaux de quatre octets :

```
private readonly byte[] _midiInput = new byte[4];
private readonly byte[] _midiOutput = new byte[4];
```

Cette capacité est conforme au manuel Sega.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://www.infochunk.com\&sz=32)

infochunk.com



Le code rejette également un nouvel octet lorsque le FIFO est plein.

**Il ne faut pas réimplémenter arbitrairement ces FIFO.**

En revanche, la documentation des interruptions précise que l'interruption MIDI d'entrée doit être relâchée lorsque toutes les données ont été consommées, et celle de sortie lorsque le FIFO cesse d'être vide.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://www.infochunk.com\&sz=32)

infochunk.com



Les méthodes actuelles `ReadMidiInput()` et `SendMidiOutput()` modifient les indicateurs `_midiFlags`, sans explicitement effacer les bits pending correspondants.

La correction doit donc porter en priorité sur le raccordement des interruptions et non sur la structure des tableaux.

## **15. Comparaison avec Yabause et Mednafen**

J'ai vérifié les sources originales suivantes :

- [Yabause — scsp2.c](https://github.com/Yabause/yabause/blob/master/yabause/src/scsp2.c?utm_source=chatgpt.com)
- [Mednafen — scsp.inc](https://github.com/OpenEmu/Mednafen-Core/blob/master/mednafen/ss/scsp.inc?utm_source=chatgpt.com)
- [MAME — scspdsp.cpp](https://github.com/mamedev/mame/blob/master/src/devices/sound/scspdsp.cpp?utm_source=chatgpt.com)

L'inversion du DMA SCSP2 est effectivement héritée de Yabause. Mednafen respecte le sens défini dans le manuel Sega.

La correction du point 11 est donc confirmée par deux références indépendantes.

Concernant le MIDI, Mednafen rejette également le cinquième octet et conserve les quatre premiers. Il efface MIOVF lors de la lecture, mais indique explicitement que cet acquittement reste à tester sur le matériel.

Il ne faut donc pas imposer au SCSP la politique provisoire retenue pour l'AICA concernant MIOVF.

## **16. Priorité des interruptions du M68000**

Une autre différence importante apparaît dans `CheckSoundInterrupts()`.

Actuellement, la méthode parcourt les sources et appelle successivement `TriggerSoundInterrupt(id)`. Le dernier appel détermine alors le niveau transmis au M68000.

Cela ne garantit pas que le niveau le plus élevé soit sélectionné.

Mednafen calcule au contraire le niveau maximal parmi toutes les interruptions activées et en attente.

### **Correction proposée —&#x20;**`Scsp.Interrupts.cs`

```
private void RecalculateSoundInterrupt()
{
    int pending =
        _soundInterruptEnable &
        _soundInterruptPending &
        0x7FF;

    if ((pending & ~0xFF) != 0)
        pending = (pending & 0xFF) | 0x80;

    int highestLevel = 0;

    while (pending != 0)
    {
        int bit = pending & -pending;
        pending &= pending - 1;

        int level = 0;

        if ((_soundInterruptLevel0 & bit) != 0)
            level |= 1;

        if ((_soundInterruptLevel1 & bit) != 0)
            level |= 2;

        if ((_soundInterruptLevel2 & bit) != 0)
            level |= 4;

        highestLevel = Math.Max(highestLevel, level);
    }

    _soundCpu.SetInterruptLevel(highestLevel);
}
```

Appeler cette méthode après chaque changement effectif de :

- SCIPD, SCIEB et SCIRE.
- SCILV0, SCILV1 et SCILV2.
- État MIDI et timers affectant les interruptions.
- Initialisation et restauration.

Lorsque plus aucune interruption n'est active, le niveau doit revenir à zéro.

Il faut vérifier la priorité sur le matériel ou les tests Saturn disponibles avant de généraliser ce remplacement aux trois moteurs.

## **17. DSP : fidélité du pipeline Mednafen**

La comparaison directe de `SaturnScspDsp.ExecuteInstruction()` avec `SS_SCSP::RunDSP()` montre que le portage reprend correctement de nombreux éléments importants.

| Élément                                     | Verdict                    |
| ------------------------------------------- | -------------------------- |
| Accumulateur 26 bits                        | Conforme à la référence    |
| TEMP et MEMS sur 24 bits                    | Conforme dans son principe |
| Coefficients signés sur 13 bits             | Conforme                   |
| Modes SHIFT                                 | Conforme                   |
| NOFL                                        | Déjà implémenté            |
| Lecture mémoire différée                    | Présente                   |
| Écriture mémoire différée                   | Présente                   |
| Conservation du pipeline entre échantillons | Présente                   |
| Adresses TEMP relatives à MDEC              | Présentes                  |
| 128 instructions par échantillon            | Correct                    |

**Il ne faut pas réutiliser le cœur DSP de l'AICA.** Le SCSP possède notamment un champ explicite de sélection du coefficient, alors que le moteur AICA utilise l'indice de l'instruction.

Les champs de pipeline existants sont importants et devront rester visibles dans l'état sauvegardé, y compris si un dynarec est ajouté.

### **17.1. Adresses de RAM du DSP**

Dans Mednafen, les écritures mémoire sont conditionnées par le bit `0x40000` de l'adresse exprimée en mots. RML utilise un contrôle de limites du tableau.

Avec la RAM Saturn actuelle de 512 Kio, ces deux mécanismes donnent généralement le même résultat pour les écritures.

Les lectures hors de cette RAM sont en revanche modélisées par un retour de zéro dans RML.

Ne pas changer ce comportement sans connaître la représentation des zones mémoire non connectées sur le SCSP. Le portage ne doit jamais provoquer un accès hors limites de la mémoire hôte.

### **17.2. Microprogramme nul**

Contrairement à l'AICA, il ne faut pas ajouter automatiquement :

```
if (programIsEmpty)
    return;
```

Le pipeline DSP SCSP conserve des opérations différées et des registres internes persistants.

Même avec un microprogramme entièrement nul, il faut préserver l'avancement MDEC et terminer les opérations mémoire précédemment programmées.

Une éventuelle optimisation des programmes nuls doit être démontrée par équivalence complète des états, pas seulement par l'absence de son.

## **18. Référence matérielle supplémentaire : MiSTer et Celeriyacon**

J'ai trouvé une référence particulièrement intéressante pour cet audit.

En octobre 2024, le cœur Saturn de MiSTer a été annoncé comme réussissant l'ensemble des tests SCSP développés par Celeriyacon, alors que Mednafen échouait encore à un contrôle lors des comparaisons précédentes.&#x20;

[image](https://www.google.com/s2/favicons?domain=https://www.segasaturnshiro.com\&sz=32)

SEGA SATURN, SHIRO!+1



Sources pertinentes :

| Source                                                                                                                | Utilité                                      |
| --------------------------------------------------------------------------------------------------------------------- | -------------------------------------------- |
| [MiSTer — SCSP RTL](https://github.com/MiSTer-devel/Saturn_MiSTer/tree/master/rtl/Saturn/SCSP?utm_source=chatgpt.com) | Implémentation matérielle FPGA               |
| [Discussion technique SCSP DSP](https://github.com/MiSTer-devel/Saturn_MiSTer/issues/230?utm_source=chatgpt.com)      | Défauts du DSP et tests matériels            |
| [Celeriyacon — scspadpcm](https://github.com/celeriyacon/scspadpcm?utm_source=chatgpt.com)                            | Utilisation intensive du DSP et des 32 slots |
| [Celeriyacon — croNSF](https://github.com/celeriyacon/cronsf?utm_source=chatgpt.com)                                  | Calculs DSP et synchronisation               |
| [Yabause — tests matériels](https://github.com/Yabause/yabause/tree/master/yabauseut?utm_source=chatgpt.com)          | Contrôles de fonctionnement Saturn           |

Le SCSP est suffisamment complexe pour que ces références soient plus intéressantes qu'une simple comparaison entre émulateurs logiciels.

## **19. Orientation des trois moteurs existants**

| Fonction                   | Legacy  | Pipeline   | SCSP2         |
| -------------------------- | ------- | ---------- | ------------- |
| PCM                        | Oui     | Oui        | Oui           |
| Enveloppes                 | Oui     | Oui        | Oui           |
| LFO                        | Oui     | Oui        | Oui           |
| DSP fonctionnel            | Non     | Oui        | Non           |
| Modulation FM              | Limitée | Présente   | Limitée       |
| Génération par échantillon | Non     | Oui        | Partiellement |
| Multithread                | Non     | Non        | Oui           |
| Fidélité potentielle       | Limitée | Supérieure | Limitée       |

Le moteur Pipeline constitue le meilleur candidat **parmi les trois moteurs actuels** pour obtenir une émulation complète. Il ne faut toutefois pas le considérer comme matériellement exact en l'état.

À terme, trois implémentations concurrentes d'une même puce ne sont pas souhaitables. Il serait préférable de disposer d'un seul cœur matériel correctement émulé, avec plusieurs modes d'exécution :

```
SCSP
├── Générateur PCM/FM fidèle
├── Registres matériels communs
├── Timers
├── DMA
├── MIDI
├── Interruptions
└── DSP
    ├── Interpréteur
    ├── Dynarec x86
    └── Dynarec x64
```

Mais conserver les trois moteurs pendant la transition, afin de disposer de références de comparaison et de ne pas perdre de compatibilité.

## **20. Ordre des corrections**

| Priorité | Travail                                                |
| -------- | ------------------------------------------------------ |
| 1        | Mesures initiales des trois moteurs                    |
| 2        | Renommage et découpage sans modification algorithmique |
| 3        | Correction du blocage multithread                      |
| 4        | Correction des masques d'interruptions                 |
| 5        | Correction de la direction DMA                         |
| 6        | Correction des niveaux audio nuls                      |
| 7        | Correction du panoramique                              |
| 8        | Correction des interruptions MIDI                      |
| 9        | Vérification des timers et de leur synchronisation     |
| 10       | Correction des accès aux registres DSP                 |
| 11       | Séparation CDDA/MPEG et sortie audio                   |
| 12       | Optimisation de l'interpréteur DSP                     |
| 13       | Optimisation du générateur PCM/FM                      |
| 14       | Implémentation du dynarec DSP x64 et x86               |
| 15       | Validation finale et nettoyage                         |

## **21. Ce qui ne doit surtout pas être fait**

- Copier les algorithmes DSP de l'AICA dans le SCSP.
- Supprimer les états persistants du pipeline DSP.
- Supprimer les anciens moteurs avant d'avoir un remplacement validé.
- Réécrire le M68000 pendant cet audit.
- Modifier le scheduler général Saturn sans nécessité démontrée.
- Utiliser les FPS comme unique preuve de fidélité.
- Créer des dizaines de fichiers de tests permanents.
- Conserver des optimisations sans bénéfice mesurable.

## **22. Conclusion provisoire**

Les corrections les mieux établies sont désormais :

- **DMA inversé dans SCSP2**, confirmé par Sega et Mednafen.
- **Niveaux audio nuls incorrects**, démontrables directement.
- **Panoramique incorrect**, confirmé par les tables Sega.
- **Masques d'interruptions incorrects**, démontrables directement.
- **Risque d'interblocage du thread SCSP2**, identifié dans le code.
- **Génération sonore dépendante du tampon hôte**, incompatible avec une progression matérielle déterministe.
- **Interruptions MIDI incomplètes**, confirmées par la documentation.

Il reste néanmoins à approfondir le générateur FM, les enveloppes, les boucles PCM, la pile sonore de modulation, les états sauvegardés et les détails du futur dynarec. Je n'ai pas encore suffisamment vérifié ces parties pour fournir des remplacements de code définitifs.

**L'audit SCSP n'est pas encore terminé.**

## Complément utilisateur 2 — 5 décembre 2026

## **23. Générateur PCM/FM : nouvelles anomalies confirmées dans le moteur Pipeline**

L'examen de `Op1()` à `Op7()` montre que le moteur Pipeline, malgré son raccordement au DSP, reste lui-même incomplet.

Plusieurs registres sont correctement décodés lors des écritures, mais ne sont pas exploités par les algorithmes de génération sonore.

| Registre    | Fonction                                  | État du moteur Pipeline                |
| ----------- | ----------------------------------------- | -------------------------------------- |
| SSCTL       | Sélection de la source sonore             | Non exploité dans `Op3()`              |
| SBCTL       | Transformation des bits du signal         | Non exploitée                          |
| SDIR        | Sortie sonore directe                     | Non exploitée dans `Op5()`             |
| STWINH      | Inhibition d'écriture dans la pile sonore | Non exploitée dans `Op7()`             |
| EGHOLD      | Maintien de l'enveloppe                   | Non exploité dans `Op4()`              |
| LPSLNK      | Liaison entre boucle et enveloppe         | Non exploitée                          |
| LFORE       | Réinitialisation du LFO                   | Décodé, mais non exploité dans `Op1()` |
| MDL         | Profondeur de modulation                  | Partiellement implémentée              |
| MDXSL/MDYSL | Sources de modulation                     | Sélection incorrectement limitée       |

Cela confirme qu'il ne suffit pas d'optimiser ce moteur : certaines fonctionnalités matérielles doivent d'abord être complétées.

### **23.1. ALFO et PLFO actifs lorsque leur profondeur est nulle**

**Fichier :** `SaturnScsp.cs`, méthodes `Op1()` et `Op5()`.

Dans `Op1()` :

```
plfoShifted = (plfoVal << slot.Regs.Plfos) >> 2;
```

Lorsque PLFOS vaut zéro, le résultat peut être différent de zéro. La modulation de fréquence reste donc active.

Même problème pour l'amplitude dans `Op5()` :

```
lfoAdd =
    ((alfoVal + 1) >> (7 - slot.Regs.Alfos)) << 1;
```

ALFOS=0 peut encore produire une atténuation.

Correction minimale :

```
plfoShifted = slot.Regs.Plfos == 0
    ? 0
    : (plfoVal << slot.Regs.Plfos) >> 2;
```

Et :

```
lfoAdd = slot.Regs.Alfos == 0
    ? 0
    : ((alfoVal + 1) >>
        (7 - slot.Regs.Alfos)) << 1;
```

Cette correction garantit que les profondeurs nulles désactivent effectivement leur modulation respective.

Elle ne démontre pas que les sept autres profondeurs sont correctement modélisées. Le calcul actuel de la modulation de fréquence devra être comparé aux tables matérielles.

**Ne pas arrêter la progression de la phase LFO lorsque les profondeurs sont nulles.** Une activation ultérieure doit pouvoir retrouver la phase correcte.

### **23.2. Attaque pouvant déborder sous zéro**

Dans `Op4()` :

```
slot.State.Attenuation = (ushort)(
    slot.State.Attenuation -
    ((slot.State.Attenuation >> attackRate) + 1));
```

Si l'atténuation vaut déjà zéro lorsque cette opération est exécutée, le résultat devient 65535 après conversion en `ushort`.

Le code ne détecte ensuite que l'égalité à zéro.

Protéger explicitement la soustraction :

```
int attenuation = slot.State.Attenuation;

int decrement =
    (attenuation >> attackRate) + 1;

slot.State.Attenuation = (ushort)
    Math.Max(0, attenuation - decrement);

if (slot.State.Attenuation == 0)
{
    ChangeEnvelopeState(
        slot,
        EnvelopeState.Decay1);
}
```

Cette protection ne modifie pas les valeurs normales de l'attaque. Elle évite un débordement arithmétique.

Le traitement d'EGHOLD et de LPSLNK devra toutefois être intégré avant de considérer les transitions d'enveloppe comme complètes.

### **23.3. Perte de la moitié de la pile de modulation**

Le tableau contient bien 64 entrées :

```
private readonly ushort[] _soundStack =
    new ushort[64];
```

Mais la sélection d'une source de modulation est effectuée ainsi :

```
private int GetSlot(Slot slot, int mdsl)
{
    return (mdsl + slot.State.Num) & 0x1f;
}
```

Le masque `0x1F` limite les lectures aux 32 premières entrées, alors que MDXSL et MDYSL contiennent six bits.

Conséquence : les sélections séparées de 32 positions sont systématiquement confondues.

Il faut reconstruire le fonctionnement de la pile circulaire de 64 entrées, avec la bonne position d'écriture et le délai matériel de modulation.

**Ne pas simplement remplacer&#x20;**`0x1F`**&#x20;par&#x20;**`0x3F` : `Op7()` utilise actuellement une représentation particulière des deux générations de 32 slots. Changer uniquement le masque pourrait sélectionner des valeurs provenant du mauvais instant.

Cette correction nécessite une adaptation coordonnée de `GetSlot()`, `Op2()` et `Op7()`.

### **23.4. Pile de modulation : fonctionnement de référence**

Le code Mednafen, issu de travaux de rétro-ingénierie, utilise une pile circulaire de 64 entrées, un compteur global de slots et un délai d'écriture de quatre slots.

Le moteur RML utilise deux groupes de 32 entrées et ne reproduit pas ce mécanisme.

Pour corriger correctement la modulation, il faut introduire dans l'état du générateur Pipeline :

```
private uint _globalSlotCounter;

private readonly ushort[] _soundStack =
    new ushort[64];

private readonly ushort[] _soundStackDelay =
    new ushort[4];
```

La sélection des deux sources devient :

```
int x = unchecked((short)_soundStack[
    (_globalSlotCounter + (uint)slot.Regs.Mdxsl)
    & 0x3F]);

int y = unchecked((short)_soundStack[
    (_globalSlotCounter + (uint)slot.Regs.Mdysl)
    & 0x3F]);
```

Le calcul issu de Mednafen est :

```
int modulation = 0;

if (slot.Regs.Mdl > 4)
{
    modulation =
        ((x + y) << 6)
        >> (16 - slot.Regs.Mdl);

    modulation &= ~1;
}
```

Attention : ce résultat contient une composante fractionnaire destinée à l'interpolation. Il ne faut pas l'ajouter directement à `SampleOffset`.

L'écriture dans la pile suit le principe suivant :

```
uint delayedSlot = _globalSlotCounter - 4;

if (_slots[delayedSlot & 0x1F].Regs.Si == 0)
{
    _soundStack[delayedSlot & 0x3F] =
        _soundStackDelay[3];
}

_soundStackDelay[3] = _soundStackDelay[2];
_soundStackDelay[2] = _soundStackDelay[1];
_soundStackDelay[1] = _soundStackDelay[0];

_soundStackDelay[0] =
    unchecked((ushort)sample);

_globalSlotCounter++;
```

Ce code correspond au fonctionnement de référence de Mednafen. Son intégration doit remplacer la représentation actuelle de la pile, et non se superposer aux opérations existantes de `Op7()`.

Conserver l'ordre des slots et vérifier notamment la transition du slot 31 vers le slot 0.

### **23.5. Interpolation PCM absente du moteur Pipeline**

Dans `Op3()` :

```
if (slot.Regs.Pcm8b == 0)
    slot.State.Wave =
        (ushort)SoundCpuReadWord(addr & ~1u);
else
    slot.State.Wave =
        (ushort)(SoundCpuReadByte(addr) << 8);

slot.State.Output = (short)slot.State.Wave;
```

Un seul échantillon PCM est lu. Aucune interpolation n'est effectuée.

Mednafen utilise une interpolation linéaire avec une fraction sur six bits, intégrant la modulation FM.

L'opération finale est :

```
private static short Interpolate(
    short sample0,
    short sample1,
    int fraction)
{
    return (short)(
        (sample0 * (64 - fraction)
        + sample1 * fraction) >> 6);
}
```

Cependant, le calcul des adresses des deux échantillons est lui-même lié :

- Au sens de lecture.
- Au mode de boucle.
- À la phase du slot.
- À la modulation FM.
- Au comportement particulier du passage entre deux slots.

Il ne faut donc pas simplement lire `addr` et `addr + 2` dans tous les cas.

**Cette correction doit être réalisée conjointement avec celle de la modulation et de l'avancement des adresses.**

Source : [Mednafen — RunSample()](https://github.com/OpenEmu/Mednafen-Core/blob/master/mednafen/ss/scsp.inc?utm_source=chatgpt.com).

### **23.6. SDIR, EGHOLD et STWINH**

Les trois bits sont déjà décodés dans `SlotRegs` :

```
Sd
Hold
Si
```

Ils doivent désormais être effectivement utilisés.

Dans le traitement du volume, le principe confirmé par Mednafen est :

```
if (slot.Regs.Sd != 0)
{
    return rawSample;
}

int attenuation =
    slot.State.Envelope == EnvelopeState.Attack
    && slot.Regs.Hold != 0
        ? 0
        : slot.State.Attenuation;

attenuation += slot.Regs.Tl << 2;
attenuation += amplitudeLfo;

attenuation = Math.Min(attenuation, 0x3FF);
```

L'application du volume doit utiliser ensuite les caractéristiques du SCSP, détaillées au point suivant.

STWINH doit inhiber l'écriture correspondante dans la pile sonore, comme indiqué au point 23.4.

Ne pas arrêter les enveloppes ou la phase du canal lorsque SDIR est actif : ce bit agit sur le traitement du signal, pas nécessairement sur l'évolution de tous les états internes.

### **23.7. Calcul d'atténuation incorrect**

Dans `ApplyVolume()`, le coefficient est calculé ainsi :

```
attClipped &= 0x3f;
attClipped ^= 0x7f;
attClipped += 1;
```

Mednafen utilise :

```
(vlevel & 0x3F) ^ 0x7F
```

Sans addition supplémentaire.

De plus, RML ne sature pas explicitement l'atténuation totale sur dix bits avant le calcul.

Proposition fondée sur Mednafen :

```
private static short ApplyVolume(
    int totalLevel,
    int envelopeAttenuation,
    short sample)
{
    int attenuation = Math.Clamp(
        (totalLevel << 2) + envelopeAttenuation,
        0,
        0x3FF);

    int coefficient =
        (attenuation & 0x3F) ^ 0x7F;

    return (short)(
        (sample * coefficient)
        >> ((attenuation >> 6) + 7));
}
```

Cette modification doit être comparée aux résultats matériels disponibles : l'écart de coefficient d'une unité est démontré entre les deux implémentations, mais la conformité bit à bit de cette formule ne découle pas du seul manuel.

## **24. Générateur de bruit**

Le moteur Pipeline possède des tables de bruit utilisées par le LFO, mais ne dispose pas d'une véritable génération de bruit sélectionnée par SSCTL.

Mednafen utilise un LFSR de 17 bits :

```
private uint _noiseLfsr = 1;

private void ClockNoise()
{
    _noiseLfsr =
        (_noiseLfsr >> 1)
        | (((_noiseLfsr >> 5) ^ _noiseLfsr)
            & 1u) << 16;
}
```

La source sonore est obtenue à partir de :

```
short noiseSample =
    unchecked((short)(_noiseLfsr << 8));
```

Le LFSR avance à chaque slot, entre la récupération du signal et le calcul ALFO, dans l'implémentation Mednafen.

Il faut conserver :

- Une phase commune du générateur.
- La progression entre les slots.
- L'état lors des sauvegardes.
- L'ordre entre PCM, bruit et LFO.

Ne pas utiliser `Random.Next()` pour remplacer ce générateur matériel.

La séquence et la phase doivent être validées à partir des travaux de rétro-ingénierie, indépendamment des tables de bruit approximatives de Yabause.

## **25. Timers : fonctionnement plus précis trouvé dans Mednafen**

Mednafen distingue explicitement le compteur 8 bits, le prédiviseur et une valeur de rechargement différée.

Cela résout une faiblesse importante de la représentation actuelle de RML.

### **État proposé**

```
private struct Timer
{
    internal int Control;
    internal byte Counter;
    internal int Reload;
}
```

Lors de l'écriture du compteur :

```
timer.Reload = value & 0xFF;
```

Lors de l'échéance du prédiviseur :

```
private void StepTimer(
    ref Timer timer,
    uint sampleCounter,
    int interrupt)
{
    uint mask =
        (1u << timer.Control) - 1;

    if ((sampleCounter & mask) != 0)
        return;

    if (timer.Reload >= 0)
    {
        timer.Counter =
            (byte)timer.Reload;

        timer.Reload = -1;
    }
    else
    {
        timer.Counter = unchecked(
            (byte)(timer.Counter + 1));
    }

    if (timer.Counter == 0xFF)
    {
        SoundInterrupt(interrupt);
        MainInterrupt(interrupt);
    }
}
```

Cette représentation permet de distinguer correctement le déclenchement à `0xFF` du retour à zéro.

Il faudra adapter la planification du M68000 en conséquence, sans perdre les échéances intermédiaires.

La référence Mednafen fournit ici une implémentation beaucoup plus intéressante que la soustraction systématique de `0xFF00` héritée de Yabause. Elle reste à confronter aux tests matériels Saturn.

## **26. MIDI : correction des interruptions**

Mednafen confirme que les bits d'interruption sont retirés lorsque le FIFO d'entrée devient vide ou lorsque le FIFO de sortie reçoit une donnée.

Dans `ReadMidiInput()` et `ReadScsp2MidiInput()`, lorsque le dernier octet est consommé :

```
if (_midiInputCount == 0)
{
    _midiFlags |= MidiInputEmpty;

    _soundInterruptPending &= ~0x008;
    _mainInterruptPending &= ~0x008;

    RecalculateSoundInterrupt();
    RecalculateMainInterrupt();
}
```

Dans `SendMidiOutput()`, après acceptation d'un octet :

```
_soundInterruptPending &= ~0x200;
_mainInterruptPending &= ~0x200;

RecalculateSoundInterrupt();
RecalculateMainInterrupt();
```

Pour `RecalculateMainInterrupt()`, le raccordement actuel avec la Saturn devra être vérifié : `SendMainInterrupt` est un callback sans paramètre, et ne permet pas directement d'exprimer la désactivation d'un signal.

Ne pas inventer un acquittement côté SCU.

## **27. Niveau maître MVOL**

Le moteur Pipeline utilise :

```
int mvolShift = 0xF - mvol;

outL = (short)Math.Clamp(
    left >> mvolShift,
    short.MinValue,
    short.MaxValue);
```

Cette formule applique un décalage d'un bit par niveau, soit approximativement 6 dB.

Elle ne garantit pas non plus un silence absolu pour MVOL=0.

Il faut utiliser une table de coefficients reproduisant la courbe matérielle du SCSP.

Ne pas réutiliser automatiquement la table du Yamaha AICA : les caractéristiques et les arrondis doivent être vérifiés spécifiquement pour le SCSP.

## **28. Réévaluation des moteurs existants**

Après examen plus approfondi, je révise ma conclusion précédente concernant le moteur Pipeline.

Il est le seul à exécuter effectivement le DSP dans son chemin audio, mais il lui manque trop de fonctionnalités matérielles pour constituer une référence fiable.

| Fonction                      | Pipeline actuel           |
| ----------------------------- | ------------------------- |
| DSP programmable              | Présent                   |
| Interpolation PCM             | Absente                   |
| Générateur de bruit           | Incomplet                 |
| Pile de modulation 64 entrées | Incorrecte                |
| STWINH                        | Ignoré                    |
| SDIR                          | Ignoré                    |
| EGHOLD                        | Ignoré                    |
| LPSLNK                        | Ignoré                    |
| Profondeur LFO nulle          | Incorrecte                |
| Panoramique                   | Incorrect                 |
| Volume maître                 | Incorrect ou approximatif |
| Timers                        | Approximatifs             |
| Priorité des interruptions    | À corriger                |

**Il serait probablement plus pertinent de porter fidèlement le générateur sonore de Mednafen que de corriger progressivement toutes les approximations du moteur Pipeline de Yabause.**

Cela permettrait également d'obtenir une architecture cohérente avec l'interpréteur DSP actuel, déjà largement issu de Mednafen.

Les anciens moteurs devront rester disponibles pendant cette transition. Leur suppression ne devra intervenir qu'après validation du nouveau moteur, notamment sur les tests matériels disponibles.

## **29. Dynarec DSP : ordre recommandé**

Le dynarec reste pertinent, mais il faut le développer sur un interpréteur stabilisé.

| Étape | Travail                                              |
| ----- | ---------------------------------------------------- |
| 1     | Valider le pipeline DSP existant                     |
| 2     | Introduire le prédécodage                            |
| 3     | Supprimer les indirections inutiles                  |
| 4     | Définir les états DSP persistants                    |
| 5     | Créer le backend x64                                 |
| 6     | Créer le backend x86                                 |
| 7     | Intégrer les conversions natives                     |
| 8     | Valider chaque moteur par comparaison différentielle |
| 9     | Optimiser le code machine généré                     |

Les états `NeedRead`, `NeedWrite`, `IoAddr`, `MrdValue` et `WriteData` devront notamment être préservés exactement.

Le moteur AICA peut servir de référence pour l'émission x86/x64 et les protections mémoire, mais pas pour les opérations DSP elles-mêmes.

## **Conclusion complémentaire**

Le problème principal du SCSP n'est finalement pas sa vitesse, mais **l'existence de trois moteurs dont aucun ne représente intégralement le matériel**.

Ma recommandation est donc désormais de privilégier :

- Un cœur matériel complet fondé sur les travaux de rétro-ingénierie de Mednafen, confronté à la documentation Sega et aux tests matériels.
- Un interpréteur DSP optimisé.
- Des dynarecs DSP x86 et x64.
- La conservation temporaire des trois anciens moteurs pour comparaison.

Les extraits de code proposés reposent sur l'analyse statique et les sources consultées. Je n'ai pas compilé ces propositions, ni établi une validation matérielle exhaustive des enveloppes, de la modulation ou des arrondis.

Il serait prématuré de demander une réécriture immédiate de l'ensemble du SCSP sans disposer d'une référence fonctionnelle et d'un protocole de comparaison précis.

## Exécution du complément — point 3

Avant : DSP8 synchrone réussi, multithread bloqué au-delà de 2 s (échec du contrôle, thread et tâche arrêtés/attendus dans finally). Après remplacement exact de l’appel direct aligné : 2/2 réussis ; écritures successives des octets AB/CD à 780/781 relues ABCD. Durées du contrôle après : 142 ms (synchrone, initialisation comprise), 10 ms (multithread). Il ne s’agit pas d’un benchmark CPU. Journaux `artifacts/scsp-thread-before.log`, `artifacts/scsp-thread-after.log`. Aucune autre logique DSP modifiée.


### Point 4 — masques IRQ

Avant : 2/4 réussis ; activer 40 avec pending 20 fabriquait pending 60 pour sound et main. Après correction exacte des deux conditions : 4/4 réussis ; pending 20 conservé, callback main uniquement lorsque sa source 20 est activée. Priorité générale et acquittement non modifiés à cette étape. Journaux `artifacts/scsp-irq-mask-before.log`, `artifacts/scsp-irq-mask-after.log`.


### Suppression des en-têtes demandée

En-têtes Copyright/Translated from/SPDX retirés de 47 fichiers SCSP. Aucun algorithme ni commentaire technique interne modifié ; aucune compilation supplémentaire pour ce retrait de commentaires.


### Point 5 — DMA

Avant : 0/4 scénarios DDIR/DGATE réussis. Après la seule inversion DDIR : les quatre premières vérifications RAM/registre passent, mais 0/4 scénarios complets à cause de DEXE resté à 1. Cause : WriteScsp2CommonWord sauvegardait le mot de commande après le finally DMA qui avait déjà effacé DEXE. Sauvegarde déplacée avant l’exécution, sans changer direction/bornes/timing ailleurs. Après : 4/4 réussis, destination et source vérifiées, DEXE=0, pending main/sound DMA=10 et un callback main. Journaux `artifacts/scsp-dma-before.log`, `artifacts/scsp-dma-after-direction.log`, `artifacts/scsp-dma-after.log`.


### Point 6 — niveaux audio nuls

GetSdlShift remplacé par le helper prescrit ApplySendLevel, utilisé dans les trois routes DISDL, IMXL et EFSDL. Avant : entrées externes −32768/−1 et EFSDL=0 donnaient −2/−2 en sortie, échec du contrôle de silence. Après : 0/0 exact. Cinq contrôles supplémentaires couvrent les signes et valeurs extrêmes sur les huit niveaux ; les niveaux non nuls conservent leurs décalages. Six contrôles fonctionnels réussis.

Coût Pipeline dans ce scénario fixe (µs/échantillon, min / moyenne / max) :

| Build | Avant | Après | Écart du temps moyen observé |
| --- | ---: | ---: | ---: |
| Debug | 25,648218 / 29,812285 / 34,004932 | 20,566260 / 21,590720 / 23,556396 | −27,58 % |
| Release | 1,471973 / 1,680544 / 2,092810 | 1,463367 / 1,533208 / 1,643701 | −8,77 % |

Même banc et paramètres avant/après, chauffe 1 s et cinq fenêtres de 8 192 appels. Mesures non alternées : écarts observés, pas preuve d’une optimisation reproductible ; il s’agit d’abord d’une correction matérielle. Le changement de PCM est attendu et vérifié par le contrôle fonctionnel. Pas de mesure FPS ou d’autre machine. Journaux `artifacts/scsp-send-before-Debug.log`, `artifacts/scsp-send-before-Release.log`, `artifacts/scsp-send-after-Debug.log`, `artifacts/scsp-send-after-Release.log`. Source de mesure temporaire supprimée ; aucun test antérieur relancé sans rapport avec ce chemin.


### Point 7 — vérification préalable du panoramique, sans modification

Références consultées le 5 décembre 2026 :

- [Manuel Sega ST-077-R2-052594](https://antime.kapsi.fi/sega/files/ST-077-R2-052594.pdf).
- [Mednafen, SDL_PAN_ToVolume](https://github.com/OpenEmu/Mednafen-Core/blob/master/mednafen/ss/scsp.inc) : la branche impaire réduit le coefficient de son quart (facteur 3/4), puis le niveau 15 est explicitement nul. Cela ne correspond pas au facteur 23170/32768 proposé dans le complément.
- [SCSP RTL MiSTer](https://github.com/MiSTer-devel/Saturn_MiSTer/blob/master/rtl/Saturn/SCSP/SCSP.sv) consulté ; cette seule lecture ne confirme pas le coefficient Q15 proposé.

La différence est numérique et concerne aussi les arrondis : aucune équivalence matérielle bit à bit n’est établie. Le complément demande de confronter ce coefficient aux mesures ou à une implémentation vérifiée ; il ne suffit donc pas d’appliquer aveuglément une courbe nominale en décibels. Aucun changement de GetPanning à cette étape, aucune substitution arbitraire par 3/4. Choix demandé à l’utilisateur : attendre confirmation matérielle ou appliquer explicitement la proposition Q15 avec sa réserve. Le point 7 reste non coché ; aucun point ultérieur n’est anticipé.

### État courant du complément

Points 3 à 6 réalisés et contrôlés dans l’ordre ; suppression des 47 en-têtes effectuée à la demande explicite intermédiaire. Les contrôles permanents utiles sont regroupés dans un seul ScspHardwareTests.cs : 2 cas de DSP8/thread, 4 de masques IRQ, 4 de DMA, 5 de niveaux audio et 1 de silence effectif. Chacun a été exécuté sur son chemin concerné ; aucune campagne générale ni benchmark Saturn relancé. Les journaux avant/après sont conservés. Aucun commit supplémentaire créé.


### Décision utilisateur — point 7

Le 5 décembre 2026, l’utilisateur choisit explicitement « Attendre la confirmation matérielle ». Le panoramique reste inchangé ; ni la proposition Q15 ni une substitution par le facteur Mednafen ne sont appliquées. Point 7 non coché, point 8 et suivants non commencés, conformément à l’ordre demandé.


### Point 7 — résultat de la recherche matérielle / FPGA

Recherche limitée au panoramique, sans modification de production, compilation, nouveau test ou benchmark. Ne pas confondre les trois niveaux de preuve suivants.

1. **Documentation Sega nominale** : [Sound Driver Implementation Manual, ST-241-042795, §7.2, p. 52 (PDF p. 55)](https://antime.kapsi.fi/sega/files/ST-241-042795.pdf#page=55) donne les niveaux en décibels et le silence aux extrémités. Elle ne décrit pas les opérations entières ou les arrondis internes ; ces valeurs ne prouvent pas le coefficient Q15.
2. **RTL MiSTer effectivement consulté** : révision `964714a0655ca10321c735da2dfb7d828d9966e0`, fichier [SCSP_pkg.sv, lignes 582–594](https://github.com/MiSTer-devel/Saturn_MiSTer/blob/964714a0655ca10321c735da2dfb7d828d9966e0/rtl/Saturn/SCSP/SCSP_pkg.sv#L582). PanLCalc/PanRCalc commencent par un décalage arithmétique signé du signal de `PAN[3:1]` bits ; pour les positions impaires, le canal atténué soustrait ensuite son propre décalage arithmétique de deux bits. Autrement dit, `t - (t >> 2)`, et non une multiplication par 23170/32768. Le bit de direction choisit le canal concerné. Dans [SCSP.sv](https://github.com/MiSTer-devel/Saturn_MiSTer/blob/964714a0655ca10321c735da2dfb7d828d9966e0/rtl/Saturn/SCSP/SCSP.sv#L958), les deux chemins direct (958–969) et effet (1239–1260) utilisent ces fonctions après LevelCalc. Il ne suffit donc pas d’avoir examiné le fichier principal sans le package.
3. **Mesures sur une Saturn** : aucune table publique de couples entrée/sortie, couvrant les deux signes, les petits échantillons, les positions impaires et la position F, n’a été retrouvée dans les références examinées. Cette absence de résultat dans la recherche ne signifie pas que de telles mesures n’existent pas.

**Corroboration logicielle, pas mesure matérielle :** [Ymir, révision d9d9da24336c5426de361208f1b042af20b1ac7a, SCSP::AddOutput](https://github.com/ymir-emu/Ymir/blob/d9d9da24336c5426de361208f1b042af20b1ac7a/libs/ymir-core/src/ymir/hw/scsp/scsp.cpp#L1072) utilise aussi la soustraction du quart. Mais il conserve 14 bits fractionnaires jusqu’à l’accumulation et traite explicitement la position F comme silence. Le [correctif 54a640f45dee73111d957fcfd18752bb71f96c01](https://github.com/ymir-emu/Ymir/commit/54a640f45dee73111d957fcfd18752bb71f96c01), daté du 16 juin 2025, contient ce calcul. Le dépôt de tests public examiné ne contient pas de test SCSP de panoramique avec résultats matériels chiffrés. Le changelog et les résultats généraux de tests SCSP ne suffisent pas à établir la précision de ce cas particulier.

**Réserve importante supplémentaire :** dans les fonctions MiSTer consultées, il n’y a pas de traitement explicite du silence de la position F. Les appelants direct/effet examinés ne l’ajoutent pas non plus. Le RTL ne doit donc pas être copié aveuglément comme oracle matériel complet. La [discussion de tests SCSP #230](https://github.com/MiSTer-devel/Saturn_MiSTer/issues/230) rapporte des essais de ROM Celeriyacon et des captures de résultats, mais les commentaires examinés ne donnent pas les valeurs mesurées de ce panoramique. Les corrections nommées scsptest dans l’historique ne prouvent pas à elles seules que cette fonction a été couverte.

Exemples **calculés à partir des formules**, pas mesurés sur une Saturn ; SDL maximal, signal avant panoramique :

| Entrée | Pan | Proposition Q15 | Fonction MiSTer consultée | Ymir (fraction conservée) |
| ---: | ---: | ---: | ---: | ---: |
| 32767 | 1 | 23169 | 24576 | 24575 |
| -32768 | 1 | -23170 | -24576 | -24576 |
| -1 | 1 | -1 | 0 | -1 |
| 1 | 1 | 0 | 1 | 0 |
| 32767 | F | 0 (branche silence proposée) | 192 | 0 |

Ces exemples montrent pourquoi « facteur 3/4 » ne suffit pas à définir un remplacement exact : l’emplacement des troncatures, le signe et la position F changent les résultats. Ils ne constituent pas une nouvelle spécification du SCSP.

**Décision conservée :** aucune approximation Q15 appliquée, aucune copie automatique du RTL ou de Ymir. La confirmation encore nécessaire est un relevé matériel numérique (ou le code et les données attendues d’un test vérifié sur Saturn) distinguant ces cas. Point 7 non coché ; aucun travail des points 8 et suivants.


### Point 7 — vérification ciblée de la couverture des tests matériels

- Référence locale examinée : `artifacts/References/Machines/Sega/Saturn/Yabause/yabauseut/src/scsp.c`, fonction `scsp_slot_test`, lignes 157–175. Les contrôles directs de panoramique/send level restent un emplacement annoncé en commentaire, sans cas de test numérique correspondant. Les noms d’autres tests ne prouvent donc pas que ces coefficients ont été mesurés. Pas de compilation/exécution de ces tests non pertinents.
- [Capture publique scsptest, publiée le 17 août 2024](https://github.com/MiSTer-devel/Saturn_MiSTer/issues/230#issuecomment-2294971843), effectivement affichée et examinée : version affichée « scsptest Aug 12 2024 ». On voit des PASS pour les registres/piles/mémoires DSP, timers, Basic PCM Playback, Noise Playback, Zero Playback, FM Test 0/1 et des opérations DSP. Aucun résultat visible de panoramique avec amplitude d’entrée et amplitude de sortie chiffrées. Cela ne permet pas de trancher le coefficient ou les arrondis du mixeur ; aucune conclusion n’est tirée sur d’éventuels contrôles non montrés.
- La copie temporaire de l’image a été supprimée dans finally après affichage. Seuls son lien source et l’analyse de couverture sont conservés.

La recherche a donc écarté deux fausses validations possibles : un emplacement de test non implémenté et une capture de PASS sans valeurs de panoramique. Elle n’apporte toujours pas les mesures de sortie du mixeur qui distingueraient Q15, soustraction sur 16 bits et calcul fractionnaire. L’ordre demeure arrêté au point 7 conformément au choix explicite de l’utilisateur. Aucun coefficient ni fichier de production modifié pendant cette reprise.


### Nouvelle instruction utilisateur — point 7

L’utilisateur autorise le coefficient 3/4 de Mednafen comme référence d’implémentation, avec conformité matérielle exacte restant à confirmer. Cette décision remplace l’attente précédente, sans autoriser Q15. Les 32 positions doivent être comparées à Mednafen et mesurées avant/après, puis le travail doit passer au MIDI (point 8). Les gains sont calculés avant multiplication pour respecter les arrondis de SDL_PAN_ToVolume et de RunSample, et non par copie de la soustraction du signal sur 16 bits de MiSTer. Source locale vérifiée : Mednafen/src/ss/scsp.inc, lignes 328–348 et 1666–1673 ; référence logicielle, pas preuve de fidélité au silicium.


### Point 7 — implémentation Mednafen autorisée et validée

MixPan calcule les gains comme SDL_PAN_ToVolume, puis effectue l’accumulation Q14 comme RunSample. Les bits fractionnaires du signal ne sont pas supprimés avant le calcul du panoramique. Niveau 0 et panoramiques F/1F : silence exact sur la route concernée ; sens des canaux conservé. IMXL conserve ApplySendLevel. Cette correction a pour référence Mednafen ; **la conformité matérielle exacte reste à confirmer**. Ni Q15 théorique ni arrondis de MiSTer copiés.

Contrôles nouveaux : 32 positions × 8 niveaux × 7 valeurs signées et limites pour le helper ; 32 positions × 8 niveaux × 4 valeurs × 2 entrées externes pour le chemin public GenerateSample. Soit 3 840 comparaisons par build, toutes réussies. Le contrôle préexistant de silence négatif est aussi réussi. Debug et Release : neuf cas fonctionnels réussis, plus un cas de mesure temporaire. Pas de nouvelle suite de tests permanente : le fichier SCSP existant est complété.

Mesures Pipeline, deux entrées externes −20003/12345, EFSDL=7, EFPAN=5/21, MVOL=15 ; chauffe 1 s et cinq fenêtres de 8 192 appels. µs/échantillon (min / moyen / max) :

| Build | Avant | Après | Écart du temps moyen observé |
| --- | ---: | ---: | ---: |
| Debug | 20,534460 / 24,043787 / 28,509521 | 28,266895 / 28,930659 / 29,699927 | +20,33 % |
| Release | 1,389404 / 1,522043 / 1,584399 | 1,488647 / 1,715032 / 2,258496 | +12,68 % |

Ces hausses brutes sont conservées et ne sont pas masquées par la réussite fonctionnelle. Passages non alternés : ni gain ni régression causale démontrés ; aucune optimisation supplémentaire anticipée pour corriger une mesure isolée. C’est une correction fonctionnelle, pas une optimisation revendiquée. Le PCM passe de 11719/−19618 à **8594/−17689**, résultat attendu selon les gains Mednafen.

Journaux `artifacts/scsp-pan-before-Debug.log`, `artifacts/scsp-pan-before-Release.log`, `artifacts/scsp-pan-after-Debug.log`, `artifacts/scsp-pan-after-Release.log`. Source temporaire supprimée. Le point 7 est validé selon la nouvelle instruction utilisateur ; le point suivant est le MIDI.


### Précisions MIDI avant modification

Manuel Sega ST-077-R2, p. 90 et 98 : MIDI-IN est retirée quand le FIFO devient vide ; MIDI-OUT quand une donnée est acceptée. Source Mednafen MIDI_ReadInput/MIDI_WriteOutput corroborante. Les quatre octets et la politique de rejet actuels sont conservés.

La référence de priorité reste réservée : Mednafen RecalcSoundInt sélectionne un niveau maximal ; le RTL MiSTer consulté contient un encodeur par source. Le manuel consulté établit les codes SCILV mais ne tranche pas ce désaccord d’arbitrage. Le présent correctif MIDI ne choisit pas une nouvelle politique générale : il réutilise CheckSoundInterrupts pour les sources restantes et retire le niveau si aucune ne reste. Cette réserve n’empêche pas de corriger les effacements MIDI documentés.

Raccordement main vérifié : SaturnMachine raccorde SendMainInterrupt à SCU.SendSoundRequest ; ce dernier appelle SendInterrupt et CheckInterruptDma(5). Un nouvel appel lors d’une désactivation pourrait donc déclencher une DMA supplémentaire. L’effacement retire uniquement le pending SCSP et ne touche ni au latch ni à l’acquittement SCU. Aucune API de désactivation n’est inventée.


### Point 8 — MIDI réalisé

Corrections : à la dernière consommation MIDI_IN dans les deux lecteurs, effacement des bits 008 main/sound ; à l’acceptation d’un octet MIDI_OUT, effacement des bits 200 main/sound. ClearMidiInterrupt réévalue uniquement les sources restantes par l’arbitrage existant, ou retire le niveau M68000 si aucune n’est activée. Reset retire aussi ce niveau. Aucun changement de CPU, aucune nouvelle politique de priorité globale, aucune réécriture des FIFO, de leur capacité ou de MIOVF.

La méthode globale RecalculateSoundInterrupt proposée au §16 n’est pas généralisée : sa priorité maximale reste une question matérielle distincte, comme indiqué avant intervention. Le correctif MIDI fonctionne sans décider cette question. Aucun état de sauvegarde SCSP existant n’a été trouvé dans le dossier ; aucun mécanisme de sérialisation nouveau n’a été inventé.

Résultats Debug des neuf scénarios MIDI, sur Legacy, Pipeline et Scsp2 sans threads :

| Contrôle | Avant | Après |
| --- | ---: | ---: |
| Dernier octet MIDI_IN, avec/sans autre pending | 0/6 | 6/6 |
| Acceptation MIDI_OUT, FIFO input/output, rejet du cinquième, reset | 0/3 | 3/3 |

Le niveau CPU observé passe de 5 à 0 après vidage, ou à 2 si une source logicielle reste ; MIDI_OUT passe de 4 à 0 à l’acceptation. Les pending non MIDI sont conservés. Les callbacks main ne sont pas réémis par la désactivation : aucun déclenchement DMA SCU supplémentaire et aucun acquittement SCU inventé. Les octets des deux FIFO restent en ordre, avec quatre octets conservés et cinquième rejeté. Reset laisse pending main/sound et IRQ CPU à zéro.

Journaux `artifacts/scsp-midi-before.log` et `artifacts/scsp-midi-after.log`. Aucun benchmark, aucune campagne générale, aucune répétition des contrôles de panoramique pendant cette étape. Le précalcul demandé est réservé au point 13.


### Point 9 — conception avant modification

Références : Mednafen local `src/ss/scsp.inc` (Reset lignes 169–171, écritures 676–688, RunSample 1415–1446) et §25 du complément. Le compteur commence à 0, Reload=-1 ; la première date de traitement est SampleCounter=0. Une écriture basse programme Reload, appliqué au prochain front de son prédiviseur, sans incrément simultané. Le front qui produit FF lève l’IRQ ; le suivant peut produire 00 sans acquittement implicite. La phase est globale et ne repart pas de zéro à chaque écriture du contrôle.

La référence Mednafen donne un modèle plus précis que le seul seuil nominal du manuel ; sa chronologie de rechargement doit rester distinguée d’une validation exhaustive sur le silicium. Aucun algorithme AICA repris.

Analyse de la tranche nulle : dans l’ancien code, UpdateNewTimer(0) remet un compteur FF00 à zéro et lève déjà l’IRQ. Le défaut d’infinité annoncé dans l’audit n’est donc pas reproduit comme tel ; ce qui est vérifiable est une IRQ possible à la date initiale sans échantillon écoulé et une représentation qui ne distingue pas FF du retour à 00. Le nouveau modèle supprime cette ambiguïté à la source.

SCSP2 : le CPU sonore est cadencé à 256 cycles par échantillon. Une tranche s’arrête à la prochaine frontière d’échantillon, distance strictement positive puisque la fraction reste entre 0 et 255. Cela permet aussi de prendre en compte un registre timer écrit par le M68000 pendant la tranche avant le front suivant. Ce n’est ni une durée artificielle d’un cycle ni une réécriture du scheduler Saturn. Legacy/Pipeline continuent d’appeler UpdateTimers avec leurs nombres d’échantillons existants ; leur granularité globale historique n’est pas déclarée équivalente à celle de SCSP2.


### Point 9 — timers réalisés

Les trois timers ont Counter sur 8 bits, Reload différé et une phase commune. Les écritures hautes seules changent Control sans recharger ; les écritures basses/mots programment Reload. Reset reprend Counter=0, Reload=-1 et SampleCounter=0 de la référence Mednafen. Les bits pending restent latched pendant FF→00 et ne sont pas acquittés par le retour à zéro. Les gardes existantes des pending évitent de réémettre un événement main déjà latched vers le callback SCU ; aucun acquittement SCU ni nouvel arbitrage IRQ introduit.

SCSP2 exécute le M68000 jusqu’à la prochaine frontière d’échantillon (256 cycles), puis traite le pas timer correspondant. Aucun TimerCyclesLeft calculé sur un faux modulo FF00, aucune durée Math.Max(1,...). Le programme STOP/ISR/RTE en RAM observe zéro marqueur et zéro pending avant 512 cycles pour le scénario de rechargement FE ; pending à la frontière 512, puis écriture du marqueur par le CPU au cours de la tranche suivante. Le modèle de rechargement/phase est celui de Mednafen et du §25 ; ces essais logiciels ne sont pas présentés comme une nouvelle mesure sur Saturn physique.

**Fonctionnel : 0/14 avant, 14/14 après en Debug, 14/14 en Release.** Les huit cas de prédiviseur contrôlent chacun les trois timers ; les écritures byte/phase/reset sont contrôlées dans Legacy, Pipeline et Scsp2. Invariance entre 1 000 appels unitaires et un appel de 1 000 échantillons, absence d’IRQ avant la première frontière et livraison au M68000 vérifiées. Journaux `artifacts/scsp-timer-functional-before.log`, `artifacts/scsp-timer-functional-after.log`, `artifacts/scsp-timer-functional-after-Release.log`.

Coût local moyen UpdateTimers, **ns/échantillon émulé**, chauffe 0,5 s par cas puis cinq fenêtres de 131 072 appels :

| Build | Chemin | Lot | Avant | Après | Écart du temps moyen observé |
| --- | --- | ---: | ---: | ---: | ---: |
| Debug | Legacy/Pipeline | 1 | 16.975 | 26.092 | +53.71 % |
| Debug | Legacy/Pipeline | 3 | 5.368 | 17.826 | +232.08 % |
| Debug | SCSP2 | 1 | 13.962 | 23.054 | +65.12 % |
| Debug | SCSP2 | 3 | 4.016 | 17.602 | +338.30 % |
| Release | Legacy/Pipeline | 1 | 2.971 | 4.599 | +54.80 % |
| Release | Legacy/Pipeline | 3 | 1.259 | 2.755 | +118.82 % |
| Release | SCSP2 | 1 | 3.305 | 5.104 | +54.43 % |
| Release | SCSP2 | 3 | 1.073 | 2.614 | +143.62 % |

Hausses conservées explicitement : le nouveau modèle exécute les fronts réels et conserve leur phase, contrairement à l’ancienne addition globale par lot. Ce n’est pas une optimisation revendiquée. Min/max dans les journaux `artifacts/scsp-timer-before-Debug.log`, `artifacts/scsp-timer-before-Release.log`, `artifacts/scsp-timer-after-Debug.log`, `artifacts/scsp-timer-after-Release.log`. Pas de FPS déduit, ni de campagne Saturn/graphique. Le banc temporaire est supprimé ; ses journaux sont conservés.

### Point 10 — accès DSP établis avant modification

Référence vérifiée : Mednafen `src/ss/scsp.inc`, RW, lignes 797–835 : fusion des octets COEF en ordre big-endian, MADRS sur 64 octets (32 mots), MPRO sur 1024 octets. Les tests matériels Yabause `yabauseut/src/scsp.c`, scsp_dsp_register_test, utilisent des mots pour ces trois zones ; les accès longs de l’API représentent deux transactions de 16 bits, pas un bus SCSP de 32 bits. Les octets correspondent au chemin M68000 existant ; aucune nouvelle autorisation d’accès 8 bits au bus principal SH-2 n’est introduite.

Défauts actuels : les octets et les longs Legacy/Pipeline n’écrivent que le tampon fantôme ; ReadLong refuse tous leurs registres DSP ; MADRS supérieur est ignoré en écriture et miroite les seize premiers mots en lecture. Correction limitée aux chemins DSP existants : même fusion que SCSP2, mêmes mots et bornes ; aucune modification du calcul des instructions DSP, des registres communs ou du bus Saturn.

### Résultat du point 10

Contrôle ciblé Debug : **3/9 avant → 9/9 après**. Les trois moteurs restituent les mêmes mots/octet et paires de mots pour COEF (bits bas non câblés masqués), les 32 MADRS distincts et les deux extrémités MPRO. Journaux `artifacts/scsp-dsp-access-before.log` et `artifacts/scsp-dsp-access-after.log`. Aucun benchmark FPS ni modification du DSP exécutant les microprogrammes.

### Point 11 — première correction, progression SCSP2

`ExecuteScspCycles` possède déjà un chemin exact piloté par sampleCount lorsque FrameAccurate est actif. Le mode inactif génère arbitrairement la place hôte disponible, même sans frontière matérielle franchie. Réutiliser le premier chemin sans modifier son tampon, son ordre de publication ni sa politique d’overrun ; le réglage de compatibilité SetFrameAccurate reste appelable. Cette correction ne prétend pas effectuer les déplacements d’intégration encore requis. Contrôle : 512 cycles = deux échantillons, quelle que soit la place hôte ; la publication peut différer, la génération et la phase ne doivent pas différer. Il s’agit d’une correction fonctionnelle, pas d’une optimisation : une différence de travail avec l’ancien chemin incorrect n’est pas un gain de performance comparable.

### Résultat de la progression SCSP2 (point 11 partiel)

**2/4 avant → 4/4 après**, Debug, pour les deux réglages FrameAccurate et les sorties libres/saturées. À 512 cycles, exactement deux échantillons sont générés et deux pas timer exécutés ; seuls les échantillons publiés varient avec la place hôte. Journaux `artifacts/scsp-host-space-before.log`, `artifacts/scsp-host-space-after.log`. Le test ne démontre pas à lui seul l’identité de toutes les phases des slots. Les déplacements d’intégration restent à effectuer : le point 11 demeure non coché.

### Point 11 — propriétaires des entrées CDDA/MPEG

Les secteurs appartiennent au lecteur : `Controllers/Sega/CD/SaturnCdAudio.cs`, à côté de SaturnCdBlock/Drive ; la machine possède cette file et relie le lecteur aux entrées physiques du SCSP. Le SCSP garde les additions et le traitement d’entrée des trois moteurs. Le mode Pipeline lit un échantillon stéréo ; les deux moteurs par blocs empruntent un bloc PCM sans allocation par appel. Les capacités et le délai du mode SCSP2 restent ceux de l’existant. Les commandes SetAudioPlaying/SetTiming sont exécutées uniquement par la couche CD. Les deux callbacks de lecture n’ont aucune commande mécanique. Les sorties hôtes, le PAL/NTSC et le thread seront traités ensuite dans le même point 11, non validé tant qu’ils restent dans la puce.

### Résultat de l’extraction CDDA/MPEG (point 11 partiel)

Les tampons sont désormais dans `Controllers/Sega/CD/SaturnCdAudio.cs`, possédés par SaturnMachine. Les notifications CD existantes sont conservées dans cette couche. SCSP ne contient plus de secteurs, de commande de lecteur ni de réception MPEG : il emprunte une entrée physique PCM, conserve sa propre addition/mise à l’échelle et ne détruit pas la source. Les spans sont libérés dans finally ; l’index producteur/consommateur SCSP2 n’est avancé qu’après lecture complète. Le reset SMPC passe lui aussi par ResetScsp dans la machine, avec l’effacement d’entrée SCSP2 historique.

La première extraction copiait le bloc vers des tableaux intermédiaires : coût Legacy Debug 16,741 → 30,503 ns/échantillon. Cette copie a été retirée. Le code final emprunte au plus deux segments du tampon circulaire sans allocation/copie de bloc ; seul l’éventuel échantillon de quatre octets coupé à la frontière est recomposé sur la pile. MPEG conserve les derniers octets lorsque la capacité est dépassée et ne lève plus une exception de longueur au franchissement de fin de tampon. Le mode MPEG historiquement non consommé par SCSP2 n’est pas transformé en nouveau décodeur/raccordement.

**4/4 contrôles ciblés passent** : données avant capacité, franchissement, entrée supérieure à deux capacités (y compris index impair et échantillon coupé), attente d’un échantillon incomplet, délai et effacement SCSP2, publication différée de l’index. Journal `artifacts/scsp-external-boundaries.log`. Compilation ciblée Sega Debug réussie : zéro erreur ; avertissements hors périmètre conservés (`artifacts/scsp-external-sega-build.log`).

Contrôle de consommation CDDA : 20 secteurs déterministes par fenêtre, 588 échantillons par secteur, cinq fenêtres après une seconde de chauffe ; les temps incluent l’injection et le calcul d’empreinte commun. ns/échantillon min / moyen / max ; passages séparés, non alternés. Les valeurs sont des mesures locales brutes, pas une preuve de gain ou de régression causale.

| Moteur | Build | Avant | Après final | Écart moyen du temps |
| --- | --- | ---: | ---: | ---: |
| Legacy | Debug | 15,162 / 16,741 / 18,767 | 11,964 / 13,662 / 15,442 | -18.39 % |
| Pipeline | Debug | 18955,910 / 20444,053 / 21095,094 | 21299,099 / 22018,238 / 23059,651 | +7.70 % |
| Scsp2 | Debug | 13,750 / 14,549 / 15,663 | 11,828 / 15,874 / 18,002 | +9.11 % |
| Legacy | Release | 4,804 / 4,847 / 4,889 | 4,541 / 4,696 / 4,906 | -3.12 % |
| Pipeline | Release | 1498,359 / 1533,922 / 1575,714 | 1484,702 / 1741,000 / 1925,417 | +13.50 % |
| Scsp2 | Release | 4,133 / 4,922 / 6,913 | 3,818 / 4,158 / 4,685 | -15.52 % |

PCM strictement identique avant/après et entre builds : Legacy `FB7D1AFC2EC9CBA5`, Pipeline `0176220792FA9625`, Scsp2 `7BFBEBD8845AFEB5`. Les variations Pipeline restent visibles ; le déplacement ne constitue pas une optimisation revendiquée. Le relevé intermédiaire sans copie donnait Pipeline 20 253,058 ns en Debug et 1 508,658 ns en Release, dans les plages de la référence ; aucune modification d’un autre composant pour compenser la dispersion.

Journaux conservés : `artifacts/scsp-external-before-warm-{Debug,Release}.log`, `artifacts/scsp-external-after-Debug.log`, `artifacts/scsp-external-after-direct-{Debug,Release}.log`, `artifacts/scsp-external-final-{Debug,Release}.log`, ainsi que les premiers relevés. Source temporaire ScspExternalAudioTemporaryTests.cs supprimée après validation. Les contrôles autonomes de frontières restent dans ScspHardwareTests.cs. Le point 11 reste ouvert pour la sortie, PAL/NTSC et le thread de la machine.

### Point 11 — propriétaires de cadence, sortie et thread

`SaturnScspHost` est l’adaptateur de machine : les tableaux `_soundLeft/Right`, `_legacyNewOutputLeft/Right`, `_newOutputLeft/Right`, leurs index, les tailles de frame/ligne, les fractions PAL/NTSC et toutes les méthodes du worker lui appartiennent. Les callbacks GetAudioSpace/UpdateAudio/ChangeAudioVideoFormat quittent RegisterConnections du SCSP pour les connexions de cet adaptateur. Les algorithmes de génération, les registres, les timers, la RAM et le M68000 restent dans Scsp. ExecuteScspCycles y renvoie le nombre de frontières d’échantillons franchies ; l’hôte appelle ensuite le générateur et publie avec le même tampon circulaire. Le mode Pipeline rend un échantillon lorsqu’il franchit sa période de 512 cycles ; l’hôte le collecte comme auparavant. Les écritures SH-2 sont sérialisées par l’hôte ; les écritures M68000 restent directes. Les événements main IRQ du worker sont reportés à la machine avec le même drapeau, sans report supplémentaire pour le chemin synchrone.

### Résultat de l’extraction de l’hôte — point 11 terminé

`SaturnScspHost` possède maintenant les buffers de restitution, les fractions PAL/NTSC, la collecte Pipeline, la file d’écritures SH-2 et le worker SCSP2. SaturnMachine possède et libère cet adaptateur ; sa propriété Scsp est un emprunt pour la RAM et les lectures. L’arrêt du worker le réveille, attend Join puis ferme l’événement ; Dispose du M68000 intervient dans finally après l’arrêt. Les erreurs du worker restent propagées. Les registres, générations, pas de timers et CPU restent dans Scsp ; aucun GetAudioSpace/UpdateAudio/Thread/format vidéo/secteur CD ne subsiste dans le dossier SCSP.

La méthode ChangeVideoFormat a exactement les mêmes tokens que la référence HEAD du découpage ; seuls son propriétaire et les appelants changent. La remise à zéro du compteur de collecte Pipeline a également suivi son propriétaire ; le compteur matériel de 512 cycles reste dans la puce. Le rappel conditionnel ManagedCore sous USE_SCSP2 est retiré car SaturnMachine configure déjà le nouvel hôte.

Validation ciblée : **58 contrôles matériels SCSP réussis** après réduction du contrat ; les **six contrôles de sortie/worker déplacés**, la comparaison PAL synchrone/threadée et la libération après erreur passent (**8 cas**). Les **deux contrôles main IRQ** confirment une livraison unique sur le thread machine, immédiate sans worker ou reportée avec worker. Les **quatre contrôles de frontières CD/MPEG** passent après déplacement du petit tampon de raccord hors de la boucle. Ces contrôles ne prétendent pas couvrir les futurs changements DSP/PCM des points 12–14.

Compilations ciblées : Sega Debug normal, Debug avec YAB_USE_SCSP2=true et Release réussies, zéro erreur. Les projets référencés des tests LocalEmulationTests n’ont pas été reconstruits (BuildProjectReferences=false). Aucune compilation globale des modules. Journaux `artifacts/scsp-host-sega-build.log`, `artifacts/scsp-host-sega-scsp2-build.log`, `artifacts/scsp-host-sega-Release-build.log`, `artifacts/scsp-host-hardware-tests.log`, `artifacts/scsp-host-after-Debug.log`, `artifacts/scsp-host-main-irq.log`, `artifacts/scsp-host-boundaries-final.log`.

Mesure PAL synthétique identique : cinq frames de 882 échantillons par fenêtre, cinq fenêtres après une seconde de chauffe, CDDA déterministe, sortie libre. Temps min / moyen / max en ns/échantillon, injection et empreinte incluses. Passages indépendants ; aucune conclusion causale sur ces seuls écarts.

| Moteur | Build | Avant | Après isolé | Écart du temps moyen |
| --- | --- | ---: | ---: | ---: |
| Legacy | Debug | 53,537 / 56,308 / 58,594 | 40,068 / 55,914 / 60,680 | -0.70 % |
| Pipeline | Debug | 23824,490 / 26179,306 / 30229,841 | 20337,800 / 22138,322 / 24537,959 | -15.44 % |
| Scsp2 | Debug | 60,068 / 141,283 / 423,175 | 46,009 / 51,061 / 55,964 | -63.86 % |
| Legacy | Release | 11,859 / 11,950 / 12,109 | 8,571 / 8,998 / 10,635 | -24.70 % |
| Pipeline | Release | 1446,961 / 1702,449 / 2346,939 | 1676,735 / 1956,948 / 2742,585 | +14.95 % |
| Scsp2 | Release | 6,531 / 7,510 / 8,844 | 8,866 / 12,472 / 15,351 | +66.07 % |

Les fenêtres Debug initiales de contrôle après extraction mêlaient les tests d’hôte à la mesure ; elles restent dans scsp-host-after-Debug.log, mais les comparaisons utilisent les passages isolés final. Tous les contrôles conservent **4 410 échantillons**, Legacy/Scsp2 `B12CA13CF13610A5` et Pipeline `4181AFEEDD2E1A15`, identiques avant/après et entre builds.

L’écart brut SCSP2 Release (+66,07 %) a motivé un seul contrôle ciblé **A/B/B/A**, dans le même processus, utilisant la DLL Chips.Tests Release conservée avant extraction (API de référence vérifiée lors du chargement), et l’hôte courant. Même source CDDA, mêmes callbacks, 1 000 frames par passage, dix séries après une seconde de chauffe alternée. Résultat : **avant 12,313 / 15,108 / 19,381 ; après 6,872 / 8,011 / 10,479 ns/échantillon**, soit −46,98 % du temps moyen observé. PCM `0BDD87D0D0397325` identique et 882 000 échantillons par passage. La régression brute ne se reproduit pas ; aucun correctif spéculatif n’a été ajouté aux générateurs. Ce résultat local n’est pas une estimation des FPS Saturn. Journal `artifacts/scsp-host-scsp2-abba-Release.log`.

Les sources temporaires de mesure sont supprimées après comparaison ; journaux conservés. Les tests autonomes d’hôte sont dans LocalEmulationTests/Emulation/SaturnScspHostTests.cs ; les six tests déplacés ne sont plus dupliqués dans Chips.Tests. Le point 11 est terminé ; le prochain est 12, interpréteur DSP.

### Point 12 — invariants et limites avant modification

Le calcul actuel de ScspDsp.Interpreter.cs est comparé à Mednafen scsp.inc/RunDSP pour l’ordre : consommation du résultat précédent, opérations différées, construction de l’adresse et armement du transfert suivant. Les données Inputs, Shifted, YReg, FrcReg, AdrsReg, MrdValue, NeedRead, NeedWrite, IoAddr et WriteData restent dans DspState entre les échantillons. Aucun raccourci de programme nul n’est ajouté. Le prédécodage est un cache dérivé des 128 mots MPRO, pas un état matériel. ScspDsp.State.cs ne contient aujourd’hui que Reset : il n’existe pas de restauration DSP SCSP à modifier ou à contourner. Les conversions FloatToInt/IntToFloat ne sont pas modifiées. Les seuls consommateurs de ScspDspInterface identifiés sont Scsp.Registers.cs et le mixeur Pipeline, plus son raccordement privé ; aucun consommateur externe à préserver par une seconde interface.

Validation initiale du point 12 : **3/3 contrôles passent avant optimisation**, journal `artifacts/scsp-dsp-pipeline-before.log`. La lecture NOFL et l’écriture armées à l’instruction 127 aboutissent bien à l’échantillon suivant, même si les 128 instructions sont devenues nulles. Reset annule l’opération et le programme sans toucher la RAM empruntée. Il s’agit de ces invariants précis, pas d’une validation exhaustive du silicium. Aucun prédécodage ni appel direct n’a encore été introduit à ce stade.

### Point 12 — prédécodage mesuré

Les 27 champs sont décodés une seule fois dans une structure readonly de petits entiers, tableau privé de 128 entrées. SetMpro actualise uniquement l’entrée modifiée ; Reset efface le cache avec le nouvel état nul. ExecuteInstruction emprunte l’entrée par référence readonly ; ses expressions et l’ordre des effets sont conservés. Les 3 contrôles permanents de transfert/reset passent ; la comparaison de 64 échantillons, de tous les champs d’état et des 512 Kio de RAM passe en Debug et Release face au binaire non prédécodé.

La première mesure temporaire a échoué dans son empreinte : conversion Int64 d’un mot MPRO UInt64. Seul ce calcul temporaire a été corrigé pour conserver les 64 bits, sans changer le DSP ni les attendus ; journal initial conservé.

Temps min / moyen / max en ns/échantillon ; DSP128 exécute 128 instructions, Pipeline inclut ses 32 slots et ce même DSP. Cinq fenêtres de 8 192 appels après au moins une seconde de chauffe ; état et RAM réinitialisés avant chaque fenêtre, hors durée mesurée.

| Chemin | Build | Avant | Prédécodé | Écart du temps moyen |
| --- | --- | ---: | ---: | ---: |
| DSP128 | Debug | 21204,309 / 23554,287 / 27238,940 | 7292,371 / 7873,657 / 8604,895 | -66.57 % |
| Pipeline | Debug | 25114,746 / 26526,174 / 30438,196 | 10775,696 / 11495,264 / 11965,161 | -56.66 % |
| DSP128 | Release | 1489,539 / 1538,394 / 1565,027 | 1474,402 / 1571,367 / 1760,229 | +2.14 % |
| Pipeline | Release | 2055,640 / 2133,740 / 2284,729 | 1952,332 / 2099,995 / 2397,546 | -1.58 % |

Gain Debug net sur ces scénarios ; Release sans régression confirmée, plages superposées pour les petits écarts. Cache conservé. Signatures inchangées : DSP128 état/RAM C74E8E0B5C4692A1 ; Pipeline 3FF864448EDB7172, PCM 7B29F1EB27132325. Les appels directs sont mesurés dans une étape suivante indépendante. Journaux artifacts/scsp-dsp-before-fixed-Debug.log, artifacts/scsp-dsp-before-Release.log et artifacts/scsp-dsp-predecoded-{Debug,Release}.log.

### Résultat du point 12 — appels directs et clôture

Les treize delegates et ScspDspInterface sont supprimés après contrôle des consommateurs. Scsp.Registers et le Pipeline appellent les méthodes internal de leur propre _dsp. Aucune nouvelle interface ni abstraction n’est créée. Les calculs de conversion, les vérifications de limites RAM et tous les champs matériels persistent comme avant. Le programme nul continue d’exécuter 128 instructions et de terminer les transferts précédents.

Après appels directs : **15/15 cas ciblés Debug réussis** (9 accès DSP, 3 transferts/reset et 3 contrôles temporaires), puis les **3 comparaisons/mesures temporaires passent en Release**. Comparaison différentielle : tous les tableaux, scalaires et 512 Kio de RAM identiques sur 64 échantillons, changement de programme, programme nul, reset et nouveau programme inclus. Les signatures d’état/RAM et PCM restent celles du prédécodage.

Comparaison indépendante de l’étape appels directs, ns/échantillon min / moyen / max :

| Chemin | Build | Prédécodé avec delegates | Appels directs | Écart du temps moyen |
| --- | --- | ---: | ---: | ---: |
| DSP128 | Debug | 7292,371 / 7873,657 / 8604,895 | 6904,858 / 7520,916 / 8203,198 | -4.48 % |
| Pipeline | Debug | 10775,696 / 11495,264 / 11965,161 | 9987,048 / 10765,120 / 11723,865 | -6.35 % |
| DSP128 | Release | 1474,402 / 1571,367 / 1760,229 | 1612,073 / 2198,408 / 4071,277 | +39.90 % |
| Pipeline | Release | 1952,332 / 2099,995 / 2397,546 | 1944,470 / 2041,597 / 2301,135 | -2.78 % |

Le premier DSP128 Release contient une fenêtre à 4 071,277 ns, hors des plages précédentes. Un seul recontrôle de ce cas, sans compilation et sans autre test, donne **1 470,813 / 1 581,523 / 1 719,067 ns**, soit +0,65 % du temps moyen du prédécodé : aucune régression confirmée sur ce chemin dont la boucle de calcul n’a pas changé. Les améliorations moyennes du Pipeline restent modestes pour cette seconde étape (−6,35 % Debug, −2,78 % Release), sans attribuer chaque petite variation aux seules indirections. Les appels directs prescrits sont conservés : moins d’indirections et d’objets de raccordement, pas de régression significative reproduite. Le bénéfice net principal de ce point est le prédécodage Debug.

Journaux conservés : artifacts/scsp-dsp-direct-{Debug,Release}.log et artifacts/scsp-dsp-direct-repeat-Release.log, ainsi que les références et les journaux du prédécodage. La source ScspDspMeasurementTemporaryTests.cs qui chargeait une DLL de référence est supprimée après validation. Les trois contrôles autonomes utiles restent dans ScspHardwareTests.cs ; aucune copie de DLL de référence n’a été créée ni supprimée. Aucun nouveau savestate SCSP, aucun backend natif et aucune modification du PCM/FM n’ont été anticipés. Le point 12 est terminé ; le prochain est 13.

### Point 13 — précalcul des gains, avant modification

Référence Mednafen `scsp.inc`, RW case 0x0B, lignes 478–480 : DirectVolume/EffectVolume sont calculés par SDL_PAN_ToVolume à l’écriture. Les formules Q14 déjà validées au point 7 sont conservées exactement, y compris atténuation 3/4, code F silencieux et niveau nul. Les registres bruts restent inchangés et restent utilisés par les lectures ; seuls quatre gains dérivés sont ajoutés. ResetNewScsp reconstruit déjà chaque Slot à zéro : les niveaux nuls correspondent donc naturellement à quatre gains nuls, sans nouvelle initialisation matérielle ni nouveau format de sauvegarde. Aucun autre calcul du Pipeline n’est anticipé.

### Point 13 — cache des gains Q14 terminé

Le calcul Mednafen du point 7 est déplacé aux écritures des registres, sans changer ses valeurs. La variante finale emploie SlotPanGains[32], cache dérivé distinct de SlotRegs et SlotState, effacé lors de ResetNewScsp. Octet 22 actualise la paire directe ; octet 23 actualise la paire d’effet ; le mot 11 actualise les deux. Les additions/multiplications Q14 restent directement dans les deux boucles du mixeur ; aucun appel MixPan par route. Une route nulle évite seulement une lecture pure GetEffectOut et une addition nulle : le DSP complet et les sept étapes des 32 slots continuent d’exécuter tous leurs effets matériels.

La première variante plaçait les gains dans SlotRegs et ralentissait le Debug actif de 6 237,393 à 7 724,348 ns/échantillon. Ce placement est retiré. La variante séparée avec helper redescend à 6 466,284 ns ; le dernier candidat retire aussi cet appel Debug, sans autre optimisation du moteur. L’agencement de SlotRegs est rétabli ; on n’attribue pas chaque fluctuation aux seuls offsets des champs.

Validation finale : quatre cas fonctionnels passent en Debug et Release (slots 0/31, écritures octet/mot, conservation de l’autre paire, lecture des bits bruts, reset ; coefficients de 32 positions × 8 niveaux ; vraies sorties externes). Les sept valeurs signées autrefois réparties entre un helper et les sorties sont toutes vérifiées sur les deux sorties réelles : 3 584 comparaisons PCM, plus 256 coefficients indépendants, sans affaiblir les valeurs attendues. Les deux scénarios de mesure passent dans chaque build. Journaux fonctionnels et mesures conservés.

Même protocole avant/après : Pipeline sans voix lancée mais progression complète des 32 slots, DSP nul exécuté normalement, entrées externes −20 003 et 12 345, soit envois nuls soit 32 réglages de gains/pan distincts ; cinq fenêtres de 8 192 appels après au moins une seconde de chauffe. Temps min / moyen / max en ns/échantillon, passages indépendants, pas des FPS.

| Réglages | Build | Avant | Cache final, sans helper | Écart du temps moyen |
| --- | --- | ---: | ---: | ---: |
| Nuls | Debug | 6495,618 / 6790,784 / 7053,821 | 6009,387 / 6763,489 / 7597,046 | -0.40 % |
| 32 actifs | Debug | 5959,045 / 6237,393 / 6974,817 | 5528,735 / 5904,333 / 6208,691 | -5.34 % |
| Nuls | Release | 1464,172 / 1601,218 / 1976,208 | 1401,770 / 1414,937 / 1428,613 | -11.63 % |
| 32 actifs | Release | 1373,169 / 1519,744 / 1646,289 | 1430,859 / 1579,421 / 1902,185 | +3.93 % |

PCM identique : envois nuls 9C1BDA7F8C872325, réglages actifs EF237DEC75452325 ; état des slots 2289AB62B6FF2225 dans tous les cas. Le gain Release du scénario nul est visible sur les cinq fenêtres ; le petit surcoût moyen Release actif reste dans des plages superposées, sans régression confirmée. Cache final conservé conformément au précalcul demandé, sans annoncer un gain uniforme.

Journaux artifacts/scsp-pan-cache-before-{Debug,Release}.log, variantes after/separated, résultat final inline-{Debug,Release}.log et functional-Release.log. Source temporaire ScspPanCacheMeasurementTemporaryTests.cs supprimée après validation, journaux conservés. Les corrections de profondeur LFO, d’attaque et de PCM/FM suivantes ne sont pas incluses dans ces mesures. Le point 13 reste ouvert.

### Point 13 — LFO nul et attaque, périmètre avant modification

Les corrections minimales sont celles fournies au §23.1 et §23.2. LFO : seul le décalage appliqué vaut zéro lorsque PLFOS/ALFOS=0 ; les tables, compteurs, phases et calculs des sept autres profondeurs sont conservés. Attaque : la soustraction ne doit jamais convertir −1 en 65535 ; Mednafen scsp.inc/RunEG sature également NewEnvLevel à zéro. Cette étape ne prétend pas résoudre les autres différences de taux, EGHOLD ou LPSLNK. Les actions coordonnées sur la modulation/interpolation/bruit/volume restent ensuite à détailler et à réaliser ; les trois moteurs sont conservés.

### Point 13 — profondeurs LFO nulles et saturation de l’attaque

Les trois modifications de Pipeline/Scsp.Pipeline.cs correspondent aux expressions fournies : PLFOS=0 donne une modulation de phase nulle, ALFOS=0 une atténuation LFO nulle ; les autres profondeurs conservent leurs expressions. Op4 sature la soustraction à zéro avant conversion ushort, puis conserve la transition existante à Decay1. Aucun EGHOLD/LPSLNK ou autre comportement n’a été anticipé.

Contrôles fonctionnels : **2/7 avant → 7/7 après en Debug**, et **7/7 après en Release**. Avant, les quatre formes PLFO non neutres échouaient et l’attaque à zéro devenait 65 535. Après, les quatre formes sont contrôlées sur leurs 256 phases et huit profondeurs, pour PLFO et ALFO ; les profondeurs 1–7 retrouvent strictement leurs calculs antérieurs. La comparaison de 1 024 pas entre profondeur nulle/non nulle conserve les mêmes compteurs et phases LFO. Attaque : 0→0 avec Decay1, 1→0 avec Decay1, 256→127 en restant Attack. Les tests de neutralité ALFO comparent au volume sans modulation ; ils ne prétendent pas valider la courbe de volume, qui reste un point suivant.

Coûts intrinsèques avant/après des opérateurs réels : delegates compilés liés hors mesure, initialisation identique des seuls champs requis par pas, aucune reflection dans les boucles. Une seconde de chauffe par cas, cinq fenêtres de 262 144 pas. ns/pas min / moyen / max ; ce ne sont ni des FPS ni le coût du générateur complet. Les six mesures passent dans les deux builds.

| Opérateur | Réglage initial | Build | Avant | Après | Écart du temps moyen | Résultat avant → après |
| --- | ---: | --- | ---: | ---: | ---: | ---: |
| PLFO | 0 | Debug | 19,001 / 21,486 / 29,738 | 15,848 / 17,696 / 19,816 | -17.64 % | 262112 → 262144 |
| PLFO | 3 | Debug | 14,182 / 15,277 / 16,479 | 14,447 / 17,118 / 20,123 | +12.05 % | 261888 → 261888 |
| ALFO | 0 | Debug | 21,377 / 22,406 / 23,434 | 21,330 / 23,534 / 26,191 | +5.03 % | 15872 → 16384 |
| ALFO | 3 | Debug | 20,742 / 21,081 / 22,398 | 22,893 / 24,717 / 26,935 | +17.25 % | 12288 → 12288 |
| ATTACK | 0 | Debug | 27,131 / 30,764 / 37,694 | 34,749 / 38,528 / 46,053 | +25.24 % | 65535 → 0 |
| ATTACK | 256 | Debug | 26,796 / 31,092 / 42,155 | 28,783 / 32,202 / 37,213 | +3.57 % | 127 → 127 |
| PLFO | 0 | Release | 5,437 / 6,441 / 7,565 | 4,810 / 6,001 / 7,644 | -6.83 % | 262112 → 262144 |
| PLFO | 3 | Release | 6,593 / 6,639 / 6,705 | 5,699 / 6,912 / 9,245 | +4.11 % | 261888 → 261888 |
| ALFO | 0 | Release | 4,208 / 4,876 / 5,699 | 4,165 / 4,841 / 5,855 | -0.72 % | 15872 → 16384 |
| ALFO | 3 | Release | 4,260 / 4,900 / 5,272 | 4,450 / 5,591 / 6,748 | +14.10 % | 12288 → 12288 |
| ATTACK | 0 | Release | 5,122 / 5,634 / 6,533 | 5,418 / 5,920 / 6,230 | +5.08 % | 65535 → 0 |
| ATTACK | 256 | Release | 5,141 / 5,411 / 6,144 | 7,505 / 8,982 / 12,160 | +66.00 % | 127 → 127 |

Ces corrections matérielles sont conservées indépendamment du gain : ALFO/PLFO nuls changent légitimement le signal, et l’attaque initialement nulle exécute désormais ChangeEnvelopeState au lieu de rester avec une atténuation invalide. Les surcoûts sont visibles, notamment l’attaque normale Release 5,411→8,982 ns/pas (+3,571 ns, +65,99 % sur ce passage). Les fenêtres indépendantes ne prouvent pas que chaque variation vient des trois expressions ; aucun autre composant n’a été modifié pour compenser. Les sept profondeurs non nulles et le pas d’attaque normal conservent leurs résultats.

Journaux conservés : artifacts/scsp-lfo-attack-functional-before.log et artifacts/scsp-lfo-attack-{before,after}-{Debug,Release}.log. La source temporaire ScspLfoAttackMeasurementTemporaryTests.cs est supprimée ; les contrôles autonomes restent dans ScspHardwareTests.cs. Les corrections coordonnées de pile de modulation/interpolation/bruit/volume/enveloppe restent ouvertes, donc le point 13 n’est pas coché.

### Point 13 — décision d’intégration requise avant modulation/interpolation

Constat vérifié dans Pipeline.Mixer.cs : à chaque stepNum, Op1 concerne stepNum, Op2 stepNum−1, Op3 stepNum−2 et Op7/mixage stepNum−6. Dans Mednafen scsp.inc/RunSample, une première passe traite enveloppes et boucles ; la seconde traite chaque slot dans l’ordre, lit les deux échantillons, avance sa phase, avance LFO/bruit, applique le volume et publie le résultat dans la pile avec retard de quatre slots.

Le compteur global de la proposition §23.4 ne peut donc pas être inséré tel quel dans Op2 et Op7 : ces méthodes ne concernent pas le même slot au même step. Ajouter arbitrairement cinq au compteur de lecture n’établirait pas les écritures intermédiaires nécessaires. De même, lire addr+2 ne résout pas la phase fractionnaire du slot suivant ni les boucles inverses. Aucune de ces adaptations spéculatives n’est appliquée.

Deux réalisations sont possibles, mais elles changent différemment l’architecture :

1. Adapter le Pipeline existant : réordonner ensemble l’avancement des adresses, la récupération PCM/interpolation et la publication de la pile selon la référence, dans les fichiers Pipeline existants. Les noms des trois modes restent disponibles, mais l’ancien ordonnancement Pipeline est remplacé.
2. Ajouter un générateur fondé sur Mednafen en conservant les trois implémentations existantes pour comparaison, comme envisagé au §28. Cela nécessite un choix de moteur supplémentaire dans l’intégration ; le §28 formule cette option comme une recommandation, pas comme une instruction d’architecture définitive.

Le choix doit être explicite avant modification : les consignes utilisateur interdisent une décision architecturale non demandée et une réécriture générale sur une recommandation provisoire. Aucune tâche de modulation/interpolation n’est cochée et aucun code de production de cette partie n’est modifié dans l’attente de ce choix.

Références indépendantes du choix, vérifiées pour la suite du même point 13 (aucune application anticipée) :

- Mednafen scsp.inc, RW commun case 0x00, lignes 509–531 : MasterVolume vaut `2 << (MVOL >> 1)`, moins son quart si le niveau est pair, et zéro pour MVOL=0. Coefficients Q8 calculés : [0, 2, 3, 4, 6, 8, 12, 16, 24, 32, 48, 64, 96, 128, 192, 256]. C’est la référence SCSP vérifiée directement, pas une table reprise de l’AICA ni une mesure physique annoncée.
- Mednafen RunEG, lignes 1054–1065 : les transitions comparent l’atténuation précédente EnvLevelCache ; LPSLNK exige InLoop, tandis que le passage normal Attack→Decay1 compare EnvLevelCache à zéro. EGHOLD agit sur le niveau appliqué au signal pendant Attack, pas sur l’arrêt de la progression d’enveloppe.
- Mednafen RunSample : la fraction d’interpolation du deuxième échantillon peut dépendre de la phase du slot suivant ; la source contient elle-même une réserve sur le cas slot 31→0 en boucle inverse nécessitant une précision sous-échantillon. Cette limite doit rester visible et ne doit pas être « corrigée » par une formule inventée.
- Le choix d’intégration détermine comment ces états sont raccordés ; aucun de ces constats n’autorise à anticiper le dynarec du point 14 ou à supprimer un ancien moteur.

## Décision utilisateur — quatrième moteur Mednafen, 5 décembre 2026

Ajouter le générateur Mednafen comme quatrième moteur, conserver Legacy/Pipeline/SCSP2 et arrêter les corrections des approximations Yabause. Cette décision remplace l’attente de choix au point 13 ; elle ne supprime pas les résultats et les tâches originales reproduites dans l’audit. Les lignes encore ouvertes visant les corrections coordonnées du Pipeline sont désormais satisfaites par le portage distinct autorisé, pas par une réécriture silencieuse de l’ancien moteur. Optimiser le nouveau seulement après validation.

Source de portage : artifacts/References/Machines/Sega/Saturn/Mednafen/src/ss/scsp.inc et scsp.h. SHA-256 scsp.inc : 0A1E00647022C86C33EDFA1601AE7A9FDDDE45884E34BF4A92015442E04F9906. Référence logicielle existante, avec ses réserves (reset EnvLevel pour SSF, FM slot 31→0 en boucle inverse), pas une revendication de conformité silicium exhaustive.

Vérification préalable DSP : Mednafen exécute RunDSP avant les voix ; celles-ci remplissent MIXS pour l’échantillon suivant. Le moteur actuel exécute le DSP après les voix. Le quatrième moteur doit conserver l’ordre Mednafen sans changer les trois anciens. Autre différence concrète : Mednafen calcule l’envoi `((uint)(short)sample << 4) >> (7-level)` avant accumulation/mask 20 bits ; SetMix existant décale déjà son entrée de quatre bits. Il ne faut donc pas lui fournir une valeur déjà mise au format ni arrondir d’abord le signal sur 16 bits. Une entrée interne d’accumulation 20 bits distincte sera ajoutée, sans modifier l’ancienne méthode.

Le générateur emprunte la RAM et le DSP de Scsp. Timers, MIDI, DMA, M68000 et sorties restent raccordés par les composants communs existants ; le pas timer du parent précède le générateur, avec le même indice d’échantillon que GlobalCounter>>5. La moitié fictive de RAM de Mednafen est remplie de zéros : le port utilise des lectures bornées retournant zéro au lieu d’allouer/corrompre une RAM hôte supplémentaire. Les écritures et masques du DSP partagé restent ceux validés ; cette adaptation mémoire est explicite.

### Harmonisation du nom du quatrième moteur — demande utilisateur

- [x] Renommer le dossier `Services/SoundGenerator/Mednafen` en `Accurate` et ses cinq fichiers en `Scsp.Accurate.cs`, `Scsp.Accurate.Envelope.cs`, `Scsp.Accurate.Lfo.cs`, `Scsp.Accurate.Registers.cs`, `Scsp.Accurate.Sample.cs` ; renommer le type en `ScspAccurateGenerator` et actualiser ses références dans `ScspHardwareTests.cs` et ce suivi, sans changement algorithmique.

### Quatrième moteur Accurate — validation du portage et raccordement

La référence temporaire C++ compile les fonctions originales de `scsp.inc`, du constructeur à `RunSample`, sans réécriture du générateur ou du DSP. Seuls les raccords de compilation, accès endian et notifications externes sont fournis par le banc. Douze scénarios de 4 096 échantillons couvrent PCM8/16, quatre boucles, sources bruit/zéro, XOR, enveloppes, LFO, pile/FM, short-wave, bornes RAM et programme DSP actif. Comparaison Debug réussie : PCM accumulé et états voix/DSP/RAM identiques aux 84 points de contrôle. Les valeurs signées du DSP sont comparées selon leur largeur architecturale (16/20/24/26 bits), sans comparer le padding des structures. Cela prouve l'identité avec cette version logicielle, pas la conformité de toutes ses réserves au silicium.

- [x] Modifier les raccords SCSP et Saturn listés ci-dessus pour sélectionner `ScspEngine.Accurate`, conserver les constructeurs booléens et les trois anciens moteurs ; ajouter les accès à la pile Accurate et le bit DAC18.
- [x] Modifier `ScspHardwareTests.cs` pour conserver les vecteurs autonomes de la référence et ajouter le contrôle intégré des registres, pile, reset et horloge ; ne pas conserver de dépendance de test à un exécutable externe.
- [x] Ajouter temporairement dans `ScspHardwareTests.cs` une mesure de coût par échantillon des quatre moteurs, sur les mêmes écritures/RAM et 32 voix, avec chauffe et cinq fenêtres ; conserver les empreintes PCM et les coûts Debug/Release dans ce relevé, puis supprimer cette méthode temporaire.
- [x] Compléter `SaturnScspHostTests.cs` avec la sélection et la progression d'Accurate dans l'hôte Saturn existant, et exécuter seulement les contrôles concernés. Conserver les limites d'une validation hôte sans prétendre avoir testé des jeux non exécutés.
- [x] Supprimer `artifacts/scsp-mednafen-reference/reference.cpp`, `.obj`, `.exe` et `fields.txt` après validation ; conserver la trace originale et les journaux Debug/Release.

- [x] Ajouter temporairement dans `SaturnScspHostTests.cs` un contrôle de démarrage de Sega Rally PAL depuis son CUE local via `ManagedCore`, 60 trames par moteur avec les mêmes entrées, sans BIOS externe (HLE existant) ; consigner volumes PCM et temps sans les confondre avec une scène jouable. Fermer chaque cœur dans finally et supprimer ensuite cette méthode et ses dossiers de session dédiés, conserver le journal.

#### Coût des quatre moteurs avant toute optimisation d’Accurate

Même RAM déterministe, 32 voix, mêmes registres PCM16/boucle normale, SDIR, volume maître 15, DSP vierge et sans CDDA. Mesure intrinsèque de génération d’un échantillon : 44 100 de chauffe puis cinq fenêtres de 44 100, aucun CPU/vidéo/présentation. Les interfaces historiques par blocs reçoivent un bloc d’un échantillon, remis à zéro avant chaque appel ; ce protocole n’est pas un classement des coûts des blocs de taille réelle. Les trois moteurs existants constituent les références contemporaines ; il ne s’agit pas d’une comparaison avant/après de leurs algorithmes inchangés.

| Moteur | Debug min / médiane / max (µs/échantillon) | Release min / médiane / max (µs/échantillon) |
|---|---:|---:|
| Legacy | 2,799 / 3,001 / 3,111 | 1,400 / 1,468 / 1,654 |
| Pipeline | 8,618 / 9,011 / 9,186 | 1,679 / 1,761 / 5,224 |
| Scsp2 | 1,249 / 1,346 / 1,458 | 0,389 / 0,919 / 1,013 |
| Accurate | 9,161 / 9,264 / 10,439 | 1,582 / 1,623 / 1,676 |

Accurate / Pipeline : coût médian Debug +2.80 %, Release -7.87 %. Ces passages ne démontrent pas un gain reproductible ; aucune optimisation du nouveau moteur n’a été tentée. Les PCM des quatre moteurs diffèrent, ce qui interdit de présenter ces écarts comme une accélération à résultat identique. Pour Accurate, l’identité au PCM Mednafen est vérifiée séparément. Sortie finale brute des anciens moteurs par blocs : 79 139 ; Pipeline écrête à 32 767 ; Accurate produit 31 136 sur ce scénario. Journaux finaux `artifacts/scsp-four-engines-final-Debug.log` et `...-Release.log`. Les deux premiers journaux sans `final` sont invalides pour Legacy : le tampon d’addition du banc n’était pas remis à zéro. Ils ne servent pas aux conclusions.

Le test de référence autonome et les contrôles DSP/pile/routage passent en Debug (5 contrôles) et Release (les mêmes 5, plus la mesure temporaire). L’hôte Accurate publie 882 échantillons PAL, avec un signal non nul et 939 horloges d’échantillon après les 939 appels explicitement fournis ; la différence vient du tampon de présentation d’une trame, pas d’une perte matérielle.

Contrôle de démarrage réel : Sega Rally Championship Europe, CUE local, BIOS HLE existant, PAL forcé, 60 trames et aucune entrée. Les quatre moteurs sont effectivement sélectionnés et terminent sans exception. Legacy/Pipeline/Accurate publient 52 920 échantillons stéréo, PCM silencieux `8661BB6B3B423FE5` ; SCSP2 publie 52 905, PCM silencieux `1487ACD2BC4AF42D`, selon son ordonnanceur historique conservé. Temps Debug : Legacy 2,386 s, Pipeline 2,696 s, SCSP2 2,522 s, Accurate 2,593 s. Ce démarrage silencieux ne valide ni une scène jouable ni la compatibilité audio de l’ensemble des jeux ; aucune conclusion de supériorité générale n’en est tirée. Journal `artifacts/scsp-accurate-media-Debug.log`.

#### Clôture de l’ajout Accurate

- Sélecteur runtime disponible dans les options audio Saturn : Legacy / Pipeline / SCSP2 / Accurate. Le défaut historique reste Legacy, ou SCSP2 dans une compilation USE_SCSP2. Les anciens constructeurs restent utilisables. Le verrou et la récupération audio SCSP2 dépendent désormais du moteur réellement sélectionné.
- Libellé traduit par Argos dans les 29 catalogues de langue ; les quatre noms invariants des moteurs restent uniquement dans `00-Base`. Contrôle XML des 29 catalogues et des quatre noms réussi. La commande de traduction avait supprimé une entrée préexistante absente du catalogue anglais dans 28 langues ; ces 28 entrées ont été rétablies, aucun libellé ancien n’est supprimé dans le diff final.
- Compilation ciblée SegaEmu Debug et Release : zéro erreur, sept avertissements hors de cet ajout. Aucun build global de l’application ou des autres modules.
- Contrôle hôte Release réussi. Le même démarrage Sega Rally Release termine les quatre moteurs : Legacy 1,554 s, Pipeline 0,536 s, SCSP2 0,408 s, Accurate 0,518 s ; ces temps incluent le démarrage/JIT et ne sont pas un benchmark de scène jouable. Legacy/Pipeline/Accurate : 52 920 échantillons, même empreinte silencieuse qu’en Debug. SCSP2 : 52 881 échantillons, `BE5ED2F841050A6D` ; sa publication asynchrone historique varie à la fin de la fenêtre. Cette réserve est conservée, aucun changement de l’ancien ordonnanceur n’est introduit dans ce lot. Journal `artifacts/scsp-accurate-host-media-Release.log`.
- Sources temporaires de mesure et contrôle média retirées des deux fichiers de tests existants ; référence C++ de compilation et ses `.obj`/`.exe` supprimés. Les sources originales Mednafen, les 84 vecteurs autonomes, la trace de référence et les journaux sont conservés. Les sessions média dédiées sont supprimées après fermeture des quatre cœurs.
- Aucun ancien moteur supprimé, aucun algorithme Pipeline corrigé de plus, aucune optimisation du nouveau générateur engagée. La supériorité générale de fidélité/compatibilité/performance n’est pas déclarée : Accurate reproduit la référence logicielle sur les scénarios mesurés ; les jeux et usages non exercés restent à valider avant tout remplacement des anciens moteurs.

### Harmonisation des noms SCSP — demande utilisateur

- [x] Renommer les fichiers `Constants/ScspConstants.cs` et `ScspTables.cs` en `Scsp.Constants.cs` et `Scsp.Tables.cs`, les neuf fichiers `Contracts/ScspXxxxx.cs` en `Scsp.Xxxxx.cs`, et les cinq fichiers `Services/Dsp/ScspDsp*.cs` en `Scsp.Dsp*.cs`, sans modifier leur contenu ni les algorithmes. Le choix de représentation des noms de types avec un point reste à confirmer avant modification de leur structure C#.

- [x] Modifier les six déclarations partielles du DSP dans `Services/Dsp/Scsp.Dsp*.cs` et `Contracts/Scsp.DspState.cs` pour imbriquer `Dsp` dans `Scsp` ; modifier les cinq déclarations `SoundGenerator/Accurate/Scsp.Accurate*.cs` pour imbriquer `Accurate` dans `Scsp`. Renommer leurs constructeurs et actualiser les références dans les sources SCSP et `ScspHardwareTests.cs`, sans modifier les calculs, états ou méthodes.
- [x] Compléter ce relevé avec le résultat de compilation ciblée SegaEmu et des tests SCSP existants après renommage ; ne créer aucun test ou banc supplémentaire.

- [x] Renommer `Contracts/Scsp.DspInstruction.cs` en `Scsp.Dsp.Instruction.cs` et `Contracts/Scsp.DspState.cs` en `Scsp.Dsp.State.cs` ; imbriquer `Instruction` dans `Scsp.Dsp` et actualiser les références. Conserver `DspState`, déjà interne à `Scsp.Dsp`, sans changement de son contenu.

Renommage des types : les 69 tests SCSP existants passent en Debug, dont la comparaison aux vecteurs Mednafen. Aucun nouveau test ni benchmark. Le type du générateur est `Scsp.Accurate`, celui du DSP `Scsp.Dsp`, et celui des instructions pré-décodées `Scsp.Dsp.Instruction`. Les noms historiques dans les résultats précédents désignent les anciennes versions et restent inchangés.

Compilation ciblée SegaEmu Debug après renommage : zéro erreur (154 avertissements). `git diff --check` réussi et aucune référence C# restante à `ScspDsp`, `ScspDspInstruction` ou `ScspAccurateGenerator`. Journaux : `artifacts/scsp-type-rename-Debug.log` et `artifacts/scsp-type-rename-sega-Debug.log`.

## Vérification après cc240fd — demande utilisateur

# **Vérification du SCSP après commit**

Révision examinée : [`cc240fd`](https://github.com/overthetop78/Retro-Media-Lab/tree/cc240fdc4cdb5fc4f26b1bee68460982905b88b9?utm_source=chatgpt.com), branche `osd-support`.

## **1. Organisation et portage**

| Élément                                  | Vérification |
| ---------------------------------------- | ------------ |
| Renommage SaturnScsp → Scsp              | Effectué     |
| Découpage Constants/Contracts/Services   | Correct      |
| Quatre générateurs séparés               | Correct      |
| Nomenclature Accurate                    | Correcte     |
| DSP partagé                              | Effectif     |
| Séparation de la sortie audio            | Effectuée    |
| Déplacement du threading hors de la puce | Effectué     |
| Interpolation PCM Accurate               | Présente     |
| Pile de modulation 64 entrées            | Présente     |
| Délai de modulation de quatre slots      | Présent      |
| LFSR 17 bits                             | Présent      |
| SDIR, EGHOLD, STWINH                     | Exploités    |
| Précalcul du panoramique                 | Effectué     |

Le générateur Accurate exécute bien le DSP avant les 32 voix, conformément à Mednafen. Les envois des voix alimentent donc le prochain échantillon DSP.

## **2. Première anomalie : sortie DAC 18 bits**

Dans `Scsp.Accurate.Sample.cs`, en fin de `RunSample()` :

```
if (Dac18Bit)
{
    left <<= 2;
    right <<= 2;
}

outputLeft = (short)left;
outputRight = (short)right;
```

Le résultat est converti en entier signé 16 bits après avoir été étendu à 18 bits.

Cela peut provoquer un débordement et une inversion du signe. Par exemple, 20 000 devient 80 000, puis 14 464 après conversion en `short`.

Il faut conserver la précision jusqu'à l'étage de conversion de la sortie audio, ou normaliser correctement vers 16 bits.

**Ne pas conserver cette conversion tronquée.**

## **3. Interruptions : correction incomplète**

Dans `Scsp.Interrupts.cs`, le mauvais masque SCSP2 a bien été corrigé.

Cependant, `CheckSoundInterrupts()` continue de parcourir les interruptions et d'appliquer successivement leurs niveaux au M68000.

La dernière interruption parcourue peut donc écraser une interruption de priorité supérieure.

**À corriger :** remplacer ce mécanisme par `RecalculateSoundInterrupt()`, proposé précédemment, sélectionnant le niveau maximal parmi toutes les interruptions activées et en attente.

Le MIDI utilise également cette ancienne méthode. Il bénéficiera directement de la correction.

## **4. DSP : optimisations déjà présentes**

Contrairement à ce que laissait entendre le dernier compte rendu, deux optimisations DSP sont déjà présentes dans le code :

| Optimisation                           | État      |
| -------------------------------------- | --------- |
| Prédécodage des 128 instructions       | Effectué  |
| Suppression de l'interface à delegates | Effectuée |
| Dynarec x64                            | Absent    |
| Dynarec x86                            | Absent    |

Il ne faut donc **pas refaire le prédécodage ni la suppression des delegates**.

L'interpréteur conserve correctement les opérations mémoire différées et les états persistants.

## **5. DMA et MIDI**

| Correction                     | Vérification              |
| ------------------------------ | ------------------------- |
| Direction DMA SCSP2            | Corrigée                  |
| Effacement DGATE               | Corrigé pour la direction |
| Capacité MIDI de quatre octets | Conservée                 |
| Acquittement MIDI en entrée    | Implémenté                |
| Acquittement MIDI en sortie    | Implémenté                |
| Recalcul des priorités IRQ     | Encore incomplet          |

## **6. Autres anomalies et points à nettoyer**

### **6.1. Registres MADRS : accès incomplet dans Accurate**

Dans `Scsp.Registers.cs`, vérifier les conditions héritées des anciens moteurs pour les 32 registres MADRS.

Accurate ne doit pas hériter des restrictions historiques de Legacy ou Pipeline. Le champ MASA du DSP permet bien de sélectionner 32 entrées.

### **6.2. Initialisations inutiles**

Dans `Scsp.Lifecycle.cs`, Accurate initialise également les tables Legacy :

```
if (_useScsp2)
    InitializeScsp2Tables();
else
    InitializeLegacyTables();
```

Éviter cette initialisation lorsque Accurate est sélectionné. Même remarque pour la réinitialisation des 32 slots Legacy.

### **6.3. Imports inutiles**

Le découpage a conservé de nombreux imports superflus, notamment :

```
using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;
```

Dans plusieurs fichiers MIDI, timers, mixage et interruptions, ces imports sont inutilisés.

### **6.4. Sauvegardes**

`Scsp.Dsp.State.cs` ne contient actuellement que `Reset()`.

La sérialisation des états persistants du DSP et du générateur Accurate reste à vérifier avec le système de sauvegarde Saturn. Ne pas considérer ce point comme implémenté.

## **7. Performances et validations**

Le [rapport SCSP](https://github.com/overthetop78/Retro-Media-Lab/blob/cc240fdc4cdb5fc4f26b1bee68460982905b88b9/docs/chips/Audio/Scsp-audit.md?utm_source=chatgpt.com) confirme les 84 points de comparaison et les 69 tests SCSP réussis après renommage.

Cependant, les 60 premières trames de Sega Rally produisent un PCM silencieux. Ce contrôle valide uniquement le démarrage, pas la compatibilité audio en jeu.

## **8. Travail restant**

| Travail                                 | Priorité |
| --------------------------------------- | -------- |
| Corriger la conversion DAC18            | Haute    |
| Corriger la priorité des IRQ            | Haute    |
| Vérifier les 32 registres MADRS         | Haute    |
| Vérifier les sauvegardes                | Haute    |
| Mesurer le DSP actif                    | Haute    |
| Optimiser l'interpréteur DSP restant    | Haute    |
| Optimiser Accurate                      | Haute    |
| Implémenter le dynarec DSP x64          | Haute    |
| Implémenter le dynarec DSP x86          | Haute    |
| Nettoyer les initialisations et imports | Basse    |
| Valider une scène réellement jouable    | Finale   |

**Le portage Accurate est globalement bien réalisé dans les parties examinées.** Quelques défauts restent néanmoins à corriger avant d'attaquer le dynarec.

J'ai contrôlé les sources publiées et le rapport, sans réexécuter personnellement les tests.

### Exécution ordonnée de cette vérification

- [x] 1. Corriger DAC18 sans troncature.
  - [x] Modifier `ScspHardwareTests.cs` : vérifier les sorties positives et négatives extrêmes d’Accurate, avec DAC18 actif/inactif, sur l’entrée externe routée vers la sortie PCM16 ; constater le défaut avant correction.
  - [x] Modifier `Scsp.Accurate.Sample.cs` : normaliser la sortie DAC18 vers le contrat PCM16 existant. Les deux bits ajoutés sont nuls dans la source ; annuler leur extension avant conversion est équivalent à conserver la valeur 16 bits calculée avant cette extension. Ne pas modifier le mixage, l’écrêtage ni les anciens moteurs.
  - [x] Compléter ce relevé avec les résultats ciblés avant/après et la portée de la normalisation.
- [x] 2. Corriger les priorités IRQ.
  - [x] Modifier `Scsp.Interrupts.cs`, les écritures SCI dans `Scsp.Registers.cs` et `Scsp.Scsp2.Registers.cs`, et l’acquittement `Scsp.Midi.cs` pour recalculer une seule fois le niveau maximal de toutes les sources activées/en attente, sans modifier les IRQ principales.
  - [x] Compléter `ScspHardwareTests.cs` avec la priorité simultanée, le masquage, l’acquittement et le changement de SCILV, puis consigner les résultats ciblés ici.
- [x] 3. Vérifier les 32 MADRS.
  - [x] Vérifier et compléter les accès octet/mot/long des 32 MADRS d’Accurate dans `Scsp.Registers.cs` et les tests existants ; ne modifier aucun accès déjà correct. Inscrire les bornes et résultats dans ce relevé.
- [x] 4. Vérifier les sauvegardes.
  - [x] Compléter ce relevé avec le raccordement réel des sauvegardes Saturn, DSP et Accurate, les états réellement sérialisés et les éléments absents ; ne pas annoncer une sauvegarde implémentée à partir de Reset().
- [x] 5. Mesurer le DSP actif.
  - [x] Détailler dans ce relevé le scénario DSP actif et les comparaisons Debug/Release, puis ajouter uniquement la mesure temporaire nécessaire dans le fichier de tests existant ; conserver PCM/états/timings et supprimer cette méthode après usage.
- [x] 6. Optimiser l’interpréteur DSP restant.
  - [x] Détailler ici les transformations justifiées par la mesure et les modifications précises de `Scsp.Dsp.Interpreter.cs` avant application ; conserver le prédécodage et les appels directs déjà présents.
- [x] 7. Optimiser Accurate.
  - [x] Détailler ici les transformations justifiées par les mesures d’Accurate avant modification de ses fichiers ; conserver les comparaisons Mednafen et retirer les candidats sans bénéfice reproductible.
- [x] 8. Implémenter le dynarec DSP x64.
  - [x] Détailler ici les fichiers, émissions et critères différentiels x64 avant création, à partir de l’état DSP stabilisé et du point 14 existant.
- [x] 9. Implémenter le dynarec DSP x86.
  - [x] Détailler ici les fichiers, émissions et critères différentiels x86 après validation x64, puis les réaliser dans cet ordre.
- [x] 10. Nettoyer les initialisations et imports.
  - [x] Modifier `Scsp.Lifecycle.cs` pour éviter les tables et slots Legacy en Accurate ; retirer seulement les imports réellement inutilisés des fichiers SCSP concernés, en conservant les branches conditionnelles.
- [x] 11. Valider une scène réellement jouable.
  - [x] Inscrire ici le média, la scène et le signal audio non nul effectivement validés, avec les mesures correspondantes ; ne pas réutiliser le démarrage silencieux comme validation audio en jeu.

DAC18 — avant : 0/6 cas réussis ; après : 6/6. Valeurs exercées : ±10 000, ±20 000, 32 767 et −32 768. La sortie reste PCM16, avec normalisation exacte de l’extension DAC18 à deux bits nuls, sans wrap ni inversion de signe. Les anciens moteurs et le PCM DAC16 ne sont pas modifiés. Journaux `artifacts/scsp-dac18-before.log` et `artifacts/scsp-dac18-after.log`.

Priorités IRQ — avant : 0/4 moteurs réussissent le contrôle simultané MIDI niveau 5 / logiciel niveau 2 ; après : les quatre passent, avec masquage, réactivation par octet, changement SCILV, acquittement mot/octet et sources hautes regroupées sur le bit 7. Les neuf cas MIDI existants concernés passent également : 13/13. Un seul recalcul écrit le niveau maximal sur le M68000 ; aucune modification des IRQ principales. Journaux `artifacts/scsp-irq-priority-before.log` et `artifacts/scsp-irq-priority-after.log`.

MADRS — les adresses 0x780–0x7BE couvrent déjà les 32 entrées en lecture/écriture octet, mot et long. Le test ciblé passe sans modification de production ; MASA=31 adresse bien MADRS31 et termine une lecture NOFL à l’échantillon suivant. Journal `artifacts/scsp-madrs32.log`. Aucun élargissement de fenêtre arbitraire.

Sauvegardes — vérification statique terminée, fonctionnalité absente : `ManagedCore.SupportsSaveStates` accepte Dreamcast ou `_system` (autres machines), pas `_saturn`. Les fonctions SaveState/LoadState rejettent Saturn avant d’accéder à `_system`. Aucun Save/Load n’est présent dans SaturnMachine, Scsp, le DSP ou Accurate ; `Scsp.Dsp.State.cs` contient seulement Reset(). Donc ni TEMP/MEMS/MIXS/EXTS/EFREG, programme et coefficients, pipeline mémoire, MDEC, ni voix/EG/LFO/pile/phase d’Accurate ne sont sérialisés pour Saturn. Les fichiers de RAM de sauvegarde persistante ne sont pas un savestate. Aucune reprise PCM Saturn n’est annoncée et aucun test de restauration inexistante n’est ajouté. Ce point demandait de vérifier, pas d’implémenter un système de sauvegarde Saturn complet.

Mesure DSP actif — ajouter temporairement dans `ScspHardwareTests.cs` le contrôle `ScspActiveDspMeasurementTemporary` : 128 instructions pré-décodées actives (produits, TEMP/MEMS/EFREG, alternance MRD/MWT sur les pas impairs, NOFL alterné), coefficients/adresses et RAM déterministes. Deux chemins : DSP seul et Accurate avec 32 voix et DSP actif. Une seconde de chauffe, puis cinq fenêtres de 8 192 échantillons ; reset/rejeu identique après chauffe. Mesurer Debug/Release, conserver empreintes PCM/état/RAM hors fenêtre et les journaux. Réutiliser ce même contrôle pour les candidats des points 6 et 7, puis supprimer sa source lors du nettoyage. Ne pas refaire le prédécodage ou la suppression des delegates.

Précision du scénario actif : MVOL=3 afin d’éviter la saturation permanente des 32 voix, et capture des 8 192 sorties PCM dans un tampon réutilisé puis empreinte calculée hors chronométrage. Les premières mesures sans cette capture restent conservées mais ne servent pas à comparer les candidats. Références finales `scsp-active-dsp-reference-{Debug,Release}.log`.

Référence DSP actif (min / moyenne / max, µs/échantillon) :

| Build | DSP seul | Accurate32 + DSP |
|---|---:|---:|
| Debug | 5.162 / 5.294 / 5.524 | 10.030 / 10.580 / 11.457 |
| Release | 1.068 / 1.129 / 1.298 | 1.851 / 1.997 / 2.158 |

Empreintes identiques entre fenêtres et builds : DSP seul état `7BF9BB5960727B78`, RAM `FD92C24DCBFA77A5` ; Accurate32 état DSP `2CCC154E5D6ED6B4`, RAM `D24B9E459A3634A5`, PCM `FECD107556A65DA5`. Les 11 contrôles fonctionnels DAC18/IRQ/MADRS passent aussi en Release. Aucune affirmation de gain à ce stade.

#### Point 6 — candidat DSP, sans nouvelle couche de cache

- [x] Modifier `Services/Dsp/Scsp.Dsp.Interpreter.cs` : déplacer textuellement le corps unchecked d’ExecuteInstruction dans la boucle des 128 instructions d’Execute, avec une seule variable locale `DspState dsp = _dsp` ; supprimer uniquement la méthode devenue inutile. Conserver l’ordre des opérations et l’instruction pré-décodée par référence, les masques, la mémoire différée, MDEC et MIXS. Ce candidat retire 128 appels par échantillon en Debug ; aucun algorithme DSP n’est changé.
- [x] Réexécuter la mesure active identique en Debug/Release et les seuls contrôles DSP/Accurate affectés, comparer empreintes complètes et vecteurs Mednafen ; retirer le candidat si la mesure n’est pas bénéfique ou si la fidélité diverge. Consigner les résultats ici.

Candidat 6.1 (corps inline seulement) : empreintes/vecteurs identiques, mais pas de gain Debug reproductible ; DSP seul environ 5,279 µs contre 5,294, Accurate32 10,923 contre 10,580. L’amélioration apparente Release du chemin complet ne suffit pas à valider ce candidat isolé. Il n’est pas retenu comme optimisation autonome.

- [x] Remplacer ce candidat dans `Scsp.Dsp.Interpreter.cs` par une boucle conservant les registres de travail scalaires dans des variables locales de mêmes types et les sept tableaux dans des références locales pendant les 128 pas ; charger avant la boucle et réécrire tous les scalaires à sa sortie, sans changer l’ordre du pipeline ni les états persistants. Aucun appel externe/callback n’existe entre les pas. Comparer les mêmes empreintes et le coût complet, avec contrôle des transferts en attente et des vecteurs Mednafen, avant conservation.

- [x] Confirmer le candidat DSP local par A/B/B/A uniquement : conserver temporairement les deux DLL Chips candidates et ce fichier candidat dans `artifacts/scsp-dsp-compare`, compiler une fois par build l’interpréteur de référence, puis alterner la DLL de test dans des processus séparés, même test actif. Restaurer la DLL de référence dans finally après chaque série, conserver les journaux, choisir le code seulement après comparaison et supprimer les copies temporaires après décision.

Confirmation A/B/B/A du candidat avec registres locaux :

| Build / chemin | Référence A (µs/échantillon) | Candidat B | Écart du coût |
|---|---:|---:|---:|
| Debug / DSP seul | 5.712 | 4.757 | -16.73 % |
| Debug / Accurate32 + DSP | 12.106 | 11.319 | -6.50 % |
| Release / DSP seul | 1.159 | 0.934 | -19.43 % |
| Release / Accurate32 + DSP | 2.278 | 1.978 | -13.20 % |

Les deux passages B réduisent le coût du DSP seul face aux deux A, dans les deux builds. Le chemin complet Debug reste plus bruité, sans divergence d’empreintes. Sept contrôles DSP/Accurate passent, y compris les 84 vecteurs Mednafen et les transactions mémoire différées. Candidat conservé ; le corps inline seul n’est pas livré séparément. Journaux A1/B1/B2/A2 conservés dans `artifacts/scsp-dsp-compare`.

#### Point 7 — Accurate, profondeur LFO nulle

- [x] Modifier seulement `Scsp.Accurate.Sample.cs` : appeler `GetPitchLfo` et `GetAmplitudeLfo` seulement si leur profondeur respective est non nulle, sinon employer zéro. Le corps des fonctions, le LFSR et l’appel inconditionnel à RunLfo restent inchangés. Aucun état de phase n’est supprimé.
- [x] Comparer seulement le chemin Accurate32 + DSP actif en Debug/Release, ancien/candidat A/B/B/A avec les mêmes DLL et le même banc ; contrôler les vecteurs Mednafen existants, conserver les journaux et retirer le candidat si son bénéfice n’est pas reproductible.

Point 7, A/B/B/A : Accurate32 + DSP actif passe en Debug de 9,971 à 9,989 µs/échantillon (+0,18 %, dispersion, aucun gain revendiqué), et en Release de 1,640 à 1,531 µs (−6,65 %). Les deux B Release sont plus rapides que les deux A ; vecteurs Mednafen et empreintes PCM/DSP/RAM identiques. Le raccourci est conservé pour ce bénéfice Release reproductible, sans prétendre accélérer Debug. RunLfo et le LFSR continuent à chaque slot, même à profondeur nulle. Journaux `artifacts/scsp-dsp-compare/lfo-{A1,B1,B2,A2}-{Debug,Release}.log`.

#### Point 8 — dynarec DSP x64, contrat avant création

Les opérations sont celles de l’interpréteur SCSP validé et de Mednafen RunDSP ; le moteur AICA ne fournit que l’exemple d’utilisation de X64Emitter et des pages de code. Aucun opcode DSP AICA n’est repris. Le fichier optionnel Mednafen `scsp_dsp_dynarec.inc` n’est pas présent dans la copie locale ; le portage des opérations part de RunDSP, pas d’un fichier natif prétendument consulté.

- [x] Créer `Services/Dsp/Scsp.Dsp.Dynarec.cs` : contexte natif séquentiel avec les dix scalaires persistants, MDEC/RBL/RBP, pointeurs temporaires vers les sept tableaux et RAM, longueur RAM, quatre temporaires de calcul ; épinglage uniquement pendant l’appel, aucune adresse managée incorporée au code. Copier les scalaires dans le contexte puis intégralement vers l’état après exécution. Conserver l’avancement final MDEC et l’effacement MIXS. Ajouter le choix interne UseDynarec, sans repli silencieux lorsque choisi.
- [x] Créer `Services/Dsp/Scsp.Dsp.X64.cs` : compiler les 128 instructions pré-décodées en émissions x64 directes avec X64Emitter ; préserver INPUTS illégal, multiplication signée 13×24 bits, shifter 26→24 bits, latences IWT/MRD/MWT et priorité lecture sur écriture, adresses 16/19 bits et bornes RAM. Émettre directement FloatToInt/IntToFloat, sans callback C# par instruction. Employer X64CodeBuffer existant (RW puis RX, table d’unwind du push RBX) sans modifier le composant commun ou la VM SH-4.
- [x] Modifier `Scsp.Dsp.cs`, `Scsp.Dsp.Interpreter.cs`, `Scsp.Dsp.Registers.cs`, `Scsp.Dsp.State.cs` et `Scsp.Lifecycle.cs` : sélectionner interpréteur/natif, invalider/libérer le code sur changement MPRO et Reset, libérer dans Dispose ; ne pas invalider sur COEF/MADRS, chargés à l’exécution. Le défaut reste interpréteur ; les anciens moteurs sont conservés.
- [x] Compléter `ScspHardwareTests.cs` : comparer le x64 réellement exécuté à l’interpréteur, état complet/RAM/PCM, écritures de programme/coefficients/adresses et Reset ; couvrir les conversions et le pipeline mémoire, puis mesurer le DSP actif uniquement. Aucun nouveau fichier de tests permanent.
- [x] Compléter ce relevé avec résultats et réserves x64 avant toute création du backend x86. Raccorder le sélecteur commun dans les options existantes après validation des deux architectures, en réutilisant les libellés existants.

x64 : comparaison différentielle complète sur 64 échantillons, trois microprogrammes pseudo-aléatoires, modifications COEF/MADRS/RBL/RBP, réécriture MPRO et Reset : identique à l’interpréteur, RAM comprise. Les 84 points de comparaison Mednafen passent aussi avec Accurate exécutant réellement le x64 ; aucun appel par instruction à l’interpréteur, conversions émises directement. Les pages sont celles du X64CodeBuffer commun, RW pendant création puis RX, avec unwind RBX ; code invalidé sur MPRO et Reset, ressources libérées dans Dispose.

| x64 natif, coût mesuré | DSP seul (µs/échantillon, moyenne) | Accurate32 + DSP |
|---|---:|---:|
| Debug | 1.182 | 5.388 |
| Release | 1.273 | 1.743 |

Ce premier x64 apporte un gain important en Debug, mais n’améliore pas le DSP seul en Release face à l’interpréteur optimisé (~0,934 µs dans le lot A/B/B/A). Le choix reste explicite et l’interpréteur demeure le défaut : aucun basculement automatique ni gain Release inventé. Journaux `scsp-dsp-x64-{differential,validation}-Debug.log`, `scsp-dsp-x64-validation-Release.log`.

#### Point 9 — backend x86 après validation x64

- [x] Déplacer seulement les émissions DSP communes de `Scsp.Dsp.X64.cs` vers `Scsp.Dsp.Compiler.cs` ; conserver dans X64 les émissions ABI/pointeurs/produit signé 64 bits. Créer `Scsp.Dsp.X86.cs` avec ABI cdecl, sauvegarde EBX/EDI, pointeurs 32 bits et produit signé EDX:EAX suivi de SHRD 12. Les opérations DSP et conversions restent communes, pas un deuxième algorithme.
- [x] Compléter `Scsp.Dsp.Dynarec.cs` avec la sélection selon l’architecture réelle du processus et un propriétaire SafeHandle x86 RW→RX, libéré sur MPRO/Reset/Dispose. Ne pas exécuter des instructions x86 dans un processus x64, et ne pas masquer une architecture non prise en charge par un repli silencieux.
- [x] Réutiliser les comparaisons différentielles et Mednafen dans un processus .NET x86 réel, puis mesurer Debug/Release ; vérifier aussi que la factorisation n’a pas modifié le x64. Conserver les résultats, sans nouveau fichier de tests permanent.
- [x] Modifier `Scsp.cs`, `SaturnMachine.cs`, `ManagedCore.cs`, `OptionConstants.cs` et la base de ressources commune pour exposer le choix DSP interpréteur/dynarec dans les options Saturn existantes ; réutiliser les libellés traduits existants et laisser le défaut interpréteur. La sélection native x86/x64 suit le processus, sans changer l’algorithme des anciens générateurs.

x86 : la sortie VSTest confirme un hôte **32-bit .NET 10.0.12**, et non la seule compilation d’un assembly AnyCPU dans un processus x64. Les comparaisons différentielles et les 84 vecteurs Mednafen passent en Debug et Release. Le contrôle natif vérifie aussi PAGE_EXECUTE_READ par VirtualQuery (aucune page RWX à l’exécution). Six contrôles/scénarios par build, dont quatre mesures interpréteur/natif sur le même processus 32 bits. Le x64 refactorisé repasse les mêmes comparaisons et protections en Release.

| x86, DSP actif | Interpréteur DSP seul | Natif DSP seul | Interpréteur Accurate32+DSP | Natif Accurate32+DSP |
|---|---:|---:|---:|---:|
| Debug | 4.788 µs | 1.193 µs | 9.811 µs | 5.416 µs |
| Release | 1.264 µs | 1.023 µs | 3.147 µs | 2.863 µs |

Ce tableau compare les modes dans le même processus et le même build. Il ne faut pas attribuer une différence brute entre x86 et x64 à la seule architecture : les runtimes installés utilisés sont 10.0.12 et 10.0.15 respectivement. Journaux `artifacts/scsp-dsp-x86-validation-{Debug,Release}.log`.

Raccordement des options DSP : compilation ciblée SegaEmu Debug et Release réussie, zéro erreur. Option Saturn `segaemu_scsp_dsp`, valeurs déjà employées Interpreter/Dynarec, libellé invariant DSP dans la base commune uniquement ; aucun nouveau libellé translatable. Les moteurs utilisant le DSP partagé (Pipeline/Accurate) suivent ce choix. Legacy et SCSP2 gardent leurs capacités historiques, sans leur inventer une intégration DSP supplémentaire. Le défaut demeure interpréteur. Journaux `artifacts/scsp-dsp-options-Sega-{Debug,Release}.log`.

#### Point 10 — nettoyage demandé

- [x] Modifier `Scsp.Lifecycle.cs` : appeler InitializeLegacyTables et réinitialiser les 32 LegacySlot uniquement lorsque le moteur n’est pas Accurate ; ne changer aucun autre chemin d’initialisation ou de reset.
- [x] Modifier uniquement les imports inutilisés dans les fichiers SCSP : retirer l’import M68000 là où aucun type de ce namespace n’est référencé, l’import static SaturnMemoryAccess là où aucune de ses fonctions n’est utilisée, et Numerics/Interop/ExceptionServices là où leurs symboles sont absents. Préserver toute directive conditionnelle et les imports réellement utilisés.
- [x] Vérifier la compilation ciblée Debug/Release et les contrôles existants de reset/génération Accurate concernés, sans benchmark de nettoyage ni campagne générale. Consigner les résultats et retirer les copies DLL/source des comparaisons temporaires en conservant leurs journaux.

Imports retirés : 84 directives dans le seul dossier SCSP ; les appels T1/T2/T3 et le type SaturnC68kInterface gardent leurs imports dans les fichiers concernés. Aucune directive conditionnelle SCSP à supprimer.

Nettoyage : quatre contrôles ciblés passent dans chaque build après compilation Chips Debug/Release, dont constructeur/reset du SCSP Accurate, vecteurs Mednafen interpréteur/natif et différentiel natif. Aucun benchmark de nettoyage. La source temporaire de mesure et les six copies DLL ainsi que le fichier candidat sont retirés ; les journaux A/B/B/A et natifs sont conservés. Aucun nouveau projet ni fichier de tests permanent créé. Pas de re-compilation pour la seule suppression de cette méthode temporaire.

#### Point 11 — scène en jeu, contrôle borné

- [x] Ajouter temporairement dans `SaturnScspHostTests.cs` un contrôle Sega Rally PAL via ManagedCore, Accurate et DSP dynarec x64, 800 trames au maximum : impulsions Start/A pendant les 400 premières, puis A maintenu. Vérifier le moteur réellement sélectionné, le flux PCM non nul et enregistrer une capture brute finale avec sa géométrie ; fermer le cœur dans finally. Consigner ce qui est effectivement visible, sans qualifier une image de menu de scène jouable.
- [x] Si la capture montre une scène jouable, comparer la même séquence avec le DSP interprété ; sinon conserver le constat précis et ne pas modifier un autre composant pour forcer cette validation SCSP. Supprimer la méthode temporaire et sa session après usage, conserver le journal et la capture utile.

Premier contrôle, 800 trames : 705 600 échantillons stéréo, 629 513 valeurs PCM non nulles ; capture `artifacts/scsp-attract-frame800.png` examinée, elle montre une démonstration 3D avec « Press Start Button ». Ce n’est pas encore une scène pilotée : aucune validation jouable annoncée.

- [x] Prolonger seulement la séquence temporaire de `SaturnScspHostTests.cs` à 1 200 trames, avec Start sur 800–807, impulsions A jusqu’à 1 000 puis A maintenu ; conserver les 800 premières entrées déjà définies. Exécuter les deux choix DSP sur le même CUE et la même séquence, enregistrer PCM et images séparés, vérifier visuellement la scène finale. Aucun correctif de CPU/vidéo/CD hors SCSP.

À 1 200 trames, les deux modes produisent exactement 1 058 400 échantillons, 1 244 562 valeurs non nulles, PCM `FFA3A8D0569D328B` et image brute SHA-256 `b47da91c31ac442aa3e68367bb87b6600586bf3b451672cc8a5837ffdee286c6`. La capture montre maintenant le titre « Press Start Button », pas encore une course. Les commandes ont bien quitté la démonstration ; un second Start est nécessaire sur cet écran.

- [x] Prolonger la séquence temporaire à 1 600 trames, ajouter Start sur 1 200–1 207 puis des impulsions A jusqu’à 1 440 et A maintenu ensuite. Garder les 1 200 premières entrées, isoler les sessions des deux modes pour leur donner le même état persistant initial, puis vérifier la capture avant de qualifier la scène.

À 1 600 trames, la capture montre le menu « SELECT GAME » et indique explicitement « CONFIRM WITH C BUTTON ». Les impulsions A ne confirment pas ce menu. Le flux audio est actif et le noyau n’a pas planté, mais cette image ne valide toujours pas une course.

- [x] Prolonger la séquence temporaire à 2 000 trames avec les confirmations C (bit 11 du pad Saturn existant) sur 1 600–1 839, puis A maintenu ; utiliser deux sessions finales neuves, une par mode. Vérifier l’image de course avant la comparaison finale, puis retirer le contrôle temporaire et toutes ses sessions dédiées.

À 2 000 trames, la confirmation C a quitté le menu, mais la capture est une transition blanche. Pas de course déclarée sur cette image.

- [x] Dernier contrôle borné : prolonger seulement la durée à 3 000 trames, mêmes entrées jusqu’à 2 000 puis A maintenu, deux sessions neuves et captures à 2 400/2 800/3 000. Si aucune course n’est visible, consigner la limite de validation plutôt que modifier le CPU, le CD ou la vidéo hors périmètre. Aucun nouveau scénario de jeu après cette limite.

#### Course réellement jouable — résultat final

Média : `G:/Retro/CDROM/Sega/Saturn/Sega Rally Championship (Europe) (Made in EU)/Sega Rally Championship (Europe) (Made in EU).cue`. ManagedCore, PAL 50 Hz, BIOS HLE existant sans ROM externe, générateur Accurate, deux sessions neuves et séparées, mêmes 3 000 trames/entrées. Capture finale examinée : course active, HUD chronomètre/compte à rebours, position 15/15 et route visible, sans « Press Start ». Il s’agit du SCSP dans la machine SegaEmu complète, hors restitution WASAPI : le mode exclusif d’Emby n’intervient pas.

| DSP | Trames | Échantillons stéréo | Valeurs PCM non nulles | Empreinte PCM |
|---|---:|---:|---:|---|
| Interpréteur | 3 000 | 2 646 000 | 4 203 660 | `3585A10BD029BA13` |
| Dynarec x64 | 3 000 | 2 646 000 | 4 203 660 | `3585A10BD029BA13` |

Le compte est exactement 60 secondes émulées à 44 100 Hz. Les images brutes finales ont été comparées octet par octet : identiques, SHA-256 `ecbd30f06c834825a32ee62ae13de92a14e5cf546952a660027986c94fbc1674`. Captures sans perte conservées : `artifacts/scsp-playable-False.png` et `artifacts/scsp-playable-True.png`, ainsi que les étapes déjà examinées. Journaux `artifacts/scsp-playable-{interpreter,native}3000-Release.log`. Durées murales observées 24,084 s et 24,935 s : elles incluent le démarrage/JIT et ne sont pas un benchmark FPS A/B.

Séquence reproductible (numéros de trame commençant à zéro, bits du pad existant ; 8=Start, 1=A, 1<<11=C) :
```csharp
uint buttons = frame < 400 ? (frame % 60 < 8 ? 8u : frame % 60 < 16 ? 1u : 0u)
    : frame < 800 ? 1u : frame < 808 ? 8u : frame < 1000 ? (frame % 40 < 8 ? 1u : 0u)
    : frame < 1200 ? 1u : frame < 1208 ? 8u : frame < 1440 ? (frame % 40 < 8 ? 1u : 0u)
    : frame < 1600 ? 1u : frame < 1840 ? (frame % 40 < 8 ? 1u << 11 : 0u) : 1u;
```

La méthode de contrôle média est retirée après fermeture des cœurs ; ses sessions dédiées sont nettoyées. Aucune modification CPU, CD ou vidéo n’a été réalisée pour la navigation. Les captures/logs sont conservés. Le contrôle VirtualQuery est conservé dans la régression native, avec les comparaisons d’état/RAM ; sa suppression a été refusée par la revue automatique car elle aurait affaibli la validation. Le nettoyage final conserve donc les assertions de protection et supprime seulement les contrôles réellement temporaires.

Bilan de cette vérification : DAC18 normalisé sans wrap, priorité IRQ globale corrigée, 32 MADRS vérifiés déjà fonctionnels, absence de savestates Saturn explicitement constatée ; DSP interprété optimisé, Accurate optimisé sans changer ses phases ; dynarecs x64/x86 natifs exécutés et comparés, conversions natives et protections validées ; nettoyage limité au SCSP, scène de course validée. L’interpréteur DSP reste le défaut, car le premier x64 ne démontre pas de gain Release sur le DSP seul. La sauvegarde Saturn n’est toujours pas implémentée et n’est pas présentée comme telle. Aucun benchmark global, aucune compilation des 24 modules, aucun fichier de tests permanent supplémentaire.

## Optimisation du dynarec après fb3417e — analyse utilisateur

# **Analyse du dynarec DSP SCSP**

J'ai récupéré le dernier commit [`fb3417e`](https://github.com/overthetop78/Retro-Media-Lab/tree/fb3417e9cf355d8cc0e466db725adb53b034c659?utm_source=chatgpt.com).

**Je vois plusieurs raisons concrètes pour lesquelles le dynarec SCSP peut être plus lent que l'interpréteur optimisé.** Son code généré est beaucoup trop dépendant des accès mémoire.

## **1. Les registres DSP ne sont pas conservés dans les registres du processeur hôte**

Dans `Scsp.Dsp.Compiler.cs` :

```
private void Load(string name, X64Register register)
    => _a.Load(Rbx, Offset(name), register, Dword);

private void Store(string name, X64Register register)
    => _a.Store(register, Rbx, Offset(name), Dword);
```

Presque chaque opération DSP recharge et sauvegarde ses valeurs dans `NativeContext`.

Cela concerne notamment :

- `Inputs`, `Shifted`, `YReg`, `FrcReg`.
- `AdrsReg`, `MrdValue`, `IoAddr`.
- `SignedInput`, `ShifterOutput`, `TempValue`, `Exponent`.

Même les variables intermédiaires sont stockées en mémoire.

Or l'interpréteur optimisé conserve désormais ces valeurs dans des variables locales, que le JIT .NET peut placer dans les registres du processeur.

**Le dynarec réintroduit précisément les accès mémoire que nous avions cherché à supprimer dans l'interpréteur.**

## **2. Les performances réelles sont dans l'audit**

J'ai retrouvé les mesures manquantes dans `Scsp-audit.md`.

| DSP actif seul            | Debug    | Release  |
| ------------------------- | -------- | -------- |
| Interpréteur x64 optimisé | 4,757 µs | 0,934 µs |
| Dynarec x64               | 1,182 µs | 1,273 µs |
| Interpréteur x86          | 4,788 µs | 1,264 µs |
| Dynarec x86               | 1,193 µs | 1,023 µs |

Le x64 est environ quatre fois plus rapide en Debug, mais présente un surcoût de 36,3 % en Release sur ces mesures. Le x86, lui, réduit son coût de 19,1 % en Release.

Les mesures x64 ne proviennent toutefois pas d'une comparaison A/B alternée, contrairement à celles de l'optimisation initiale.

## **3. Optimisations à effectuer dans le dynarec**

### **3.1. Allocation des registres hôtes**

**Fichiers :** `Scsp.Dsp.Compiler.cs`, `Scsp.Dsp.X64.cs`, `Scsp.Dsp.X86.cs`.

Pour x64, une allocation possible serait :

| Registre hôte | Utilisation          |
| ------------- | -------------------- |
| RBX           | Contexte DSP         |
| R12D          | Accumulateur Shifted |
| R13D          | Inputs               |
| R14D          | YReg                 |
| R15D          | FrcReg               |
| ESI           | AdrsReg              |
| EDI           | MdecCt               |

Les registres persistants doivent être chargés au prologue et sauvegardés à l'épilogue.

Adapter les sauvegardes des registres non volatils et les informations d'unwind Windows.

Pour x86, réaliser une allocation distincte adaptée au nombre inférieur de registres disponibles. Ne pas imposer la stratégie x64 au backend x86.

### **3.2. Supprimer les traitements mémoire inutiles**

`EmitPendingMemory()` est systématiquement émis pour chacune des 128 instructions.

Il génère deux chemins conditionnels complets, incluant la conversion Unpack, même lorsque le microprogramme ne demande aucun transfert.

Analyser à la compilation la succession des opérations MRD/MWT pour spécialiser les étapes dont l'état est connu.

Attention : préserver les opérations différées entre échantillons, notamment au passage de l'instruction 127 à l'instruction 0 et lorsque MRD/MWT sont simultanés.

### **3.3. Supprimer les calculs temporaires inutilisés**

Dans `Emit()` :

```
Load("MdecCt", Rax);
Immediate(Add, op.Tra, Rax);
Immediate(And, 127, Rax);
ReadIndexed("Temp");
Sign(24, Rax);
Store("TempValue", Rax);
```

TEMP est systématiquement chargé, même lorsqu'il n'alimente ni X ni l'additionneur.

La lecture peut être omise si :

```
bool needsTemp =
    op.Xsel == 0 ||
    (op.Zero == 0 && op.Bsel == 0);
```

De même, `SignedInput` et `ShifterOutput` ne doivent être matérialisés que lorsque leurs consommateurs en ont besoin.

Conserver impérativement les mises à jour des registres persistants, même lorsqu'elles ne sont pas immédiatement utilisées.

### **3.4. Précalculer les paramètres circulaires**

Ces opérations sont émises à chaque instruction concernée :

```
Load("Rbl", Rcx);
Move(0x2000, Rdx);
_a.ShiftByCl(Left, Rdx, Dword);
Immediate(Subtract, 1, Rdx);
```

Calculer une seule fois par échantillon :

```
uint ringMask = (0x2000u << rbl) - 1;
uint ringBase = (uint)rbp << 12;
```

RBL, RBP et MDEC ne changent pas pendant les 128 instructions.

Ne pas invalider le dynarec lors de leur modification : leurs valeurs doivent rester dynamiques.

### **3.5. Réduire les rechargements de pointeurs**

Chaque accès TEMP, MEMS, MIXS, RAM, COEF ou MADRS recharge actuellement son pointeur depuis `NativeContext`.

Conserver les pointeurs les plus utilisés dans les registres hôtes disponibles, particulièrement en x64.

Mesurer cette optimisation conjointement avec l'allocation des registres DSP afin d'éviter une pression excessive sur les registres.

### **3.6. Réduire la taille du code généré**

Remplacer les séquences de branchements courts du shifter et des conversions Pack/Unpack par des instructions conditionnelles `CMOV` lorsque cela réduit effectivement le coût.

Le dynarec AICA peut servir de référence technique pour ces émissions, mais **pas pour les algorithmes de conversion SCSP**.

## **4. Ordre des optimisations**

| Priorité | Modification                                     |
| -------- | ------------------------------------------------ |
| 1        | Registres DSP conservés dans les registres hôtes |
| 2        | Spécialisation des transferts mémoire différés   |
| 3        | Suppression des calculs et lectures inutiles     |
| 4        | Précalcul RBL/RBP                                |
| 5        | Optimisation des pointeurs                       |
| 6        | Réduction des branchements et du code généré     |

Mesurer chaque candidat avant/après en Debug et Release, conserver uniquement les gains démontrés et réutiliser les comparaisons différentielles existantes.

**Le problème du dynarec actuel est qu'il traduit les opérations DSP en instructions natives, mais sans véritable optimisation de l'utilisation des registres hôtes.**

Ces causes sont identifiées dans le code effectivement consulté. Leur contribution individuelle au ralentissement reste à mesurer.

### Actions ordonnées

- [x] Référence et contrôle communs aux six candidats.
  - [x] Ajouter temporairement dans `ScspHardwareTests.cs` une mesure du DSP natif seul, microprogrammes dense et à consommateurs partiels, même RAM/coefficients/MADRS, chauffe puis cinq fenêtres fixes ; enregistrer état/RAM et taille du code hors chronométrage. Exécuter x64/x86, Debug/Release, réutiliser les deux comparaisons natives existantes. Aucun benchmark de machine complète.
- [x] 1. Registres DSP hôtes.
  - [x] Modifier `Scsp.Dsp.Compiler.cs`, `Scsp.Dsp.X64.cs`, `Scsp.Dsp.X86.cs` et la référence unwind de `Scsp.Dsp.Dynarec.cs` : Load/Store/Set utilisent les registres persistants lorsqu’alloués ; x64 R12D=Shifted, R13D=Inputs, R14D=YReg, R15D=FrcReg, ESI=AdrsReg, EDI=MdecCt ; x86 ESI=Shifted et EBP=Inputs, EBX contexte/EDI pointeur conservés. Charger/sauvegarder au prologue/épilogue, adapter les pushes, l’argument cdecl et l’unwind x64.
  - [x] Comparer fidélité et coûts avant/après, conserver uniquement les allocations bénéfiques et documenter les valeurs.
- [x] 2. Transferts différés.
  - [x] Modifier `Scsp.Dsp.Compiler.cs` : conserver l’étape 0 générale pour l’état entrant arbitraire, propager à la compilation la connaissance de NeedRead/NeedWrite après chaque instruction ; émettre seulement la lecture, l’écriture ou le contrôle encore nécessaire. Préserver la priorité lecture, une écriture restant pendante, les requêtes simultanées et la frontière 127→0.
  - [x] Modifier le test différentiel existant dans `ScspHardwareTests.cs` : ajouter une chaîne de 128 MRD/MWT simultanés puis un programme nul, pour contrôler l’écriture pendante et 127→0 ; réutiliser les comparaisons natives et mesurer le candidat isolé, consigner les résultats.
- [x] 3. Consommateurs des temporaires.
  - [x] Modifier la mesure temporaire dans `ScspHardwareTests.cs` : porter les fenêtres de 16 384 à 131 072 échantillons, les premières fenêtres étant trop courtes ; conserver strictement les mêmes versions A/B et comparer les binaires alternés.
  - [x] Modifier `Scsp.Dsp.Compiler.cs` : lire TEMP seulement si Xsel=0 ou Zero=0/Bsel=0 ; matérialiser SignedInput seulement pour Xsel, Yrl ou Adrl avec Shift!=3 ; matérialiser ShifterOutput seulement pour Frcl/Ewt/Twt/Mwt ou Adrl avec Shift=3. Continuer les mises à jour des registres persistants ; mesurer et vérifier séparément.
- [x] 4. Paramètres circulaires.
  - [x] Modifier `Scsp.Dsp.Dynarec.cs` et `Scsp.Dsp.Compiler.cs` : calculer RingMask/RingBase une fois lors de la construction du contexte de chaque échantillon, conserver RBL/RBP dynamiques, remplacer leurs calculs répétés dans les instructions ; mesurer et vérifier.
- [x] 5. Pointeurs.
  - [x] Modifier `Scsp.Dsp.Compiler.cs` et `Scsp.Dsp.X64.cs` : utiliser les registres libres pour les pointeurs les plus fréquents, avec l’allocation DSP du point 1 conservée et l’unwind adapté si RBP est employé ; ne pas imposer cette allocation au x86 déjà occupé. Mesurer l’ensemble et conserver seulement un bénéfice démontré.
- [x] 6. Branches et taille.
  - [x] Modifier les émissions du shifter et Pack/Unpack dans `Scsp.Dsp.Compiler.cs` pour comparer CMOV aux branches actuelles, sans changer les algorithmes SCSP ; mesurer, comparer tailles et états, retirer toute variante non bénéfique.
- [x] Clôture.
  - [x] Compléter ce relevé avec chaque résultat avant/après et les candidats retenus/retirés ; retirer la seule méthode temporaire de mesure et les copies de comparaison, conserver journaux et contrôles natifs de non-régression. Aucun commit sans demande.

### Point 1 — résultats alternés A/B/B/A

Coût en ns/échantillon, DSP seul. A = avant, B = allocation hôte. Les quatre passages et leurs cinq fenêtres sont conservés dans `artifacts/scsp-native-opt-1-paired-*.log`.

| Architecture / build / programme | A1 | B1 | B2 | A2 | Écart des moyennes B/A |
|---|---:|---:|---:|---:|---:|
| x64 Debug / dense | 1059.61 | 1077.95 | 1028.41 | 1326.49 | -11.72 % |
| x64 Debug / partiel | 978.28 | 958.98 | 963.70 | 1080.72 | -6.62 % |
| x64 Release / dense | 950.38 | 957.28 | 1154.54 | 1157.77 | +0.17 % |
| x64 Release / partiel | 878.08 | 776.55 | 741.26 | 1008.59 | -19.55 % |
| x86 Debug / dense | 1144.24 | 878.58 | 882.60 | 1019.09 | -18.59 % |
| x86 Debug / partiel | 1142.70 | 801.72 | 778.76 | 1000.56 | -26.26 % |
| x86 Release / dense | 901.06 | 1079.74 | 914.48 | 858.66 | +13.33 % |
| x86 Release / partiel | 928.55 | 722.59 | 683.77 | 959.28 | -25.50 % |

Allocation retenue : bénéfice reproduit sur les programmes partiels et en x86 ; le programme dense x64 reste proche de la référence et ne démontre pas de gain isolé. Le premier passage Debug x64 défavorable ne se reproduit pas dans le contrôle alterné. États et RAM identiques ; les deux comparaisons différentielles natives passent en processus x64 et x86. Aucun gain FPS revendiqué.

### Point 2 — spécialisation des transferts

Les étapes générales ne subsistent qu’à l’entrée et lorsque l’écriture pendante est inconnue. Une lecture connue conserve la priorité et laisse l’écriture pendante. La chaîne simultanée MRD/MWT et le programme nul suivant sont ajoutés au test différentiel existant. Les quatre exécutions x64/x86 Debug/Release passent chacune les deux contrôles différentiels et les deux mesures.

| Architecture / build | Dense ns/échantillon | Partiel ns/échantillon |
|---|---:|---:|
| x64 Debug | 814.45 | 707.02 |
| x64 Release | 769.64 | 648.44 |
| x86 Debug | 1027.54 | 784.39 |
| x86 Release | 681.45 | 581.79 |

Empreintes inchangées. Le passage dense x86 Debug est contrôlé séparément en B/A/A/B avant décision, car il est défavorable dans ce premier relevé. Journaux `artifacts/scsp-native-opt-2-*.log`.

Contrôle x86 Debug B/A/A/B : dense A=968.18/998.46, B=865.91/839.80 ns (−13.27 % sur les moyennes) ; partiel A=1102.41/865.88, B=811.40/779.56 ns (−19.17 %). Spécialisation retenue, la régression du premier passage ne se reproduit pas.

### Point 3 — temporaires, contrôle A/B/B/A prolongé

| Architecture / build / programme | A1 | B1 | B2 | A2 | Écart B/A |
|---|---:|---:|---:|---:|---:|
| x64 Debug / dense | 888.71 | 915.48 | 1013.95 | 961.65 | +4.27 % |
| x64 Debug / partiel | 970.74 | 782.25 | 746.00 | 848.76 | -16.01 % |
| x64 Release / dense | 771.54 | 831.60 | 762.08 | 868.06 | -2.80 % |
| x64 Release / partiel | 809.95 | 627.21 | 580.21 | 734.38 | -21.82 % |
| x86 Debug / dense | 936.74 | 859.38 | 851.57 | 987.84 | -11.10 % |
| x86 Debug / partiel | 840.27 | 859.12 | 691.85 | 809.57 | -5.99 % |
| x86 Release / dense | 757.97 | 862.55 | 698.32 | 745.58 | +3.81 % |
| x86 Release / partiel | 589.51 | 646.87 | 627.17 | 631.55 | +4.34 % |

Programme dense : code généré inchangé (37 976 octets x64, 31 847 x86), ses écarts temporels mesurent donc la dispersion. Programme partiel : 32 336→27 898 octets x64, 27 386→23 492 x86. Conservation x64, gain partiel reproduit ; retrait x86 faute de bénéfice en Release. Les comparaisons différentielles et les empreintes restent identiques.

- [x] Retrait du candidat 3 x86 avant le point 4 : modifier `Scsp.Dsp.X86.cs` et `Scsp.Dsp.Compiler.cs` pour conserver les émissions antérieures x86 ; le x64 garde la suppression des temporaires inutilisés.

### Point 4 — paramètres circulaires par échantillon

| Architecture / build / programme | Avant ns | Après ns | Écart |
|---|---:|---:|---:|
| x64 Debug / dense | 964.72 | 906.02 | -6.08 % |
| x64 Debug / partiel | 764.13 | 750.76 | -1.75 % |
| x64 Release / dense | 796.84 | 767.18 | -3.72 % |
| x64 Release / partiel | 603.71 | 497.49 | -17.59 % |
| x86 Debug / dense | 962.29 | 869.10 | -9.68 % |
| x86 Debug / partiel | 824.92 | 709.70 | -13.97 % |
| x86 Release / dense | 751.77 | 676.51 | -10.01 % |
| x86 Release / partiel | 610.53 | 601.61 | -1.46 % |

Retenu. Les deux comparaisons différentielles passent dans les quatre combinaisons architecture/build, notamment RBL/RBP modifiés à chaque échantillon. Empreintes état/RAM inchangées. Le microprogramme mesuré utilise TABLE=1 : ces coûts mesurent le précalcul de la base ; le masque circulaire est couvert fonctionnellement, sans gain isolé revendiqué. Journaux `artifacts/scsp-native-opt-4-*.log`.

- [x] Contrôle du point 5 : conserver les versions des seuls fichiers `Scsp.Dsp.Compiler.cs` et `Scsp.Dsp.X64.cs` pour comparer directement les binaires Debug x64 A/B/B/A, le premier relevé dense étant défavorable ; écrire les résultats ici avant décision.

### Point 5 — pointeurs x64

TEMP/COEF/MADRS conservés en R8/R9/R11 ; aucune sauvegarde supplémentaire ni changement unwind. Allocation x86 inchangée.

| Build / programme | Avant ns | Après ns | Écart |
|---|---:|---:|---:|
| Debug / dense | 906.02 | 1015.93 | +12.13 % |
| Debug / partiel | 750.76 | 648.61 | -13.61 % |
| Release / dense | 767.18 | 676.43 | -11.83 % |
| Release / partiel | 497.49 | 481.34 | -3.25 % |

Contrôle alterné Debug x64 :

| Programme | A1 | B1 | B2 | A2 | Écart B/A |
|---|---:|---:|---:|---:|---:|
| dense | 954.72 | 963.13 | 780.87 | 1137.41 | -16.64 % |
| partiel | 797.47 | 643.92 | 641.45 | 788.63 | -18.96 % |

Retenu : gain confirmé par le contrôle ; états/RAM et goldens du générateur inchangés. Le test différentiel x86 passe après le changement du helper commun. Journaux `artifacts/scsp-native-opt-5-*.log`.

### Point 6 — CMOV

| Architecture / build / programme | Avant ns | CMOV ns | Écart |
|---|---:|---:|---:|
| x64 Debug / dense | 1015.93 | 963.19 | -5.19 % |
| x64 Debug / partiel | 648.61 | 792.70 | +22.22 % |
| x64 Release / dense | 676.43 | 844.36 | +24.83 % |
| x64 Release / partiel | 481.34 | 626.31 | +30.12 % |
| x86 Debug / dense | 869.10 | 757.17 | -12.88 % |
| x86 Debug / partiel | 709.70 | 696.39 | -1.88 % |
| x86 Release / dense | 676.51 | 734.15 | +8.52 % |
| x86 Release / partiel | 601.61 | 603.07 | +0.24 % |

Candidat retiré : réduction de taille, mais absence de bénéfice commun et dégradation Release dans les deux architectures. Aucun algorithme de conversion modifié. Les quatre séries fonctionnelles passent (état, RAM, goldens Accurate). Code dense/partiel x64 : 36 522/27 410→35 002/26 958 octets ; x86 : 31 463/27 002→29 843/26 150. Ces essais ne justifient pas de conserver CMOV. Journaux `artifacts/scsp-native-opt-6-*.log`.

- [x] Clôture de la mesure : restaurer `Scsp.Dsp.Compiler.cs` depuis la version retenue au point 5 ; construire uniquement les tests Chips Debug/Release, contrôler les deux comparaisons différentielles x64/x86, comparer avant/après final en A/B/B/A sur les mêmes fenêtres prolongées. Conserver les journaux, puis retirer le contrôle temporaire et les copies.

### Complément de comparaison du point 2

| Architecture / build / programme | Avant (point 1 alterné) ns | Après ns | Écart |
|---|---:|---:|---:|
| x64 Debug / dense | 1053.18 | 814.45 | -22.67 % |
| x64 Debug / partiel | 961.34 | 707.02 | -26.45 % |
| x64 Release / dense | 1055.91 | 769.64 | -27.11 % |
| x64 Release / partiel | 758.90 | 648.44 | -14.56 % |
| x86 Debug / dense | 880.59 | 1027.54 | +16.69 % |
| x86 Debug / partiel | 790.24 | 784.39 | -0.74 % |
| x86 Release / dense | 997.11 | 681.45 | -31.66 % |
| x86 Release / partiel | 703.18 | 581.79 | -17.26 % |

Ces premières fenêtres de 16 384 échantillons sont plus dispersées que les fenêtres prolongées de 131 072 employées à partir du contrôle du point 3. Le résultat défavorable x86 Debug est remplacé pour la décision par le contrôle alterné détaillé au point 2, pas masqué.

### Résultat final — code initial fb3417e contre lot retenu

Même contrôle temporaire pour les deux binaires : RAM de 512 Kio, 128 instructions, entrées/coefficients/MADRS identiques, 0,5 s de chauffe, puis cinq fenêtres de 131 072 échantillons par passage, 1 024 échantillons de reprise avant chaque fenêtre, ordre A/B/B/A. Chronométrage sans compilation native ni calcul d’empreinte ; coût incluant le même raccordement managé et la même alimentation MIXS/EXTS. Il s’agit du DSP seul, pas de FPS machine.

| Architecture / build / programme | Avant ns/échantillon | Après ns/échantillon | Écart de coût |
|---|---:|---:|---:|
| x64 Debug / dense | 1120.83 | 812.12 | -27.54 % |
| x64 Debug / partiel | 1125.46 | 788.71 | -29.92 % |
| x64 Release / dense | 1083.53 | 852.20 | -21.35 % |
| x64 Release / partiel | 973.51 | 515.04 | -47.09 % |
| x86 Debug / dense | 985.59 | 856.86 | -13.06 % |
| x86 Debug / partiel | 1102.60 | 792.85 | -28.09 % |
| x86 Release / dense | 1010.13 | 756.17 | -25.14 % |
| x86 Release / partiel | 1166.63 | 662.00 | -43.26 % |

Chaque moyenne regroupe dix fenêtres. Les empreintes état/RAM sont identiques sur toutes les fenêtres A/B de chaque scénario. Les deux tests permanents passent en Debug et Release, dans de vrais processus x64 et x86 (8 exécutions ciblées réussies) :

- `DspNativeMatchesInterpreterAcrossProgramsMemoryAndReset` compare tous les registres/tableaux DSP et la RAM à chaque échantillon, programmes changés, reset, RBL/RBP/COEF/MADRS dynamiques, chaînes MRD/MWT et passage au programme nul ; vérifie aussi la protection RX du code natif.
- `AccurateNativeMatchesOriginalMednafen` compare les références PCM, générateur, DSP et RAM des scènes Accurate existantes.

Retenus : registres DSP x64/x86, transferts différés spécialisés, temporaires inutilisés supprimés en x64 seulement, paramètres circulaires par échantillon, pointeurs fréquents en x64. Retirés : suppression de temporaires x86 et candidat CMOV. Aucun algorithme DSP ou réglage par défaut modifié, aucun repli interpréteur ajouté.

Journaux finaux : `artifacts/scsp-native-opt-final-*.log` ; journaux individuels : `artifacts/scsp-native-opt-0-*` à `scsp-native-opt-6-*`. Aucun benchmark de machine complète, aucun nouveau fichier permanent de tests.

Nettoyage effectué : seule méthode de mesure temporaire retirée de `ScspHardwareTests.cs`, répertoire de copies `artifacts/scsp-native-opt-backup` supprimé, journaux conservés. Le test différentiel permanent reste enrichi du cas MRD/MWT. Pas de recompilation déclenchée pour ce retrait sans changement de production. Aucun commit effectué.

## Comparaison interpréteur et FPS finaux — demande complémentaire

- [x] DSP seul, mêmes programmes.
  - [x] Ajouter temporairement dans `tests/RetroMediaLab.Chips.Tests/SegaEmu/ScspHardwareTests.cs` une comparaison interpréteur/natif A/B/B/A des programmes dense et partiel précédents, 0,5 s de chauffe et cinq fenêtres de 131 072 échantillons ; comparer les empreintes état/RAM, mesurer x64/x86 Debug/Release, consigner les coûts et écarts ici.
- [x] Sega Rally final.
  - [x] Ajouter temporairement dans `tests/RetroMediaLab.LocalEmulationTests/Emulation/SaturnScspHostTests.cs` une mesure de la machine ManagedCore complète, média PAL et séquence de 3 000 images déjà conservés, Accurate, DSP interprété puis natif x64, Debug/Release ; mesurer les 200 dernières images en dix fenêtres de vingt, publier min/moy/max et empreintes PCM/image, disposer chaque cœur en finally. Réutiliser les assemblies existantes et construire seulement les projets concernés.
- [x] Clôture.
  - [x] Compléter ce document avec les résultats ; retirer les deux méthodes temporaires et leurs sessions après fermeture des cœurs, conserver les journaux. Ne modifier aucune source de production, aucun commit.

### DSP seul — interpréteur contre dynarec final

Comparaison directe I/N/N/I, mêmes programmes dense/partiel et même protocole que la dernière comparaison native : cinq fenêtres de 131 072 échantillons par passage, chauffe 0,5 s, reprise 1 024 échantillons ; alimentation MIXS/EXTS comprise, compilation et empreintes exclues du temps.

| Architecture / build / programme | Interpréteur ns/échantillon | Dynarec ns/échantillon | Écart de coût |
|---|---:|---:|---:|
| x64 Debug / dense | 4698.11 | 778.90 | -83.42 % |
| x64 Debug / partiel | 4708.77 | 643.24 | -86.34 % |
| x64 Release / dense | 1027.53 | 617.13 | -39.94 % |
| x64 Release / partiel | 1207.85 | 511.34 | -57.67 % |
| x86 Debug / dense | 5386.14 | 764.84 | -85.80 % |
| x86 Debug / partiel | 5263.55 | 697.27 | -86.75 % |
| x86 Release / dense | 1362.79 | 629.95 | -53.78 % |
| x86 Release / partiel | 1446.22 | 601.67 | -58.40 % |

Les huit scénarios passent ; les empreintes de l’état DSP complet et de la RAM sont contrôlées à chaque fenêtre et identiques entre interpréteur et natif. Processus réellement x64 et x86. Journaux `artifacts/scsp-interpreter-compare-{x64,x86}-{Debug,Release}.log`. Ces résultats locaux ne sont pas des FPS machine.

### Sega Rally — résultats finaux, mise à jour progressive

Machine SegaEmu complète via ManagedCore, processus x64, générateur Accurate, SH-2 Saturn interprétés, audio C68k existant ; seul le moteur DSP varie. Sega Rally Championship Europe, PAL 50 Hz, BIOS HLE, mêmes entrées de la séquence conservée, sessions neuves et séparées. Rendu logiciel Saturn et publication d’images CPU inclus, hors interface RML/WPF et hors WASAPI ; aucun backend GPU prétendu. Pas de limiteur.

2 800 images de préparation, puis 200 images de course, dix fenêtres de vingt. Le temps cumule les appels RunFrame ; empreintes PCM/image et préparation des entrées hors chronométrage. Moyenne = 200 / temps total, min/max = fenêtres de vingt images.

| Build | DSP | FPS min | FPS moyen | FPS max |
|---|---|---:|---:|---:|
| Debug | Interpréteur | 19.703 | 20.478 | 21.182 |
| Debug | Dynarec DSP x64 | 19.880 | 21.136 | 21.720 |
| Release | Interpréteur | 103.399 | 111.829 | 117.720 |
| Release | Dynarec DSP x64 | 113.605 | 117.494 | 120.022 |

Premier passage : 2 646 000 échantillons stéréo, PCM `3585A10BD029BA13`, image SHA-256 `ECBD30F06C834825A32EE62AE13DE92A14E5CF546952A660027986C94FBC1674`, identiques à la référence de course conservée. Journal `artifacts/scsp-final-fps-Debug.log`.

Debug final : DSP natif +3.21 % de FPS moyens contre interpréteur ; mêmes 2 646 000 échantillons, même empreinte PCM et même image finale. Ce gain machine est distinct de la réduction de coût du DSP seul et ne démontre pas à lui seul un gain reproductible de 3.21 % (un passage machine par mode).

Release final : 111.829→117.494 FPS moyens, soit +5.07 %. Les quatre passages machine retrouvent la référence de course : 2 646 000 échantillons, PCM `3585A10BD029BA13`, image SHA-256 `ECBD30F06C834825A32EE62AE13DE92A14E5CF546952A660027986C94FBC1674`. Journaux `artifacts/scsp-final-fps-{Debug,Release}.log`. Un passage par mode/build : les FPS finaux sont mesurés, les faibles écarts machine restent soumis à la dispersion ; aucune campagne supplémentaire demandée ou lancée.

Les seules compilations de ce complément concernent les deux projets de tests, avec `BuildProjectReferences=false` et réutilisation des assemblies ; la DLL Chips finale est explicitement utilisée pour Sega Rally. Aucun code de production modifié pendant ces mesures.

Clôture du complément : les deux contrôles temporaires et leurs imports dédiés ont été retirés ; les cœurs sont fermés en finally et leurs sessions supprimées. Les journaux sont conservés. Pas de nouvelle compilation pour le retrait de ces méthodes, pas de nouveau test permanent, pas de commit.
