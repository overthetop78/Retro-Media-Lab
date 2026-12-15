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

  - [x] Copier les DLL de référence existantes dans artifacts/Tests_Chips/Controllers/Hitachi/SMPC/Baseline/Debug et Release ; références binaires identifiées par le commit et leurs empreintes.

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

  - [x] Créer les tests permanents autonomes sous tests/RetroMediaLab.Chips.Tests/Controllers/Hitachi/SMPC : Smpc.Test.Bus.cs et tests Register, Command, Peripheral, Rtc, Timing et Context.

  - [x] Corriger Smpc.Command.Intback.cs pour ne pas remplacer le dernier octet de données par le code commande ; les 21 cas ciblés passent dans les deux configurations.

  - [x] Modifier Smpc.Timing.cs pour isoler le chemin sans commande après mesure du surcoût ; remesurer ce chemin avant conservation.

  - [ ] Adapter temporairement le banc intrinsèque du projet Chips.Tests existant, puis supprimer sa source utilisant les DLL de référence après consolidation.

  - [x] Compléter ce document avec les tests Debug/Release, mesures intrinsèques avant/après, allocations et fidélité. Réutiliser les références valides sans relancer les composants inchangés.

  - [x] Modifier Smpc.Timing.cs et Smpc.Timing.Tests.cs pour conserver la phase de collecte INTBACK encore en attente lorsque V-BLANK-IN precede V-BLANK-OUT ; valider sur NiGHTS avant les autres mesures.

  - [x] Adapter le banc Saturn existant et compléter ce document avec les FPS Debug/Release sur NiGHTS analogique et les autres périphériques déjà validés, selon leur protocole existant ; conserver les réserves explicites.

  - [ ] Supprimer uniquement les nouveaux fichiers et tests temporaires utilisant des DLL/images externes, après consolidation ; conserver les tests permanents autonomes, bancs existants et références techniques utiles.



Les chemins Constants, Contracts, Enums, Interfaces et Services sont relatifs à src/RetroMediaLab.Chips/Controllers/Hitachi/SMPC, sauf indication SegaEmu explicite.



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

Le controle automatique a refuse la suppression des huit copies DLL Baseline/Current, les considerant comme des references a conserver sans autorisation explicite. Elles restent dans artifacts/Tests_Chips/Controllers/Hitachi/SMPC/{Baseline,Current}/{Debug,Release}. Les JSON des mesures intrinseques et FPS sont egalement conserves comme preuves ; les valeurs utiles et leurs protocoles sont consolides dans ce document. Aucun contournement du refus n'a ete utilise.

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

## Corrections finales et contrôles du 15 décembre 2026

Référence de production : `6c5da781f97bb04f61b70b503a30b0ab01f0aebf`, branche `osd-support`. Les résultats suivants concernent les modifications non commitées de ce lot ; aucun commit n’est autorisé.

### Travail réalisé

- [x] Modifier `Smpc.Peripheral.Intback.cs` : transmettre directement un span de 15/255 octets, conserver l’absence de lecture dans les modes réservés/désactivés et la notification unique de fin de collecte.
- [x] Modifier `Saturn.Input.Constants.cs` : ajouter l’en-tête du pistolet `0xA0`.
- [x] Modifier `Saturn.Machine.cs` : exiger en-tête `0xA0` et identifiant `0x25` avant de lire les coordonnées du premier port. Aucune condition sur `Size`, qui vaut volontairement 1 pour le pistolet.
- [x] Adapter `Smpc.Test.Bus.cs` à la capacité du span reçu, sans consommer les ports désactivés.
- [x] Compléter les tests permanents : 16 combinaisons de modes des deux ports, données intégrales sur continuations, spans exacts, notification unique, absence de nouvelle lecture lors des continuations et conservation indépendante des latches/DDR sous IOSEL.
- [x] Exécuter les 58 cas fonctionnels SMPC en Debug et Release : 58/58, aucun échec ni cas ignoré. Le microbenchmark temporaire est comptabilisé séparément.
- [x] Vérifier dans l’assemblage Saturn sept cas isolés, en Debug et Release : pistolet `Size=1`, pad, déconnexion avec identifiant résiduel, mauvais en-tête, mauvais identifiant, EXLE désactivé et EXTEN désactivé. Les coordonnées et le drapeau VDP2 sont contrôlés après une vraie avancée vidéo, CPU mis à l’écart uniquement pour ce contrôle isolé. Ce n’est pas une validation du pistolet dans un jeu.
- [x] Compiler Chips et SegaEmu ainsi que le banc ciblé en Debug et Release : zéro erreur, zéro avertissement.
- [x] Ajouter la méthodologie de profilage demandée dans `docs/project/testing.md`.

Seuls les trois fichiers de production prévus sont modifiés. Le filtrage du latch est finalement isolé dans `LatchGunCoordinates()`, marqué `NoInlining`, dans le même fichier machine. Il n’ajoute aucune abstraction ni dépendance entre puces et garde les valeurs et l’ordre des opérations. Le routage existant reste celui du premier port.

### Mesures intrinsèques

Banc Chips.Tests existant, bus de mesure sans journalisation reproduisant la copie bornée de l’adaptateur Saturn. Chaque appel comprend BREAK, préparation et commande INTBACK, collecte à V-BLANK-OUT et avancement de 300 µs. Port 1 : source de 256 octets ; port 2 désactivé. Par mode/version/build : 10 000 appels de chauffe, cinq échantillons de 1 000 000 d’appels, tiering et PGO .NET désactivés, aucune autre mesure concurrente. Le compteur confirme 5 010 000 lectures par mode : aucun transfert supprimé du banc.

Contrairement à l’ancien tableau intrinsèque de ce document, il s’agit ici de la collecte de données périphériques, et non d’INTBACK limité à l’état système. Série avant puis après, sans alternance A/B/B/A pour ce microbenchmark. Les valeurs sont min / moyenne / médiane / max, en ns par collecte ; le pourcentage compare les médianes de coût.

| Build | Mode | Avant (ns) | Après (ns) | Écart du coût | Octets alloués/appel |
| --- | --- | --- | --- | --- | --- |
| Debug | 15 | 313.373 / 322.576 / 319.035 / 341.941 | 314.423 / 322.855 / 320.861 / 332.170 | +0.57 % | 0 / 0 |
| Debug | 255 | 328.707 / 334.464 / 334.410 / 340.554 | 335.913 / 344.561 / 341.455 / 359.848 | +2.11 % | 0 / 0 |
| Release | 15 | 54.352 / 54.870 / 54.504 / 56.571 | 53.088 / 58.750 / 55.078 / 72.816 | +1.05 % | 0 / 0 |
| Release | 255 | 56.654 / 60.917 / 60.655 / 65.255 | 60.418 / 61.784 / 61.797 / 63.460 | +1.88 % | 0 / 0 |

Le volume copié passe de 256 à 15 ou 255 octets par collecte. Aucun gain de temps n’est démontré par ces relevés ; les légers surcoûts ne sont pas présentés comme une accélération. Aucune allocation par collecte n’est mesurée.

### NiGHTS PAL : protocole et résultats sans profileur

BIOS EUR lu directement à son chemin d’origine, même image PAL et même BRAM initiale dans le dossier de référence du banc Saturn. Aucun BIOS copié. Même scénario recalé : les 18 premières commandes conservées, attente de 305 images avant le deuxième Start, puis 240 images neutres supplémentaires (2 681 images de préparation au total), 50 de chauffe neutre et 200 mesurées. Stick à ±40 % sur les mêmes phases de 12 images, sans saut ; fenêtre PCM de validation de 120 images hors chronométrage. SH-2 et DSP SCU interprétés, mêmes options vidéo/audio que la référence. Tiering et PGO désactivés. Chaque FPS est celui d’une fenêtre de 200 images, pas une médiane multi-scènes.

Le premier relevé Debug (13,453 FPS) a chevauché une compilation : il est exclu. Le passage propre donne la valeur avant du tableau. Les petites différences ne sont pas attribuées automatiquement au matériel.

| Debug | FPS |
| --- | --- |
| Avant | 16.345 |
| Filtre en ligne, avant extraction | 15.746 |
| Filtre extrait NoInlining | 17.403 |

Premier groupe Release A/B/B/A (A = référence, B = span borné + filtre en ligne) :

| Ordre | Version | FPS |
| --- | --- | --- |
| 1 | A | 85.719 |
| 2 | B | 81.047 |
| 3 | B | 81.600 |
| 4 | A | 84.743 |

Moyennes descriptives de ce groupe : 85.231 → 81.324 FPS (-4.58 %). Cet écart a justifié le profilage et l’isolation des modifications. Le premier A avait été préparé avant l’ajout au banc des contrôles isolés exécutés après les mesures ; les comparaisons finales utilisent le même banc commun.

Isolation et contrôle final Release, même état initial, mêmes 50/200 images et même banc de diagnostic (marqueurs sans collecteur actif) :

| Configuration | FPS |
| --- | --- |
| Span borné seul, ancien assemblage machine | 98.793 |
| Filtre en ligne seul, ancienne DLL Chips | 97.996 |
| Deux modifications, filtre en ligne | 83.948 |
| Référence complète | 98.517 |
| Deux modifications, filtre extrait NoInlining | 94.757 |

Extraction, Debug : 15.746 → 17.403 FPS (+10.52 %).

Extraction, Release : 83.948 → 94.757 FPS (+12.88 %).

L’extraction est conservée pour son bénéfice observé dans les deux builds et les contrôles fonctionnels préservés. Elle réduit le code occasionnel incorporé au grand scheduler. Les résultats ne prouvent pas à eux seuls un mécanisme précis de cache d’instructions ; le premier jeu de mesures et les variations ultérieures restent visibles. Le Release extrait reste inférieur au dernier passage de référence complète : ne pas annoncer une absence démontrée de régression ni une clôture définitive des performances.

Dans tous les passages ci-dessus : empreintes vidéo initiale, après chauffe et après mesure identiques, PCM de validation identique, champs CPU primitifs relevés identiques. Ces champs comprennent PC, PR, GBR/VBR, MACH/MACL, état idle, interruptions et compteur résiduel `Cycles` ; ils ne constituent pas une capture de tous les GPR ni un compteur exhaustif des cycles/instructions invités. L’allocation totale machine mesurée reste de 341 754,84 octets/image, indépendante des zéro octet par collecte SMPC. Aucun nouveau coût d’allocation dû au span n’est observé.

### Profilage réellement réalisé

Windows x64, Ryzen 7 5700X, runtime .NET 10.0.16 ; AMD uProf 6.0.1520 et PerfView 4.0.2. Aucun réglage système, Hyper-V, VSync ou limitation de vitesse modifié. Les FPS sous profileur sont exclus des comparaisons sans instrumentation.

- AMD uProf : attachement au PID après la chauffe, TBP 1 ms et piles utilisateur FPO. La première capture de lancement avait un argument mal quoté ; le premier raccordement natif du contrôleur était incorrect ; un premier attachement a couvert l’attente du banc. Ces essais ne sont pas exploités. Les deux attachements corrigés produisent des rapports, mais ils n’attribuent pas le coût du JIT managé : 0,207 s observée dans la référence et 0,193 s dans la version courante, essentiellement runtime/natif. Pas de pourcentage de coût total ni de nombre d’appels déduit de cette couverture partielle.
- PerfView : relance avec élévation Windows du script complet, capture ETW CPU + CLR/JIT et marqueurs du banc ; démarrage et arrêt confirmés. L’export comporte zéro échantillon CPU exploitable. Aucun temps CPU n’en est inventé. La commande CSV utilisée ne prend pas directement le format nettrace ; les traces EventPipe sont donc analysées avec TraceEvent, la bibliothèque du tooling .NET.
- EventPipe : deux traces attachées après chauffe avec profils `dotnet-sampled-thread-time,dotnet-common` et événements `RML-SMPC-Profile`. Analyse bornée par Begin/End aux 200 images, en distinguant thread de la machine, attentes et threads vidéo. Les grands temps d’attente des autres threads ne sont pas des coûts CPU de l’émulation.
- GC : trois collectes de génération 2 en arrière-plan dans chaque fenêtre, même motif `AllocLarge`. Les événements de suspension dus à l’échantillonnage ne sont pas comptés comme des pauses GC. Aucun écart du nombre de GC ne démontre ici la cause de la baisse.
- JIT : `ExecuteFrame` passe de 2 118 octets avant filtre à 2 156 octets avec filtre incorporé. Les différences observées portent sur les vérifications, la portée du branchement et les déplacements des blocs suivants. Les deux paires de DLL sont bien optimisées Release (`IgnoreSymbolStoreSequencePoints`, sans `DisableOptimizations`). Le volume du code ne prouve pas à lui seul un coût cache.

Durées échantillonnées dans la fenêtre de 200 images sur le thread machine, en ms ; elles ne sont ni des chronométrages propres exhaustifs ni des comptes d’appels :

| Fonction | Avant | Filtre incorporé |
| --- | --- | --- |
| SH-2 `Sh2Core.Execute` | 687,4 | 673,1 |
| SH-2 interpréteur | 473,7 | 547,5 |
| Fetch High WRAM | 306,8 | 379,2 |
| `SaturnTitan.DigPixel` | 135,6 | 88,4 |
| `Smpc.Execute` (inclusif) | 1,50 | non observé |

Le profil met en évidence des différences réparties sur les chemins SH-2/mémoire et vidéo, inchangés par ce lot. L’absence d’échantillon SMPC dans la seconde capture ne signifie pas un coût nul. Aucun de ces autres composants n’est modifié pour compenser cet écart.

### Virtua Cop 2 PAL : résultat réel de l’essai

Image disponible : `Virtua Cop 2 v1.000 (1996)(Sega)(PAL)[!]`, CUE et 44 pistes du corpus Saturn local. L’utilisateur a confirmé de rester sur ce jeu. BIOS EUR original, BRAM initiale existante ; sélection temporaire d’un pad pour passer le BIOS.

- Après 612 puis 1 812 images : écran noir. Après 3 612 images PAL (72,24 s émulées) : lecteur CD BIOS, 44 pistes.
- Confirmation de Start Application par A (touche X, 12 images), puis 600 images supplémentaires : retour au lecteur CD. Total avant essais des paquets : 4 224 images PAL (84,48 s émulées).
- Contrôle direct du média en lecture seule : CUE `MODE1/2048`, piste de données de 32 821 248 octets (multiple de 2 048), signature `SEGA SEGASATURN`, région `E`, titre `VIRTUA COP2`. Cela ne démontre ni l’intégrité complète du disque ni la cause du retour BIOS.
- Aucune scène jouable atteinte. Aucune capture noire ou BIOS publiée comme gameplay, aucun FPS de ce jeu retenu.
- Contrôle partiel par instantanés souris hôtes rejoués dans la projection SDK existante, avec affectations explicites et état d’axe conservé par le banc. Il ne valide pas l’acquisition physique GameInput d’une souris réelle.
- Port 1 : mouvement et gâchette donnent `25 6C 00 AE 00 68` (x=174, y=104, appui), puis `25 7C 00 E0 00 79` (x=224, y=121, relâchement).
- Port 2, après remise du premier en pad : `25 6C 00 93 00 72` (x=147, y=114, appui), puis `25 7C 00 93 00 72` (relâchement). Cela vérifie la transmission du paquet, pas le latch vidéo du second port.
- Cœur fermé dans `finally` après la commande Quit. Aucun BIOS copié ou modifié.

Restent ouverts : démarrage de Virtua Cop 2, tir et précision dans le jeu, calibration, rechargement, acquisition physique et routage vidéo du second port. Ce lot ne contient pas de correction CD ni de routage inventé du second port. Ne pas clôturer la validation réelle du pistolet sur les seuls contrôles isolés.

### Empreintes de contrôle

- Debug, extraction conservée : Chips `70296D7ED4FED82B6792C67E4602D4F21FEA736F2B188E13D77E58954B3F1C45`, module Sega `CEC46EA905B93C1EFDA26088C81B8E8ACCAC602110163ABAABC6F6282F00DA48`.
- Release, extraction conservée : Chips `27D1FE456474396F08BD74EFFE5F82BA6CECC2C55CE616A3323A6D64A81D3A78`, module Sega `654B622B125E526D764AEBBDEB81448809E167F4D2FF33FCFBC292FDB359DD73`.
- InitialVideo : `753BF77453764B81BF0A3C48E1E21F6CB6F62FD7612F40CD6AA8DD6C1EDC9917`.
- StartVideo : `BE16C0087997ACE76BB91A960B911C6E2C69BA854D5656B7B73DC843FCFDB4A2`.
- EndVideo : `0145203BC8B961A1B92B633C432D5610C4F6BA4512EDEBBC3804FC85417883CE`.
- Pcm : `E258822682CD13BC5057DE385781A9BCA8A4A30771749A33CDFAC646CC6C3A35`.

### Nettoyage du présent lot

- [x] Retirer le microbenchmark temporaire de Chips.Tests et reconstruire ses deux assemblies sans ce test : zéro erreur/avertissement.
- [x] Rétablir exactement les trois fichiers préexistants du banc Saturn modifiés pour le diagnostic ; supprimer les sources SMPC et le script de profilage ajoutés. Banc reconstruit en Debug et Release : zéro erreur/avertissement.
- [ ] Retirer les copies DLL et la session temporaire créées dans ce lot. La suppression groupée a été refusée par le contrôle automatique : les copies Baseline/Current ont été considérées comme des références à conserver. Aucune DLL ni sauvegarde de référence n’a été supprimée ; aucun contournement du refus. Les références du lot sont conservées pendant la validation encore ouverte.
- [ ] Les traces et rapports du présent lot restent disponibles pendant la validation ouverte. La synthèse unique `artifacts/Tests_Machines/Sega/Saturn/Results/Saturn.Smpc.Final.Summary.json` regroupe les mesures ; les conclusions et valeurs nécessaires sont autonomes dans ce Markdown. Aucun processus de jeu ou de profilage du lot ne reste actif.

Aucun commit créé. L’audit ne constitue pas une validation matérielle exhaustive du latch externe et la validation en jeu reste bloquée.

### Diagnostic SCDQ — Virtua Cop 2 PAL, 15 décembre 2026

Diagnostic uniquement : aucun registre, comportement ou timing de production modifié ; aucun bit forcé, aucun commit. Le retour au BIOS était déjà documenté par `ae54dc7f9`, antérieur au SMPC. Les 277 lectures de secteurs observées ne présentent ni erreur ni différence avec les données utiles de la piste source comparées ; cela ne certifie pas l'intégrité de toute l'image.

Le code invité attend `HIRQ & 0x0400` à `0x060491D8`, dans la routine `0x060491C4`. HIRQ est lu à `0x25890008` ; sa valeur pendant l'attente défaillante est `0x0BD3` (masque d'interruption `0xFFFF`). La limite logicielle est `0x5F33` ; l'échec retourne R0=1 après 24 372 tours à `0x060491F2`.

| Événement | Image | Horloge contrôleur (µs) | HIRQ / compteur périodique |
| - | -: | -: | - |
| Dernière activation avant l'attente | 579 | 11 586 107 | `0x0FD3`, compteur 5/50 000 |
| Acquittement SH-2 maître | 579 | 11 586 107 | écriture `0xFBFF`, `0x0FD3 → 0x0BD3` |
| Début attente 5 | 579 | 11 586 363 | `0x0BD3`, compteur 773/50 000 |
| Expiration attente 5 | 580 | 11 602 746 | `0x0BD3`, compteur 49 922/50 000 |
| Activation suivante | 580 | 11 602 772 | `0x0BD2 → 0x0FD2`, compteur 0/50 000 |
| Acquittement suivant | 580 | 11 602 982 | écriture `0xFBFF`, `0x0FD3 → 0x0BD3` |

Les acquittements sont des écritures effectives du SH-2 maître à `0x25890008`, instruction `0x06042E36`. Aucun effacement de SCDQ n'est observé entre le début et l'expiration de l'attente 5. L'attente suivante réussit après 24 338 tours.

À l'expiration : lecteur actif mais en pause (`Status=0x01`), aucune recherche ni commande en cours, FAD interne 171, piste 1/index 1, authentification 4. Le rapport Q est `410101000014000000AA`, avec FAD rapporté 170 ; cette position rapportée est distincte du FAD interne. Il reste 78 unités au compteur, soit 26 µs selon l'incrément existant `timing * 3`. L'événement arrive effectivement 26 µs plus tard. Lors de cette activation, GetStatus est en attente (`Command=1`, `CommandTiming=43`) : le chemin périodique publie Q et SCDQ avant son retour anticipé.

Ces temps sont ceux de l'horloge contrôleur, actualisée par tranches, pas des horodatages absolus de chaque instruction. Les deux événements portant le même temps restent ordonnés dans la trace ; `CpuSliceCycles` est un avancement dans la tranche, pas un compteur CPU cumulatif.

| Commande | CR1–CR4 écrits | CR1–CR4 retournés | HIRQ réponse |
| - | - | - | - |
| GetStatus | `0000 0000 0000 0000` | `0100 4101 0100 00AA` | `0x0BD1` |
| GetBufferSize | `5000 0000 0000 0000` | `0100 00C8 1800 00C8` | `0x0BD1` |
| GetSectorNumber | `5100 0000 0000 0000` | `0100 0000 0000 0000` | `0x0BD3` |

Chemins impliqués, sous `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Hardware/CD/Block/Services/` :

- `Saturn.Cd.Block.Timing.cs` : `Execute()` incrémente le compteur (ligne 70), traite l'échéance (138), appelle `WriteSubcodeQReport()` (195), puis `SetHirq(HirqScdq)` (198 ou 212). `SetTiming()` (341) sélectionne ici 50 000 unités en pause.
- `Saturn.Cd.Block.Subchannel.cs` : `WriteSubcodeQReport()` (97), construction du rapport Q.
- `Saturn.Cd.Block.Interrupt.cs` : `SetHirq()` et `UpdateInterruptLine()`, publication du bit et de la ligne.
- `Saturn.Cd.Block.Register.Write.cs` : `WriteWord()` (23), acquittement par `HIRQ &= value` (30).
- `Saturn.Cd.Block.Register.Read.cs` : `ReadWord()`, lecture HIRQ sans acquittement SCDQ.
- `Saturn.Cd.Block.Command.Status.cs` : `GetStatus()` ; `Saturn.Cd.Block.Command.Transfer.cs` : `GetBufferSize()` et `GetSectorNumber()`.

L'appel de `Execute()` vient de `Saturn.Machine.cs`, `ExecuteFrame()`. La trace ciblée est conservée dans `artifacts/Tests_Machines/Sega/Saturn/Results/Saturn.VirtuaCop2.Scdq.Focused.jsonl`, avec le relevé complet `Saturn.VirtuaCop2.Boot.Current.Hirq.Transitions.jsonl`.

Conclusion limitée : événement généré, acquittement identifié, puis expiration logicielle juste avant l'échéance suivante du modèle actuel. La trace exclut un événement jamais généré et un effacement prématuré pendant cette attente. Elle ne démontre pas à elle seule si la programmation CD, l'ordonnancement ou le budget de la boucle SH-2 respecte le matériel. Aucune correction de période ni du CPU n'est déduite arbitrairement de ces 26 µs. Analyse matérielle et modification de production laissées à la revue utilisateur.
### Complément : chaîne temporelle SCDQ et code complet

Relevé du worktree le 15 décembre 2026, sans modification de production. Les extraits ci-dessous sont les méthodes complètes, sans réécriture, avec leurs lignes de départ. Aucun benchmark ni test de jeu relancé pour cette lecture.

#### Constante, échéance et cadence

- Il n'existe pas ici de constante nommée pour la pause : `SetTiming(0)` affecte le littéral `50000` à `Area.PeriodicTiming`. Les compteurs progressent de `timing * 3`, où `timing` est exprimé en microsecondes entières : période théorique 50 000 / 3 = 16 666,667 µs. Les 16 665 µs entre les activations observées restent compatibles avec la quantification des appels et le reste conservé après soustraction.
- `Execute()` teste `PeriodicCycles >= PeriodicTiming`, soustrait une période et traite un événement. Il ne contient pas de boucle de rattrapage périodique. Aucune échéance absolue n'est enregistrée pour SCDQ.
- `GetTimeToNextSector()` calcule l'arrondi supérieur `(PeriodicTiming - PeriodicCycles + 2) / 3` uniquement en lecture. Il retourne zéro en pause ; recherche dans `src` : aucun appelant. Il ne pilote donc pas l'attente observée.
- En PAL, déciligne = 1 / (50 × 313 × 10) s. En mode déciligne actif dans la trace : 156 500 tranches/s, soit environ 6,389776 µs par appel. Le CD est appelé après les tranches SH-2 et les événements vidéo/SMPC, sous condition `_smpcCdRunning`. Hors mode déciligne, l'appel est par ligne (15 650/s PAL).

#### Conversion et fractions

Il n'y a pas de conversion des cycles SH-2 effectivement consommés en microsecondes CD. `ChangeTiming()` prépare deux incréments indépendants à partir de la même durée de déciligne : budget SH-2 et temps contrôleur. Le CD reçoit le budget temporel du scheduler, pas `State.Cycles`.

`TimingBits=20`, `TimingMask=(1u << TimingBits)-1`. Les incréments sont arrondis au plus proche par `+0.5` puis conversion en `uint`. Pour la fréquence PAL observée de 28 437 500 Hz : `_decilineStop=190535974` (181,709264755 cycles), `_decilineUsec=6700166` (6,389776230 µs). L'erreur théorique d'arrondi du temps est environ −0,020027 µs par seconde émulée ; elle ne suffit pas à expliquer 26 µs sur une seule période.

`_usecFrac >> 20` fournit alternativement des microsecondes entières ; `_usecFrac &= TimingMask` conserve la fraction pour l'appel suivant. La fraction n'est donc pas jetée à chaque tranche. Le budget SH-2 est délivré par nombres pairs de cycles, et son reste est conservé par `(TimingMask << 1) | 1`. Le cœur conserve aussi son dépassement de budget dans `State.Cycles`. En revanche, `ChangeTiming()` remet explicitement les deux accumulateurs à zéro : leurs fractions sont perdues lors d'un changement d'horloge/format. Aucune preuve n'attribue la première attente défaillante à cette remise à zéro.

#### Commandes et publication périodique

L'écriture CR1 active `Area.Command=1` et retire `StatusPeriodic`; CR4 programme 50 µs, sauf commande 0x02 à 250 µs. `Execute()` avance d'abord les deux compteurs, puis traite les commandes avant de tester la période. L'exécution de la commande et la lecture de sa réponse sont distinctes : `Area.Command` est remis à zéro à la lecture CR4.

À l'échéance périodique, le rapport Q est reconstruit dans tous les cas de ce chemin. Si `Area.Command != 0`, SCDQ est positionné puis `Execute()` retourne sans remplacer CR1–CR4 par la réponse périodique. Ainsi, l'occupation commande/réponse suspend la publication des registres périodiques, mais pas le compteur ni l'événement SCDQ dans cette implémentation. La lecture CR4 ne réinitialise pas le compteur : la publication périodique attend la prochaine échéance. Si une commande vient d'être exécutée pendant la tranche, son flag reste actif jusqu'à cette lecture.

Cela correspond au chemin observé : SCDQ est activé avec GetStatus en attente (`CommandTiming=43`). Cette description du code ne constitue pas une certification de ses délais matériels. Il reste à examiner notamment le budget réel de la boucle SH-2 et l'ordre des accès invités par rapport aux tranches contrôleur ; aucune période n'est raccourcie pour compenser.

#### Sources intégrales des méthodes concernées

**src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Saturn.Machine.cs : 651**

```csharp
    private double Sh2Frequency(int frequencyType)
    {
        double frequencyBase = IsPal ? 28437500.0 : (39375000.0 / 11.0) * 8.0;
        double frequencyMultiplier = frequencyType == 0 ? 15.0 / 16.0 : 1.0;
        return frequencyBase * frequencyMultiplier;
    }
```


**src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Saturn.Machine.cs : 658**

```csharp
    private void ChangeTiming(int frequencyType)
    {
        double shiftedFrequency = Sh2Frequency(frequencyType) * (1 << TimingBits);
        double shiftedUsec = 1.0e6 * (1 << TimingBits);
        double decilineTime = IsPal ? 1.0 / 50 / 313 / 10 : 1.0 / (60 / 1.001) / 263 / 10;

        _decilineCount = 0;
        LineCount = 0;
        _sh2FrequencyType = frequencyType;
        _decilineStop = (uint)(shiftedFrequency * decilineTime + 0.5);
        _sh2CycleFrac = 0;
        _decilineUsec = (uint)(shiftedUsec * decilineTime + 0.5);
        _usecFrac = 0;
    }
```


**src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Saturn.Machine.cs : 687**

```csharp
    public void ExecuteFrame()
    {
        bool oneFrameExecuted = false;
        uint cyclesIncrement = DecilineMode ? _decilineStop : _decilineStop * 10;
        uint usecIncrement = DecilineMode ? _decilineUsec : _decilineUsec * 10;

        uint m68kCycles = 0;
        uint m68kCenticycles = 0;
        uint m68kCyclesPerDeciline = 0;
        uint scspCyclesPerDeciline = 0;
        uint sh1CyclesPerDeciline = 0;
        uint cddCyclesPerDeciline = 0;
        uint lines = IsPal ? 313u : 263u;
        uint frames = IsPal ? 50u : 60u;

        if (_useCdBlockLle)
        {
            sh1CyclesPerDeciline = GetCyclesPerLineDivision(20_000_000, frames, lines, 10);
            cddCyclesPerDeciline = GetCyclesPerLineDivision(1_000_000, frames, lines, 10);
        }

        if (!_useScsp2 && _useNewScsp)
        {
            scspCyclesPerDeciline = GetCyclesPerLineDivision(44100 * 512, frames, lines, 10);
            m68kCyclesPerDeciline = GetCyclesPerLineDivision(44100 * 256, frames, lines, 10);
        }
        else if (IsPal)
        {
            m68kCycles = DecilineMode ? 72u : 722u;
            m68kCenticycles = DecilineMode ? 20u : 0;
        }
        else
        {
            m68kCycles = DecilineMode ? 71u : 716u;
            m68kCenticycles = DecilineMode ? 62u : 20u;
        }

        _connections.DoMovie();

        while (!oneFrameExecuted)
        {
            if (DecilineMode)
            {
                _sh2CycleFrac += cyclesIncrement;
                uint sh2Cycles = (_sh2CycleFrac >> (TimingBits + 1)) << 1;
                _sh2CycleFrac &= (TimingMask << 1) | 1;

                if (!PlayingSsf)
                {
                    _master.Execute(_masterMemory, sh2Cycles);
                    if (_slaveRunning)
                        _slave.Execute(_slaveMemory, sh2Cycles);
                }
                if (_useScsp2)
                    _scspHost.ExecuteNewScsp(1);
                _decilineCount++;
                if (_decilineCount == 9)
                    Vdp2.HBlankIn();

                Scu.Execute(sh2Cycles);
            }
            else
            {
                uint decilineCycles = _decilineStop >> TimingBits;
                _sh2CycleFrac += cyclesIncrement;
                uint sh2Cycles = (_sh2CycleFrac >> (TimingBits + 1)) << 1;
                _sh2CycleFrac &= (TimingMask << 1) | 1;

                if (!PlayingSsf)
                {
                    _master.Execute(_masterMemory, sh2Cycles - decilineCycles);
                    if (_slaveRunning)
                        _slave.Execute(_slaveMemory, sh2Cycles - decilineCycles);
                }
                Vdp2.HBlankIn();
                if (!PlayingSsf)
                {
                    _master.Execute(_masterMemory, decilineCycles);
                    if (_slaveRunning)
                        _slave.Execute(_slaveMemory, decilineCycles);
                }
                if (_useScsp2)
                    _scspHost.ExecuteNewScsp(10);
                Scu.Execute(sh2Cycles);
            }

            if (!_useScsp2)
                _scspHost.SynchronizeSoundCpu();

            if (!DecilineMode || _decilineCount == 10)
            {
                Vdp2.HBlankOut();
                if (!_useScsp2)
                    _scspHost.Execute();
                _decilineCount = 0;
                LineCount++;
                if (LineCount == Vdp2.VBlankLineCount)
                {
                    Smpc.NotifyVBlankIn();
                    Vdp2.VBlankIn();
                    _connections.ApplyCheats();
                }
                else if (LineCount == _maxLineCount)
                {
                    Smpc.NotifyVBlankOut();
                    Vdp2.VBlankOut();
                    if ((Smpc.ExternalLatchEnable & SaturnInputConstants.ExternalLatchPort1) != 0)
                    {
                        LatchGunCoordinates(_connections.Peripheral.Port1.Data);
                    }
                    _connections.MpegCard.SetVideoInterrupt(Vdp2.Registers, Video);
                    LineCount = 0;
                    oneFrameExecuted = true;
                }
            }

            _usecFrac += usecIncrement;
            Smpc.Execute((int)(_usecFrac >> TimingBits));
            if (_smpcResetRequested)
            {
                _smpcResetRequested = false;
                ResetNoLoad();
            }
            if (_smpcCdRunning)
                CdBlock.Execute(_usecFrac >> TimingBits);
            _usecFrac &= TimingMask;

            if (!_useScsp2 && !_useNewScsp)
            {
                uint cycles = m68kCycles;
                _savedCenticycles += m68kCenticycles;
                if (_savedCenticycles >= 100)
                {
                    cycles++;
                    _savedCenticycles -= 100;
                }
                Scsp.ExecuteSoundCpu((int)cycles);
            }
            else if (!_useScsp2)
            {
                _savedM68kCycles += m68kCyclesPerDeciline;
                uint m68kIntegerPart = _savedM68kCycles >> ScspFractionalBits;
                Scsp.ExecuteSoundCpu((int)m68kIntegerPart);
                _savedM68kCycles -= m68kIntegerPart << ScspFractionalBits;

                _savedScspCycles += scspCyclesPerDeciline;
                uint scspIntegerPart = _savedScspCycles >> ScspFractionalBits;
                _scspHost.ExecuteNewScspMixer((int)scspIntegerPart);
                _savedScspCycles -= scspIntegerPart << ScspFractionalBits;
            }

            if (_useCdBlockLle && _smpcCdRunning)
            {
                _savedSh1Cycles += sh1CyclesPerDeciline;
                uint sh1IntegerPart = _savedSh1Cycles >> ScspFractionalBits;
                _sh1!.ExecuteSh1(_sh1Memory!, sh1IntegerPart, _cdDrive!);
                _savedSh1Cycles -= sh1IntegerPart << ScspFractionalBits;

                _savedCddCycles += cddCyclesPerDeciline;
                uint cddIntegerPart = _savedCddCycles >> ScspFractionalBits;
                _cdDrive!.Execute((int)cddIntegerPart);
                _savedCddCycles -= cddIntegerPart << ScspFractionalBits;
            }
        }

        if (!_useScsp2)
            _scspHost.SynchronizeSoundCpu();
        _connections.FlushTsunami();
    }
```


**src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Hardware/CD/Block/Services/Saturn.Cd.Block.Timing.cs : 341**

```csharp
    public void SetTiming(int playing)
    {
        if (playing != 0)
        {
            if (Area.IsAudio != 0 || Area.Speed1X == 1)
                Area.PeriodicTiming = 40000;
            else
                Area.PeriodicTiming = 20000;
        }
        else
        {
            Area.PeriodicTiming = 50000;
        }
    }
```


**src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Hardware/CD/Block/Services/Saturn.Cd.Block.Timing.cs : 221**

```csharp
    public int GetTimeToNextSector()
    {
        if ((Area.Status & 0xF) != StatusPlay)
            return 0;

        int time = (int)(unchecked(Area.PeriodicTiming - Area.PeriodicCycles + 2) / 3);
        return time < 0 ? 0 : time;
    }
```


**src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Hardware/CD/Block/Services/Saturn.Cd.Block.Timing.cs : 356**

```csharp
    private void SetCommandTiming(byte command)
    {
        Area.CommandTiming = command == 0x02 ? 250u : 50u;
    }
```


**src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Hardware/CD/Block/Services/Saturn.Cd.Block.Timing.cs : 17**

```csharp
    public void Execute(uint timing)
    {
        if (_systemResetMicroseconds != 0)
        {
            if (timing < _systemResetMicroseconds)
            {
                _systemResetMicroseconds -= timing;
                return;
            }

            timing -= _systemResetMicroseconds;
            ushort interruptMask = Area.Reg.HirqMask;
            Reset();
            Area.Reg.HirqMask = interruptMask;
            Area.Reg.Hirq = 0;
            Area.CdDeviceOutput = null;
            Area.CdDeviceOutputNumber = 0xFF;
            if (GetMediaDriveStatus() is 0 or 1)
            {
                _driveStartupMicroseconds = 1_000_000 + (1_000u * 1_000_000 + CdClockHz - 1) / CdClockHz;
                Area.Status = StatusBusy;
            }
            SetHirq(HirqCmok | HirqDchg | HirqEsel | HirqEhst | HirqMped | HirqEcpy | HirqEfls);
        }

        uint seekTiming = AdvanceEjection(timing);
        if (_driveStartupMicroseconds != 0)
        {
            if (seekTiming < _driveStartupMicroseconds)
            {
                _driveStartupMicroseconds -= seekTiming;
                seekTiming = 0;
            }
            else
            {
                seekTiming -= _driveStartupMicroseconds;
                _driveStartupMicroseconds = 0;
                RefreshMediaToc();
                if (_initialSeekPhase == InitialSeekPhase.None
                    && (Area.Status & 0x0F) == StatusBusy)
                {
                    _seekToPlayback = false;
                    _seekOriginFad = 0;
                    _seekPauseFad = 150;
                    _initialSeekPhase = InitialSeekPhase.Position;
                    _initialSeekMicroseconds = CdClocksToMicroseconds(500);
                }
            }
        }
        if (_initialSeekPhase != InitialSeekPhase.None)
            AdvanceInitialSeek(seekTiming);

        Area.StatusCycles = unchecked(Area.StatusCycles + timing * 3);
        Area.PeriodicCycles = unchecked(Area.PeriodicCycles + timing * 3);

        uint commandTime = timing;
        while (commandTime > 0)
        {
            if (Area.CommandExecutionTiming != 0)
            {
                if (commandTime < Area.CommandExecutionTiming)
                {
                    Area.CommandExecutionTiming -= commandTime;
                    break;
                }

                commandTime -= Area.CommandExecutionTiming;
                Area.CommandExecutionTiming = 0;
                CompleteDelayedCommand();
                continue;
            }

            if (Area.CommandTiming == 0)
                break;
            if (commandTime < Area.CommandTiming)
            {
                Area.CommandTiming -= commandTime;
                break;
            }

            commandTime -= Area.CommandTiming;
            ExecuteCommand();
            Area.CommandTiming = 0;
        }

        if (Area.StatusCycles >= Area.StatusTiming && _ejectPhase == EjectPhase.None)
        {
            Area.StatusCycles -= Area.StatusTiming;
            switch (GetMediaDriveStatus())
            {
                case 0:
                case 1:
                    if ((Area.Status & 0xF) == StatusNoDisc || (Area.Status & 0xF) == StatusOpen)
                    {
                        Area.Status = StatusPause;
                        Area.DiskChanged = 1;
                    }
                    break;
                case 2:
                    if ((Area.Status & 0xF) != StatusNoDisc)
                    {
                        Area.Status = StatusNoDisc;
                        _playbackPositionFad = null;
                        Area.RootDirectoryRecord = default;
                        Area.CurrentDirectorySector = 0;
                        _fileInfoValid = false;
                    }
                    break;
                case 3:
                    if ((Area.Status & 0xF) != StatusOpen)
                    {
                        Area.Status = StatusOpen;
                        _playbackPositionFad = null;
                        Area.RootDirectoryRecord = default;
                        Area.CurrentDirectorySector = 0;
                        _fileInfoValid = false;
                    }
                    break;
            }
        }

        if (Area.PeriodicCycles >= Area.PeriodicTiming)
        {
            Area.PeriodicCycles -= Area.PeriodicTiming;

            switch (Area.Status & 0xF)
            {
                case StatusPause:
                    break;
                case StatusPlay:
                {
                    int result = ReadFilteredSector(Area.Fad, out Partition? partition);
                    switch (result)
                    {
                        case 0:
                            Area.Fad++;
                            Area.CdInterface!.ReadAheadFad(Area.Fad);

                            if (partition is not null)
                            {
                                Area.OneSectorStored = true;
                                SetHirq(HirqCsct);
                            }

                            if (Area.Fad >= Area.PlayEndFad)
                            {
                                if (Area.RepeatCount >= Area.MaxRepeat)
                                {
                                    Area.Status = StatusPause;
                                    SetTiming(0);
                                    SetHirq(HirqPend);
                                    if (Area.PlayType == PlayTypeFile)
                                        SetHirq(HirqEfls);
                                }
                                else
                                {
                                    Area.Fad = Area.PlayFad;
                                    if (Area.RepeatCount < 0xE)
                                        Area.RepeatCount++;
                                    Area.Track = FadToTrack(Area.Fad);
                                }
                            }
                            break;
                        case -1:
                        case -2:
                            break;
                    }
                    break;
                }
                case StatusScan:
                    AdvanceScan();
                    break;
                case StatusSeek:
                    break;
                case StatusRetry:
                    break;
            }

            WriteSubcodeQReport(Area.TransferSubcodeQ);
            if (Area.Command != 0)
            {
                SetHirq(HirqScdq);
                return;
            }

            if (_authenticatingDisc)
            {
                Area.Reg.Cr1 = (StatusPeriodic << 8) | 0xFF;
                Area.Reg.Cr2 = Area.Reg.Cr3 = Area.Reg.Cr4 = 0xFFFF;
            }
            else
            {
                Area.Status |= StatusPeriodic;
                ReportCdStatus(Area.Status);
            }
            SetHirq(HirqScdq);
        }

        if (Area.CartridgeType == NetlinkCartridge)
            _connections.ExecuteNetlink(timing);
        else if (Area.CartridgeType == JapaneseModemCartridge)
            _connections.ExecuteJapaneseModem(timing);
    }
```


**src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Hardware/CD/Block/Services/Saturn.Cd.Block.Register.Write.cs : 23**

```csharp
    public void WriteWord(uint address, ushort value)
    {
        address &= 0xFFFFF;
        switch (address)
        {
            case 0x90008:
            case 0x9000A:
                Area.Reg.Hirq &= value;
                UpdateInterruptLine();
                return;
            case 0x9000C:
            case 0x9000E:
                Area.Reg.HirqMask = value;
                UpdateInterruptLine();
                return;
            case 0x90018:
            case 0x9001A:
                Area.Status &= unchecked((byte)~StatusPeriodic);
                Area.Command = 1;
                Area.Reg.Cr1 = value;
                return;
            case 0x9001C:
            case 0x9001E:
                Area.Reg.Cr2 = value;
                return;
            case 0x90020:
            case 0x90022:
                Area.Reg.Cr3 = value;
                return;
            case 0x90024:
            case 0x90026:
                Area.Reg.Cr4 = value;
                SetCommandTiming((byte)(Area.Reg.Cr1 >> 8));
                return;
            case 0x90028:
            case 0x9002A:
                Area.Reg.MpegRgb = value;
                return;
        }
    }
```


**src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Hardware/CD/Block/Services/Saturn.Cd.Block.Register.Read.cs : 26**

```csharp
    public ushort ReadWord(uint address)
    {
        ushort value = 0;
        address &= 0xFFFFF;
        if (_systemResetMicroseconds != 0 && address is >= 0x90018 and <= 0x90026)
            return 0;

        switch (address)
        {
            case 0x90008:
            case 0x9000A:
                value = Area.Reg.Hirq;

                if (Area.BufferFull != 0)
                    value |= HirqBful;
                else
                    value &= unchecked((ushort)~HirqBful);

                if (Area.DiskChanged != 0)
                    value |= HirqDchg;
                else
                    value &= unchecked((ushort)~HirqDchg);

                if (Area.OneSectorStored)
                    value |= HirqCsct;
                else
                    value &= unchecked((ushort)~HirqCsct);

                Area.Reg.Hirq = value;
                UpdateInterruptLine();
                return value;

            case 0x9000C:
            case 0x9000E: return Area.Reg.HirqMask;
            case 0x90018:
            case 0x9001A: return Area.Reg.Cr1;
            case 0x9001C:
            case 0x9001E: return Area.Reg.Cr2;
            case 0x90020:
            case 0x90022: return Area.Reg.Cr3;
            case 0x90024:
            case 0x90026:
                Area.Command = 0;
                return Area.Reg.Cr4;
            case 0x90028:
            case 0x9002A: return Area.Reg.MpegRgb;
            case 0x98000:
                switch (Area.InfoTransferType)
                {
                    case 0:
                        value = Area.TransferCount % 4 == 0
                            ? (ushort)(Area.Toc[Area.TransferCount >> 2] >> 16)
                            : unchecked((ushort)Area.Toc[Area.TransferCount >> 2]);
                        Area.TransferCount += 2;
                        Area.CdWordNumber += 2;
                        if (Area.TransferCount >= 0xCC * 2)
                        {
                            Area.TransferCount = 0;
                            Area.InfoTransferType = -1;
                        }
                        break;

                    case 1:
                        value = (ushort)((Area.TransferFileInfo[Area.TransferCount] << 8) |
                            Area.TransferFileInfo[Area.TransferCount + 1]);
                        Area.TransferCount += 2;
                        Area.CdWordNumber += 2;
                        if (Area.TransferCount >= 0x6 * 2)
                        {
                            Area.TransferCount = 0;
                            Area.InfoTransferType = -1;
                        }
                        break;

                    case 2:
                        if (Area.TransferCount % (0x6 * 2) == 0)
                            SetupFileInfoTransfer(2 + Area.TransferCount / (0x6 * 2));
                        value = (ushort)((Area.TransferFileInfo[Area.TransferCount % (0x6 * 2)] << 8) |
                            Area.TransferFileInfo[Area.TransferCount % (0x6 * 2) + 1]);
                        Area.TransferCount += 2;
                        Area.CdWordNumber += 2;
                        if (Area.TransferCount >= Area.TransferFileInfoByteCount)
                        {
                            Area.TransferCount = 0;
                            Area.InfoTransferType = -1;
                        }
                        break;

                    case 3:
                        value = (ushort)((Area.TransferSubcodeQ[Area.TransferCount] << 8) |
                            Area.TransferSubcodeQ[Area.TransferCount + 1]);
                        Area.TransferCount += 2;
                        Area.CdWordNumber += 2;
                        if (Area.TransferCount >= 5 * 2)
                        {
                            Area.TransferCount = 0;
                            Area.InfoTransferType = -1;
                        }
                        break;

                    case 4:
                        value = (ushort)((Area.TransferSubcodeRw[Area.TransferCount] << 8) |
                            Area.TransferSubcodeRw[Area.TransferCount + 1]);
                        Area.TransferCount += 2;
                        Area.CdWordNumber += 2;
                        if (Area.TransferCount >= 12 * 2)
                        {
                            Area.TransferCount = 0;
                            Area.InfoTransferType = -1;
                        }
                        break;
                }
                break;
        }

        return value;
    }
```


**src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Hardware/CD/Block/Services/Saturn.Cd.Block.Command.cs : 22**

```csharp
    private void ExecuteCommand()
    {
        _executingCommandData[0] = Area.Reg.Cr1;
        _executingCommandData[1] = Area.Reg.Cr2;
        _executingCommandData[2] = Area.Reg.Cr3;
        _executingCommandData[3] = Area.Reg.Cr4;
        int instruction = _executingCommandData[0] >> 8;
        Area.Reg.Hirq &= unchecked((ushort)~HirqCmok);
        UpdateInterruptLine();

        if (_authenticatingDisc)
        {
            Area.Reg.Cr1 = Area.Reg.Cr2 = Area.Reg.Cr3 = Area.Reg.Cr4 = 0xFFFF;
            SetHirq(HirqCmok);
            return;
        }

        switch (instruction)
        {
            case 0x00: GetStatus(); break;
            case 0x01: GetHardwareInfo(); break;
            case 0x02: GetToc(); break;
            case 0x03: GetSessionInfo(); break;
            case 0x04: InitializeCdSystem(); break;
            case 0x05: OpenTray(); break;
            case 0x06: EndDataTransfer(); break;
            case 0x10: PlayDisc(); break;
            case 0x11: SeekDisc(); break;
            case 0x12: ScanDisc(); break;
            case 0x20: GetSubcodeQRw(); break;
            case 0x30: SetCdDeviceConnection(); break;
            case 0x31: GetCdDeviceConnection(); break;
            case 0x32: GetLastBufferDestination(); break;
            case 0x40: SetFilterRange(); break;
            case 0x41: GetFilterRange(); break;
            case 0x42: SetFilterSubheaderConditions(); break;
            case 0x43: GetFilterSubheaderConditions(); break;
            case 0x44: SetFilterMode(); break;
            case 0x45: GetFilterMode(); break;
            case 0x46: SetFilterConnection(); break;
            case 0x47: GetFilterConnection(); break;
            case 0x48: ResetSelector(); break;
            case 0x50: GetBufferSize(); break;
            case 0x51: GetSectorNumber(); break;
            case 0x52: CalculateActualSize(); break;
            case 0x53: GetActualSize(); break;
            case 0x54: GetSectorInfo(); break;
            case 0x55: ExecuteFadSearch(); break;
            case 0x56: GetFadSearchResults(); break;
            case 0x60: SetSectorLength(); break;
            case 0x61: GetSectorData(); break;
            case 0x62: DeleteSectorData(); break;
            case 0x63: GetThenDeleteSectorData(); break;
            case 0x64: PutSectorData(); break;
            case 0x65: CopySectorData(); break;
            case 0x66: MoveSectorData(); break;
            case 0x67: GetCopyError(); break;
            case 0x70: ChangeDirectory(); break;
            case 0x71: ReadDirectory(); break;
            case 0x72: GetFileSystemScope(); break;
            case 0x73: GetFileInfo(); break;
            case 0x74: ReadFile(); break;
            case 0x75: AbortFile(); break;
            case 0x90: MpegGetStatus(); break;
            case 0x91: MpegGetInterrupt(); break;
            case 0x92: MpegSetInterruptMask(); break;
            case 0x93: MpegInitialize(); break;
            case 0x94: MpegSetMode(); break;
            case 0x95: MpegPlay(); break;
            case 0x96: MpegSetDecodingMethod(); break;
            case 0x9A: MpegSetConnection(); break;
            case 0x9B: MpegGetConnection(); break;
            case 0x9D: MpegSetStream(); break;
            case 0x9E: MpegGetStream(); break;
            case 0xA0: MpegDisplay(); break;
            case 0xA1: MpegSetWindow(); break;
            case 0xA2: MpegSetBorderColor(); break;
            case 0xA3: MpegSetFade(); break;
            case 0xA4: MpegSetVideoEffects(); break;
            case 0xAF: MpegSetLsi(); break;
            case 0xE0: AuthenticateDevice(); break;
            case 0xE1: IsDeviceAuthenticated(); break;
            case 0xE2: GetMpegRom(); break;
        }
    }
```


**src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Hardware/CD/Block/Services/Saturn.Cd.Block.Command.cs : 17**

```csharp
    private void CompleteDelayedCommand()
    {
        SetHirq(Area.DelayedHirq);
    }
```


**src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Hardware/CD/Block/Services/Saturn.Cd.Block.Command.Status.cs : 17**

```csharp
    private void ReportCdStatus(byte status)
    {
        uint fad = ReportedFad;
        Area.Reg.Cr1 = (ushort)((status << 8) | ((Area.Options & 0xF) << 4) | (Area.RepeatCount & 0xF));
        Area.Reg.Cr2 = (ushort)((Area.ControlAddress << 8) | Area.Track);
        Area.Reg.Cr3 = (ushort)(((uint)Area.Index << 8) | ((fad >> 16) & 0xFF));
        Area.Reg.Cr4 = unchecked((ushort)fad);
    }
```


**src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Hardware/CD/Block/Services/Saturn.Cd.Block.Command.Status.cs : 34**

```csharp
    private void GetStatus()
    {
        ReportCdStatus(Area.Status);
        SetHirq(HirqCmok);
    }
```


**src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Hardware/CD/Block/Services/Saturn.Cd.Block.Subchannel.cs : 97**

```csharp
    private void WriteSubcodeQReport(Span<byte> report)
    {
        uint fad = ReportedFad & 0xFFFFFF;
        uint relativeFad = 0xFFFFFF;
        byte track = Area.Track;
        byte index = Area.Index;
        byte controlAddress = Area.ControlAddress;
        if (_playbackPositionFad.HasValue && _subcodeRelativeFad is uint relative)
            relativeFad = relative;
        else if (track is >= 1 and <= 99 && Area.Toc[track - 1] != 0xFFFFFFFF)
        {
            relativeFad = unchecked(fad - (Area.Toc[track - 1] & 0xFFFFFF));
        }

        report[0] = controlAddress;
        report[1] = track;
        report[2] = index;
        report[3] = unchecked((byte)(relativeFad >> 16));
        report[4] = unchecked((byte)(relativeFad >> 8));
        report[5] = unchecked((byte)relativeFad);
        report[6] = 0;
        report[7] = unchecked((byte)(fad >> 16));
        report[8] = unchecked((byte)(fad >> 8));
        report[9] = unchecked((byte)fad);
    }
```


**src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Hardware/CD/Block/Services/Saturn.Cd.Block.Interrupt.cs : 17**

```csharp
    private void SetHirq(ushort interrupt)
    {
        Area.Reg.Hirq |= interrupt;
        UpdateInterruptLine();
    }
```


**src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Hardware/CD/Block/Services/Saturn.Cd.Block.Interrupt.cs : 23**

```csharp
    public void UpdateInterruptLine() =>
        _connections.SetInterruptLine(_area is not null && (Area.Reg.Hirq & Area.Reg.HirqMask) != 0);
```


**src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Core.cs : 64**

```csharp
    public void Execute(Sh2Bus memory, uint cycles)
    {
        Sh2Interpreter.Execute(State, memory, cycles);
        memory.ExecuteSh2Peripherals(cycles);
        State.Cycles = State.Cycles < cycles ? 0 : State.Cycles - cycles;
    }
```

### Attente SH-2 de SCDQ : instructions et cycles mesurés

Relevé ciblé du 15 décembre 2026, même Virtua Cop 2 PAL, même BIOS EUR d'origine et même BRAM initiale que le diagnostic précédent. Moteur réellement exécuté : `Sh2Core/Sh2Interpreter`, sans émulation du cache (`CacheEmulationEnabled=false`). Aucune mesure de performances hôte tirée de cette trace instrumentée. Aucun changement de production, aucun commit.

#### Bornes et durée : rectification des intervalles

La routine commence à `0x060491C4`. La cinquième invocation échoue après **24 372 itérations** et atteint `0x060491F2` avec R0=1 ; cette borne précède l'épilogue et le retour. Le test HIRQ commence à `0x060491D8`. Le masque est `0x0400`, la limite R1 est `0x5F33` (24 371), et `CMP/GT R1,R8` accepte donc 24 372 tours avant l'expiration.

| Borne | Image / ligne / déciligne | Horloge contrôleur (µs) | Cycles dans la tranche / budget |
| - | - | -: | -: |
| Dernier acquittement SCDQ, store `0x06042E36` | 579 / 112 / 5 | 11 586 107 | 37 / 180 |
| Entrée de la routine, `0x060491C4` | 579 / 116 / 5 | 11 586 363 | 49 / 182 |
| Premier test, `0x060491D8` | 579 / 116 / 5 | 11 586 363 | 65 / 182 |
| Décision d'expiration, `0x060491F2` | 580 / 59 / 9 | 11 602 746 | 139 / 182 |

**16 639 µs est l'intervalle entre l'activation/acquittement SCDQ précédent et l'expiration, pas la durée de la nouvelle boucle.** Le compteur R8 de la nouvelle attente démarre environ 256 µs après cet acquittement, après les échanges de commandes. La différence des horloges contrôleur entre entrée et expiration vaut 16 383 µs. Les cycles permettent une mesure plus fine : **465 992 cycles / 28 437 500 Hz = 16 386,532 µs**. Depuis le premier test, le delta vaut 465 976 cycles (16 385,969 µs). L'horloge contrôleur est quantifiée par tranches, d'où la différence avec cette conversion des cycles.

L'activation suivante demeure à 11 602 772 µs : l'expiration la précède de 26 µs dans les timestamps contrôleur. Aucun acquittement SCDQ n'est intervenu pendant cette attente.

#### Désassemblage complet de la routine

Code relevé en RAM invitée, sans modifier les registres ni les instructions. Les constantes sous la routine sont des données, pas des instructions.

```asm
060491C4  2F86  MOV.L R8,@-R15
060491C6  2F96  MOV.L R9,@-R15
060491C8  2FA6  MOV.L R10,@-R15
060491CA  4F22  STS.L PR,@-R15
060491CC  E800  MOV   #0,R8
060491CE  9915  MOV.W @(0x060491FC,PC),R9 ; 0x0400
060491D0  DA0B  MOV.L @(0x06049200,PC),R10; acquittement 0x06042E08
060491D2  D00C  MOV.L @(0x06049204,PC),R0 ; lecture HIRQ 0x06042DFC
060491D4  400B  JSR   @R0
060491D6  0009  NOP                      ; slot JSR
060491D8  2099  AND   R9,R0
060491DA  2008  TST   R0,R0
060491DC  8D05  BT/S  0x060491EA         ; HIRQ absent
060491DE  7801  ADD   #1,R8              ; slot BT/S
060491E0  D409  MOV.L @(0x06049208,PC),R4 ; 0x0000FBFF
060491E2  4A0B  JSR   @R10               ; acquittement si SCDQ présent
060491E4  0009  NOP                      ; slot JSR
060491E6  A004  BRA   0x060491F2
060491E8  E000  MOV   #0,R0              ; slot BRA, succès
060491EA  9108  MOV.W @(0x060491FE,PC),R1 ; 0x5F33
060491EC  3817  CMP/GT R1,R8
060491EE  8FF0  BF/S  0x060491D2         ; encore un tour si R8 <= limite
060491F0  E001  MOV   #1,R0              ; slot BF/S / chemin expiration
060491F2  4F26  LDS.L @R15+,PR
060491F4  6AF6  MOV.L @R15+,R10
060491F6  69F6  MOV.L @R15+,R9
060491F8  000B  RTS
060491FA  68F6  MOV.L @R15+,R8           ; slot RTS

060491FC        .WORD 0x0400
060491FE        .WORD 0x5F33
06049200        .LONG 0x06042E08
06049204        .LONG 0x06042DFC
06049208        .LONG 0x0000FBFF
```

Sous-routine de lecture réellement appelée à chaque tour :

```asm
06042DFC  D101  MOV.L @(0x06042E04,PC),R1 ; 0x25890008
06042DFE  6011  MOV.W @R1,R0
06042E00  000B  RTS
06042E02  600D  EXTU.W R0,R0             ; slot RTS
06042E04        .LONG 0x25890008
```

Le chemin d'acquittement en cas de succès (E0–E8) n'est jamais exécuté pendant cette invocation défaillante. L'acquittement précédent est bien le store `MOV.W R4,@R1` à `0x06042E36`, valeur `0xFBFF`, adresse `0x25890008`.

#### Bilan des cycles et des budgets

L'instrumentation du banc observe les instructions réellement exécutées via les délégués existants, les accès HIRQ et les restes de budget. Elle inclut les branchements exécutés directement par `CheckIdle()`, sans compter les simples prélectures de son analyseur comme des instructions. Les cycles des slots retardés sont exclus du coût propre du branchement pour éviter un double comptage. Les délégués d'origine sont appelés une seule fois et restaurés dans `finally` ; aucun budget n'est ajouté ou retiré.

| Partie mesurée | Instructions | Cycles |
| - | -: | -: |
| Routine d'attente et helper HIRQ | 365 587 | 465 635 |
| Chemins d'interruption intervenus dans l'intervalle (deux RTE observés) | 302 | 357 |
| **Total** | **365 889** | **465 992** |

Les 357 cycles sont ceux effectivement comptabilisés pour ces instructions d'interruption ; ils ne constituent pas une certification du coût matériel d'entrée d'interruption. Le tableau JSON conserve tous leurs PC, opcodes et compteurs.

Entre les deux bornes, **2 564 changements de déciligne consécutifs**, aucun saut de tranche observé. Les nouveaux budgets valent 180 ou 182 cycles, pour une somme de **465 902 cycles**. Le budget de la première et de la dernière tranche vaut 182, donc la somme des budgets franchis est identique. Ajustement des positions de borne : **465 902 + 139 − 49 = 465 992**. Ce bilan coïncide exactement avec la somme des coûts des instructions et des branches directes : **458 304 + 7 688 = 465 992**. Les reports d'exécution à l'entrée des nouvelles tranches vont de 0 à 2 cycles ; ils ne sont pas perdus au changement de tranche.

Le temps CD n'est donc pas comparé à un compteur CPU remis à zéro sans compensation : les budgets soustraits par `Sh2Core.Execute()` sont réintégrés dans le delta de la trace. Les valeurs absolues de ce compteur reconstruit ont une origine locale au relevé, pas à l'allumage de la machine.

#### Coût HIRQ et état des contrôles de bus

**24 372 lectures de `0x25890008`, toutes à `0x06042DFE`, toutes `0x0BD3`.** Le délégué de lecture ajoute zéro cycle à chacune. `Movwl()` ajoute ensuite son unique cycle d'instruction ; aucun état d'attente supplémentaire n'est observé sur ce chemin. L'émulation du cache est désactivée pour ce relevé, y compris pour le code RAM. Les accès RAM et les lectures PC-relatives de cette boucle ne reçoivent pas non plus de coût de bus supplémentaire dans ce chemin.

Registres relevés, inchangés entre les bornes : BCR1=`0x03F1`, BCR2=`0x00FC`, WCR=`0x5555`, SCU ASR0=ASR1=`0x1FF01FF0`. Leur présence en stockage ne prouve pas l'application de leurs délais : les accès observés n'en tiennent pas compte. La sélection du délai externe ne peut pas être déduite des seules valeurs stockées sans considérer le raccordement SCU/CD et les signaux d'attente. Aucun nombre de cycles A-bus n'est inventé ici.

#### Comparaison au manuel SH7095 et divergence interne démontrée

Le [manuel matériel Hitachi SH7095](https://retrocdn.net/images/8/88/Hitachi_SH7095_Hardware_User_Manual.pdf) donne les coûts de base des transferts (table 2.12, p.31), des branches (table 2.16, p.37), puis décrit les états d'attente externes (section 7.4.2, p.143). MOV, MOV.W et MOV.L valent un cycle de base ; JSR/RTS deux, hors instruction de slot. BT/BF valent 3/1 selon la prise ; BT/S et BF/S 2/1. Les coûts de base ne suffisent pas à fixer la durée réelle d'un accès au périphérique : les attentes du bus et les dépendances du pipeline doivent être considérées. Il est donc incorrect de présenter le MOV.W HIRQ à un cycle comme un accès matériel complet validé.

| Instruction | Coût propre normal observé | Autre chemin observé |
| - | -: | - |
| JSR `0x060491D4` | 2 | slot NOP : 1, compté séparément |
| RTS `0x06042E00` | 2 | slot EXTU.W : 1, compté séparément |
| BT/S pris `0x060491DC` | 2 | `CheckIdle()` : **3**, 1 882 occurrences |
| BF/S pris `0x060491EE` | 2 | `CheckIdle()` : **3**, 679 occurrences |
| BF/S non pris à l'expiration | 1 | une occurrence ; MOV #1 exécuté séparément |
| MOV.W HIRQ | 1 | zéro cycle d'attente ajouté par la lecture |

Un tour d'échec ordinaire coûte ainsi **19 cycles** dans le chemin normal. Pour cette invocation : `24 372 × 19 − 1 + 7` (dernier BF/S non pris et prologue) = **463 074 cycles**. `CheckIdle()` ajoute **2 561 cycles** par ses branches retardées à trois cycles. Total routine : **465 635 cycles**, conforme au relevé. Cet écart allonge l'attente de **90,057 µs** ; il ne constitue donc pas une explication d'expiration anticipée. Aucune correction de ce chemin n'est appliquée dans ce lot de diagnostic.

La sous-estimation des accès externes reste une piste concrète : aucun coût externe n'est compté ici, mais sa valeur matérielle complète n'est pas établie par ce relevé. Les dépendances comme MOV.L suivi de l'utilisation immédiate du registre doivent également être confrontées au pipeline avant toute correction. Il ne faut ni ajouter forfaitairement un cycle à chaque lecture ni retirer le surcoût des branches pour essayer de faire passer ce jeu : une correction éventuelle devra être générique et documentée.

#### Chemins exacts à examiner pour une correction ultérieure

- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Interpreter.cs` : `Bfs()` ligne 1415, `Bts()` 1498, `Jsr()` 1533, `Movli()` 1904, `Movwi()` 2048, `Movwl()` 2061, `Rts()` 2226 ; coût des instructions et branchements normaux.
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Idle.cs` : `CheckIdle()` ligne 490, branchement direct `state.Cycles += 3` pour les formes prises, y compris retardées ; `ParseIdle()` ligne 598 pour le second chemin d'inactivité. Ce relevé n'établit pas de mise en sommeil complète de cette boucle.
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Bus.cs` : `Read16()` ligne 99 et `MappedMemoryReadWordNocache()` 195 ; routage de la lecture, sans coût externe dans le chemin observé.
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Hardware/Memory/Services/Saturn.Memory.Mapping.SH2.cs` : lignes 28–32 sélection de CheckABusWait, lignes 68–79 routage CS2 vers YGR ou bloc CD HLE.
- `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/Services/Registers/Scu.Registers.cs` : stockage ASR0/ASR1, notamment ligne 206.
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Core.cs` : `Execute()` ligne 64, exécution de la tranche et conservation du dépassement de budget.
- `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Saturn.Machine.cs` : `ExecuteFrame()` ligne 687, budgets et ordre CPU/contrôleur déjà reproduits intégralement ci-dessus.

Le relevé unique `artifacts/Tests_Machines/Sega/Saturn/Results/Saturn.VirtuaCop2.Sh2.Wait.json` contient le code invité, tous les compteurs par PC, les lectures et écritures HIRQ et les budgets de tranches. Cette synthèse reste autonome sans ce JSON. Les DLL de référence restent conservées. Aucune modification du SH-2, du bloc CD ou de sa période SCDQ.
Détail des instructions de la routine réellement exécutées (coût propre, slots séparés) :

| PC | Opcode | Implémentation | Exécutions | Cycles | Branches directes |
| - | - | - | -: | -: | -: |
| 06042DFC | D101 | Movli | 24372 | 24372 | 0 |
| 06042DFE | 6011 | Movwl | 24372 | 24372 | 0 |
| 06042E00 | 000B | Rts | 24372 | 48744 | 0 |
| 06042E02 | 600D | Extuw | 24372 | 24372 | 0 |
| 060491C4 | 2F86 | Movlm | 1 | 1 | 0 |
| 060491C6 | 2F96 | Movlm | 1 | 1 | 0 |
| 060491C8 | 2FA6 | Movlm | 1 | 1 | 0 |
| 060491CA | 4F22 | Stsmpr | 1 | 1 | 0 |
| 060491CC | E800 | Movi | 1 | 1 | 0 |
| 060491CE | 9915 | Movwi | 1 | 1 | 0 |
| 060491D0 | DA0B | Movli | 1 | 1 | 0 |
| 060491D2 | D00C | Movli | 24372 | 24372 | 0 |
| 060491D4 | 400B | Jsr | 24372 | 48744 | 0 |
| 060491D6 | 0009 | Nop | 24372 | 24372 | 0 |
| 060491D8 | 2099 | And | 24372 | 24372 | 0 |
| 060491DA | 2008 | Tst | 24372 | 24372 | 0 |
| 060491DC | 8D05 | Bts | 24372 | 50626 | 1882 |
| 060491DE | 7801 | Addi | 24372 | 24372 | 0 |
| 060491EA | 9108 | Movwi | 24372 | 24372 | 0 |
| 060491EC | 3817 | Cmpgt | 24372 | 24372 | 0 |
| 060491EE | 8FF0 | Bfs | 24372 | 49422 | 679 |
| 060491F0 | E001 | Movi | 24372 | 24372 | 0 |


### Validation ciblée des delay slots après correction CheckIdle

15 décembre 2026 : 13/13 cas passent en Debug, puis 13/13 en Release. Huit nouveaux cas autonomes dans CPU/Hitachi/SH2/Sh2.Idle.Tests.cs vérifient BT/BF et BT/S/BF/S pris contre le chemin normal Sh2Core/Sh2Interpreter sans CheckIdle ; puis BT/S et BF/S non pris avec budgets de 1 et 2 cycles. Le slot est exécuté une seule fois, pendant la même tranche si son budget le permet, sinon à la reprise. PC, registres et reste de cycles concordent. Les cinq cas existants sélectionnés couvrent BSR/RTS et quatre parcours natifs x64 de branches retardées avec slot légal/illégal. Ces parcours compilés appartiennent à Sh2<TBus>, distinct du Sh2Core de Saturn ; ils ne sont pas présentés comme une validation de dynarec Saturn.

Seule la correction utilisateur des deux coûts de branches prises est conservée dans SH2. Aucun changement de delay slot, de bus externe ou de période SCDQ ; pas de refonte et pas de nouveau commit.

### Reprise de finalisation : latch externe du second port

15 décembre 2026, worktree non commité. Le commit isolé `0457c73b0` a été retiré à la demande de l'utilisateur ; la correction CheckIdle reste dans le worktree avec le reste du lot. Aucun nouveau commit réalisé.

La nouvelle constante `ExternalLatchPort2=2` et le second appel à `LatchGunCoordinates(Port2.Data)` sont ajoutés dans l'assemblage Saturn, au même point V-BLANK-OUT que le premier port. Chaque port reste conditionné par son propre bit effectif `Smpc.ExternalLatchEnable`. Le contrôle du paquet `0xA0 / 0x25` et la lecture des coordonnées restent mutualisés ; aucune dépendance SMPC → VDP2 ajoutée, aucune nouvelle interface. Le SMPC expose seulement l'autorisation, SegaEmu réalise le raccordement, VDP2 conserve son contrôle EXTEN.

Le [manuel Sega SMPC, EXLE1/EXLE2](https://www.infochunk.com/saturn/segahtml_en/hard/smpc/hon/p01_20.htm) décrit la possibilité d'utiliser TH sur chacun des deux ports comme entrée de latch VDP2, et la condition de direction d'entrée. Le cas TH en sortie est testé dans le mode direct ; en mode de contrôle SMPC, la direction effective reste celle gérée par le SMPC.

| Validation ciblée | Debug | Release |
| - | -: | -: |
| Delay slots / branches interprétées et cas natifs existants | 13/13 | 13/13 |
| Suite SMPC, dont huit nouveaux cas EXLE/IOSEL/DDR des deux ports | 66/66 | 66/66 |
| Raccordement réel Saturn → VDP2, cas isolés avec BIOS EUR d'origine | 12/12 | 12/12 |
| Compilation du banc et du module concerné | 0 erreur, 0 avertissement | 0 erreur, 0 avertissement |

Le contrôle d'intégration initialise ManagedCore avec le véritable BIOS EUR dans son dossier firmware original, puis avance réellement une image de Saturn avec les CPU SH-2 écartés pour isoler le latch. Il contrôle HCNT=294, VCNT=114 et le flag de latch pour des coordonnées (147,114), après V-BLANK-OUT. Il n'appelle pas directement le helper et ne simule pas seulement son résultat.

Cas isolés vérifiés dans chaque build : pistolet `Size=1` sur port 1 ; même cas sur port 2 ; port 2 autorisé avec EXLE1+EXLE2 et premier port déconnecté ; mauvais masque du port 1 ; mauvais masque du port 2 ; EXLE désactivé ; EXTEN désactivé ; port 2 direct avec TH en entrée ; TH en sortie ; paquet pad ; déconnexion avec identifiant pistolet résiduel ; en-tête pistolet avec mauvais identifiant. Les cas négatifs vérifient l'absence de latch et des compteurs inchangés.

Les huit nouveaux tests permanents de registre SMPC vérifient indépendamment les deux ports, le mode SMPC/direct, la direction TH et la désactivation d'un seul bit EXLE sans affecter l'autre port. Les huit nouveaux cas SH-2 restent autonomes en mémoire, sans DLL externe ni fichier de firmware.

Limite conservée : le latch est encore échantillonné au point vidéo existant, sans nouveau séquencement raster des tirs. Les deux autorisations sont routées, mais ces contrôles ne valident pas l'ordre matériel de deux impulsions simultanées issues de deux pistolets ; aucune priorité matérielle n'est revendiquée. Aucun nouveau résultat FPS ni gain de performances n'est déduit des tests fonctionnels. La réserve de performances Release précédemment documentée reste ouverte.

### Contrôle SCDQ après la correction limitée de CheckIdle

Même Virtua Cop 2 PAL, BIOS EUR original, BRAM initiale de référence et séquence de démarrage. Relevé Release ciblé jusqu'à la première attente en échec et à la première observation de SCDQ suivante, sans forcer le bit. Les quatre premières attentes réussissent ; la cinquième expire comme auparavant. Les délais CD et CS2 restent inchangés.

| Mesure, cinquième attente | Avant correction CheckIdle | Après |
| - | -: | -: |
| Nombre de tours | 24 372 | 24 372 |
| Cycles entrée 0x060491C4 → décision 0x060491F2 | 465 992 | 463 431 |
| Durée calculée à 28 437 500 Hz | 16 386,532 µs | 16 296,475 µs |
| Horloge contrôleur à l'entrée | 11 586 363 µs | 11 586 363 µs |
| Horloge contrôleur à l'expiration | 11 602 746 µs | 11 602 657 µs |
| Horloge contrôleur, prochain SCDQ observé | 11 602 772 µs | 11 602 772 µs |
| Avance de l'expiration sur cet événement | 26 µs | 115 µs |
| HIRQ à l'expiration | 0x0BD3 | 0x0BD3 |

L'écart de cycles est exactement −2 561 (−90,057 µs calculées), conforme à la suppression du surcoût des branches prises. Le nouveau bilan est 463 074 cycles de routine et 357 cycles d'instructions d'interruption déjà présents, sans surcoût CheckIdle. Il ne s'agit pas d'une accélération mesurée sur l'hôte.

Après correction : dernier acquittement `0xFBFF` à `0x25890008`, instruction `0x06042E36`, image 579 / ligne 112 / déciligne 6, cycle 44 sur un budget de 182. Entrée de la routine à l'image 579 / ligne 116 / déciligne 6, cycle 44 sur 180. Expiration à l'image 580 / ligne 58 / déciligne 6, cycle 117 sur 182 ; compteur périodique 49 655 / 50 000 (345 unités restantes = 115 µs), pause, FAD171. Première observation du bit suivant à l'image 580 / ligne 60 / déciligne 4, début de tranche, compteur zéro, HIRQ `0x0FD2`.

Les timestamps contrôleur sont quantifiés par tranches, comme dans le relevé précédent. Cette sonde observe SCDQ au premier fetch suivant sa publication ; elle ne prétend pas mesurer une sous-phase électrique de l'événement. Elle confirme que la correction certaine de CheckIdle ne suffit pas à supprimer l'expiration. Aucune compensation ajoutée au CD, à la fréquence SH-2 ou aux accès mémoire.

### État de clôture de cette reprise

Le second port est désormais raccordé et ses conditions d'activation sont vérifiées dans les deux builds. Les tests de delay slots passent sans autre modification du SH-2. Le tir, la calibration, le rechargement et deux joueurs dans Virtua Cop 2 restent non validés : le démarrage demeure bloqué par l'attente CD. Le traitement des délais du bus externe est réservé à l'audit complet, conformément à la demande utilisateur ; il n'est pas corrigé ici pour débloquer le jeu.

Les fichiers du banc sont rétablis après les contrôles. Les sources temporaires de validation, leur session BRAM et leurs trois JSON de travail sont supprimés après consolidation dans cette section. Les tests permanents sont conservés. Les DLL de référence, les sauvegardes de référence et les traces antérieures du diagnostic ouvert restent préservées. Aucun processus d'émulation lancé par ces contrôles ne reste actif.
## Bilan final des performances et clôture du périmètre SMPC

15 décembre 2026. Aucune nouvelle correction SH-2 ou CD effectuée pour ces mesures. Le worktree conserve seulement la correction CheckIdle déjà validée, les corrections SMPC et le routage du latch du second port. Aucun commit créé.

### Référence et protocole identiques

La référence des dernières corrections SMPC est `6c5da781f97bb04f61b70b503a30b0ab01f0aebf`. Les DLL Release de référence existantes sont réutilisées. Les DLL Debug conservées correspondaient à des commits antérieurs ; les deux assemblies Debug nécessaires ont été reconstruites à partir de cette référence, en remplaçant uniquement les quatre unités de source concernées dans le banc temporaire, sans modifier les sources du worktree.

Un premier groupe Release A/B/B/A, avec la référence strictement inchangée, donne 81,667 / 79,421 / 81,413 / 83,276 FPS (moyennes 82,471 → 80,417, −2,49 %). **Ce groupe n'isole pas le SMPC** : la correction CheckIdle est présente uniquement après, et les empreintes invitées divergent déjà avant la chauffe. Ces résultats sont conservés comme limite méthodologique, pas comme preuve d'une régression SMPC.

Le contrôle final met donc la correction déjà validée des deux lignes CheckIdle dans les deux versions : A = référence SMPC 6c5da781 + cette correction SH-2 ; B = worktree final. Cela ne constitue aucune nouvelle modification de production. Les références et binaires de contrôle sont identifiés ci-dessous par SHA-256. Le même code du banc est chargé dans un contexte AssemblyLoadContext isolé dans chaque processus, avec les deux assemblies explicitement sélectionnées, pour A comme pour B.

- NiGHTS PAL, même image, BIOS EUR original à son chemin firmware habituel, même BRAM initiale de référence. Aucun BIOS copié.
- Reprise des 18 premières commandes ; attente de 305 images à la troisième commande, puis 240 images neutres supplémentaires : 2 681 images de préparation.
- 50 images de chauffe neutre, 200 mesurées. Stick X à ±40 % sur les mêmes phases de 12 images, sans saut. Validation PCM de 120 images hors mesure.
- SH-2 réellement exécuté : `RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2Core` / interpréteur ; SCU DSP réellement sélectionné : `Interpreter`. Vidéo et audio identiques à la configuration de référence.
- Windows x64, runtime vérifié `.NET 10.0.16`, TieredCompilation et TieredPGO désactivés dans les deux versions. Aucune limitation de vitesse, VSync ou sonde de diagnostic ajoutée.
- Ordre A/B/B/A en Release, puis A/B/B/A en Debug, sans compilation ni autre benchmark pendant les fenêtres chronométrées. Deux fenêtres par version et par build, sur cette scène uniquement.

Les chiffres historiques 98,517 / 94,757 FPS ne sont pas directement mélangés à ce nouveau groupe : le déroulement invité et le contexte de mesure ont changé. La comparaison contrôlée ci-dessous sert à décider de la régression finale du lot, pas à réécrire les anciennes mesures.

### Résultats finaux

| Build | Avant, moyenne FPS | Après, moyenne FPS | Écart | Avant min–max | Après min–max |
| - | -: | -: | -: | - | - |
| Debug | 15,764 | 16,137 | +2,37 % | 15,744–15,784 | 15,963–16,312 |
| Release | 80,251 | 80,314 | +0,08 % | 77,051–83,452 | 79,047–81,582 |

| Build | A1 FPS | B1 FPS | B2 FPS | A2 FPS |
| - | -: | -: | -: | -: |
| Debug | 15,784 | 15,963 | 16,312 | 15,744 |
| Release | 77,051 | 81,582 | 79,047 | 83,452 |
Avec deux passages par version, moyenne et médiane coïncident ; ce n'est pas une distribution statistique étendue. Le Release présente une dispersion importante, avec des plages qui se recouvrent. Aucun gain Release significatif n'est revendiqué. La moyenne Debug progresse sur ce scénario. **Aucune régression significative n'est confirmée dans cette comparaison finale.** Ces résultats ne sont pas généralisés à toutes les scènes ou tous les jeux ; aucune nouvelle campagne de profilage n'est justifiée par cet écart final.

Allocations sur le thread mesuré : moyenne avant/après Debug **342 063,70 octets/image**, avec les mêmes valeurs 342 074,84 et 342 052,56 dans les deux groupes ; Release **341 754,84 octets/image** dans les quatre passages. Il ne s'agit pas d'allocations attribuées au SMPC : les mesures intrinsèques de collecte sans allocation restent distinctes et acquises.

Dans les huit passages contrôlés : vidéo initiale, après chauffe et après mesure strictement identiques, PCM de validation identique, champs CPU primitifs relevés identiques. Les champs disponibles ne constituent ni un contexte machine complet ni un compteur exhaustif d'instructions/cycles ; aucune telle instrumentation n'a été ajoutée pour les FPS.

Empreintes communes aux deux builds et aux deux versions contrôlées :

- Vidéo après préparation : `644EA6DE939AFF94F10F14CB6D8DED5E3F3B689CD1F4CAFC49E263768DD5C313`.
- Vidéo après chauffe : `EAEC753A1A42C75C7D0EFB27682AB97DC815C850280D1F374267F68CE51E1AB3`.
- Vidéo après mesure : `552B9BFFF7409449ADAD10C669FB83A1431C23DD8D95CFF834C595CF8F497401`.
- PCM : `FAB6D9F3207FDC9C84E2B189AA88FDAB693F7FF5276B19D94CEB759BB3C77349`.
- Référence de commandes d'origine : `8167C6AC306EC44675F0415196A9B0A86323AE175449550B8D861031CEF0A979`.
- BRAM initiale : `20E49FC5B63AF355D4950429A220382D6A5C51DE1D1DDD69159A199EB416B8F6`.

Un passage supplémentaire réservé aux captures, exclu des tableaux FPS, a confirmé visuellement le gameplay NiGHTS : décor du niveau, HUD et personnage visibles. Les captures des images 2 681 et 2 931 sont conservées sous `artifacts/Tests_Machines/Sega/Saturn/Captures/Saturn.Smpc.Nights.Closing.Start.png` et `Saturn.Smpc.Nights.Closing.End.png`. Ce passage retrouve les mêmes empreintes.

### Identification des assemblies de comparaison

Les chemins des références sont `artifacts/Tests_Machines/Sega/Saturn/Baseline/{Debug,Release}/Smpc.Closing.Control.Chips.dll` et `Smpc.Final.Baseline.Sega.dll`. Les assemblies finales mesurées proviennent du banc courant, compilé depuis le worktree ; les versions informatives portent encore le commit de base 6c5da781. Les SHA-256 distinguent donc les contenus réels.

| Build / version | Chips SHA-256 | Sega SHA-256 |
| - | - | - |
| Debug / Avant, SH-2 commun | 83469AAF7BC0CFB6EE3B7F6E4D345EB6533038190A8EE2242BB65A2A05448F6A | 7B678B458232214D9163DE4002F270699E252D8998A7EF0A943C5CDE4740917B |
| Debug / Après | BBF29115F541E85C505DCC2DCA1C2AB19FE1F7FE5EA2CFE6611ED2389EE1210F | B2DD7C3635E781ADE3C548858D3CFA7161DC6C7CD40F02826B17CF8D0FA51E6D |
| Release / Avant, SH-2 commun | 030E8C50C334C72F9A7DD1D279F7598D9A2D64CC496D2666B593B850DC8D7CC1 | 6D1499AE52DA10E5033083ED5865FFE74E3802D54E5AAC72F65DB4CB32F45299 |
| Release / Après | 1F1BF9341A2875BFD219A4AC8F5FA12D91A6A9C6CCCF84DDFC5F0BBDC3FD37B7 | D3A3CFF12FBBAE09722860F9A07B2CD4D93048D895F750D998031D3B5C73A81E |
### Clôture et suites explicitement reportées

Le périmètre des corrections et de la validation SMPC de ce lot peut être clôturé : tests fonctionnels Debug/Release acquis (13/13 SH-2 ciblés, 66/66 SMPC, 12/12 raccordements de latch), collecte bornée, garde de paquet pistolet et second port raccordé ; aucune régression finale confirmée sous NiGHTS avec un SH-2 commun. Les limites matérielles et de contexte déjà documentées restent applicables. Il ne s'agit pas d'une certification cycle par cycle ni d'une validation complète du pistolet.

Le blocage Virtua Cop 2 et les conditions de reprise de la validation du pistolet sont consolidés dans `docs/machines/Sega/Saturn/Saturn.Cd.Sh2.Wait.Diagnostic.md`, pour le futur audit SH-2/CD. La cinquième attente SCDQ expire encore 115 µs avant l'événement après la correction limitée de CheckIdle. Aucun coût de bus ni période CD n'est corrigé ici. Restent à faire en jeu : calibration, précision, tir, rechargement, souris hôte réellement acquise et deux joueurs, avec captures de gameplay.

Le banc original est restauré après usage et reconstruit dans les deux builds sans instrument temporaire. Les sources/outils de contrôle, projets MSBuild temporaires, session BRAM de travail et treize JSON de travail sont retirés après consolidation. Les références binaires nécessaires sont conservées, y compris les binaires Debug reconstitués et les contrôles avec SH-2 commun ; seules leurs copies de compilation redondantes sont retirées après vérification des empreintes. Les références de commandes, BRAM, BIOS originaux et traces antérieures restent intacts.

Aucun nouveau commit effectué. Aucune modification de production supplémentaire pendant la campagne finale.