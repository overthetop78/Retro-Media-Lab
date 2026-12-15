# SMPC — organisation et validation

## Première divergence NiGHTS — résultat du diagnostic

Comparaison limitée aux images 0 à 441 incluses, sans analyser les conséquences ultérieures. Les quatre changements d'entrée hôte présents dans cette fenêtre sont identiques. Les crochets du banc observent les lectures MMIO des deux SH-2, les écritures IREG/COMREG/SF, les copies des ports et les demandes d'interruption ; ils ne modifient aucun délai de production et ne servent pas à mesurer les FPS.

| Événement | Référence 3ad4d62a | Worktree corrigé |
| --- | --- | --- |
| Première collecte, port 1 | Image 75, ligne 207, tranche 0 | Image 74, ligne 313, tranche 0 : V-BLANK-OUT |
| Premier paquet périphérique publié | Image 75, ligne 207, tranche 0 | Image 75, ligne 4, tranche 6 |
| Première collecte Start | Image 120, ligne 207, tranche 0 | Image 120, ligne 236, tranche 6 |
| Données Start copiées | `F116F7FF7F7F0000` | `F116F7FF7F7F0000` |
| Écriture CKCHG352 par le maître | Image 430, ligne 302, tranche 1 ; PC `0x0000052C` | Image 430, ligne 302, tranche 4 ; même PC |
| NMI du changement d'horloge | Image 430 | Image 435 |
| Premier Start consommé après ce changement | Image 436 ; PC `0x06006746` ; octet `F7` | Image 441 ; même PC et même octet |

Dans la version corrigée, COMREG reçoit CKCHG352 à **8 619 440 µs** du compteur SMPC et la NMI est publiée à **8 719 440 µs** : **100 000 µs exactement**. L'ancien code utilisait 1 µs. Les cinq images PAL de décalage sont donc cohérentes avec cette correction documentée. Le changement d'horloge remet aussi la position vidéo à zéro ; sa ligne enregistrée lors de la NMI ne doit pas être interprétée comme une position continue de balayage.

Les 276 copies de ports de la référence et les 274 copies du worktree, dans cette fenêtre limitée, sont toutes identiques octet pour octet à leurs données sources respectives. Aucune corruption de transmission n'est observée sur cet intervalle. Les instants de collecte et de publication INTBACK diffèrent, comme attendu après suppression de la ligne fixe 207 et application d'OPE. Une différence du nombre d'événements dans une fenêtre dont le déroulement invité diverge ne constitue pas, à elle seule, une interruption perdue.

La première différence **de prise en compte sur une autre image**, pour la même entrée Start, suit la NMI retardée de 100 ms. Cette observation explique pourquoi les empreintes vidéo et PCM du rejeu fixe précédent ne prouvaient pas une régression matérielle. Elle ne constitue pas une preuve d'absence de régression dans toutes les situations.

Les positions image/ligne/tranche sont celles du scheduler réellement observé. La collecte est enregistrée juste après la copie et avant le flush, sans avancement du temps émulé entre ces opérations. Le compteur SMPC en microsecondes n'existe pas dans l'ancienne implémentation : aucune valeur globale artificielle n'est reconstruite pour cette dernière. Les interruptions tracées sont les demandes publiées vers le SCU et la NMI ; les lectures MMIO apportent séparément la preuve de consommation par le CPU.



Référence de départ : 3ad4d62a8. Audit utilisateur du 15 décembre 2026. Validations realisees ; copies binaires conservees dans l'attente d'une autorisation de nettoyage. Aucun commit cree.



## Périmètre et ordre de réalisation



- [x] 1. Identification et références

  - [x] Compléter ce fichier avec les références physiques documentées, les spécifications Sega et les écarts constatés dans les sources locales ; ne pas inventer de révision.

  - [x] Copier les DLL de référence existantes dans artifacts/Tests_Chips/Controllers/Sega/SMPC/Baseline/Debug et Release ; références binaires identifiées par le commit et leurs empreintes.

- [x] 2. Réorganisation

  - [x] Créer Constants/Smpc.{Constants,Register.Constants,Command.Constants,Timing.Constants,Peripheral.Constants,Rtc.Constants}.cs avec les valeurs matérielles et protocoles actuellement dispersés.

  - [x] Extraire Contracts/Smpc.Port.Data.cs, Contracts/Smpc.Rtc.State.cs et Enums/Smpc.{Region,Command}.cs ; adapter les références sans alias.

  - [x] Déplacer les services existants dans Clock, Commands, Control, Interrupts, Peripheral, Registers, Rtc et Timing ; extraire uniquement les responsabilités réelles indiquées dans l'audit et supprimer les anciens fichiers remplacés.

- [x] 3. Autonomie

  - [x] Remplacer Contracts/Smpc.Connections.cs par Interfaces/ISmpc.Bus.cs : signaux de commande, interruptions et accès aux deux ports matériels.

  - [x] Créer SegaEmu/Machines/Saturn/Hardware/SMPC/Services/Saturn.Smpc.Bus.cs et adapter Saturn.Machine.cs et ses consommateurs : assemblage, région disque, chargement IP, notifications d'entrées et politique d'heure hôte/movie dans SegaEmu.

- [x] 4. Registres

  - [x] Modifier Services/Registers/Smpc.Register.{Read,Write}.cs et leurs constantes : droits et masques documentés ; vérifier les accès 16/32 bits avant toute modification.

- [x] 5. Périphériques

  - [x] Modifier Services/Peripheral/Smpc.Peripheral.Intback.cs et Services/Commands/Smpc.Command.Intback.cs : offsets de continuation et fin exacte des deux ports.

  - [x] Modifier Services/Peripheral/Smpc.Peripheral.Direct.cs : traitements PDR/DDR communs aux deux ports, en préservant les particularités documentées.

  - [x] Modifier ISmpc.Bus.cs, Smpc.Peripheral.Intback.cs et Saturn.Smpc.Bus.cs pour notifier la capture matérielle ; SegaEmu seul effectue MarkFramePolled.

- [x] 6. Commandes

  - [x] Modifier Services/Commands/Smpc.Command.Execute.cs, Services/Control/Smpc.Control.{Reset,Processor,Region}.cs et Services/Interrupts/Smpc.Interrupt.cs : commandes système documentées, OREG31, SF, réception pendant une commande active et reset des états transitoires.

  - [x] Modifier l'adaptateur Saturn pour raccorder les signaux réellement utilisés, sans déplacer l'assemblage dans Chips.

- [x] 7. Temps et RTC

  - [x] Modifier Services/Timing/Smpc.Timing.cs et Services/Clock/Smpc.Clock.cs : unités explicites et synchronisation INTBACK sur les événements vidéo documentés, PAL/NTSC.

  - [x] Modifier Services/Rtc/Smpc.Rtc.cs et Contracts/Smpc.Rtc.State.cs : calendrier interne, fractions temporelles, SETTIME et persistance ; supprimer toute dépendance de Chips au temps hôte et au mode movie.

- [x] 8. Contextes

  - [x] Créer Services/State/Smpc.Context.cs : contexte binaire versionné des registres, SMEM, RTC, commande et transfert en attente, sans callbacks ; aucune sauvegarde Saturn partielle.

- [ ] 9. Validation et mesures

  - [x] Créer les tests permanents autonomes sous tests/RetroMediaLab.Chips.Tests/Controllers/Sega/SMPC : Smpc.Test.Bus.cs et tests Register, Command, Peripheral, Rtc, Timing et Context.

  - [x] Corriger Smpc.Command.Intback.cs pour ne pas remplacer le dernier octet de données par le code commande ; les 21 cas ciblés passent dans les deux configurations.

  - [x] Modifier Smpc.Timing.cs pour isoler le chemin sans commande après mesure du surcoût ; remesurer ce chemin avant conservation.

  - [ ] Adapter temporairement le banc intrinsèque du projet Chips.Tests existant, puis supprimer sa source utilisant les DLL de référence après consolidation.

  - [x] Compléter ce document avec les tests Debug/Release, mesures intrinsèques avant/après, allocations et fidélité. Réutiliser les références valides sans relancer les composants inchangés.

  - [x] Modifier Smpc.Timing.cs et Smpc.Timing.Tests.cs pour conserver la phase de collecte INTBACK encore en attente lorsque V-BLANK-IN precede V-BLANK-OUT ; valider sur NiGHTS avant les autres mesures.

  - [x] Adapter le banc Saturn existant et compléter ce document avec les FPS Debug/Release sur NiGHTS analogique et les autres périphériques déjà validés, selon leur protocole existant ; conserver les réserves explicites.

  - [ ] Supprimer uniquement les nouveaux fichiers et tests temporaires utilisant des DLL/images externes, après consolidation ; conserver les tests permanents autonomes, bancs existants et références techniques utiles.



Les chemins Constants, Contracts, Enums, Interfaces et Services sont relatifs à src/RetroMediaLab.Chips/Controllers/Sega/SMPC, sauf indication SegaEmu explicite.



## Références historiques acquises



Lecture de registre, ns : Debug 3,682 → 3,997 ; Release 1,729 → 1,309, chantier architectural Saturn documenté dans Saturn.Architecture.c4bf12c9.md. Ce sont des références historiques, pas des mesures du présent lot.



## Identification et spécification retenues



Le manuel de maintenance PAL 013-1 identifie IC9 comme 315-5744. Le schéma VA0.5 et la photographie ST-V montrent le marquage A05 et HD404920FS (Hitachi), QFP 64. Aucun comportement distinct d'une seconde révision SMPC n'est établi dans le corpus consulté : aucun sélecteur ni numéro de révision n'est inventé. SMPC reste le nom du composant ; l'implémentation est HLE, sans dynarec.



Sources :

- [Manuel Sega SMPC — présentation](https://www.infochunk.com/saturn/segahtml_en/hard/smpc/hon/p01_10.htm).

- [Manuel Sega SMPC — registres](https://www.infochunk.com/saturn/segahtml_en/hard/smpc/hon/p01_20.htm) : accès octet uniquement ; SF ne peut être que positionné par le CPU ; OREG/SR en lecture, IREG/COMREG/DDR/IOSEL/EXLE en écriture ; ports 7 bits.

- [Commandes système](https://www.infochunk.com/saturn/segahtml_en/hard/smpc/hon/p02_30.htm) : MSHON/CDON/CDOFF documentées mais réservées au système ; SYSRES et changement d'horloge, NMI et contrôle des processeurs.

- [INTBACK et états](https://www.infochunk.com/saturn/segahtml_en/hard/smpc/hon/p02_40.htm), [procédure](https://www.infochunk.com/saturn/segahtml_en/hard/smpc/hon/p03_11.htm), [optimisation temporelle](https://www.infochunk.com/saturn/segahtml_en/hard/smpc/hon/p03_12.htm) : démarrage à V-BLANK-OUT, apprentissage du temps de collecte, marge d'une milliseconde avant V-BLANK-IN ; aucune ligne fixe PAL/NTSC.

- [RTC](https://www.infochunk.com/saturn/segahtml_en/hard/smpc/hon/p02_50.htm) : batterie, reset froid au 31/12/1993 23:59:59, correction bissextile spécifiée jusqu'en 2099 ; entrées calendaires invalides non définies.

- [Maintenance Sega PAL 013-1](https://gamingdoc.org/wp-content/uploads/2021/03/sega_service_manual_-_sega_saturn_pal_-_no._013-1_june_1995.pdf), [marquage A05](https://w.atwiki.jp/arcadegames/pages/66.html).



Références d'implémentation déjà présentes : artifacts/References/Machines/Sega/Saturn/Mednafen/src/ss/smpc.cpp et Yabause/yabause/src/smpc.c. Mednafen conserve SMEM sur reset normal, possède un latch de commande en attente et détecte les changements de CONT. Ses 92 cycles de prise en compte et 380 cycles SETTIME à 4 MHz expliquent les deux phases 23 + 95 µs déjà présentes ; le minimum de manuel n'est pas une latence maximale garantie. Les limites HLE de durée interne seront distinguées des échéances documentées.



Les lectures d'adresses non lisibles et les accès 16/32 bits n'ont pas de résultat matériel garanti dans ces documents. Aucun nouveau découpage multioctet n'est inventé.



## Comportements temporels retenus

Le SMPC recoit une date initiale de SegaEmu puis avance exclusivement avec le temps emule. Le reset normal conserve RTC, STE et SMEM ; ColdReset efface SMEM et reinitialise le calendrier et STE. SETTIME est applique atomiquement a son echeance et preserve le temps ecoule ensuite. Les acces 16/32 bits restent non implementes. Les lectures d'adresses non lisibles retournent zero comme politique HLE, sans pretendre reproduire un bus ouvert.

Prise en compte de commande a 23 us, puis echeance totale : 30 us pour les commandes simples, 40 us pour CD et SETSMEM, 118 us pour SETTIME (23 + 95), environ 300 us pour INTBACK etat, minimum documente de 100 ms pour SYSRES et CKCHG. Alpha demeure inconnu : aucun delai supplementaire arbitraire ni precision firmware cycle par cycle n'est annonce.

La premiere collecte INTBACK commence a V-BLANK-OUT. OPE apprend la periode entre V-BLANK-IN et la duree de collecte ; les suivantes sont anticipees avec la marge documentee de 1 ms. Les continuations de paquets d'une meme collecte n'attendent pas un nouveau V-BLANK-OUT. La taille et les offsets restent memorises jusqu'au dernier paquet ; NPE, PDL et SF suivent les donnees restantes. CONT change de valeur ; il est prioritaire sur BREAK seulement lors de l'attente apres l'etat systeme.

MSHON est idempotent dans Saturn : le maitre est deja execute. SYSRES est differe a la frontiere de tranche de la machine. CDOFF arrete les avancements du bloc CD et reinitialise ses buffers logiques ; aucun contenu physique de DRAM non garanti n'est invente. Le bouton physique est lisible meme lorsque sa NMI est interdite. L'antirebond est de trois VINT ; une seule NMI par pression maintenue constitue le choix HLE explicite du complement utilisateur.

Le code materiel de cartouche CTG0/CTG1 n'est pas expose par l'assemblage existant. OREG8 reste zero ; il n'est pas assimile arbitrairement a l'identifiant de cartouche lu sur CS1. La simulation electrique complete des broches et les contenus VRAM/DRAM non garantis restent hors de cette HLE. Aucun moteur de sauvegarde Saturn partiel n'est cree ; SupportsSaveStates reste false.

## Complement technique utilisateur - suite du lot



La validation machine est suspendue apres le rejeu NiGHTS : l'image Current reste fixe et differe de la reference. Aucun gain FPS n'est retenu.



- [ ] 10. Appliquer le complement sans refaire les deplacements

  - [x] Creer Enums/Smpc.Intback.Phase.cs et Smpc.Peripheral.Mode.cs ; modifier Smpc.State.cs et les services INTBACK, registres et temps : phases, CONT/BREAK, premiere collecte seulement a V-BLANK-OUT, SR/NPE/PDL/SF et parametres captures.

  - [x] Modifier ISmpc.Bus.cs et Saturn.Smpc.Bus.cs : signaux groupes et lecture des ports ; conserver le raccordement direct existant.

  - [x] Modifier Smpc.Control.Reset.cs, Smpc.Control.Processor.cs, Smpc.Rtc.cs et les constantes : bouton physique, STE, cold reset et etats systeme.

  - [x] Modifier Smpc.Context.cs et les tests permanents : nouveaux etats, bornes 31/32/33/64/70, CONT/BREAK, SF, STE, deux instances et restauration SETTIME.

  - [ ] Completer ce document avec les resultats consolides puis supprimer les fichiers temporaires du present lot apres validation.



Le latch unique de commande en attente correspond a PendingCommand de Mednafen ; ce n'est pas une file logicielle extensible. Les emissions concurrentes restent hors du protocole logiciel Sega garanti.



- [x] 11. Diagnostic cible de l'integration NiGHTS

  - [x] Modifier temporairement Smpc.Timing.Constants.cs pour isoler l'effet du delai CKCHG, puis restaurer immediatement le fichier ; comparer uniquement le demarrage dans le banc Saturn existant, sans retenir de FPS de cette variante.

  - [x] Corriger le raccordement SMPC responsable, ajouter le test autonome correspondant et reconstruire les DLL finales.



  - [x] Modifier Smpc.Timing.cs, Smpc.Peripheral.Intback.cs, Smpc.State.cs et les tests : capturer les ports au debut effectif de la collecte, a V-BLANK-OUT, avant que l'appelant ne remplace les entrees de l'image suivante ; conserver le delai de publication.



  - [x] Modifier Smpc.Timing.cs, Smpc.Command.Intback.cs, Smpc.State.cs, Smpc.Context.cs et Smpc.Timing.Tests.cs : appliquer OPE apres apprentissage de la periode video et de la duree de collecte, avec la marge documentee de 1 ms avant V-BLANK-IN ; conserver le premier demarrage a V-BLANK-OUT.



## Premiere divergence des entrees et interruptions - demande utilisateur



- [x] 12. Comparaison diagnostique, sans changer les timings corriges

  - [x] Creer temporairement Benchmarks/Saturn.Smpc.Trace.cs dans le banc Saturn existant et modifier Saturn.Smpc.Performance.cs : observer les lectures MMIO reelles des deux SH-2, les entrees fournies et les interruptions SMPC, avec image/ligne/tranche et PC.

  - [x] Completer ce document avec la premiere divergence de donnees consommees et celle des interruptions, en distinguant changement de contenu et decalage temporel.

  - [x] Supprimer Saturn.Smpc.Trace.cs et ses raccordements temporaires apres consolidation ; ne pas conserver de sonde en production ni utiliser les traces pour les FPS.



  - [x] Modifier Saturn.Smpc.Trace.cs et Saturn.Smpc.Performance.cs : inclure les ecritures SF, les collectes des deux ports et leur position emulee exacte ; limiter les deux replays a l'image 441 incluse, premiere prise en compte decalee deja observee.


## Mesures intrinseques conservees

Reference : 3ad4d62a8 ; code courant du present lot. SDK .NET 10.0.401, Windows x64, tiering et PGO desactives. Aucun autre benchmark execute simultanement. Le modele CPU n'a pas ete releve : interrogation CIM refusee ; aucune modification des permissions ou des reglages systeme.

Banc Chips.Tests existant, chargement isole de la DLL de reference ; memes delegues d'appel et memes donnees RTC et pad numerique. Ordre A/B/B/A, 10 000 appels de chauffe par operation et episode, puis cinq echantillons de 1 000 000 d'appels. Dix echantillons par version au total. Les chiffres incluent le cout du delegue du banc. Allocation mesuree uniquement autour de la boucle, avant le stockage des echantillons.

Les groupes min / moyenne / mediane / max sont en ns par operation. L'ecart est celui du cout median : positif = surcout. Les comparaisons portent sur une lecture OREG, une ecriture PDR en mode TH, SSHON et son achevement, l'avance inactive de 1 us, l'avance RTC d'une seconde et INTBACK avec etat systeme uniquement. Les transitions materielles nouvellement corrigees rendent les chemins de commande plus complets ; ces lignes ne sont pas une mesure d'algorithmes fonctionnellement identiques.

| Configuration | Operation | Avant : min / moy / med / max | Apres : min / moy / med / max | Ecart median | Octets/appel avant / apres |
| --- | --- | --- | --- | --- | --- |
| Debug | Lecture registre | 5.022 / 5.780 / 5.436 / 7.585 | 7.081 / 7.425 / 7.297 / 8.051 | +34.24 % | 0 / 0 |
| Debug | Port direct TH | 47.961 / 50.453 / 49.311 / 61.448 | 60.642 / 62.967 / 62.309 / 67.073 | +26.36 % | 0 / 0 |
| Debug | Commande systeme | 46.376 / 49.218 / 49.749 / 51.826 | 111.707 / 114.695 / 113.474 / 122.216 | +128.10 % | 0 / 0 |
| Debug | Avancement inactif | 8.586 / 9.185 / 9.019 / 10.266 | 8.248 / 9.096 / 8.879 / 11.607 | -1.55 % | 0 / 0 |
| Debug | RTC | 35.408 / 37.881 / 37.577 / 40.372 | 41.956 / 44.480 / 43.821 / 46.663 | +16.62 % | 0 / 0 |
| Debug | INTBACK etat | 132.300 / 135.009 / 135.102 / 138.812 | 222.832 / 235.322 / 226.611 / 277.906 | +67.73 % | 0 / 0 |
| Release | Lecture registre | 2.589 / 2.729 / 2.699 / 2.971 | 3.054 / 3.246 / 3.221 / 3.517 | +19.31 % | 0 / 0 |
| Release | Port direct TH | 4.963 / 5.691 / 5.313 / 7.464 | 7.333 / 8.165 / 7.713 / 10.417 | +45.18 % | 0 / 0 |
| Release | Commande systeme | 9.379 / 10.283 / 10.256 / 11.039 | 18.730 / 21.450 / 20.561 / 25.992 | +100.48 % | 0 / 0 |
| Release | Avancement inactif | 4.065 / 4.146 / 4.127 / 4.318 | 3.866 / 4.162 / 4.141 / 4.976 | +0.35 % | 0 / 0 |
| Release | RTC | 6.281 / 6.763 / 6.444 / 8.915 | 7.391 / 7.864 / 7.507 / 9.200 | +16.49 % | 0 / 0 |
| Release | INTBACK etat | 20.618 / 21.774 / 21.446 / 23.978 | 30.770 / 32.923 / 31.898 / 41.595 | +48.74 % | 0 / 0 |

Aucune allocation par appel n'est mesuree. Le chemin inactif Release reste voisin de 4,1 ns ; le cout supplementaire des commandes et d'INTBACK est explicite et ne doit pas etre masque par les FPS. Les petites differences d'avancement inactif sont dans la dispersion observee. Aucun resultat n'est generalise a tous les jeux.

## Recalage du scenario NiGHTS

- [x] Creer References/Input.Saturn.Nights.ThreeDPad.Smpc.Reference.Commands.json a partir de la reference existante, sans modifier cette derniere.
- [x] Modifier Benchmarks/Saturn.Smpc.Performance.cs : conserver les 18 premieres commandes, ajouter 240 images neutres, puis 50 images de chauffe et 200 mesurees ; retirer les sauts du motif de mesure et appliquer des mouvements analogiques symetriques a 40 %.
- [x] Compenser uniquement dans le scenario courant les cinq images PAL dues a CKCHG352 : la pause neutre precedant le deuxieme Start passe de 300 a 305 images. Aucun delai de production n'est reduit.
- [x] Retirer les crochets de traces et supprimer Saturn.Smpc.Trace.cs avant les FPS ; les cartographies et delegues normaux sont conserves pendant les mesures.
- [x] Completer ce document avec Debug et Release, les captures de cadrage et les limites de comparaison.
- [ ] Supprimer les sources et configurations de mesure temporaires apres consolidation ; conserver les references preexistantes.

Protocole calibre : premieres commandes (nombre d'images, touche logique hote utilisee par le banc) : 120 neutre ; 12 Return ; 300 neutre (305 pour Current) ; 12 Return ; 240 neutre ; 12 Return ; 480 neutre ; 12 Return ; 180 neutre ; 12 Z ; 180 neutre ; 12 Return ; 120 neutre ; 12 Z ; 180 neutre ; 12 Z ; 240 neutre ; 300 neutre ; 240 neutre. Cela represente 2676 images avant et 2681 apres. Return est affecte a Start et Z a B par la configuration conservee.

La chauffe est neutre. Pendant les 200 images mesurees, stick X a +40 % pour les phases 40 a 51, a -40 % pour les phases 70 a 81, neutre sinon, cycle de 120 images ; aucun saut. La fenetre PCM de validation contient ensuite 120 images et ne fait pas partie du chronometrage. Les empreintes video sont calculees hors du chronometrage. Le DSP SCU reste Interpreter ; NiGHTS n'a pas execute d'instructions DSP en jeu dans le controle precedent documente dans Scu.Organization.Validation.md : aucune variante DSP inactive supplementaire n'est benchmarkee ici.

## Validation acquise

40 cas SMPC autonomes reussis en Debug et Release : droits des registres, SF, PDR/DDR symetriques, commandes et publication OREG31, latch unique en attente, callback de reset, tailles 31/32/33/64/70, NPE/PDL/SF, CONT/BREAK, port desactive, captures au bord video, OPE PAL/NTSC, bouton reset et NMIREQ, RTC/STE/calendrier, deux instances et contextes pendant SETTIME et INTBACK. Aucun test de machine n'est assimile a une preuve cycle-accurate. Aucune traduction, chaine de diagnostic construite ou allocation mesuree n'est ajoutee aux chemins critiques du SMPC.

Les compilations ciblees Chips et SegaEmu ont reussi sans avertissement en Debug et Release. Les references de performances SCU et les composants non modifies ne sont pas relances.

Le test temporaire Smpc.Performance.Temporary.Tests.cs a ete supprime apres consolidation des deux tableaux. Les 40 tests autonomes ne dependent pas des DLL de reference ni des images de jeux.

## Peripheriques deja valides : controles complementaires

- [x] Creer deux configurations temporaires Input.Saturn.SegaRally.{Pad,Wheel}.Smpc.Reference.Commands.json depuis les references conservees, sans les modifier ni appliquer automatiquement le recalage specifique NiGHTS.
- [x] Modifier Saturn.Smpc.Performance.cs pour les entrees de course : B pour accelerer, directions numeriques pour le pad et axe X a 40 % pour Arcade Racer.
- [x] Completer ce document avec les comparatifs FPS Debug/Release, les captures de course et leurs limites.
- [x] Supprimer ces configurations et sources temporaires apres consolidation.

Sega Rally couvre les formats de paquets du pad et d'Arcade Racer ; NiGHTS couvre le pad 3D. Sonic R ne constitue pas un type de peripherique supplementaire et n'est pas relance. Les jeux sans reference de gameplay valide ne sont pas annonces comme valides.

## NiGHTS calibre : FPS sans instrumentation

Meme Spring Valley et meme cadrage face a la structure centrale, verifies sur les captures avant/apres ; aucune identite pixel par pixel n'est imposee. BIOS EUR original, meme image PAL, meme sauvegarde initiale et meme configuration. Les deux processus emploient le meme contexte de chargement .NET et les memes parametres de tiering/PGO. Les DLL effectivement chargees sont identifiees ci-dessous. Une seule fenetre de 200 images est mesuree apres 50 images de chauffe ; les petites differences restent soumises a la variabilite des mesures.

| Configuration | Avant | Apres | Ecart FPS |
| --- | --- | --- | --- |
| Debug | 17.435 | 17.253 | -1.04 % |

Debug Baseline : DLL Chips SHA-256 `ECC86D25AE4F842B789605460273C51ECE0A2D78A35C9BF4E6A39DB49EEDAF32` ; video initiale `C9DEAB49C69DC82CBD1B7E3B411E926D5F7F0E440CDFA7AFEF6C4A7B0603CB8B` ; video finale `A9B6DD9F1A424EF58100A597AA4BF08F7190F3B32B7480CE0A38DFF9B272900F` ; PCM de validation `86886126102D08CF61D91AB4AEC4468D08A707961BB90EC06D99FCF293FF8BD8`.

Debug Current : DLL Chips SHA-256 `59793FA12A52D288ACA842B91C38819169A59DDF55B35925100194A0292A1FE8` ; video initiale `753BF77453764B81BF0A3C48E1E21F6CB6F62FD7612F40CD6AA8DD6C1EDC9917` ; video finale `3B337D0F9763467BF57494F431EC3380877B6E12A6D72931DAFCF207367B7818` ; PCM de validation `E258822682CD13BC5057DE385781A9BCA8A4A30771749A33CDFAC646CC6C3A35`.
| Release | 91.469 | 91.889 | +0.46 % |

Release Baseline : DLL Chips SHA-256 `B9EF6EEE289984845D2E5B96DB96CBB307DA6767A1AC06085E6C617FA20F00ED` ; video initiale `C9DEAB49C69DC82CBD1B7E3B411E926D5F7F0E440CDFA7AFEF6C4A7B0603CB8B` ; video finale `A9B6DD9F1A424EF58100A597AA4BF08F7190F3B32B7480CE0A38DFF9B272900F` ; PCM de validation `86886126102D08CF61D91AB4AEC4468D08A707961BB90EC06D99FCF293FF8BD8`.

Release Current : DLL Chips SHA-256 `4AB0D1B87190B7B826526A7B13DB1D56CBA5FDD4F5C1EC16939BB0A69CAE3EC4` ; video initiale `753BF77453764B81BF0A3C48E1E21F6CB6F62FD7612F40CD6AA8DD6C1EDC9917` ; video finale `3B337D0F9763467BF57494F431EC3380877B6E12A6D72931DAFCF207367B7818` ; PCM de validation `E258822682CD13BC5057DE385781A9BCA8A4A30771749A33CDFAC646CC6C3A35`.

Ces ecarts ne demontrent ni gain ni regression. Les etats CPU et empreintes ne sont pas strictement identiques : correction CKCHG, synchronisation des entrees et interruptions modifiees. Le recalage rend les scenes equivalentes pour ce controle de charge, sans pretendre restaurer un contexte machine identique. Le champ Cycles du SH-2 collecte par le banc est un residu de tranche, pas un compteur total de cycles : il n'est pas presente comme une preuve d'identite des instructions executees.

La reference de scenario originale n'est pas modifiee. Le nouveau scenario de mesure peut etre reconstruit avec la sequence complete et le decalage de cinq images ci-dessus ; il n'exige aucune sauvegarde Saturn partielle.

## Sega Rally : pad et Arcade Racer

References de gameplay existantes conservees : course Desert reellement demarree, voiture et HUD visibles. Les replays originaux de 3372 images (pad) et 3398 images (volant) sont repris tels quels. Le recalage de cinq images de NiGHTS n'est pas applique automatiquement a ces scenarios differents. Chauffe neutre de 50 images, puis 200 mesurees : B pour accelerer ; directions clavier pour le pad, axe X a 40 % pour Arcade Racer sur les memes phases de 12 images. Aucun saut, aucune instrumentation. Les captures avant/apres ont ete inspectees.

| Configuration | Peripherique | Avant FPS | Apres FPS | Ecart | Video initiale identique | Video finale identique | PCM identique |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Release | Pad | 138.500 | 138.916 | +0.30 % | oui | oui | non |
| Release | Wheel | 142.099 | 140.954 | -0.81 % | non | oui | non |
| Debug | Pad | 25.445 | 24.595 | -3.34 % | oui | oui | non |

| Debug | Wheel | 26.748 | 26.517 | -0.86 % | non | oui | non |

La baisse Debug du pad n'est pas masquee. Une fenetre par version et des etats CPU non strictement identiques ne permettent pas d'en attribuer la cause au SMPC ni de conclure a sa reproductibilite. Le PCM n'est pas declare identique ; les delais de commandes et de remise en route sonore ont change. Aucune analyse en cascade des empreintes n'est relancee apres la premiere divergence documentee sur NiGHTS.

### Empreintes des controles Sega Rally

Les empreintes PCM correspondent a la fenetre de validation post-mesure, pas a une sonde dans le chronometrage. Les etats CPU collectes sont partiels (champs primitifs seulement) ; les tableaux de registres ne sont pas inclus. Les deux controles Arcade Racer ont un etat partiel CPU identique, contrairement aux controles pad. Les quatre images finales Sega Rally sont identiques avant/apres.

Saturn.SegaRally.Pad Debug Baseline : video initiale `B3A3787E754548BCF7F37186B74EEE881AC235D48BE365EEBAA93A2531B7F398` ; video finale `405C051D1345B06AAF5C9E74FBD234EFA1800F958580BF3D879BEA1A72900438` ; PCM `241CB7C77A187657ADC839749D1B190FEF3EC73A430A935A601F1686B674261B`.

Saturn.SegaRally.Pad Debug Current : video initiale `B3A3787E754548BCF7F37186B74EEE881AC235D48BE365EEBAA93A2531B7F398` ; video finale `405C051D1345B06AAF5C9E74FBD234EFA1800F958580BF3D879BEA1A72900438` ; PCM `C84615DCA3A8086D7A686BB2FB376656FC8A6909BFE0CBC529B4B34EF62B70EC`.

Saturn.SegaRally.Wheel Debug Baseline : video initiale `B56C01C6995831784B2E638A4EE95AE37FABA29BE511CFABCCE47B4CAE46D1AF` ; video finale `EA6EB6A25545490ADEC5C187E77730085BB3DEBFDEA2E6158D4C9FF643145D5C` ; PCM `31643E58A308B339D84C7D4C52415C2D0C249A3E2CC31717DEC6FD5C55D73AA8`.

Saturn.SegaRally.Wheel Debug Current : video initiale `584F26C3E58DE80C9000BD22D200F4919011111CE2BF817B9C1A68FE7F8A3671` ; video finale `EA6EB6A25545490ADEC5C187E77730085BB3DEBFDEA2E6158D4C9FF643145D5C` ; PCM `EE3476FE2F2E3A00C5A85B89E71ACA778C59BFF2F8CB382A3E038261991F6A5D`.

Saturn.SegaRally.Pad Release Baseline : video initiale `B3A3787E754548BCF7F37186B74EEE881AC235D48BE365EEBAA93A2531B7F398` ; video finale `405C051D1345B06AAF5C9E74FBD234EFA1800F958580BF3D879BEA1A72900438` ; PCM `241CB7C77A187657ADC839749D1B190FEF3EC73A430A935A601F1686B674261B`.

Saturn.SegaRally.Pad Release Current : video initiale `B3A3787E754548BCF7F37186B74EEE881AC235D48BE365EEBAA93A2531B7F398` ; video finale `405C051D1345B06AAF5C9E74FBD234EFA1800F958580BF3D879BEA1A72900438` ; PCM `C84615DCA3A8086D7A686BB2FB376656FC8A6909BFE0CBC529B4B34EF62B70EC`.

Saturn.SegaRally.Wheel Release Baseline : video initiale `B56C01C6995831784B2E638A4EE95AE37FABA29BE511CFABCCE47B4CAE46D1AF` ; video finale `EA6EB6A25545490ADEC5C187E77730085BB3DEBFDEA2E6158D4C9FF643145D5C` ; PCM `31643E58A308B339D84C7D4C52415C2D0C249A3E2CC31717DEC6FD5C55D73AA8`.

Saturn.SegaRally.Wheel Release Current : video initiale `584F26C3E58DE80C9000BD22D200F4919011111CE2BF817B9C1A68FE7F8A3671` ; video finale `EA6EB6A25545490ADEC5C187E77730085BB3DEBFDEA2E6158D4C9FF643145D5C` ; PCM `EE3476FE2F2E3A00C5A85B89E71ACA778C59BFF2F8CB382A3E038261991F6A5D`.

### References binaires et firmware

Les DLL de reference ont ete copiees avant les modifications. Leurs empreintes et le commit permettent de les identifier apres suppression des copies temporaires.

Baseline Debug retromedialab.chips.dll : `ECC86D25AE4F842B789605460273C51ECE0A2D78A35C9BF4E6A39DB49EEDAF32`.

Baseline Debug retromedialab.emulation.sega.dll : `FB43B880EA9BF4305002A5D98A373888A0EE66F2DB41E9EC4218D70CC79037A7`.

Baseline Release retromedialab.chips.dll : `B9EF6EEE289984845D2E5B96DB96CBB307DA6767A1AC06085E6C617FA20F00ED`.

Baseline Release retromedialab.emulation.sega.dll : `5F09C6AE4D85963E31299A72A4EA04847EEA5CB402EF1351B494D157E1599458`.

BIOS EUR original, fourni depuis son emplacement habituel : SHA-256 `96E106F740AB448CF89F0DD49DFBAC7FE5391CB6BD6E14AD5E3061C13330266F`.

## Nettoyage de cloture

- [x] Supprimer les trois configurations temporaires *.Smpc.Reference.Commands.json et Saturn.Smpc.Performance.cs ; retablir le runner et le projet du banc sans ces raccordements.
- [ ] Supprimer uniquement les DLL Baseline/Current et resultats bruts SMPC crees pour ce lot, apres consolidation des mesures et empreintes ci-dessus ; supprimer le repertoire de session temporaire Smpc.Session et la capture noire de diagnostic.
- [x] Reconstruire les projets de tests et le banc preexistants pour retirer leurs classes temporaires compilees, verifier le diff et conserver les 40 tests autonomes ainsi que les captures de gameplay utiles.

Aucun commit effectue. Les limitations declarees restent valables : HLE et non firmware cycle-accurate, alpha inconnu, CTG0/CTG1 non exposes par l'assemblage, sauvegarde complete Saturn hors perimetre, un seul passage FPS par configuration et aucune generalisation des ecarts faibles a tous les jeux.

## Etat final et conservation des preuves

Les sources temporaires de mesure et de trace ont ete retirees. Les projets Chips.Tests et le banc Saturn preexistant ont ete reconstruits en Debug et Release, sans avertissement ni erreur, pour retirer les classes temporaires compilees. Le diff ne presente pas d'erreur d'espacement. Les 40 tests autonomes, les references de scenario preexistantes et les captures de gameplay classees par jeu/build/version sont conserves.

La session temporaire Smpc.Session, ses deux copies de travail (BRAM et BIOS), les traces MMIO brutes et la capture noire de diagnostic ont ete supprimees. Le BIOS source d'origine est intact ; la copie de session avait la meme empreinte avant suppression. La materialisation de ce BIOS par le core dans sa session est le fonctionnement existant, non une nouvelle source de firmware.

Le controle automatique a refuse la suppression des huit copies DLL Baseline/Current, les considerant comme des references a conserver sans autorisation explicite. Elles restent dans artifacts/Tests_Chips/Controllers/Sega/SMPC/{Baseline,Current}/{Debug,Release}. Les JSON des mesures intrinseques et FPS sont egalement conserves comme preuves ; les valeurs utiles et leurs protocoles sont consolides dans ce document. Aucun contournement du refus n'a ete utilise.

Le nettoyage de ces copies binaires reste donc ouvert. Aucun commit cree.

## Corrections ciblées après audit du commit 4f306ea4

- [x] Registres : SF ignore les écritures nulles ; CONT/BREAK ne modifie que les transactions INTBACK actives.
- [x] GPIO : IOSEL sélectionne indépendamment le pilotage direct de chaque port. Les latches CPU restent conservés lorsque le SMPC possède le port et ne pilotent plus ses broches. Le mode HLE ne reproduit pas les formes d’onde internes du firmware de collecte.
- [x] Collecte : les modes réservés ou désactivés ne lisent pas le port et ne consomment pas ses deltas. Une notification explicite termine la collecte si au moins un port a été lu, indépendamment du port 2.
- [x] Latch externe : VDP2 reçoit uniquement les coordonnées depuis l’assemblage Saturn, après VBlankOut ; aucune dépendance vers SMPC. Le routage existant du premier port est conservé.
- [x] Tests existants : attentes SF et sélection du mode direct ajustées ; notification du bus de test déplacée en fin de collecte.
- [x] Compilation ciblée Debug et Release de Chips, SegaEmu et Chips.Tests : zéro erreur, zéro avertissement.

Les tests fonctionnels ne sont pas réexécutés dans ce lot. La compilation des tests vérifie uniquement leur adaptation au contrat modifié ; elle ne constitue pas une validation des six comportements corrigés. Le contrôle du diff ne signale aucune erreur d’espacement. Aucun commit créé pour ces corrections.

Aucune modification RTC ou des échéances INTBACK. Les mesures intrinsèques et FPS précédentes restent conservées ; aucune nouvelle campagne de jeux.

Référence IOSEL : manuel Sega, accès directs SH-2 et sélection indépendante par port, https://www.infochunk.com/saturn/segahtml_en/hard/smpc/hon/p03_18.htm. Le logiciel doit sélectionner le mode INTBACK sans données pour un port géré directement.
