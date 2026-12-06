# Exécution de la séparation Adaptec

Référence impérative : Adaptec.Audit.md, conservée intégralement. Ordre des douze étapes ci-dessous. Racine source ancienne : src/RetroMediaLab.Chips/Controllers/Adaptec/ACB4000/ACB4000/. Carte cible : src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Hardware/Winchester/ACB4000/. Les corps matériels sont conservés pendant les déplacements. Aucune optimisation de carte/firmware/Winchester/AcornEmu. Chaque groupe est détaillé avant ses modifications effectives.

- [x] 1. Références ASIC.
  - [x] Créer tests/RetroMediaLab.Chips.Tests/Controllers/Adaptec/Adaptec.Performance.Temporary.Tests.cs : mêmes charges ECC 32 bits (deux polynômes), synchroniseur lecture, encodeur MFM et tampon, sept passages après chauffe ; ns/opération, sommes et états finaux ; écrire les journaux Debug/Release dans artifacts/adaptec-review.
  - [x] Ajouter les résultats de référence à ce fichier avant toute modification de production ; conserver les binaires Chips de référence pour les comparaisons ultérieures dans artifacts/adaptec-review/reference.
- [x] 2. AIC010.
  - [x] Déplacer et renommer les quatre fichiers de constantes, le branchement, le bus séquenceur et les services registres/ECC/séquenceur/horloges vers Chips/Controllers/Adaptec/AIC010 selon la table fournie ; créer IAic010 et scinder Aic010.cs/Registers.cs sans réécriture algorithmique.
  - [x] Retirer CreateFirmwareConfiguration/InitializeFirmware d’Aic010Ecc ; déplacer l’initialisation dans Acb4000.Firmware.Ecc.cs et le câblage/arbitrage tampon dans Acb4000.Wiring.Buffer.cs, côté carte ; maintenir les trois entrées d’horloge aux destinations prescrites.
- [x] 3. AIC250.
  - [x] Déplacer synchroniseur et encodeur vers AIC250 et créer leurs deux interfaces ; scinder les constantes physiques MFM des constantes de codec de carte et actualiser les références.
  - [x] Documenter dans ce relevé l’attribution matérielle du pipeline ; créer Aic250.Read.Pipeline.cs uniquement si confirmée, sinon conserver le pipeline de carte et sa réserve sans bloquer la suite.
- [x] 4. AIC300.
  - [x] Déplacer/séparer contrôleur tampon et hôte dans les six fichiers Aic300 prescrits, créer IAic300 et IAic300Memory ; déplacer les champs avec leurs responsabilités, sans nouvelle RAM ni copie.
  - [x] Séparer les constantes registres/tampon/hôte et les valeurs firmware ; créer Acb4000.Firmware.Buffer.Constants.cs et le relais Acb4000.Wiring.SequencerBus.cs côté carte ; supprimer la dépendance directe AIC300 vers le bus AIC010, adapter l’instanciation prescrite.
- [x] 5. Carte ACB4000.
  - [x] Déplacer tous les fichiers restants de la carte, interfaces, enums, constantes, firmware, codecs et services dans AcornEmu aux noms de l’arbre fourni ; répartir Acb4000.Aic.cs selon la table, conserver les comportements.
- [x] 6. Dépendances et câblage.
  - [x] Actualiser imports, alias, visibilité des entrées/sorties nécessaires et références des utilisateurs de la carte ; garantir que les trois ASIC ne dépendent pas du firmware ou d’AcornEmu, sans modifier les algorithmes de carte.
- [x] 7. Tests et documentation.
  - [x] Déplacer/renommer les tests intrinsèques dans AIC010/AIC250/AIC300 ; déplacer les tests de carte dans LocalEmulationTests/ACB4000 et scinder les contrôles de câblage, sans affaiblir d’assertions.
  - [x] Répartir AdaptecAcb4000.md dans AIC010.md/AIC250.md/AIC300.md et docs/machines/Acorn/Winchester/ACB4000{,.Wiring.Buffer,.Profile}.md, conserver sources et résultats historiques et actualiser les liens.
- [x] 8. Validation de la réorganisation.
  - [x] Compiler Chips/Acorn et les projets de tests concernés Debug/Release, exécuter uniquement les tests ASIC/carte/raccordement pertinents ; consigner les résultats ici.
- [x] 9. Mesures après réorganisation.
  - [x] Adapter uniquement les noms de types du banc temporaire, mesurer les mêmes charges Debug/Release et consigner valeurs avant/après, états et dispersion dans ce relevé.
- [x] 10. Corrections intrinsèques.
  - [x] Modifier Aic010.Ecc.Byte.cs pour le calcul indépendant du polynôme de carte ; Aic010.Clocks.Constants.cs/Clocks.cs pour BitsPerByte ; déplacer RegisterPage dans Acb4000.Memory.Constants.cs et corriger les références, puis valider les mêmes chemins concernés. Toute dépendance nécessaire à la compilation de l’étape 8 doit être explicitée à l’étape 6, sans ajouter de comportement matériel.
- [x] 11. Optimisations individuelles.
  - [x] Essayer séparément la table ECC programmable par instance, le masque de pointeur AIC300 et l’expression MFM AIC250 exacts du document ; mesurer chaque candidat dans les deux builds, vérifier les états, retirer uniquement les candidats défavorables ; ne pas appliquer la table aux modes non validés.
- [x] 12. Bilan des mesures et clôture.
  - [x] Consigner tous les avant/après en ns/µs/% et les résultats des tests ; supprimer le banc temporaire et ses copies binaires après consolidation, garder les preuves utiles ; vérifier diff, dépendances et disparition de l’ancien dossier. Aucun commit automatique.

## Étape 1 — références avant réorganisation

Sept passages par charge après trois chauffes ; 1 000 000 opérations par passage, tiering désactivé. Constructeurs et programmation initiale inclus dans le coût amorti du lot, pas une allocation par opération. Les sommes/états finaux sont identiques dans les sept passages de chaque charge. Aucun test matériel supplémentaire n’est déduit de ces seules sommes.

| Build | Charge | Médiane ns/opération | Min | Max | Somme/état |
| --- | --- | ---: | ---: | ---: | --- |
| debug | AIC010-ECC-firmware | 10.560 | 10.166 | 14.024 | 970662610688 |
| debug | AIC010-ECC-programmable | 64.430 | 63.058 | 74.096 | 755914298624 |
| debug | AIC250-read | 12.322 | 12.265 | 14.499 | 0 |
| debug | AIC250-write | 8.702 | 8.036 | 9.456 | 921877 |
| debug | AIC300-buffer | 34.751 | 30.724 | 39.635 | 127631392 |
| release | AIC010-ECC-firmware | 3.950 | 3.466 | 6.013 | 970662610688 |
| release | AIC010-ECC-programmable | 25.583 | 24.013 | 27.354 | 755914298624 |
| release | AIC250-read | 3.260 | 2.842 | 3.760 | 0 |
| release | AIC250-write | 1.479 | 1.257 | 2.047 | 921877 |
| release | AIC300-buffer | 3.093 | 2.930 | 4.069 | 127631392 |

Référence Debug SHA-256 : `4FB7A0C030D96F3EBC6B55C361C00663EA65C5F43CC3DBC0A8D51E03FBB09192`.

Référence Release SHA-256 : `0C17526157A03BBF9346DC3B9F4CC4425D51596549FAA90BB08F244AC1E12BE9`.

### Détail d’exécution de l’étape 2
- [x] Renommer les types Aic010, Aic010Ecc, Aic010Sequencer, Aic010Clocks, IAic010SequencerBus et leurs constantes/enum ; déplacer leurs fichiers suivant la table, actualiser les références sans modifier les tests avant l’étape 7.
- [x] Créer IAic010.cs avec les opérations/propriétés publiques nécessaires au propriétaire ; répartir les méthodes de registres de Aic010.Registers.cs et garder constructeur/propriétés dans Aic010.cs.
- [x] Créer côté carte Acb4000.Firmware.Ecc.cs : une initialisation ECC partagée par InitializeEcc et les constructeurs autonomes des canaux de carte, afin de retirer intégralement les deux helpers firmware de la puce sans duplication de programmation.
- [x] Déplacer l’arbitrage existant dans Acb4000.Wiring.Buffer.cs et les appels de cellule dans Acb4000.Wiring.Clocks.cs ; passer le callback de carte aux trois canaux qui appellent actuellement aic.ClockReferenceCell (Read/Write/Format, plus transmission par ParameterChannel). Ce sont des raccordements requis, sans changement de cadence ni nouvelle interface de machine.

Les fichiers de câblage/firmware sont préparés côté carte dans son emplacement actuel ; ils seront déplacés à l’étape 5 avec les autres fichiers. L’adaptation des tests est réservée à l’étape 7 ; aucune compilation d’une référence intermédiaire incohérente n’est déclarée comme validation finale.

Étape 2 : fichiers AIC010 extraits, types renommés et interface créée ; initialisation ECC et arbitrage déplacés côté carte. Les raccordements aux AIC250/AIC300 et la validation complète suivent les étapes prescrites. Aucun benchmark intermédiaire lancé.

### Détail de l’étape 3

Attribution confirmée par lecture visuelle de la fiche Adaptec AIC-250, page 5 (ADDRESS MARK DETECT TIMING : NRZ OUT, 4-BIT DELAY ; WRITE ADDRESS MARK TIMING : sortie MFM retardée de trois bits). Source constructeur : https://ftpmirror.your.org/pub/misc/bitsavers/pdf/adaptec/asic/AIC-250_Encoder_Decoder.pdf, téléchargée dans artifacts/adaptec-review et page 5 rendue/examinée. L’extraction du pipeline fournie par le document est donc applicable, sans nouvelle temporisation.
- [x] Créer AIC250/{Constants,Interfaces,Services} avec synchroniseur/encodeur renommés publics et leurs interfaces exactes ; conserver tous les corps.
- [x] Créer Aic250.Mfm.Constants.cs pour BitsPerByte, CellsPerBit, CellsPerByte et MissingClockA1 ; garder les masques de représentation du codec dans Acb4000MfmConstants et remplacer ses constantes physiques par des références à la source commune.
- [x] Créer Aic250.Read.Pipeline.cs avec le décalage fourni ; remplacer uniquement le champ, ses trois resets et le décalage du canal de carte.

### Détail de l’étape 4
- [x] Répartir exactement les méthodes indiquées dans Aic300.{Registers,Buffer,Buffer.Peripheral,Host,Host.Cycles}.cs ; garder constructeur/propriétés générales dans Aic300.cs et déplacer les champs privés avec leur port.
- [x] Créer IAic300Memory avec les deux opérations séquentielles existantes ReadBuffer/WriteBuffer ; IAic300 en hérite et expose les contrôles/transferts existants. Aucun fournisseur de RAM virtuel ni copie ajouté ; le constructeur byte[] reste le chemin emprunté exact demandé.
- [x] Répartir les constantes en trois classes Aic300RegisterConstants/Aic300BufferConstants/Aic300HostConstants ; extraire les six valeurs firmware dans Acb4000FirmwareBufferConstants et actualiser les alias concernés.
- [x] Créer le relais Acb4000SequencerBus exact, adapter l’instanciation de carte et ConnectBufferClockInputs avant InitializeAic ; ne pas modifier la progression des horloges.

### Détail de l’étape 5
- [x] Déplacer tous les fichiers restants de la carte vers le dossier Winchester/ACB4000 prescrit, avec les noms exacts des tables ; conserver les codecs et paramètres comme code de carte.
- [x] Répartir Acb4000.Aic.cs : champs de câblage et accès ASIC/tampon dans Wiring.Buffer, champs de fréquence + AdvanceIdleTicks/TickAicSystemClock dans Wiring.Clocks, InitializeAic dans Firmware, fonctions de lecture dans Firmware.Read et BeginNativeWrite dans Firmware.Write.
- [x] Conserver les constantes de représentation du codec issues de la scission MFM dans Acb4000.Mfm.Constants.cs, complément nécessaire de la scission explicitement demandée (fichier absent de l’arbre illustratif), sans déplacer ces masques dans AIC250.

### Détail de l’étape 6
- [x] Créer AIC010/Services/Aic010.Ecc.Byte.cs avec le calcul scalaire fourni au §6.1 ; rendre Aic010Ecc partial et remplacer uniquement son appel au codec de carte. Cette indépendance est nécessaire avant la compilation de l’étape 8.
- [x] Modifier Aic010.Clocks.Constants.cs/Clocks.cs : constante BitsPerByte propre à AIC010 ; déplacer les adresses absolues ECC dans Acb4000.Memory.Constants.cs et adapter Acb4000.Memory.cs, conformément au §6.3.
- [x] Actualiser les alias restants et rendre accessibles les signaux physiques empruntés par la carte ; vérifier statiquement l’absence de dépendance des ASIC vers la carte.

Les corrections 6.1–6.3 de l’audit sont appliquées ici pour supprimer les références interdites avant compilation : aucun nouveau comportement. Les cinq adresses ECC absolues accompagnent RegisterPage dans les constantes mémoire de carte ; les numéros internes restent dans AIC010. Les notifications/cycles physiques AIC300 et les sorties CLKA/CLKB nécessaires au propriétaire sont publiques. Aucun type de carte n’est référencé par les trois ASIC.

### Détail de l’étape 7
- [x] Déplacer et renommer les fichiers des tests intrinsèques et de carte suivant la table ; actualiser leurs imports/types et leurs helpers de programmation ECC sans dépendance de Chips.Tests vers AcornEmu.
- [x] Scinder Acb4000.ClockedBuffer.Tests.cs entre notifications AIC300 et câblage ACB4000 ; utiliser le véritable câblage de carte dans les contrôles d’arbitrage. Garder les assertions existantes.
- [x] Scinder les tests encodeur : tests physiques intrinsèques AIC250 et comparaison au codec/microprogramme côté carte ; conserver les cas exhaustifs.
- [x] Répartir les sections historiques de AdaptecAcb4000.md dans les six documents prescrits, conserver chaque section et ses références, actualiser les liens entrants.

### Etape 8 - validation ciblee
- [x] Corriger les erreurs de raccordement dans les fichiers deplaces ; compiler Chips/Acorn et les projets de tests Debug/Release, sans reconstruire les autres modules.
- [x] Executer les tests ASIC/carte deplaces et les raccordements Winchester concernes ; consigner les resultats.

- [x] Modifier Chips.csproj pour conserver l’acces interne des tests deplaces dans LocalEmulationTests ; adapter les deux constructeurs de canal Read aux callbacks de carte, sans rendre publiques les donnees de diagnostic.

Validation : Chips/Acorn et les projets de tests compilent dans les deux builds. ASIC : 153/153 Debug et Release. Carte/raccordement : Debug 715/718 puis correction du helper ECC et 5/5 du fichier concerne ; Release 718/718. Aucun attendu affaibli. Les trois echecs initiaux provenaient uniquement du helper deplace qui laissait RESET ECC actif.

### Etape 9 - mesures apres reorganisation
- [x] Executer Adaptec.Performance.Temporary.Tests.cs avec les memes cinq charges, sept passages et tiering desactive ; ecrire reorganisation-debug.csv/reorganisation-release.csv dans artifacts/adaptec-review et comparer les signatures aux references.
- [x] Ajouter au present releve les medianes, minimums, maximums et ecarts ; identifier explicitement le surcout du remplacement scalaire ECC transitoire du paragraphe 6.1.

| Build | Charge | Avant ns/op | Reorganisation ns/op (min/max) | Ecart temps |
| --- | --- | ---: | ---: | ---: |
| debug | AIC010-ECC-firmware | 10.560 | 67.146 (64.398/70.881) | +535.88% |
| debug | AIC010-ECC-programmable | 64.430 | 70.135 (64.529/71.920) | +8.85% |
| debug | AIC250-read | 12.322 | 13.399 (11.933/13.968) | +8.74% |
| debug | AIC250-write | 8.702 | 8.391 (8.091/8.843) | -3.58% |
| debug | AIC300-buffer | 34.751 | 29.505 (28.219/33.504) | -15.10% |
| release | AIC010-ECC-firmware | 3.950 | 24.825 (24.496/28.256) | +528.49% |
| release | AIC010-ECC-programmable | 25.583 | 24.847 (24.585/25.444) | -2.87% |
| release | AIC250-read | 3.260 | 2.857 (2.842/3.580) | -12.34% |
| release | AIC250-write | 1.479 | 1.754 (1.260/2.187) | +18.62% |
| release | AIC300-buffer | 3.093 | 2.970 (2.902/3.309) | -3.98% |

Signatures des cinq charges strictement identiques aux references. Le calcul scalaire ECC transitoire prescrit au 6.1 explique le surcout majeur du polynome firmware ; il sert de reference fonctionnelle et sera remplace par la table programmable du point suivant. Les autres ecarts comprennent la dispersion de mesure ; aucun gain architectural n’en est deduit.

### Etape 10 - corrections intrinseques
- [x] Aic010.Ecc.Byte.cs, BitsPerByte et RegisterPage ont deja ete corriges au point 6 pour permettre la compilation independante ; les tests ECC/horloges et memoire/carte du point 8 valident ces chemins. Aucun second patch applique.

### Etape 11 - optimisations individuelles
- [x] Modifier seulement Aic010.Ecc.Byte.cs avec la table programmable fournie ; ajouter dans Aic010.Ecc.Tests.cs le controle utile des changements de polynome sur le chemin octet face au chemin bit ; mesurer ECC Debug/Release et consigner le choix.
- [x] Modifier seulement Aic300.Buffer.cs/Registers.cs avec le masque fourni ; etendre Aic300.Buffer.Tests.cs au bouclage des 256 tailles et reset ; mesurer Debug/Release et consigner le choix.
- [x] Essayer seulement l’expression fournie de Aic250.Write.Encoder.cs ; comparer le code JIT et les mesures Debug/Release, executer les controles MFM existants et retirer le candidat si defavorable.

- [x] Modifier le banc temporaire avec RML_ADAPTEC_CASE pour mesurer uniquement la charge du candidat suivant ; conserver ses sept passages et ses assertions.

- [x] Dans Aic010.Ecc.Byte.cs, appeler EnsureByteTable seulement si ses deux conditions de validite exigent une reconstruction ; meme table et memes conditions, suppression du seul appel inutile du chemin chaud Debug. Comparer aux mesures de la forme initiale fournie, sans changer l’algorithme ECC.

ECC : 26 controles fonctionnels reussis dans chaque build, dont changements successifs de polynome compares aux horloges bit. Table fournie : 13.277/12.839 ns Debug et 4.389/4.511 ns Release (firmware/programme). Le seul deplacement de la condition de validite avant l’appel du helper supprime l’appel Debug quand la table est valide : 10.604/10.777 ns. Release premier passage tres disperse 5.984/3.449 ns, puis confirmation sans changement 3.288/3.479 ns. Tous les journaux sont conserves, aucun resultat ecarte du releve. Par rapport aux references : firmware Debug +0.42% (pas de gain revendique), Release -16.76% ; programmable Debug -83.27%, Release -86.40%. Correction generique et table conservees.

AIC300 : 31 controles fonctionnels reussis Debug/Release, dont masques des 256 tailles, pointeurs proches de la borne et RESET. Le nouveau controle utilisait initialement de mauvais numeros de ports : corrige vers les constantes existantes ReadPointerLow/WritePointerLow, sans changer l’attendu. Masque : 25.753 ns Debug contre 29.505 apres extraction (-12.72%) ; 3.025 ns Release contre 2.970 (+1.85%, dans la dispersion de reference, pas de gain revendique). Signatures identiques ; candidat conserve pour le gain Debug.

MFM : candidat fourni conserve. Debug 8.633 -> 7.173 ns (-16.91%), Release 1.388 -> 1.356 ns (-2.29%, pas de gain significatif revendique). Code JIT Debug MinOpts 256 -> 197 octets ; les dumps ClockBit Release sont absents car le chemin est integre au banc optimise (pas de mesure de taille Release revendiquee). Deux controles intrinsèques et cinq controles codec/microprogramme existants reussis dans chaque build, dont tous les octets et les deux bits precedents ; signatures identiques. Aucun retard ni signal WAM change.

### Etape 12 - cloture
- [x] Corriger les liens relatifs des six documents deplaces ; supprimer uniquement les imports dupliques des fichiers deplaces ; verifier diff, anciens types et dependances.
- [x] Ajouter le tableau final complet (references, reorganisation, candidats, medianes/min/max/variations et sommes) a Adaptec.Validation.md ; conserver CSV et dumps utiles dans artifacts/adaptec-review.
- [x] Supprimer Adaptec.Performance.Temporary.Tests.cs, les seules copies binaires de reference et les repertoires sources anciens vides ; conserver sources constructeur et journaux. Ne pas relancer une compilation uniquement pour ce nettoyage.

## Tableau final des mesures conservees

Temps par operation, mediane de sept passages apres chauffe. Une operation tampon contient une ecriture et une lecture ; une operation MFM est un bit, une operation synchroniseur une cellule, une operation ECC un octet. ns/op multiplie par 1000 donne les microsecondes par million d’operations. Valeurs normalisees, aucun FPS machine mesure pour ce lot ASIC.

| Build | Charge | Reference ns/op | Final ns/op | Final min/max | Temps final us/million | Ecart temps | Signature |
| --- | --- | ---: | ---: | ---: | ---: | ---: | --- |
| debug | AIC010-ECC-firmware | 10.560 | 10.604 | 10.111/11.530 | 10603.8 | +0.42% | 970662610688 |
| debug | AIC010-ECC-programmable | 64.430 | 10.777 | 10.168/11.387 | 10776.9 | -83.27% | 755914298624 |
| debug | AIC250-read | 12.322 | 13.399 | 11.933/13.968 | 13398.9 | +8.74% | 0 |
| debug | AIC250-write | 8.702 | 7.173 | 5.987/7.875 | 7172.6 | -17.57% | 921877 |
| debug | AIC300-buffer | 34.751 | 25.753 | 25.165/26.410 | 25753.0 | -25.89% | 127631392 |
| release | AIC010-ECC-firmware | 3.950 | 3.288 | 3.269/3.791 | 3287.8 | -16.76% | 970662610688 |
| release | AIC010-ECC-programmable | 25.583 | 3.479 | 3.245/4.314 | 3478.6 | -86.40% | 755914298624 |
| release | AIC250-read | 3.260 | 2.857 | 2.842/3.580 | 2857.2 | -12.34% | 0 |
| release | AIC250-write | 1.479 | 1.356 | 1.294/2.344 | 1356.2 | -8.30% | 921877 |
| release | AIC300-buffer | 3.093 | 3.025 | 2.957/3.599 | 3025.0 | -2.19% | 127631392 |

Les ecarts de ce tableau portent sur la reference originale et incluent la dispersion entre campagnes. Les comparaisons causales de chaque optimisation figurent au point 11 (MFM avant/candidat mesures consecutivement, masque avant/candidat apres extraction). Aucun gain n’est attribue au simple deplacement du synchroniseur. La pointe de 18.257 ns du premier passage ECC Release est conservee dans le CSV ; la confirmation identique sans changement de code est explicitement indiquee.

Validation finale par chemins : 153 controles ASIC avant optimisations dans les deux builds, 26 controles ECC avec table, 31 controles tampon avec masque, 2 controles MFM intrinsèques et 5 controles MFM avec codec/microprogramme apres candidat dans chaque build. Carte/raccordement apres extraction : Release 718/718 ; Debug 715/718 puis correction du helper et 5/5 du fichier concerne. Aucune campagne sur les autres composants.

Les deux nouveaux controles permanents sont autonomes : invalidation de la table ECC lors des changements de polynome et masques des 256 tailles/restauration du masque au RESET. Aucun fichier de test permanent supplementaire cree pour les mesures.

Architecture : AIC010 depend seulement du bus IAic010SequencerBus ; AIC300 conserve la RAM byte[] empruntee et ne depend pas d’AIC010 ; l’adaptateur et les notifications d’arbitrage appartiennent a l’ACB4000. Aucune dependance projet Chips vers AcornEmu. Pas de nouvelle RAM ni copie par transfert. Algorithmes de carte/firmware/Winchester non optimises. Les references constructeur et toutes les sections historiques de la fiche ont ete conservees dans les six documents cibles.

Cloture : banc source temporaire et copies binaires de reference supprimes ; CSV, dumps JIT et documentation constructeur conserves dans artifacts/adaptec-review. Anciens repertoires ACB4000 de Chips/Chips.Tests verifies vides puis supprimes. Diff sans erreur d’espacement ; aucun ancien type/namespace en production ou tests. Aucun commit effectue.


## Revue du commit 871911c

Le nettoyage, le partage de l’AIC250 et la validation complementaire sont suivis dans [Adaptec.Corrections.871911c.md](Adaptec.Corrections.871911c.md). L’ancienne mesure AIC250 avec somme nulle ne prouve pas une acquisition : elle est remplacee pour la qualification par deux parcours explicites, attente et 4096 detections AMD reussies. Les mesures historiques ci-dessus restent conservees avec cette limite.
