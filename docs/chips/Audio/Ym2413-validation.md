# Suivi d’exécution YM2413

La référence de travail est `Ym2413-audit.md`, remplacée intégralement par la version fournie le 5 décembre 2026 dans la pièce jointe `907630f7-d67a-475b-8f9d-2a81e291b07b`. Ce suivi contient les actions concrètes et leurs résultats. Les anciennes cases ne valident pas la nouvelle révision.

## Ordre de réalisation de la nouvelle révision

- [x] Remplacer intégralement `docs/chips/Audio/Ym2413-audit.md` par le nouveau texte fourni, sans mélange avec l’ancienne prescription ; conserver l’historique de mesures dans ce fichier de suivi.
- [x] 1. Architecture et organisation.
  - [x] Déplacer les fichiers existants de `src/RetroMediaLab.Chips/Audio/Yamaha/YM2413` dans `Sample/{Services,Models,Constants}` et `Cycle/{Services,Models,Constants}`, avec les noms `Ym2413.Sample.*` et `Ym2413.Cycle.*` indiqués ; conserver les ROM réellement partagées dans Common et les variantes dans Enums. Déclarer les types `Ym2413.Sample` et `Ym2413.Cycle`, adapter les références sans modifier les calculs.
  - [x] Répartir `advance` dans `Sample/Services/Ym2413.Sample.Envelope.cs`, `.Phase.cs`, `.Noise.cs`, avec coordination dans `.Timing.cs` ; déplacer MixChannel vers `.Channel.cs`, init_tables vers `.Initialization.cs` ; extraire IO Cycle dans `.IO.cs`. Garder l’ordre exact et mesurer le lot de réorganisation sur les mêmes séquences/PCM.
- [x] 2. Corrections, dans l’ordre du nouvel audit.
  - [x] 2.1 Modifier `Cycle/Services/Ym2413.Cycle.cs` : constructeur initialisant le moteur, Reset refusant les variantes hors plage avant mutation.
  - [x] 2.2 Modifier les points de chargement dans `Sample/Services/Ym2413.Sample.Context.cs` et `Cycle/Services/Ym2413.Cycle.Context.cs` : rejeter eg_timer_overflow nul et variante Cycle invalide avant toute écriture ; ajouter explicitement System.IO aux fichiers utilisant InvalidDataException.
  - [x] 2.3 Vérifier le retrait du status/Read du circuit dans les fichiers Sample existants ; garder l’emplacement binaire historique réservé, sans recréer un contrôle propre à Sega dans la puce.
  - [x] 2.4 Modifier `SegaEmu/Audio/SoundUnit.cs` et `.Context.cs` : Synchronize avant toute écriture FM, nom `_fmOutputEnabled`, appliquer le latch au mixage ; sérialiser le latch Sample dans l’ancien octet 5965. Rétablir la taille/version antérieure des contextes machine Sample, sans conserver l’ajout de quatre octets de l’ancienne révision.
  - [x] 2.5 Vérifier et compléter `SoundUnit.ResetFm` : remise à zéro de l’accumulateur, de l’échantillon et de la phase Cycle.
  - [x] 2.6 Vérifier la branche DS1001 de `Cycle/Services/Ym2413.Cycle.Channel.cs`, puis consigner qu’aucun patch ne doit être appliqué conformément à la rectification explicite du nouvel audit.
  - [x] Mesurer le lot corrections et vérifier les contrôles ciblés correspondants ; consigner les résultats et les cas modifiant légitimement le PCM.
- [ ] 3. Optimisations, dans l’ordre du nouvel audit.
  - [x] 3.1 Terminer le retrait d’ArrayPointer dans tous les fichiers Sample/Cycle, y compris patch_pointer et buffers int ; interface Clock(Span<int>) conservant les deux sorties physiques et leur ordre temporel. Réutiliser les objets directs déjà présents sans réappliquer les transformations.
  - [x] 3.2 Modifier Sample.Initialization/Tables/State/Context : tables tl_tab/sin_tab/fn_tab statiques, création unique, sérialisation des emplacements historiques sans accepter leur mutation par un contexte chargé.
  - [x] 3.3 Modifier OPLL_initalize dans Sample.Initialization : cinq constantes entières exactes, fréquence traitée par la table statique.
  - [x] 3.4 Modifier SoundUnit.UpdateOpll/ResetFm/Context : somme progressive `_opllSum`, sérialisation et reconstruction depuis les anciens contextes, sans dégrader la continuité PCM ni la compatibilité.
  - [x] 3.5 Consigner dans ce suivi l’absence de dynarec YM2413 ; ne créer aucun moteur supplémentaire.
  - [ ] Mesurer les candidats sur les deux moteurs, en Debug/Release, conserver uniquement les bénéfices démontrés et préserver les corrections.
- [ ] 4. Tests et mesures.
  - [ ] Répartir les tests utiles existants dans les douze fichiers `tests/RetroMediaLab.Chips.Tests/Yamaha/YM2413/Ym2413.*Tests.cs` listés dans l’audit ; compléter uniquement les contrôles manquants de registres, timing, enveloppes, phase, opérateurs, instruments, rythme, LFO, bruit, reset, contextes et performances.
  - [ ] Ajouter temporairement aux contrôles machine existants les mesures de Phantasy Star et Wonder Boy III avec FM, moteurs Sample/Cycle et CPU disponibles, Debug/Release ; mêmes entrées et scène, FPS/temps YM2413/débit/cycles/allocations/PCM. Réutiliser les médias disponibles et les références initiales valides ; ne pas assimiler le test synthétique précédent à ces jeux.
  - [ ] Inscrire ici les résultats des trois lots ; retirer les bancs et sources temporaires utilisant des médias après fermeture de leurs cœurs, conserver journaux et références. Aucun commit sans demande.

## Historique antérieur — exigences et mesures remplacées

Le contenu ci-dessous est conservé comme trace, pas comme plan actif. Les anciennes décisions de format de sauvegarde (quatre octets supplémentaires et signature 6) et de Clock(out,out) sont remplacées par le nouvel audit. Ne pas reprendre les anciennes cases comme preuve de conformité.

## Exécution — actions dans l’ordre

- [x] Référence initiale nécessaire aux trois lots demandés.
  - [x] Ajouter temporairement des mesures aux fichiers `tests/RetroMediaLab.Chips.Tests/SegaEmu/Ym2413Tests.cs`, `Ym2413CycleTests.cs` et au contrôle machine existant `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/AudioStateSourceTests.cs` : même séquence FM, coûts/allocations des deux puces Debug/Release et FPS/temps CPU/PCM Master System pour les modes CPU disponibles ; consigner la référence ici avant modification.
- [x] 2. Réorganisation stricte.
  - [x] Déplacer et découper les onze fichiers de `src/RetroMediaLab.Chips/Audio/Yamaha/YM2413/Instruction` vers Services/Constants/Models selon les tableaux de l’audit ; renommer CycleOpll en Ym2413Cycle, actualiser les références au namespace racine, retirer les anciens fichiers une fois leur contenu déplacé. Ne changer aucun calcul dans ce lot.
- [x] 3. Corrections techniques.
  - [x] Modifier `Services/Ym2413.Registers.cs`, `.Audio.cs`, `.Context.cs`, `Models/Ym2413.State.cs` : retirer status/Read du circuit, réserver l’ancien emplacement sérialisé ; déplacer le contrôle FM dans `SoundUnit.cs` et l’enregistrer pour les deux moteurs dans `SoundUnit.Context.cs` avec taille/version adaptées.
  - [x] Modifier `Services/Ym2413Cycle.cs`, `.Timing.cs` et `SoundUnit.cs` : exposer melodic/rhythm par out, conserver l’ordre sortie puis clock, adapter les appels.
  - [x] Modifier `SoundUnit.ResetFm` : réinitialiser accumulateur, échantillon et phase du moteur cyclique ; conserver la synchronisation prescrite.
  - [x] Compléter les tests ciblés demandés dans les deux fichiers de tests de puce et l’existant machine ; mesurer le lot corrections et consigner résultats/limites, sans élargir aux autres puces.
- [ ] 4. Optimisations, séparées des corrections.
  - [x] Modifier les méthodes YM2413/Ym2413Cycle n’utilisant qu’un objet : remplacer les ArrayPointer par les objets correspondants ; conserver les pointeurs des vrais tableaux et les algorithmes.
  - [ ] Modifier `Services/Ym2413.Initialization.cs` : appliquer InitializeFrequencyTables et son appel exactement comme demandé.
  - [ ] Modifier `SoundUnit.cs` et `.Context.cs` : somme progressive sur 18 cycles, reset/sérialisation cohérents ; supprimer l’ancien accumulateur après adaptation.
  - [ ] Mesurer le lot optimisé avec les mêmes contrôles et les deux builds ; conserver les gains établis, retirer les candidats défavorables, sans retirer les corrections matérielles.
- [ ] 5. Clôture.
  - [ ] Terminer les seuls tests ciblés listés dans l’audit ; documenter les comportements réellement validés, les résultats des trois lots et les limites sans prétendre terminer l’audit algorithmique déclaré incomplet.
  - [ ] Retirer les mesures/sessions temporaires des fichiers de tests, garder les tests de non-régression utiles et les journaux ; aucun commit sans demande.

### Référence initiale — mesures

Coût standard = un échantillon (72 cycles maître), coût cyclique = une étape (4 cycles maître). Cinq fenêtres identiques, commandes FM conservées dans les contrôles temporaires ; aucune comparaison PCM entre algorithmes différents.

| Build | Moteur | ns/unité | unités/s | Allocations mesurées |
|---|---|---:|---:|---:|
| Debug | standard | 8645.421 | 115668 | 0 octets |
| Debug | cycle | 4865.653 | 205522 | 0 octets |
| Release | standard | 2788.510 | 358614 | 0 octets |
| Release | cycle | 1033.782 | 967322 | 0 octets |

Master System : programme Z80 synthétique déterministe, FM active et même suite de registres pour les deux moteurs, pas un jeu commercial. Modes 0=interpréteur, 1=blocs managés, 2=blocs natifs x64. 50 images de chauffe après programmation, cinq fenêtres de vingt images ; temps CPU du processus et PCM consignés dans `artifacts/ym2413-initial-machine-{Debug,Release}.log`. Les six scénarios réussissent dans chaque build.

Découpage effectué suivant les tableaux : contenu des 44 méthodes des deux anciens Operations et MixChannel déplacé sans modifier leur corps, namespace racine et nom Ym2413Cycle appliqués aux appelants. Instruction retiré. Aucun dossier Enums vide créé : aucun enum autonome à déplacer dans ces moteurs.

### Précision de nomenclature demandée pendant l’exécution

- [x] Renommer les fichiers `Ym2413Cycle.*.cs` en `Ym2413.Cycle.*.cs`, déclarer le type imbriqué `Ym2413.Cycle`, et actualiser les appelants/tests. Cette précision utilisateur remplace les noms sans séparateur proposés dans l’audit ; aucun algorithme changé.

Corrections appliquées : activation FM déplacée au SoundUnit et réservée dans le contexte de puce ; emplacement historique 5965 conservé, sorties mélodique/rythmique séparées avant Clock ; reset du tampon/phase cyclique. Le contexte SMS standard gagne quatre octets pour le contrôle machine ; signature des seules machines 8 bits portée à SEGAEMU 00000006, les machines 16 bits gardent leur signature 5. Les anciennes sauvegardes SMS sont refusées avant mutation au lieu d’être interprétées avec un mauvais format.

### Lot corrections — résultats avant optimisation

| Build / moteur | Initial ns/unité | Corrections ns/unité | Écart |
|---|---:|---:|---:|
| Debug / standard | 8645.421 | 8840.578 | +2.26 % |
| Debug / cycle | 4865.653 | 5033.896 | +3.46 % |
| Release / standard | 2788.510 | 3121.950 | +11.96 % |
| Release / cycle | 1033.782 | 1253.001 | +21.21 % |

Debug et Release : 15 contrôles de puce (mesures comprises) et 8 scénarios machine passent par build. Contrôle machine : activation désactivée/activée, synchronisation avant changement, trois reprises PCM successives, restauration du latch muet et remise à zéro de la phase cyclique. Les mesures Master System des trois modes CPU sont conservées dans `artifacts/ym2413-corrections-machine-*.log` ; la modification de PCM machine est attendue, les écritures adresse sont désormais synchronisées et l’activation appartient à la machine. Le PCM des mesures de puce reste identique aux fenêtres initiales.

### Arborescence détaillée demandée avant les optimisations

- [x] Déplacer les fichiers Services et Models dans Sample/Cycle, puis Synthesis/Generators/Registers, exactement selon le tableau utilisateur ; garder namespaces/types racine afin de ne pas confondre dossier et composant physique.
- [x] Créer `Constants/Common/Ym2413.Rom.cs` avec la ROM instruments encodée, logsinrom et exprom, déplacer les tables de calcul dans Constants/Sample et Constants/Cycle ; remplacer les quinze instruments cycliques dupliqués par le décodage de la même ROM, après comparaison exacte de leurs 24 champs. Conserver les six entrées rythmiques cycliques distinctes et les variantes différentes.
- [x] Créer `Enums/Ym2413.Variant.cs` pour les trois variantes déjà existantes, conserver les constantes publiques historiques comme alias ; ajouter dans `Ym2413CycleTests.cs` les empreintes des ROM originales pour contrôler leur identité après extraction. Aucun algorithme de synthèse changé.

Extraction architecturale : les 15 patches mélodiques décodés sont identiques champ par champ aux originaux. L’empreinte des 21 patches cycliques avant extraction est `1A0D3ECDF271EEEA6C8A74C6DDBD48C1970F43F4244AA84381844764D478F162` ; le contrôle permanent compare le résultat entier, percussions comprises. Les tables spécifiques ne sont pas forcées dans une représentation commune lorsqu’elles diffèrent.

Contrôle de la réorganisation affinée : 5 tests ciblés réussis (empreinte ROM d’origine, reprise PCM standard et cyclique). Les valeurs des ROM et les sorties sont conservées. Aucune source laissée directement dans Services, Models ou Constants ; Instruction absent.

### 4.1 — objets directs

| Build / moteur | Corrections ns/unité | Objets directs ns/unité | Écart |
|---|---:|---:|---:|
| Debug / standard | 8840.578 | 1005.269 | -88.63 % |
| Debug / cycle | 5033.896 | 801.176 | -84.08 % |
| Release / standard | 3121.950 | 1026.165 | -67.13 % |
| Release / cycle | 1253.001 | 489.661 | -60.92 % |

Retenu. Les seize contrôles passent dans les deux builds, y compris les reprises exactes et l’empreinte ROM. Les cinq empreintes/fenêtres de puce sont identiques aux mêmes fenêtres du lot corrections, zéro allocation dans les boucles. Le vrai tableau de neuf canaux de rhythm_calc conserve son ArrayPointer ; seuls les wrappers d’objet unique ont été remplacés.

- [ ] Avant 4.2, ajouter temporairement dans `Ym2413Tests.cs` une mesure de construction de la puce (cinq fenêtres de 64 instances, même chauffe) pour distinguer l’initialisation des tables du chemin audio ; écrire les coûts avant/après puis retirer la méthode avec le banc temporaire.

- [ ] Contrôle ciblé du 4.2 : ajouter dans la méthode temporaire `Ym2413InitializationTemporary` la mesure par délégué de la seule initialisation des fréquences, sur la DLL corrections conservée dans la sortie des tests machine et la DLL actuelle, A/B/B/A. La construction entière est dominée par init_tables et présente 121 838→121 510 ns en Debug, 65 835→70 689 ns en Release ; ne pas attribuer ce seul écart à la boucle de fréquences.

## Ajustement définitif du point 1 fourni par l’utilisateur

- [x] Déplacer les fichiers actuels dans les sous-dossiers Generators/Registers/Synthesis sous `Cycle/Services` et `Sample/Services`, en appliquant exactement les 38 noms de fichiers du dernier arbre.
- [x] Séparer les trois modèles Sample et le Patch Cycle dans leurs fichiers dédiés ; leurs types internes deviennent State/ChannelState/OperatorState et Cycle.State/Patch, sans changer les champs ni leur sérialisation.
- [x] Séparer Tables et Instruments pour chaque moteur ; conserver une seule définition des quinze instruments mélodiques communs, dans `Sample/Constants/Ym2413.Sample.Instruments.cs`, partagée par le type contenant ; déplacer les ROM propres au Cycle dans ses Tables. Retirer les dossiers racine Constants et Enums remplacés, sans dupliquer les données.
- [x] Vérifier les 38 chemins, la compilation et les seuls contrôles pertinents du découpage ; ne pas appliquer de nouvelle correction fonctionnelle pendant ces déplacements.

Le dernier arbre de 38 fichiers est appliqué ; les chargements/sauvegardes publics sont rangés avec leur sérialisation dans Context. Les six contrôles de déplacement passent en Debug ; le premier échec de compilation était un constructeur interne non renommé, corrigé en State(), sans modification de calcul. Journal `artifacts/ym2413-final-tree-Debug.log`.

### Nouvelle révision — points 2.1 à 2.6

2.1 et 2.2 appliqués et contrôlés en Debug : construction Cycle prête à Clock, variantes et overflow invalides rejetés avant mutation. 2.3 déjà présent (statut retiré de la puce). 2.4 : `_fmOutputEnabled` remplace `_opllStatus` et utilise l’octet Sample 5965 historique, sans les quatre octets ajoutés auparavant ; signature machine SEGAEMU 00000005 rétablie. 2.5 : accumulateur/phase/échantillon Cycle réinitialisés. 2.6 : la branche DS1001 contient déjà `output_r=0` puis un return hors condition mute ; aucun patch appliqué, conformément à la rectification.

Les six contrôles ciblés Debug passent ; SegaEmu compile. Les résultats des mesures antérieures restent historiques et ne remplacent pas les mesures de ce lot révisé. Sources de référence consultées : datasheet Yamaha https://map.grauw.nl/resources/sound/yamaha_ym2413_ds.pdf et Nuked-OPLL https://github.com/nukeykt/Nuked-OPLL/blob/master/opll.c ; le manuel SMSPower est inaccessible à l’outil web, sans invention de données supplémentaires.

### Référence avant les optimisations de la nouvelle révision

| Build / moteur | ns/unité |
|---|---:|
| Debug / standard | 899.900 |
| Debug / cycle | 707.392 |
| Release / standard | 836.803 |
| Release / cycle | 408.298 |

Les 19 contrôles de puce (bancs temporaires inclus) et les 8 scénarios machine passent dans chacun des deux builds. Compilation Sega ciblée réussie. La compatibilité Sample utilise de nouveau le format 5 et le latch au byte 5965. Journaux `artifacts/ym2413-revised-base-*`.

### 3.1 — retrait complet des pointeurs émulés

| Build / moteur | Avant ns/unité | Après ns/unité | Écart |
|---|---:|---:|---:|
| Debug / standard | 899.900 | 611.308 | -32.07 % |
| Debug / cycle | 707.392 | 306.755 | -56.64 % |
| Release / standard | 836.803 | 670.108 | -19.92 % |
| Release / cycle | 408.298 | 187.599 | -54.05 % |

19 contrôles réussis dans chaque build, mêmes valeurs PCM des fenêtres comparées. Aucun ArrayPointer restant sous YM2413 ; Clock(Span<int>) publie MO/RO avant la progression. Allocation mesurée des boucles : zéro.

### 3.2 — tables immuables partagées

| Build | Construction avant ns/instance | Après ns/instance | Allocation avant par instance | Après |
|---|---:|---:|---:|---:|
| Debug | 156211.250 | 931.563 | 38568 octets | 3656 octets |
| Release | 68913.750 | 633.437 | 38568 octets | 3584 octets |

Les trois tables sont statiques et initialisées une seule fois ; la région fréquence historique 1868..5963 est réécrite à l’identique à la sauvegarde et ignorée au chargement pour empêcher de modifier la table commune. Test de contexte modifié et seconde instance : table canonique inchangée et PCM identique. 20 contrôles passent par build. Journaux `artifacts/ym2413-shared-tables-*.log`.

3.3 : OPLL_initalize contient uniquement les cinq constantes entières prescrites ; la création de fréquence est statique au 3.2. Les valeurs sont déjà exactes dans les contrôles de fréquence et les reprises PCM ; aucun changement supplémentaire d’algorithme ni gain isolé de compteur revendiqué.

- [ ] Mesure isolée 3.4 : ajouter temporairement à `AudioStateSourceTests.cs` un délégué sur UpdateOpll, même programme FM et cinq fenêtres de 131 072 étapes, avant/après la somme progressive. Compiler uniquement Sega et le projet de tests existant, avec les dépendances compilées réutilisées. Conserver le format ancien de 36 valeurs + sample/cycles/activation : enregistrer la somme partielle dans une représentation canonique de ces 36 valeurs, reconstruire la somme depuis les premières 2*cycles valeurs à la lecture. Tester un ancien accumulateur non canonique, les phases 0..17 et la continuité PCM.

### 3.4 — accumulateur progressif

| Build | Avant ns/étape | Après ns/étape | Écart |
|---|---:|---:|---:|
| Debug | 285.188 | 282.187 | -1.05 % |
| Release | 207.556 | 167.342 | -19.37 % |

Retenu pour le bénéfice Release ; Debug proche de la dispersion. PCM des cinq fenêtres strictement identique avant/après, aucune allocation dans la boucle. Quatre contrôles passent par build, dont les 18 phases de contexte ancien. Le format reste de 36 entiers d’accumulateur + sample/cycles/activation ; sauvegarde canonique (somme partielle dans la première valeur, autres à zéro), chargement calculant la somme des 2*cycles premières valeurs. Cela conserve aussi la lecture par les anciens hôtes : seules ces valeurs influencent le prochain groupe complet. Reset met la somme à zéro.

3.5 : aucun dynarec YM2413 créé ; seuls les deux moteurs de synthèse sont optimisés.

## Clôture demandée — trois travaux restants

- [x] Corriger le reset Sample dans `Sample/Services/Ym2413.Sample.Reset.cs` : la commande de remise à zéro vise actuellement 0x0F, alors que le contrôle rythmique et le retrait des clés de percussion sont au registre 0x0E. Remplacer cette adresse, sans masquer le test ResetAfterSoundClearsKeysAndSilencesOutput. Le même défaut est présent dans HEAD, avant le découpage.
- [ ] Exécuter les 38 contrôles fonctionnels en Debug/Release, puis actualiser les coûts CPU/allocations dans `Ym2413.PerformanceTests.cs` avec un échauffement temporel identique et sans exécution simultanée des deux moteurs. Séparer moteur Cycle seul et chemin SoundUnit/accumulateur.
- [ ] Ajouter temporairement dans `AudioStateSourceTests.cs` les comparaisons Phantasy Star Japon et Wonder Boy III USA/Europe, FM activée, CPU interprété/blocs managés/blocs natifs, Debug/Release. Conserver quatre états de référence compatibles (un par jeu/moteur) et la même fenêtre après chargement ; publier immédiatement les FPS et PCM. Construire une référence utilisant exactement les sources YM2413/SoundUnit de HEAD dans des binaires isolés, restaurer les fichiers de travail en finally, ne pas créer un second worktree.
- [ ] Inscrire ici les tableaux finaux et leurs limites ; retirer les tests externes temporaires, garder les états/journaux de référence et les douze fichiers de tests autonomes demandés. Aucun commit sans demande.

Reset Sample corrigé : OPLLWriteReg(14,0) retire bien les clés de percussion et le mode rythmique ; l’ancienne adresse 15 ne traitait pas ce registre. Les 38 contrôles fonctionnels et les 3 mesures autonomes (41 cas) passent en Debug/Release, sans modifier l’attente du test. Journaux `artifacts/ym2413-final-functional-performance-*.log`.

Validation des scènes : Phantasy Star Japon produit un signal FM variable sur la référence. Wonder Boy III USA/Europe, en région automatique, ne fournit qu’une valeur constante sur le FM ; ces premiers passages sont conservés comme essais invalides pour la validation musicale. Le banc sera réglé sur le matériel japonais pour ce jeu, avec un état distinct portant Japan, sans modifier l’émulateur ni la ROM.

- [ ] Contrôle borné de scène Wonder Boy III dans le seul banc média : confirmer 1 200 images de démarrage avec une impulsion bouton 1 à 800..807, capturer l’image finale et vérifier le signal FM. La région Japon seule à 400 images reste silencieuse ; aucune correction CPU/VDP ou modification de ROM n’est autorisée pour ce contrôle. Source : SMS Power confirme que ce jeu ne recherche le FM qu’en région japonaise (https://www.smspower.org/museum/wb3/).

Wonder Boy III reste silencieux après le contrôle borné à 1 200 images (région Japon, aucune variation FM). Conformément à l’autorisation utilisateur, il est remplacé par Aleste (Japan), disponible localement et exploitant le YM2413 ; pas d’autre recherche de scène Wonder Boy ni correction de CPU. Les essais Wonder Boy restent identifiés comme invalides pour le FM.

Aleste (Japan) valide la seconde scène : sortie FM variable dans Sample et Cycle. Les références avant modifications sont issues des sources actives de HEAD (be81b414c) ; les types courants inutilisés peuvent être présents dans l’assembly de référence, mais SegaEmu y utilise uniquement les types Instruction originaux. Les fichiers de travail ont été restaurés en finally et Instruction supprimé après compilation. Les quatre états valides sont conservés sous `artifacts/sessions/Sega/MasterSystem/{PhantasyStar,Aleste}/states` et réutilisés pour les comparaisons.

- [ ] Stabiliser la mesure finale dans `Ym2413.PerformanceTests.cs` : chauffe temporelle du JIT, puis nouvelle instance, même programmation et même nombre fixe de cycles de préparation que la référence initiale. La chauffe ne doit pas changer l’état FM mesuré. Les résultats restent distincts du coût intégré SoundUnit.

## Résultats finaux actualisés

Les 38 contrôles fonctionnels passent en Debug et Release, sans masquer le défaut de reset. Les trois mesures de performance autonomes passent également.

### Puces seules — dernières mesures

JIT chauffé 0,5 s, puis nouvelle instance, même programmation et nombre fixe de cycles de préparation que la référence initiale. Cinq fenêtres identiques, moteurs séquentiels dans une même collection xUnit. Standard : 65 536 échantillons/fenêtre ; Cycle : 262 144 étapes/fenêtre (4 cycles maître/étape). Compilation, initialisation et hash hors temps.

| Build / moteur | Départ ns/unité | Dernier ns/unité | Écart | Débit final unités/s | Allocation boucle | CPU processus/fenêtre |
|---|---:|---:|---:|---:|---:|---:|
| Debug / standard | 8645.421 | 568.642 | -93.42 % | 1758576 | 0 octets | 31.250 ms |
| Debug / cycle | 4865.653 | 318.278 | -93.46 % | 3141905 | 0 octets | 106.250 ms |
| Release / standard | 2788.510 | 592.221 | -78.76 % | 1688559 | 0 octets | 37.500 ms |
| Release / cycle | 1033.782 | 190.677 | -81.56 % | 5244471 | 0 octets | 50.000 ms |

Les cinq valeurs/empreintes PCM finales correspondent aux cinq fenêtres initiales de chaque moteur/build. Le temps CPU est celui d’un lot autonome, pas une ventilation par puce du temps d’un jeu. Les références initiales ne sont pas un A/B alterné.

### Chemin Cycle intégré à SoundUnit

| Build | Avant somme progressive ns/étape | Dernier ns/étape | Écart |
|---|---:|---:|---:|
| Debug | 285.188 | 305.196 | +7.02 % |
| Release | 207.556 | 94.047 | -54.69 % |

Le premier relevé intégré Release après optimisation était de **167,342 ns/étape**. Les 178,413 ns précédemment cités désignaient le moteur seul à un autre stade : ne pas mélanger ces chemins. Les dernières valeurs sont celles du tableau ci-dessus.

### Jeux : avant/après

Sources actives de référence : be81b414c, YM2413/SoundUnit originaux ; version finale : worktree corrigé. Même état par jeu/moteur pour tous les modes/builds : 400 images de démarrage, bouton 1 sur 250..257, puis sauvegarde ; chaque passage charge cet état, chauffe 50 images et mesure 100 images, en cinq fenêtres de vingt. FM active et variable. Machine SegaEmu complète, rendu logiciel, hors interface RML/WPF et périphérique sonore physique. Séquence de démarrage/jeu déterministe, sans qualification non vérifiée de scène pilotée. Cadence nominale 59,923 Hz.

Le temps inclut RunFrame, extraction/hash PCM et observation FM, identiques des deux côtés. Moyenne=100/temps total, min/max=fenêtres de vingt. CPU=processus sur ces 100 images ; ce n’est pas le seul temps du YM2413. Un passage complet/configuration, sans A/B/B/A machine : les faibles écarts restent soumis à la dispersion.

#### Phantasy Star (Japan)

| Build | Moteur | CPU | Avant Min / Moy / Max FPS | Après Min / Moy / Max FPS | Δ moyen | CPU avant / après ms | PCM |
|---|---|---|---:|---:|---:|---:|---|
| Debug | Sample | Interpréteur | 64.23 / 68.61 / 72.73 | 131.16 / 133.84 / 140.04 | +95.08 % | 1421.88 / 1078.12 | identique |
| Debug | Sample | Blocs managés | 75.98 / 76.95 / 78.01 | 121.94 / 130.80 / 137.61 | +69.98 % | 1296.88 / 765.62 | identique |
| Debug | Sample | Blocs natifs x64 | 74.37 / 79.63 / 83.03 | 149.37 / 152.86 / 161.21 | +91.97 % | 1093.75 / 468.75 | identique |
| Debug | Cycle | Interpréteur | 12.61 / 12.91 / 13.22 | 80.72 / 82.71 / 85.70 | +540.56 % | 7546.88 / 1203.12 | identique |
| Debug | Cycle | Blocs managés | 12.83 / 13.09 / 13.22 | 89.06 / 90.24 / 91.53 | +589.28 % | 7562.50 / 1109.38 | identique |
| Debug | Cycle | Blocs natifs x64 | 13.01 / 13.19 / 13.26 | 83.88 / 87.64 / 90.46 | +564.73 % | 7484.38 / 828.12 | identique |
| Release | Sample | Interpréteur | 719.73 / 1208.72 / 1497.41 | 192.34 / 215.64 / 242.03 | -82.16 % | 78.12 / 687.50 | identique |
| Release | Sample | Blocs managés | 236.80 / 337.54 / 637.73 | 120.22 / 139.97 / 156.36 | -58.53 % | 328.12 / 921.88 | identique |
| Release | Sample | Blocs natifs x64 | 916.41 / 1026.80 / 1198.29 | 1902.79 / 2111.74 / 2388.91 | +105.66 % | 93.75 / 46.88 | identique |
| Release | Cycle | Interpréteur | 456.73 / 463.92 / 471.45 | 889.49 / 904.54 / 924.85 | +94.98 % | 250.00 / 109.38 | identique |
| Release | Cycle | Blocs managés | 174.69 / 223.03 / 302.32 | 221.54 / 307.82 / 530.42 | +38.02 % | 453.12 / 328.12 | identique |
| Release | Cycle | Blocs natifs x64 | 447.31 / 460.75 / 477.76 | 822.32 / 840.89 / 870.33 | +82.50 % | 218.75 / 125.00 | identique |

#### Aleste (Japan)

| Build | Moteur | CPU | Avant Min / Moy / Max FPS | Après Min / Moy / Max FPS | Δ moyen | CPU avant / après ms | PCM |
|---|---|---|---:|---:|---:|---:|---|
| Debug | Sample | Interpréteur | 79.79 / 82.05 / 83.49 | 130.68 / 140.80 / 147.92 | +71.59 % | 1218.75 / 703.12 | identique |
| Debug | Sample | Blocs managés | 80.91 / 82.23 / 84.85 | 146.89 / 150.54 / 152.23 | +83.08 % | 1203.12 / 687.50 | identique |
| Debug | Sample | Blocs natifs x64 | 81.20 / 88.32 / 95.29 | 152.59 / 162.42 / 172.14 | +83.90 % | 1140.62 / 609.38 | identique |
| Debug | Cycle | Interpréteur | 12.29 / 13.03 / 13.32 | 83.49 / 85.06 / 88.68 | +552.68 % | 7625.00 / 921.88 | identique |
| Debug | Cycle | Blocs managés | 13.22 / 13.26 / 13.34 | 84.20 / 88.78 / 90.81 | +569.57 % | 7515.62 / 1093.75 | identique |
| Debug | Cycle | Blocs natifs x64 | 12.90 / 13.05 / 13.12 | 92.64 / 93.92 / 97.64 | +619.87 % | 7609.38 / 1046.88 | identique |
| Release | Sample | Interpréteur | 474.83 / 509.78 / 538.37 | 1974.31 / 2225.24 / 2507.62 | +336.51 % | 187.50 / 46.88 | identique |
| Release | Sample | Blocs managés | 103.75 / 197.21 / 406.76 | 111.52 / 203.27 / 446.52 | +3.07 % | 515.62 / 515.62 | identique |
| Release | Sample | Blocs natifs x64 | 628.21 / 648.68 / 655.91 | 2062.81 / 2236.58 / 2417.01 | +244.79 % | 156.25 / 62.50 | identique |
| Release | Cycle | Interpréteur | 486.58 / 493.78 / 501.30 | 849.56 / 891.95 / 924.76 | +80.64 % | 203.12 / 156.25 | identique |
| Release | Cycle | Blocs managés | 93.64 / 152.07 / 253.04 | 102.14 / 173.21 / 340.82 | +13.90 % | 656.25 / 578.12 | identique |
| Release | Cycle | Blocs natifs x64 | 335.64 / 412.67 / 454.33 | 258.29 / 374.35 / 757.54 | -9.28 % | 281.25 / 500.00 | identique |

**24 comparaisons avant/après : PCM strictement identique et 73 595 trames audio stéréo pour 100 images dans chaque configuration.** La sortie FM varie réellement dans les deux moteurs/jeux. Les trois modes CPU d’un même jeu/moteur produisent aussi le même PCM. Les essais Wonder Boy III silencieux sont conservés dans les journaux mais ne constituent pas une validation FM.

Journaux finaux : `artifacts/ym2413-games-before-*` (Phantasy), `ym2413-games-aleste-before-*`, `ym2413-games-after-*`, `ym2413-final-performance-stable-*`, `ym2413-final-functional-performance-*`. Références de bruit Cycle relevées sur la DLL antérieure aux changements : elles contrôlent la non-régression, sans prétendre être une mesure indépendante du silicium. La comparaison exhaustive des algorithmes internes annoncée incomplète dans l’audit d’origine n’est pas présentée comme réalisée.

## Vérification de la dispersion demandée par l’utilisateur

Aleste Sample Debug CPU interprété : 66,744 FPS au contrôle de sélection, puis 82,053 FPS dans la matrice initiale. Ces deux valeurs distinctes doivent rester visibles ; le PCM est identique. Un autre passage, Phantasy Sample Release CPU interprété, est anormalement défavorable malgré les autres chemins rapides. La création initiale d’un état ajoutait une préparation non identique entre processus ; une chauffe de 50 images seule ne garantit pas la stabilisation du JIT.

- [ ] Modifier le seul contrôle média temporaire : chauffer le JIT au moins 1,5 s avant de recharger l’état de référence, puis conserver les mêmes 50 images fixes et 100 images mesurées. Comparer uniquement Aleste Sample Debug CPU interprété et Phantasy Sample Release CPU interprété en A/B/B/A, avec copie/restauration des seules DLL de test en finally. Ne modifier aucun code de production.

## Stabilisation finale — cinq passages, médiane

- [x] Modifier le seul contrôle média temporaire dans `AudioStateSourceTests.cs` : une chauffe minimale du JIT indépendante de la scène, puis cinq passages par configuration/version, chacun rechargeant le même état avant les 50 images fixes et les 100 images mesurées. Retenir la médiane des FPS moyens ; min/max et CPU associés sont ceux de ce passage médian. Conserver les cinq lignes dans les journaux et vérifier le PCM à chaque passage. Ne pas relancer les 38 contrôles fonctionnels.
- [x] Exécuter uniquement ce benchmark pour les 24 configurations (deux jeux, deux moteurs, trois CPU, deux builds) avant/après, puis remplacer les tableaux de clôture par les médianes et conserver les résultats précédents comme historique.


## Résultats stabilisés — médianes de cinq passages

Ces résultats remplacent les comparaisons à passage unique ci-dessus, conservées comme historique. Machine SegaEmu complète, rendu brut sans WPF ni sortie audio matérielle ; deux jeux japonais FM, état et entrées identiques. Chaque configuration/version : chauffe JIT minimale de 1,5 s, puis cinq rechargements du même état, chacun suivi de 50 images de chauffe et 100 images mesurées. Médiane des cinq FPS moyens. Les min/max de fenêtres associés et les cinq valeurs individuelles restent dans les journaux.

| Jeu | Build | FM | CPU | Avant FPS médian | Après FPS médian | Écart |
|---|---|---|---|---:|---:|---:|
| Aleste | Debug | Sample | Interpréteur | 78.20 | 167.75 | +114.51 % |
| Aleste | Debug | Sample | Blocs managés | 78.14 | 177.00 | +126.53 % |
| Aleste | Debug | Sample | Natif x64 | 81.21 | 203.97 | +151.17 % |
| Aleste | Debug | Cycle | Interpréteur | 12.83 | 84.11 | +555.64 % |
| Aleste | Debug | Cycle | Blocs managés | 12.55 | 88.70 | +606.79 % |
| Aleste | Debug | Cycle | Natif x64 | 12.88 | 106.81 | +729.38 % |
| PhantasyStar | Debug | Sample | Interpréteur | 72.11 | 160.63 | +122.76 % |
| PhantasyStar | Debug | Sample | Blocs managés | 71.78 | 160.75 | +123.93 % |
| PhantasyStar | Debug | Sample | Natif x64 | 78.36 | 192.48 | +145.64 % |
| PhantasyStar | Debug | Cycle | Interpréteur | 12.59 | 90.79 | +620.92 % |
| PhantasyStar | Debug | Cycle | Blocs managés | 12.58 | 92.51 | +635.46 % |
| PhantasyStar | Debug | Cycle | Natif x64 | 12.76 | 96.47 | +655.98 % |
| Aleste | Release | Sample | Interpréteur | 2241.85 | 2571.42 | +14.70 % |
| Aleste | Release | Sample | Blocs managés | 1571.32 | 2192.02 | +39.50 % |
| Aleste | Release | Sample | Natif x64 | 1914.06 | 2172.10 | +13.48 % |
| Aleste | Release | Cycle | Interpréteur | 483.01 | 737.04 | +52.59 % |
| Aleste | Release | Cycle | Blocs managés | 412.76 | 796.18 | +92.89 % |
| Aleste | Release | Cycle | Natif x64 | 468.25 | 746.60 | +59.45 % |
| PhantasyStar | Release | Sample | Interpréteur | 1859.41 | 2413.09 | +29.78 % |
| PhantasyStar | Release | Sample | Blocs managés | 1961.17 | 2175.61 | +10.93 % |
| PhantasyStar | Release | Sample | Natif x64 | 1959.39 | 1701.28 | -13.17 % |
| PhantasyStar | Release | Cycle | Interpréteur | 483.90 | 750.31 | +55.06 % |
| PhantasyStar | Release | Cycle | Blocs managés | 441.23 | 769.31 | +74.36 % |
| PhantasyStar | Release | Cycle | Natif x64 | 454.40 | 758.23 | +66.86 % |

Les 240 passages (24 configurations × deux versions × cinq passages) sont réussis. Les 73 595 trames audio stéréo et les empreintes PCM sont identiques avant/après pour chaque configuration ; le contrôle interne vérifie aussi l’identité entre les cinq passages. Aucun des 38 tests fonctionnels n’a été relancé, aucun code de production modifié. Journaux : `artifacts/ym2413-games-median-{before,after}-{Debug,Release}.log`. Les anciennes valeurs Aleste 66,744 et 82,053 FPS ne sont pas des médianes et restent des observations historiques distinctes.

## Nettoyage final du banc média

- [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/AudioStateSourceTests.cs` : supprimer uniquement le bloc délimité BEGIN/END TEMPORARY YM2413 MACHINE MEASUREMENT et son import System.IO devenu inutilisé ; conserver les contrôles permanents et leur délégué.
- [x] Supprimer `artifacts/ym2413-audit-copies`, copies de compilation temporaires ; conserver les journaux et les quatre états de référence jouables dans artifacts/sessions.

Réserve Release Phantasy Star Sample natif : avant 1 872–1 998 FPS, après 1 236–2 059 FPS sur les cinq passages. Les fenêtres complètes ne durent que 49–81 ms après modification ; les médianes signalent une baisse observée mais ne suffisent pas à établir une causalité dans la puce. Aucun correctif CPU ou nouvelle optimisation n’est introduit pour compenser cette mesure.

Nettoyage effectué : bloc temporaire retiré, contrôles permanents conservés, 38 fichiers de production et 12 fichiers de tests autonomes présents. Les journaux fonctionnels antérieurs attestent 38 contrôles fonctionnels et trois mesures réussis dans chaque build ; ils n’ont pas été relancés. `git diff --check` réussit. La réserve de performance reste ouverte ; les anciennes cases de clôture globale ne sont pas cochées artificiellement.
