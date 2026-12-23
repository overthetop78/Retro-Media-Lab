# Enregistrement vidéo des machines

## Objet et statut

Spécification des décisions prises avec l’utilisateur. Cette fonction est à réaliser ; ce document ne décrit pas une implémentation déjà livrée. Aucun encodeur ni bibliothèque d’encodage n’est choisi par ce document.

L’enregistrement est une fonction commune aux machines. Il reçoit directement leur image et leur son, indépendamment de la sélection de leur onglet. Il ne filme pas le bureau et ne capture pas le son des autres applications.

## Emplacement des fichiers

- Racine : `Environment.GetFolderPath(Environment.SpecialFolder.MyVideos)`.
- Sous-dossier : `Retro Media Lab/<marque>/<machine>/`.
- Préparer le dossier lors du premier enregistrement.
- Le classement par jeu est prévu ultérieurement, lorsqu’un titre identifié sera disponible ; ne pas assimiler arbitrairement le nom du fichier média au titre du jeu.
- Aucun déplacement ni migration des fichiers existants.
- Le nom de base des vidéos reste à définir ; les fichiers successifs d’un même enregistrement doivent être numérotés et ne pas écraser un fichier existant.

## Commandes et portée des réglages

- Réglages d’enregistrement communs à toutes les machines.
- Chaque machine possède sa propre session d’enregistrement, son fichier, ses tampons et son état de pause.
- Commandes manuelles pour démarrer et arrêter l’enregistrement.
- Commandes et indicateur dans l’OSD en plein écran ; hors de l’image de la machine en mode fenêtré.
- Une modification des réglages s’applique au prochain enregistrement, sans interrompre ni reconfigurer celui en cours.

## Enregistrement automatique et pauses

Deux cases indépendantes :

- **Enregistrement automatique** : enregistrer les machines allumées, de leur allumage à leur extinction, y compris celles dont l’onglet n’est pas sélectionné.
- **Pause automatique à la perte de focus** : suspendre l’enregistrement lorsqu’on quitte l’écran de cette machine, notamment lors d’un changement d’onglet ou de l’ouverture du sélecteur de disquette ou de cartouche. Reprendre au retour sur son écran.

La pause automatique se rapporte à chaque machine, pas uniquement à l’application entière. Avec cette option désactivée, une machine peut continuer à être enregistrée dans un onglet non sélectionné.

L’utilisation de l’OSD appartenant à la machine conserve son focus pour l’enregistrement. Ne pas traiter les interactions avec cet OSD comme une sortie de l’écran de la machine.

Une pause de l’émulation suspend également son enregistrement. Une suspension conserve le fichier ouvert et reprend dans le même fichier, sans ajouter la durée de pause à la vidéo. Elle suspend ensemble le son et l’image enregistrés, sans commander elle-même une pause de l’émulation.

L’extinction ou la fermeture de la machine termine son enregistrement et finalise son fichier.

## Image, shaders et OSD

- Case **Inclure les shaders** : choisir entre l’image directe et l’image après application des shaders.
- Les parcours d’enregistrement, y compris avec shaders, doivent fonctionner hors de l’onglet actif lorsque l’enregistrement n’est pas suspendu.
- Trois choix indépendants pour inclure les éléments de présentation : **menu**, **menu flottant**, **FPS**.
- Les éléments OSD non sélectionnés restent exclus de la vidéo.
- Composer les éléments sélectionnés dans la sortie destinée à l’enregistrement. Il n’est pas nécessaire de transformer l’OSD en shader ni de capturer le bureau.

## Résolution, proportions et cadence

Résolutions proposées : **native**, **720p**, **1080p**, **1440p**, **2160p**. La résolution reste indépendante des codecs et du conteneur. Prévoir le choix des proportions du cadre, notamment **16:9** et **9:16**.

La source est l’image effectivement retenue pour l’enregistrement, avec les shaders si cette option est sélectionnée.

- **Natif** : lorsqu’un changement de dimensions de cette source impose un nouveau format vidéo, finaliser le fichier courant et en ouvrir un nouveau avec les nouvelles dimensions, en conservant la continuité de l’enregistrement.
- **Upscale** : conserver les dimensions de sortie choisies et adapter la nouvelle image à l’intérieur, en respectant ses proportions. Un passage du rendu émulé de 4:3 à 16:9 change le contenu du cadre, pas les dimensions du fichier vidéo 1080p, par exemple.
- Ne pas étirer ou découper automatiquement le jeu pour remplir le cadre.

Prévoir un anticrénelage pendant l’upscaling avec les niveaux **×2, ×4, ×8, ×16**. Il vise à atténuer les effets d’escalier accentués par l’agrandissement, sans prétendre recréer des détails absents. Ces niveaux concernent le traitement d’upscaling, pas l’ajout de MSAA dans les machines. Leur correspondance avec le filtre retenu devra être définie lors de la réalisation.

La cadence est choisie dans une liste, sans saisie numérique arbitraire. Choix proposés : **native**, **30**, **50**, **60**, **120 FPS**, **fréquence de l’écran hôte**. La liste fixe exacte reste à confirmer ; les choix natif, 30, 60 et fréquence hôte ont été discutés explicitement. La fréquence hôte est relevée au démarrage de l’enregistrement.

L’enregistrement reçoit les images indépendamment de leur affichage à l’écran. Une conversion vers une cadence supérieure peut répéter des images et ne doit pas accélérer le jeu ni inventer de nouvelles images intermédiaires.

## Son

- Enregistrer uniquement le son de la machine et ne pas interrompre son écoute.
- Inclure les traitements internes de la machine, tels que son DSP, qui font partie du son produit.
- Case **Inclure les filtres audio** pour les filtres ajoutés par RML.
- Le volume d’écoute et le bouton muet restent indépendants de l’enregistrement.
- Conserver un horodatage commun entre audio et vidéo, y compris lors des pauses et changements de fichier.

## Conteneur, codecs et sélection compatible

La dernière décision remplace les préréglages par plateforme par des sélecteurs directs :

| Sélecteur | Choix à examiner selon les capacités disponibles |
|---|---|
| Conteneur | MKV, AVI, WebM, MP4… |
| Codec vidéo | H.264/AVC, H.265/HEVC, AV1, VP9, MPEG-1, MPEG-2… |
| Codec audio | PCM sans compression, AAC, Opus, MP3, Vorbis, FLAC ; identification du codec Dolby demandé à confirmer |

Ces listes expriment les formats envisagés, pas une promesse de compatibilité de toutes leurs combinaisons. AVI et WAV sont des conteneurs ; x264 et x265 sont des encodeurs de H.264 et HEVC. Le son direct non compressé correspond à PCM.

Le filtrage fonctionne dans les deux sens, sans imposer d’ordre :

- Choisir un conteneur filtre les codecs compatibles.
- Choisir un codec en premier filtre les conteneurs compatibles.
- Chaque choix tient compte de l’ensemble des sélections et des encodeurs effectivement disponibles.
- Ne pas remplacer silencieusement une sélection déjà effectuée.

## Barres de compression

- Une barre vidéo et une barre audio, adaptées au codec et à l’encodeur sélectionnés.
- Des repères rouges délimitent uniquement la **plage recommandée** ; pas de texte explicatif supplémentaire sur cette plage.
- La recommandation recherche un compromis entre qualité conservée, réduction de taille et coût d’encodage.
- Pour le sans-perte, cette plage concerne l’effort d’encodage et le gain de compression : le réglage ne crée pas de pertes.
- Pour PCM, aucune compression à régler.
- Ne pas présenter la position de la barre comme une réduction garantie de la taille du fichier.
- Les correspondances des barres et les plages recommandées doivent être établies pour les encodeurs réellement utilisés, sans seuils inventés.

## Encodage et découpage

- Priorité à un encodeur matériel compatible ; recours au CPU si aucun encodeur matériel utilisable ne permet le codec choisi.
- Encodage indépendant du jeu, sur un worker dédié, avec tampons réutilisables et file bornée.
- Ne pas ajouter de politique de ralentissement du jeu, de saut d’images en surcharge ou d’adaptation automatique des réglages : ces propositions ont été refusées par l’utilisateur.
- Taille maximale d’un fichier configurable **à partir de 100 Mo**.
- Atteindre la limite ne termine pas l’enregistrement : poursuivre dans un nouveau fichier numéroté.
- Conserver en tampon les suites de trames nécessaires au découpage ; écrire dans le fichier suivant ce qui ne tient plus dans le précédent, puis libérer les tampons écrits.
- Coordonner encodage et conteneur pour que chaque fichier soit lisible indépendamment, sans perte de trames ni rupture de synchronisation audio/vidéo.
- Tenir compte de l’audio et des données de finalisation dans la limite. Le fichier précédent peut rester en dessous de la limite ; ne pas imposer son dépassement.
- Finaliser les fichiers et libérer effectivement les encodeurs, workers, tampons et ressources graphiques lors de l’arrêt, de la fermeture et après erreur, dans les blocs de nettoyage appropriés.

## Points techniques restant à établir

- Bibliothèque d’encodage et raccordement aux sorties existantes de l’application.
- Matrice réelle conteneurs/codecs/encodeurs, incluant la variante Dolby souhaitée.
- Paramètres précis des barres, plages recommandées et filtres d’upscaling.
- Nom de base des fichiers et convention de numérotation des parties.
- Méthode de publication/finalisation par conteneur et traitement des erreurs d’encodage. Aucun changement automatique d’encodeur en cours de fichier n’est validé.

## Références techniques consultées

Les décisions utilisateur ci-dessus priment sur les propositions abandonnées pendant la discussion. Les références servent à préciser les capacités des composants lors de la réalisation :

- [Encodeurs et paramètres FFmpeg](https://www.ffmpeg.org/ffmpeg-codecs.html).
- [Conteneurs et segmentation FFmpeg](https://www.ffmpeg.org/ffmpeg-formats.html).
- [Formats audio/vidéo et compatibilité des conteneurs — OBS](https://obsproject.com/kb/audio-video-formats-guide/).
- [Encodage matériel — OBS](https://obsproject.com/kb/hardware-encoding).

Le choix d’un conteneur ou d’une bibliothèque dans ces références ne constitue pas sa sélection pour RML.
