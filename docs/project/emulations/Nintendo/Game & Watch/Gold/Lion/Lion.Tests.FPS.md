# Game & Watch — Lion

Série **Gold**, Nintendo, **LN-08**, 29 avril 1981. Board propre à cet appareil, dans `NintendoEmu/Machines/GameAndWatch/Boards/Gold/Lion/`.

## Émulation et commandes

Deux dompteurs commandés indépendamment, trois niveaux chacun. Deux lions en Game A, trois en Game B. Chaque lion repoussé donne deux points ; trois évasions terminent la partie.

Q / A : dompteur gauche ; P / L : dompteur droit. Toutes les commandes passent par GameInput et sont réaffectables dans RML. Le panneau **Options** contient Game A (F1), Game B (F2), Time (T), Réveil (F3) et ACL (Entrée). Les touches de jeu règlent aussi les heures et minutes dans le mode de réglage.

Le code C# reproduit directement le jeu ; aucune ROM ni aucun SVG n’est à sélectionner. Le fond LCD, le décor fixe vectoriel couleur et les segments actifs sont composés dans la même image vidéo, puis transmis au rendu et aux shaders de RML. Le buzzer produit du PCM mono synthétisé, sans fichier sonore lu pendant le jeu.

L’horloge conserve l’heure réglée et ajoute le temps réel écoulé à la réouverture. Le réglage et l’activation du réveil persistent aussi. Le réveil dure une minute ; Time l’arrête. Pendant une partie, son animation est conservée sans interrompre le son du jeu.

Les états versionnés contiennent le jeu, ses événements en cours, les entrées, la suite pseudo-aléatoire, l’horloge/réveil et l’audio courant. La restauration vérifie les valeurs avant de modifier la board.

## FPS

Le moteur fonctionnel C# n’expose pas de choix interpréteur/dynarec.

| Tests | Commit | Debug Interpreter | Debug Dynarec | DebugOptimized Interpreter | DebugOptimized Dynarec | Release Interpreter | Release Dynarec |
|---|---|---:|---:|---:|---:|---:|---:|
| Fonctionnel C# | afa19f43f5 + worktree | — | — | 7382.304 | — | — | — |
| Fonctionnel C# · avant | afa19f43f5 + worktree | — | — | 7263.003 | — | — | — |
| Fonctionnel C# · après | afa19f43f5 + worktree | — | — | 8326.037 | — | — | — |
| Fonctionnel C# | afa19f43f5 + worktree | — | — | 11203.864 | — | — | — |
| Fonctionnel C# | afa19f43f5 + worktree | — | — | 11227.752 | — | — | — |
| Fonctionnel C# | afa19f43f5 + worktree | — | — | 11069.365 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 33451.947 | — | — | — |
| Fonctionnel C# | 57d7a060a7 + worktree | — | — | 35234.815 | — | — | — |

Mesure du 30/12/2026 : 10 s de chauffe et 30 s chronométrées, sans limite de vitesse. Rejeu Game A / Game B, 120 trames par scène, mêmes savestates et commandes entre configurations ; restauration incluse. Empreintes image/PCM vérifiées. Board, LCD et audio compris ; présentation RML et shaders exclus. Aucun dynarec disponible pour ces moteurs ; les colonnes Interpreter indiquent l’exécution C# actuelle. Résultats structurés dans `artifacts/Tests_Machines/Nintendo/Game & Watch/Gold/Lion/Results/`.

## Validation fonctionnelle

**15 contrôles réussis en DebugOptimized** : sélection RML sans ROM, panneaux de commandes, touche F3 réservée au réveil, passage par le cœur NintendoEmu, réglage manuel de l’heure et du réveil, déclenchement à la minute réglée, arrêt par Time, score en Game A/B, fin de partie après trois erreurs, contrat vidéo/PCM et reprise identique de 600 trames (image, son et état final).

L’actualisation après fermeture est contrôlée avec un décalage UTC de **125 secondes** : l’heure réglée à 01:00 revient à 01:02:05, sans changer l’alarme réglée à 00:01.

Captures : `artifacts/Tests_Machines/Nintendo/Game & Watch/Gold/Lion/Captures/` ; résultats structurés dans `Results/`. Ces validations portent sur la board et le cœur RML, pas sur une manipulation manuelle de toutes les fenêtres de l’application.

## Références et limites

- [Simulation fonctionnelle de référence, Itizso](https://itizso.itch.io/nintendo-lion) : règles, transitions et positions des éléments.
- [Description du matériel et des segments LCD](https://github.com/mamedev/mame/blob/master/src/mame/handheld/hh_sm510.cpp).
- [Tracés LCD de référence](https://mdk.cab/game/gnw_lion).

Les contours du décor et les segments LCD sont recalés ensemble depuis les coordonnées de la référence. La teinte du fond et les couleurs du décor sont relevées sur celle-ci. Les vitesses aux niveaux extrêmes et les bips n’ont pas été étalonnés sur un appareil physique ; les contrôles ci-dessus ne constituent pas une preuve d’identité matérielle.

Capture de contrôle avec tous les LCD allumés : `artifacts/Tests_Machines/Nintendo/Game & Watch/Gold/Lion/Captures/Lion.AllLcd.png`.

## Correction du rendu — 30 décembre 2026

Comparaison du code à Judge : renderer déjà partagé et même boucle de synthèse PCM. Les mouvements en butée invalidaient néanmoins l'image sans changement de position des dompteurs ; la préparation d'une fuite pouvait aussi demander une recomposition avant tout déplacement visible. La correction préserve la logique, les sons et les compteurs ; les positions identiques n'invalident plus l'image, et la description visible est comparée avant recomposition. Elle inclut chiffres, période AM/PM, mode A/B, ratés, alarme, positions des deux dompteurs et des deux ou trois lions. Cache dérivé non sauvegardé, sans changement du format de savestate ni des temporisations.

DebugOptimized : **7263.003 → 8326.037 FPS (+14.64 %)**. Deux scènes Game A/B de 120 trames sauvegardées, mêmes commandes, 10 s de chauffe et 30 s de mesure par version ; restauration incluse, hors présentation RML et shaders. Empreintes image/PCM identiques : `D049EAE4870BAE02004A20890F5A73AD12F27F3C4F6FB84BEC6358635A33732D` et `1ADF41C733825CD3CCA9EF6F67444B0637D4FECB3E2382DD64D03D277F8B7E56`. Assembly Nintendo avant : `DC921C8F13BA91E8C6D0BCEF2803941D30FD442C6A190DC71A011DA3FAF0FBE8` ; après : `1F0629EA5313876F058CE5178196DB7D6882594A681F2CE7D6491EF5472CB592`. Allocations normalisées : 50.739 → 48.575 octets/trame, restaurations comprises. Ce passage avant/après ne constitue pas un profil par circuit ; aucun temps local n'est inventé. Résultats et protocole conservés ici indépendamment des JSON temporaires.

## Décor fixe préparé au démarrage — 30 décembre 2026

Le groupe imprimé `Inlay` (cage et végétation) est tracé une seule fois à l'initialisation, avec exactement les mêmes chemins, couleurs, placement et anticrénelage. Les pixels opaques obtenus sont conservés en mémoire. Chaque composition reprend ces pixels sans retracer le décor, puis superpose les LCD ; aucun fichier raster de fond n'a été ajouté. Le tampon supplémentaire représente 7110720 octets. Les objets LCD et leurs tables ne sont pas modifiés.

Banc autonome conservé : `artifacts/Tests_Machines/Nintendo/Game & Watch/Gold/Lion/Benchmarks/Lion.Fps.csproj`, code `Lion.Fps.cs`, builds dans `Lion/Current/<configuration>/`. Il utilise uniquement les scènes A/B et résultats de Lion. Invocation depuis la racine du dépôt : `dotnet "artifacts/Tests_Machines/Nintendo/Game & Watch/Gold/Lion/Current/DebugOptimized/net10.0/RetroMediaLab.LocalEmulationTests.dll" DebugOptimized <référence-Git> <libellé>`.

Même banc avant/après, deux scènes sauvegardées de 120 trames, 10 s de chauffe et 30 s de mesure par version : **7893.524 → 11203.864 FPS (+41.94 %)** en DebugOptimized. La dernière ligne Fonctionnel C# consigne le résultat après préparation du décor. Comparaison de chaque trame des deux rejeux, images et PCM identiques : `D049EAE4870BAE02004A20890F5A73AD12F27F3C4F6FB84BEC6358635A33732D` et `1ADF41C733825CD3CCA9EF6F67444B0637D4FECB3E2382DD64D03D277F8B7E56`. Assembly Nintendo avant : `1F0629EA5313876F058CE5178196DB7D6882594A681F2CE7D6491EF5472CB592` ; après : `884B677DC528F717AF60EEC39A4A61D29043EC22ECF389838F8D3636AD7F597E`. Allocations normalisées : 48.579 → 48.579 octets/trame, restaurations comprises. Présentation RML et shaders exclus ; aucun temps par circuit mesuré lors de ce passage.

## Captures du rendu actuel — 30 décembre 2026

Deux captures produites par le renderer réel du banc Lion, sans écrasement des images précédentes : `artifacts/Tests_Machines/Nintendo/Game & Watch/Gold/Lion/Captures/Lion.Background.png` (décor seul, aucun LCD) et `artifacts/Tests_Machines/Nintendo/Game & Watch/Gold/Lion/Captures/Lion.AllLcd.Current.png` (même décor et tous les segments LCD). Elles montrent les contours actuels, avant le nouveau relevé plus précis du fond. Aucun FPS remesuré pour ces captures.

## Fond Lion relevé plus finement — 30 décembre 2026

Référence : `artifacts/References/Machines/Nintendo/GameAndWatch/Gold/Lion/screen.jpg`, zone native 2048 × 1348. Le décor ocre et vert est relevé sans approximation polygonale supplémentaire, sur les bords des cellules source pour conserver l’épaisseur des barreaux : 2 160 sommets ocre, 5 568 verts. Les tracés LCD ne sont pas modifiés. Couleurs médianes de l’encre : #804912 et #1C7814 ; teinte LCD existante conservée. Le grain et l’éclairage de la photographie ne sont pas reproduits.

La surface native des formes vectorielles correspond exactement aux masques extraits : 184 685 pixels ocre, 155 683 verts. Après réduction et anticrénelage à 1646 × 1080, recouvrement des masques source/rendu : 98,475 % ocre, 99,061 % vert. Ces nombres comparent les masques de couleur et ne prouvent pas une identité avec chaque pixel de la photographie.

Captures réellement générées par le renderer : `artifacts/Tests_Machines/Nintendo/Game & Watch/Gold/Lion/Captures/Lion.Background.Precise.png` (fond seul) et `Lion.AllLcd.Precise.png` dans le même dossier (tous les LCD). Anciennes captures conservées. Invocation : commande `captures Precise` du banc Lion.

Deux rejeux A/B de 120 trames ont été comparés entre le binaire avant correction visuelle et le nouveau : PCM et états complets identiques à chaque trame. Les anciennes fixtures visuelles sont conservées sous `States/Lion.Fps.GameA.BeforePrecise.json` et `Lion.Fps.GameB.BeforePrecise.json` ; seules les empreintes image/PCM attendues des fixtures courantes sont renouvelées pour le décor intentionnellement corrigé. Les savestates et commandes ne changent pas. Les relevés FPS précédents restent associés à leur ancienne assembly ; aucun nouveau FPS n’est annoncé pour cette correction visuelle.

Source SHA-256 : `7eb6c1ac90c8539389b0c1fd0ac193d6faef1872f49db6b482d5d27469c283b0`. Tracés LCD inchangés SHA-256 : `b7e9b59961db5fca4755f48c71704f0470ae1a0da6caca49fa77c18977d5be6c`. Assembly avant : `884B677DC528F717AF60EEC39A4A61D29043EC22ECF389838F8D3636AD7F597E`, après : `B96F4A29B470423F657773E0890C8D79811AAFE503EBEA6BD6ECE9D52B9405CC`.

GameA : état `ABACC7196B31270D9830407D9C5EE8B23943BEE5D8577236A0A7D174E2599090`, PCM `3278955CAA612F1359891820BD6809ED27B7322931FAF58F82E98043FCC8CD24`, nouvelle empreinte image/PCM `09F4AEDDF26F81746505AE1D23E5E25F1560D90EDBBE3B66376B561DFDE24DED`.

GameB : état `0730CF0F0E6CC04B407A62A00CDF86A8C77DFA5B17BBA0F0F29F7D6877F2BF43`, PCM `3278955CAA612F1359891820BD6809ED27B7322931FAF58F82E98043FCC8CD24`, nouvelle empreinte image/PCM `0DBE66950F4D936EC2AFFD539EB813922CA67B88FD6F0BA910D9A7B884066DB3`.

## Calage demandé sur les photos de l’appareil — 30 décembre 2026

La simulation 3D de référence ne suffit pas à valider le calage sur le véritable appareil. Ses coordonnées reproduisaient celles des anciens tracés, mais les photos fournies et les repères précisés imposent des corrections : les queues des colonnes centrales doivent presque toucher le barreau central ; les museaux des deux colonnes voisines sont alignés sur leurs barreaux.

La cage est inchangée. Seuls les lions des colonnes 2 à 5 sont translatés horizontalement, sans modification de forme ni de taille. Colonne 3 : décalages +14 / +13 / +14.001 pixels natifs selon les rangées ; colonne 4 : +15.001 / +17 / +15. Colonne 2 : +14 / +17.5 / +17 ; colonne 5 : +11.5 / +9.5 / +10.5. Écart visé de la queue au barreau : 2 pixels natifs, soit environ 1,6 pixel de sortie.

GAME A est déplacé de −0.5 en X et +18.999 en Y ; GAME B de +27 en X et +19.999 en Y. Ligne de base commune Y=1279, sous la cage (bas Y=1192), centrage entre la base et la végétation latérale. Les autres LCD et les gardiens ne sont pas déplacés. La figure d’alarme n’est pas déplacée ; son morceau de corps supplémentaire reste à identifier précisément avant modification.

Les coins inférieurs gauche/droite de la végétation sont complétés en angles droits, conformément à la demande : 1 032 pixels verts natifs ajoutés derrière la découpe arrondie du plastique. La sortie vidéo est rectangulaire ; les marges et la résolution sont conservées. Le fond corrigé reste préparé une fois au démarrage.

Les fichiers habituels `Captures/Lion.Background.png` et `Captures/Lion.AllLcd.png` sont remplacés par ces captures corrigées ; les variantes antérieures restent disponibles. Deux rejeux A/B complets de 120 trames conservent exactement le PCM et les états à chaque trame. Les anciennes fixtures visuelles sont préservées sous `States/Lion.Fps.GameA.BeforeAligned.json` / `Lion.Fps.GameB.BeforeAligned.json` ; seules les empreintes des images intentionnellement modifiées sont renouvelées. Aucun nouveau FPS n’est annoncé.

Assemblies du contrôle de calage : avant `B96F4A29B470423F657773E0890C8D79811AAFE503EBEA6BD6ECE9D52B9405CC`, après `26F0C62EF98A8231C854F7E3AEEFBD6ACF1CA6CC048FB5746C052CDECB58BA66`.

GameA : état `ABACC7196B31270D9830407D9C5EE8B23943BEE5D8577236A0A7D174E2599090`, PCM `3278955CAA612F1359891820BD6809ED27B7322931FAF58F82E98043FCC8CD24`, image/PCM `C0F78FBBA3B09387966DF04852454662610F4A9487F888BCD3268BB9674E355E`.

GameB : état `0730CF0F0E6CC04B407A62A00CDF86A8C77DFA5B17BBA0F0F29F7D6877F2BF43`, PCM `3278955CAA612F1359891820BD6809ED27B7322931FAF58F82E98043FCC8CD24`, image/PCM `5A5D8949A4228691FEA22F58DDEF80985BF9BCB4199347A8E823127241B06A71`.

## Morceau LCD dépassant à gauche et marges — 30 décembre 2026

Le contour extérieur de `lcd.alarm1` est découpé à X=69 natif pour retirer le bout de corps et sa bande verticale dépassant la zone visible gauche, conformément à la découpe fournie. La figure n’est pas déplacée ; ses six contours intérieurs, la tête, les bras, la cloche et les autres segments ne sont pas modifiés. Les captures habituelles sont remplacées : fond seul, tous LCD, Game A/B et FPS A/B, horloge, réglage/sonnerie d’alarme et fin de partie. Les modes sont réellement exécutés et vérifiés avant capture. Aucun FPS remesuré.

Les deux rejeux A/B de 120 trames conservent PCM et états complets identiques ; leurs images restent également identiques car la figure d’alarme n’est pas activée dans ces scènes. Les empreintes attendues des fixtures courantes sont vérifiées sans les modifier pour cette correction du corps.

Mesure des bords unis de la capture tous LCD (1646 × 1080) : gauche 54 px, droite 43 px, haut 80 px, bas 42 px. Ces valeurs mesurent l’espace jusqu’au premier pixel dessiné, pas seulement la limite physique du panneau. La zone visible du panneau relevée sur la photographie est approximativement [69,67]–[1987,1294] dans le canevas natif 2048 × 1348, soit des marges natives 69/67/61/54. Le cadrage source est donc légèrement dissymétrique, et l’espace vide prévu au-dessus des segments ajoute une différence verticale. Cette lecture ne nécessite pas de déplacer les lions ni de modifier leur calage relatif à la cage.

Assembly avant correction du corps : `26F0C62EF98A8231C854F7E3AEEFBD6ACF1CA6CC048FB5746C052CDECB58BA66` ; après : `FB4DF049CBF49AB849C51E748D1D9A49B659C563F75FE48B4D057AD85A6EE9EA`.

## Relevé final après corrections de Lion — 30 décembre 2026

Cadrage corrigé par une translation de sortie unique de −6 pixels en X et −19 en Y à l’initialisation. Dimensions conservées à 1646 × 1080 ; formes et positions relatives de la cage, du décor et des LCD inchangées. Marges mesurées sur la capture tous LCD : **48 px à gauche, 49 à droite, 61 en haut et 61 en bas**. Le décalage d’un pixel horizontal vient du partage d’un nombre impair de pixels. Les dix captures habituelles de Lion sont remplacées par le rendu final. Les références visuelles avant cadrage sont conservées dans les fixtures BeforeMargins ; PCM et états A/B identiques à chaque trame.

Les deux dernières lignes du tableau correspondent au témoin juste avant recentrage puis au rendu final : **11227.752 / 11069.365 FPS** en DebugOptimized. Mêmes deux scènes A/B de 120 trames sauvegardées et mêmes commandes, 10 s de chauffe et 30 s chronométrées par passage, restauration toutes les 120 trames incluse ; board, LCD et PCM compris, hors présentation RML et shaders. Le relevé final est **11069.365 FPS**. L’écart d’un passage à l’autre est -1.41 % ; aucun gain ni coût causal du centrage n’est déduit de ces deux passages isolés. Allocations normalisées : 48.579 puis 48.575 octets/trame, restaurations comprises.

Assembly Nintendo du témoin : `FB4DF049CBF49AB849C51E748D1D9A49B659C563F75FE48B4D057AD85A6EE9EA` ; finale : `177DC8FB0A5D725B540E1860F476029BE5034558B1CFD79353B95B02C60A6282`. Référence Git des mesures : `afa19f43f5 + worktree` avant le commit demandé ; les empreintes des assemblies identifient les binaires exacts. Aucun dynarec disponible pour ce moteur fonctionnel ; les FPS sont consignés dans la colonne Interpreter. Les colonnes Debug et Release ne sont pas remesurées dans ce passage.

Empreinte image/PCM finale GameA : `73F4BC0484F69ADB57B1042D5FD845E3CE7E0F9C3D1C442BCA8FF84E35A9DE7B`.

Empreinte image/PCM finale GameB : `CEB47AD5CCC56B2C7344F58956800303D07DD2C1F1574B63AEF6AF87995298D8`.
