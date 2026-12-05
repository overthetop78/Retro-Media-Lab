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
