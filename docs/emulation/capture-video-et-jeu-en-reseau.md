# RML — Capture vidéo et jeu en réseau

## Enregistrement et lecture

Permettre d’enregistrer une session depuis la vue Émulation et de relire la vidéo dans RML. Proposer deux sources vidéo au moment de lancer l’enregistrement.

- **Émulation brute** — enregistrer l’image produite par l’émulateur, avec sa définition et sa cadence, avant le traitement vidéo de RML.
- **Émulation avec les effets d’écran** — enregistrer l’image après les réglages d’image, l’échantillonnage et la simulation d’écran sélectionnés. Décider si l’utilisateur peut aussi inclure l’OSD dans la capture.

L’utilisateur choisit le conteneur, le format vidéo et le format audio parmi les combinaisons prises en charge. Il peut aussi enregistrer sans piste audio. Déterminer quels réglages de qualité proposer par format et vérifier que les vidéos produites sont lisibles dans RML avec leur son, y compris lors de la navigation dans la vidéo.

Prévoir un découpage facultatif en fichiers numérotés. L’utilisateur peut fixer une taille maximale par partie, par exemple en Go. Chaque partie doit pouvoir être ouverte séparément. Étudier comment basculer à un point de découpe lisible, en tenant compte de la place nécessaire pour finaliser le fichier, sans perdre d’image ni désynchroniser le son à la jonction.

## Jeu en réseau et manette distante

Étudier une communication entre RML et un client distant, éventuellement un émulateur externe, pour associer une manette distante à un port joueur et jouer à la même partie. Identifier les émulateurs externes avec lesquels on pourra réellement échanger des entrées et synchroniser une session.

Deux approches sont à comparer. Si chaque poste exécute le jeu, associer les pressions et relâchements à des numéros de trame, échanger les entrées dans les deux sens et vérifier régulièrement que les états d’émulation concordent. Il faudra définir les conditions de compatibilité, notamment le jeu, le BIOS, le cœur, les réglages et l’état de départ. Si seul l’hôte exécute le jeu, lui transmettre les entrées du client et renvoyer l’image et le son de la partie au client.

Évaluer dans les deux cas le délai entre l’appui et sa prise en compte, la gestion des paquets perdus, la mise en pause et la reprise après une déconnexion. Prévoir une association explicite des joueurs et retirer les entrées maintenues d’un client lorsqu’il se déconnecte.
