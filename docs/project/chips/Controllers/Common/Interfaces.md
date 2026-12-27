# Controllers / Common / Interfaces

Revue statique, sans build, test ni benchmark. Quatre fichiers au départ, aucun fichier racine du dossier Common. Les consommateurs matériels sont HD63463 et le contrôleur ATA PIO du SDK ; le SDK réalise les adaptations vers MediaEngine. Les contrôleurs Intel8271 et WD177x emploient des broches et flux de cellules, pas ce contrat de secteurs. Aucun gain CPU n’est déduit du seul emplacement commun.

## Ordre de travail

- [x] Examiner les contrats communs et leurs routes, dans l’ordre des fichiers.
  - [x] Retirer la séparation de géométrie sans consommateur autonome.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Common/Interfaces/IDisk.Sectors.cs` : retirer l’héritage IDiskGeometry et ajouter directement ses cinq propriétés SectorSize, SectorCount, Cylinders, Heads et SectorsPerTrack, sans changer leurs types.
    - [x] Supprimer `src/RetroMediaLab.Chips/Controllers/Common/Interfaces/IDisk.Geometry.cs` après vérification de ses références src/tests, sans changer les fournisseurs de géométrie.
  - [x] Documenter le retrait de `Interfaces/IDisk.Geometry.cs` et ses routes dans ce rapport.
  - [x] Documenter les 19 blocs/96 questions de `Interfaces/IDisk.Sector.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Retirer du contrat matériel la surcharge non consommée par les contrôleurs.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Common/Interfaces/IDisk.Sectors.cs` et `src/RetroMediaLab.Emulation/Interfaces/IEmulationDiskImage.cs` : déplacer la surcharge WriteSector(index, data, deletedDataMark) et son comportement existant vers le contrat média SDK ; conserver la lecture et l’écriture matérielles ordinaires et toutes les implémentations existantes.
  - [x] Documenter les 19 blocs/96 questions de `Interfaces/IDisk.Sectors.cs` et corriger les défauts constatés dans ce fichier et ses routes.
  - [x] Isoler les valeurs de position non précisée du contrat.
    - [x] Créer `src/RetroMediaLab.Chips/Controllers/Common/Constants/Drive.Signal.Constants.cs` avec DriveSignalConstants interne, UnspecifiedSector=-1 et UnspecifiedLogicalBlock=-1L ; employer ces constantes dans `Interfaces/IDrive.Signals.cs` et dans les deux implémentations de tests `tests/RetroMediaLab.Chips.Tests/Shared/TestDriveSignals.cs` et `tests/RetroMediaLab.LocalEmulationTests/Controllers/ATA/PIO/AtaPio.Tests.cs`.
    - [x] Modifier `src/RetroMediaLab.Emulation/Services/EmulationMediaProcessingService.Drives.cs` : retirer les valeurs optionnelles du relais privé DriveMechanics.Seek, dont les appels utilisent le contrat IDriveSignals ; conserver ses quatre arguments et son transfert.
  - [x] Documenter les 19 blocs/96 questions de `Interfaces/IDrive.Signals.cs` et corriger les défauts constatés dans ce fichier et ses routes.

## Fichier : Interfaces/IDisk.Geometry.cs — supprimé

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Cinq propriétés de géométrie, toujours consommées au travers de IDiskSectors.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Aucun consommateur autonome dans src/tests ; seul IDiskSectors héritait de ce type. Les cinq propriétés rejoignent IDiskSectors sans changement de type ou de fournisseur.

### Bloc 3 — Découpage et nommage

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Oui : séparation retirée. Aucun appel de propriété ajouté ou supprimé dans les fournisseurs et consommateurs. L’interface de géométrie est supprimée ; aucun gain de vitesse annoncé. Questions arrêtées pour le fichier supprimé, conformément à la directive.

## Fichier : Interfaces/IDisk.Sector.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : vue en lecture des données et attributs enregistrés d’un secteur.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Contrat sectoriel partagé par HD63463 et ATA PIO du SDK ; aucune particularité de machine.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucun nom de format, conteneur, chemin ou service MediaEngine.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Chips ne référence pas MediaEngine ; le SDK réalise la projection des données.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** HD63463 lit données/intégrité/codes ; ATA lit les données/intégrité ; le SDK préserve les attributs lors de la matérialisation.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Une vue commune, pas une seconde copie des données de secteur.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Les treize propriétés sont consommées ou retransmises par la projection SDK et sa matérialisation ; pas de suppression de diagnostics enregistrés.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : IDisk.Sector.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Identité, données et attributs physiques du même secteur.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Un contrat pour la vue, sans fichier par propriété.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Interface publique dans Controllers.Common.Interfaces.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Interfaces du contrat de contrôleurs ; aucune puce particulière imposée par son contenu.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Aucune valeur matérielle en brut dans le contrat.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** ReadSectorAsync renvoie cette vue ; HD63463 et ATA la consomment ; EmulationDiskSectorView projette MediaDiskSector.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Une projection d’interface vers le secteur canonique ; accès ReadOnlyMemory sans conversion de conteneur.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Les contrôleurs ne demandent pas au secteur de lire un fichier ou de fermer le média.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Intel8271 et WD177x reçoivent des cellules/broches ; ils ne réalisent pas le même échange sectoriel, donc leur absence de ce contrat n’est pas une preuve de défaut.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans les getters de la vue SDK.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Propriétés en lecture seule ; bool? distingue inconnu, valide et invalide.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucune méthode de traitement dans cette interface.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Les treize valeurs appartiennent à la même vue ; pas de fusion avec la session de média propriétaire.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Aucun calcul CRC/ECC imposé par un getter.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Le résultat porte les attributs déjà lus, sans demander un second secteur.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle dans le contrat ou les getters de la projection.

- **Recommence-t-elle un parcours déjà effectué ?** Aucun parcours du secteur pour exposer Data.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Aucune recherche.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Tailles de données vérifiées par les consommateurs avant leurs copies/calculs ; la vue ne fabrique pas une taille.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste dans la vue.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Une vue par lecture sectorielle dans l’adaptateur courant, getters lors du traitement de ce secteur.

- **Cette granularité est-elle nécessaire ?** Les contrôleurs sectoriels consomment les attributs d’un secteur ; les contrôleurs à flux suivent une autre granularité.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Aucun regroupement de secteurs imposé par la vue.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** La vue garde le secteur source ; pas d’ouverture de fichier par propriété.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** La vue n’avance ni pointeur de bus ni temps émulé.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Les getters de la projection renvoient les valeurs du secteur source sans recalcul.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Les consommateurs interrogent les propriétés dont ils ont besoin ; aucun scan par getter.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Pas de copie de payload ; les codes et préfixes sont aussi des ReadOnlyMemory.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Aucune notification.

- **Les états dérivés sont-ils invalidés précisément ?** Pas de cache dérivé dans la vue.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Mémoires en lecture transmises directement ; aucun accès de registre via banque générique.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Lire un attribut ne déclenche pas d’accès à un registre du contrôleur.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** CHS, index logique et données sont distincts ; aucun mapping de machine dans le contrat.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de conversion de boutisme dans la projection.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Les consommateurs copient les données dans leurs buffers matériels quand leur protocole le requiert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** La projection SDK ne copie ni Data, ni RecordedErrorCheckCode, ni RecordedDataPrefix.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Matérialisation conserve les mêmes mémoires ; si la vue provient du SDK, elle rend directement son secteur Source.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Une allocation EmulationDiskSectorView par lecture dans le relais courant ; aucune allocation par getter. Ce coût n’est pas présenté comme un gain.

- **Les capacités et buffers sont-ils réutilisés correctement ?** La vue emprunte les mémoires du fournisseur ; elle ne loue pas de buffer.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Aucun buffer intermédiaire de copie ajouté par ce contrat.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache de secteurs dans cette interface.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Materialize reconnaît sa propre vue et réutilise Source au lieu de reconstruire le secteur canonique.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Aucun stockage mutable commun ajouté.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Aucune éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Pas de table indexée dans la vue.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de file.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation locale.

- **Les données consommées sont-elles retirées exactement une fois ?** La vue ne consomme aucun octet du bus à la lecture d’une propriété.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Les mémoires restent sous la responsabilité du fournisseur ; la vue ne les libère pas.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Aucune transaction annulée par le contrat de secteur.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité dans les getters.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Aucun reliquat.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance calculée.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente dans la vue ; la lecture de secteur relève du fournisseur et de ses consommateurs.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Pas d’événement délivré par ces propriétés.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** La taille du secteur ne constitue pas un quantum machine imposé par ce contrat.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Chaque vue porte un secteur ; aucun état global de puce.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread choisi ou créé.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou dans les getters SDK.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** La vue n’ouvre ni ne ferme le média.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** ReadOnlyMemory ne garantit pas l’immuabilité du tableau sous-jacent ; le propriétaire sérialise les accès à son image.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Contrôles du HD63463 dépendent des données, du préfixe et du code enregistré ; ATA dépend des données et de l’indication d’intégrité.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune sérialisation indépendante ajoutée par la vue.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de calcul à vectoriser dans les getters ; calculs d’erreur dans leurs propriétaires.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Aucune publication à différer.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Attributs optionnels conservés sans transformer inconnu en valide.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Getters de données sans effet de bus ; traitements d’erreur restent dans les contrôleurs.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucune invalidation des mémoires dans la vue.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Aucune continuation native.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Aucun contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Ce contrat n’ajoute pas de repli dynarec.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Vue liée au secteur source ; sa création ne réinitialise pas le contrôleur.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle, abonnement ou ressource native possédé par cette interface ; le média est fermé par son propriétaire.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucun cache vidé.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune ressource matérielle recréée par un getter.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune fermeture automatique de l’image à la fin de vie de la vue.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Aucune exception comme contrôle fréquent dans les getters SDK.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Diagnostics et validités optionnels transmis tels quels, sans masquer les erreurs enregistrées.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal dans le contrat.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Contrôles de longueur nécessaires dans les consommateurs ; pas de validation dupliquée dans chaque getter.

- **Les validations nécessaires sont-elles placées au bon niveau ?** La vue décrit ; les contrôleurs décident des statuts matériels à partir de ces données.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Contrat et implémentation SDK examinés ; aucune référence à modifier.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Pas d’ancienne vue concurrente créée.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Contrat sans connaissance de conteneur, d’application ou de puce précise.

- **La documentation décrit-elle le fonctionnement conservé ?** Fichier conservé ; coût de l’objet adaptateur identifié, aucun gain CPU universel revendiqué et aucun build/test exécuté.

## Fichier : Interfaces/IDisk.Sectors.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : accès sectoriel et géométrie nécessaires aux contrôleurs de blocs.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Contrat matériel commun à HD63463 et ATA PIO du SDK, pas une implémentation de lecteur ou de fichier.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucun choix de machine ni nom de format.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Le SDK fournit l’image compatible avec ce contrat ; Chips ne référence pas MediaEngine.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** HD63463 utilise lecture/écriture et ordre des secteurs ; ATA utilise accès par blocs et géométrie ; IEmulationDiskImage implémente ce contrat.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** IDiskGeometry sans consommateur autonome supprimé ; ses cinq propriétés sont intégrées ici.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Surcharge avec deletedDataMark non consommée par les deux contrôleurs déplacée vers le contrat média SDK.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : interface d’accès à plusieurs secteurs.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Géométrie, recherche et accès appartiennent à la même session matérielle empruntée.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Fusion de la géométrie et retrait de la surcharge média sans ajouter de nouvelle interface.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Interface publique dans Controllers.Common.Interfaces.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Contrat matériel sans dépendance de format ou de puce précise.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Aucune valeur en brut.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible ; l’exception standard de la surcharge déplacée reste dans le SDK.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** HD63463 parcourt l’ordre physique de piste et lit les secteurs ; ATA lit/écrit des blocs ; SDK transmet à IMediaRuntimeDisk.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** IEmulationDiskImage est directement compatible : pas d’adaptateur de session supplémentaire propre à chaque contrôleur. La vue de secteur reste une projection allouée par le SDK.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Les formats et la persistance restent dans le SDK/MediaEngine, pas dans les implémentations de puce.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Intel8271/WD177x reçoivent des flux de cellules et broches. Les remplacer par cette interface sectorielle changerait la frontière matérielle, sans preuve de gain.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Le contrat ne déclenche aucun callback implicite.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Lecture potentiellement différée, index logique et données readonly ; WriteSector ordinaire reçoit le contenu ; propriétaire garde la possession de l’image.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucun helper de traitement dans le contrat courant.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Géométrie et accès regroupés ; surcharge média déplacée sans changer le contrat matériel ordinaire.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Chemin de lecture SDK déjà disponible immédiatement via ValueTask ou différé selon le fournisseur.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Une lecture produit la vue complète ; GetTrackSectors fournit l’ordre existant, sans demander un secteur pour chaque identifiant.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle dans le contrat.

- **Recommence-t-elle un parcours déjà effectué ?** Aucun parcours imposé par une déclaration d’interface.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Recherche effectuée par le fournisseur, pas dupliquée ici.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Les consommateurs et le fournisseur valident les tailles et indices ; aucun nouvel index fabriqué.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** GetTrackSectors retourne l’ordre enregistré, identifiants dupliqués compris.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Une lecture par secteur demandé ou fragment dans les contrôleurs ; pas de lecture par getter de géométrie dans l’interface.

- **Cette granularité est-elle nécessaire ?** Granularité sectorielle adaptée aux deux consommateurs actuels, pas universelle à toutes les puces.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Les appels peuvent utiliser l’ordre de piste existant ; aucun regroupement ignorant les effets du contrôleur ajouté.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** L’image reste attachée pendant plusieurs commandes.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Le contrat n’avance pas le temps émulé et n’impose pas la durée d’un secteur.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Géométrie obtenue du fournisseur, pas reconstruite ici.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** ATA conserve sectorSize pendant son opération ; pas de table commune reconstruite par accès.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Fusion de géométrie sans copie de valeurs : propriétés toujours fournies par la même image.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Changements d’image observés par les contrôleurs ; contrat sans notifications ajoutées.

- **Les états dérivés sont-ils invalidés précisément ?** Pas de cache commun dans ces déclarations.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** ReadOnlyMemory pour la lecture et ReadOnlySpan pour l’écriture ; aucun buffer de banque générique.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Les contrôleurs restent propriétaires de leurs registres et interruptions.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** FindSector distingue identité CHS et index ; GetTrackSectors préserve l’ordre physique.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de conversion de conteneur dans le contrat.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Les buffers matériels des contrôleurs conservent leurs copies nécessaires au protocole ; le contrat n’en ajoute pas.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie de données dans l’interface ; la projection SDK partage les mémoires du secteur source.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Le SDK conserve la géométrie fournie sans la déduire d’une seule capacité.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** ValueTask évite une Task supplémentaire sur la branche déjà disponible ; une vue secteur est quand même allouée. Une lecture différée entraîne une attente dans les consommateurs actuels.

- **Les capacités et buffers sont-ils réutilisés correctement ?** L’image et ses données restent sous leur propriétaire ; pas de buffer commun ajouté.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** WriteSector transmet le span au fournisseur sans copie imposée par la signature.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache imposé par le contrat.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Ordre de piste fourni par le backend, pas recalculé dans l’interface.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Un contrat permet d’utiliser la même session pour les deux consommateurs, sans modèle de disque parallèle.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Changement de média traité par les propriétaires des contrôleurs.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Aucune politique d’éviction dans le contrat.

- **Les index correspondent-ils aux éléments réellement disponibles ?** La lecture utilise l’index renvoyé par les recherches du fournisseur.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de file dans l’interface.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Aucune politique de saturation introduite.

- **Les données consommées sont-elles retirées exactement une fois ?** Les ValueTask sont consommées une seule fois par les branches immédiate/différée des lecteurs.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** L’ordre des demandes dépend du contrôleur ; le contrat ne réordonne pas les secteurs.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Annulation transmise au fournisseur par CancellationToken ; aucun succès fabriqué.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité par le contrat.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Budgets et délais restent dans les contrôleurs et leurs machines.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance calculée ici.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Les lecteurs HD63463 et ATA attendent synchroniquement une lecture réellement différée via AsTask/GetAwaiter/GetResult ; le contrat ne garantit donc pas un chemin sans attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Aucune publication de signal imposée ici.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Un secteur n’est pas défini comme quantum de scheduler dans ce contrat.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Session empruntée ; accès et données appartiennent au fournisseur.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** L’interface ne crée aucun thread ; les contrôleurs s’exécutent sous leur propriétaire.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou dans le contrat.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas d’ouverture/fermeture d’image par appel de propriété.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Le SDK indique que le propriétaire sérialise les accès ; aucune concurrence ou publication supplémentaire ajoutée.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Adresse et fragments dépendent de la géométrie ; lecture-modification-écriture partielle dépend du secteur existant.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune sérialisation indépendante imposée par l’interface.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de calcul à vectoriser dans ces déclarations.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** La lecture doit être disponible avant sa consommation ; aucune publication anticipée inventée.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Bool d’intégrité, ordre et géométrie sont conservés sans arrondi ou synthèse.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Lecture et écriture déclarées distinctement ; aucun effet de registre matériel caché dans le contrat.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Retrait de la surcharge média ne supprime pas l’écriture ordinaire ; géométrie reste accessible au même fournisseur.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Une ValueTask lue une fois, pas une relance de l’accès pour son résultat.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Aucun contexte natif dans ce contrat.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Ce contrat ne compense pas une limite de dynarec.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Attachement et changement d’image restent dans les propriétaires ; ce contrat ne ferme ni ne restaure le média.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Pas d’IDisposable matériel imposé : les contrôleurs empruntent ; IEmulationDiskImage porte la fermeture par son propriétaire.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucun cache vidé ici.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Reset du contrôleur ne reconstruit pas l’image dans ce contrat.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Références d’image actualisées par les contrôleurs ; aucune migration ou copie de fichier ajoutée.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Aucune exception de boucle dans le contrat courant ; erreurs des fournisseurs propagées par les lecteurs.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** La surcharge média conserve son refus de marque non prise en charge dans IEmulationDiskImage ; pas d’écriture silencieusement marquée dans Chips.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal dans le contrat.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Pas de contrôle de géométrie répété à chaque déclaration ; validations dans les opérations concernées.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Fournisseur valide les accès ; contrôleur conserve ses vérifications de taille et statuts matériels.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Aucun usage de IDiskGeometry restant ; SDK garde la surcharge de marque et son implémentation ; signatures ordinaires inchangées.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Interface de géométrie et corps de surcharge retirés de Common ; aucun contrat en doublon créé.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Contrat courant limité à la géométrie et aux accès réellement consommés par les deux contrôleurs.

- **La documentation décrit-elle le fonctionnement conservé ?** Rangement de responsabilités documenté ; allocation de vue et attente différée signalées, aucun gain CPU universel revendiqué et aucun build/test exécuté.

## Fichier : Interfaces/IDrive.Signals.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : commandes de moteur, activité et position d’un lecteur emprunté.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Contrat de sortie partagé par HD63463 et ATA PIO ; la machine fournit le lecteur.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune connaissance de profil sonore, de fenêtre ou de format.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Chips émet seulement des commandes ; le relais SDK raccorde le fournisseur de mécanique.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** HD63463 transmet ses positions atteintes ; ATA commande moteur, activité et position ; SDK implémente via IEmulationDriveMechanics.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Une seule interface de ces commandes, pas une implémentation de lecteur commune ajoutée.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Les trois commandes sont utilisées ; les deux valeurs de position non précisée sont nommées dans les constantes.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : signaux de lecteur.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Moteur, activité et position du même lecteur emprunté.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Un contrat court ; aucune interface par commande.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Interface publique dans Controllers.Common.Interfaces.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Interfaces du raccordement ; aucun service audio implémenté dans Chips.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Correction : défauts de secteur/bloc non précisés isolés dans Constants/Drive.Signal.Constants.cs.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible ; noms de constantes techniques seulement.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** ATA transmet les commandes aux débuts/fins de transferts et déplacements ; HD63463 fournit les positions ; le relais SDK appelle IMediaDriveMechanics.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Un relais SDK vers le fournisseur ; aucune copie de données de disque.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Pas d’appel de puce vers le moteur audio ou un lecteur concret ; raccordement par contrat fourni.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Intel8271/WD177x exposent des broches et pas à pas ; leurs machines raccordent ces autres signaux sans utiliser automatiquement cette interface CHS/bloc.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** L’interface n’impose aucun rappel ; méthodes void du fournisseur.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** SetMotor et SetActivity transmettent des niveaux ; Seek transmet une position avec adresses optionnelles non précisées.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Les trois commandes ne représentent pas le même effet.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Aucune commande composite moteur/seek imposée à tous les consommateurs.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Aucun traitement de profil ou de PCM inclus ici.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Aucune réponse retournée ; le contrôleur conserve son propre état matériel.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle dans le contrat ou le relais SDK.

- **Recommence-t-elle un parcours déjà effectué ?** Aucun parcours du disque pour signaler Seek.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Aucune recherche.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Valeurs par défaut inchangées à -1 ; coordonnées et bloc conservent leurs types.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Commandes aux points d’activité et de position des contrôleurs, pas une simulation de chaque signal électrique.

- **Cette granularité est-elle nécessaire ?** Granularité choisie par le consommateur ; ce contrat ne crée pas de boucle par cellule.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Le fournisseur de mécanique gère ses niveaux et événements ; aucun lot de commandes réordonné ici.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Relais et fournisseur conservés pendant la vie du lecteur.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Le signal de position reste lié aux décisions du contrôleur, sans modification de son temps émulé.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de calcul dupliqué dans le contrat.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** ATA conserve sa référence Signals lors de l’attachement ; HD63463 utilise son fournisseur de lecteur.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Pas de copie de l’état du lecteur dans l’interface.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Les notifications réelles appartiennent au fournisseur ; pas de compteur commun ajouté.

- **Les états dérivés sont-ils invalidés précisément ?** Pas de cache.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Aucun accès RAM ni média.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Aucun accès à un registre d’une autre puce.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** CHS et bloc logique sont transmis distinctement ; adresse non fournie reste -1.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Aucune conversion de contenu disque.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie de buffer de données ou de PCM dans ce contrat.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Le relais SDK construit un MediaDrivePosition readonly record struct ; pas d’objet de position alloué pour ce passage.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de commande imposée par l’interface ; coûts propres aux événements du fournisseur non mesurés ici.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Relais conservé ; pas de buffer commun ajouté.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Position passée directement au fournisseur de mécanique.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Aucun état stocké dans le contrat.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Aucune éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Pas de table indexée.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de file dans l’interface.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Aucune saturation imposée.

- **Les données consommées sont-elles retirées exactement une fois ?** Pas de consommation de données de média.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Ordre d’appel conservé dans le relais.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Reset/arrêt des opérations gérés par le propriétaire ; le contrat n’annule pas des transactions de bus.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité dans les déclarations.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Aucun reliquat.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance calculée ici.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente dans le relais ; le fournisseur reste responsable de son traitement.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Le contrat n’émet pas d’interruption ni de fin de commande de contrôleur.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Lecteur emprunté ; la puce ne le possède pas.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread choisi ou créé.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou dans le contrat ou le relais.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune acquisition de lecteur par commande ; références fournies par le propriétaire.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication interthread ajoutée.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Position issue du contrôleur ; lecteur distinct fourni par unité.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune sérialisation indépendante imposée.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de calcul vectorisable dans ces déclarations.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Niveaux et positions transmis au point de leur appel.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Valeurs par défaut, types et ordre de transfert conservés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Commandes sans effet de registre implicite dans le contrat.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun reset de média ou de contrôleur par un setter de signal.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Aucune continuation native.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Aucun contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de repli dynarec.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Attachement, éjection et destruction restent sous le propriétaire du lecteur ; pas de durée de vie créée par ces commandes.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle/thread possédé par l’interface ; la puce ne libère pas le lecteur emprunté.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucun cache vidé ici.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucun objet lecteur reconstruit par changement d’activité.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Changements de lecteur actualisent les références côté contrôleur/machine, pas via un singleton commun.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Aucune exception de boucle imposée par le contrat.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Le contrat n’avale pas les erreurs du fournisseur.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal dans le relais SDK.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Pas de validation de position dupliquée dans l’interface.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Le contrôleur valide sa commande matérielle ; le fournisseur reçoit la position atteinte.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Interface et deux implémentations de tests utilisent les mêmes constantes ; relais privé SDK ne répète plus les valeurs optionnelles.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Aucun second contrat ajouté ; signatures à quatre paramètres inchangées.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Contrat limité aux trois commandes, sans service audio ni fichier exposé.

- **La documentation décrit-elle le fonctionnement conservé ?** Défauts nommés, valeurs conservées ; aucun gain de vitesse annoncé et aucun build/test exécuté.

## Contrôle de couverture

- [x] Modifier `docs/project/chips/Controllers/Common/Interfaces.md` avec la correspondance des fichiers actuels et des questions, après contrôle des références et du diff.

Trois interfaces actuelles, chacune documentée par les 19 blocs/96 questions dans l’ordre exact, plus le retrait de IDiskGeometry. La géométrie conserve ses fournisseurs ; la surcharge de marque conserve son API côté SDK. Les différences avec les contrôleurs à flux, l’allocation de vue et l’attente de lecture différée sont explicitées ; aucune accélération universelle n’est annoncée.

Contrôle de diff sans erreur sur le périmètre modifié ; aucun build, test ou benchmark exécuté.
