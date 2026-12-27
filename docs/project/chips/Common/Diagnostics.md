# Common / Diagnostics

Revue statique des3sources après le commit de worktree `2b2cb4b93e`. Aucun build, test ou benchmark exécuté.

## Corrections et limites

- Get déplacé des constantes vers GetIdentifier privé dans ChipException, son seul appelant. Neuf constantes publiques conservées.
- Chip.Error.Exception.cs renommé Chip.Exception.cs ; type, namespace, constructeur et propriétés inchangés.
- Enum inchangée0..8. Fallback technique InvalidConfiguration conservé pour code inconnu ; App utilise Unexpected dans ce cas.
- Traduction : ExceptionDescriptionFunctions.Describe(ChipException), ErrorDescriptionResourceKeys et10clés (9catégories+paramètre) présentes dans00-Base et29langues. Aucun texte ajouté.
- Producteurs repérés : LC8951,Holly,SMPC,YGR019A,SCU,R6785,YM6046. Leur logique matérielle complète reste à auditer dans leurs dossiers ; ce rapport ne la déclare pas validée.

## Ordre de travail

- [x] Examiner chaque source et ses routes ; répondre aux19blocs/96questions.
  - [x] Vérifier et corriger `Constants/Chip.Error.Identifiers.cs`.
  - [x] Vérifier et corriger `Contracts/Chip.Exception.cs`.
  - [x] Vérifier et corriger `Enums/Chip.Error.cs`.

## Fichier : Constants/Chip.Error.Identifiers.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : neuf identifiants techniques d’erreur.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Contrat logiciel commun, aucune puce physique.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucun comportement propre à une machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** Identifiants indépendants de App ; la traduction reste chez l’application.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** ChipException utilise ces constantes pour Message ; App utilise l’enum pour traduire.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Une méthode Get mêlée aux constantes a rejoint son seul appelant ChipException.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Les neuf valeurs correspondent au contrat d’erreur et à la sélection du message.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : identifiants de ChipError.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Constantes seules après déplacement de Get.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Pas de fichier par identifiant.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Classe publique de contrat commun, constantes publiques conservées.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Constants/Chip.Error.Identifiers.cs est à sa place.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Neuf valeurs dérivées par nameof, aucune chaîne recopiée.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Identifiants techniques invariants ; dix clés d’affichage dans App présentes dans00-Base et29langues.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** ChipException sélectionne un identifiant à chaque construction d’exception.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Plus de helper Get intermédiaire dans ce fichier.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** App traduit directement le code Error, pas de dépendance inverse.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** Une constante par code.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Constantes de compilation.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucune méthode après correction.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Get déplacé dans l’exception qui l’utilise.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de traitement fréquent.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Constantes réutilisées directement.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Aucune recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Neuf noms d’enum existants.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** À la construction d’exception via les expressions compilées.
- **Cette granularité est-elle nécessaire ?** Oui.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Aucun lot utile.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Pas d’initialisation dynamique.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Aucun effet temporel.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Constantes, pas de recalcul.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Aucune relecture.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** Noms dérivés de l’enum, pas de copie littérale divergente.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Aucune notification.
- **Les états dérivés sont-ils invalidés précisément ?** Aucun cache.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Aucun accès RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** Aucun registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Pas de traduction d’adresse.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Aucune conversion.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie de buffer.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Aucune conversion runtime.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Pas de tableau/delegate/allocation dynamique ajoutée.
- **Les capacités et buffers sont-ils réutilisés correctement ?** Pas de buffer.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** Identifiants utilisés directement par l’exception.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Aucun stockage mutable.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Aucune éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** Pas d’index de média.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de file.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.
- **Les données consommées sont-elles retirées exactement une fois ?** Pas de consommation.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pas de donnée en attente.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas d’attente.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle émulé.
- **Les reliquats et dépassements sont-ils conservés correctement ?** Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune barrière.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Aucun événement matériel.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Immuable, aucun état mutable partagé.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Aucun échange interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Aucune opération runtime.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de travail parallèle.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de vectorisation.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** Pas de publication.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Noms et valeurs des neuf constantes conservés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Aucun helper après déplacement de Get.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun effet.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Aucune continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Aucun contexte.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Pas d’initialisation runtime.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune référence mutable.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Ne produit pas d’exception.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucune erreur traitée ici.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Aucun contrôle.
- **Les validations nécessaires sont-elles placées au bon niveau ?** Code d’erreur défini par les producteurs ; traduction chez App.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** ChipException utilise les mêmes constantes ; namespace conservé.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Get retiré du fichier de constantes, une seule sélection privée dans ChipException.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** API des constantes conservée.
- **La documentation décrit-elle le fonctionnement conservé ?** Séparation et parcours de traduction documentés ; aucun build/test exécuté.


## Fichier : Contracts/Chip.Exception.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : transporter un diagnostic de puce structuré.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Contrat logiciel commun des puces et de leurs consommateurs.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune logique spécifique à une machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** Dépend uniquement de System.Exception et contrats locaux ; App dépend du contrat, pas l’inverse.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Producteurs LC8951,Holly,SMPC,YGR019A,SCU,R6785,YM6046 ; App décrit ChipException.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Une exception commune, pas de nouvelle implémentation.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Error,Component,Parameter,Value sont utilisés par le descripteur App.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune compilation conditionnelle.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Renommé Chip.Exception.cs selon le type réel ChipException.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Constructeur, propriétés et sélection de Message concernent le même diagnostic.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** GetIdentifier rejoint son seul appelant, sans nouveau fichier service.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Type public sealed contractuel ; propriétés en lecture seule ; sélection privée.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Contracts conservé, nom corrigé.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Message choisi depuis ChipErrorIdentifiers, sans texte utilisateur brut.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** App décrit les neuf codes via clés présentes dans00-Base et29langues ; aucun nouveau texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Construction sur erreur de configuration/contexte/opération ; App retrouve ChipException dans sa chaîne.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** La sélection locale remplace l’ancien appel interne Get, pas de nouvelle couche.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Aucun routage vers puce ou machine.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** Même contrat pour tous les producteurs ; App centralise l’affichage.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Enregistre code/composant/paramètre/valeur et Message technique.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Constructeur transporte réellement le diagnostic.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Sélection du message fusionnée à son propriétaire.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Objet créé seulement sur erreur, pas dans traitement normal des échantillons.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Propriétés évitent de parser Message pour identifier le diagnostic.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle dans ChipException.
- **Recommence-t-elle un parcours déjà effectué ?** Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Switch de neuf codes, pas de scan.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Fallback InvalidConfiguration conservé pour code non reconnu ; Error conserve toutefois la valeur d’origine.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par exception, hors traitement normal.
- **Cette granularité est-elle nécessaire ?** Oui.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Pas de lot d’erreurs ajouté.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Données capturées une fois à construction.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Propagation de l’exception relève de ses producteurs.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Message choisi une fois.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** App lit les propriétés structurées.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** Error et Message ont rôles code/identifiant, pas deux états matériels.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Propriétés fixées au constructeur.
- **Les états dérivés sont-ils invalidés précisément ?** Aucun cache.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Aucun accès RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** Aucun registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Pas d’adresse transformée.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Aucun buffer copié.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie de buffers ; Value référence l’objet fourni.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Aucune conversion imposée par le contrat ; un argument valeur peut être boxé par l’appelant.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Allocation d’exception seulement au chemin d’erreur ; pas d’allocation de table/delegate ici.
- **Les capacités et buffers sont-ils réutilisés correctement ?** Pas de buffer propre.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** Diagnostic écrit directement dans les propriétés.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage dupliqué de contexte matériel.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Aucune éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** Pas d’index.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de file.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.
- **Les données consommées sont-elles retirées exactement une fois ?** Pas de consommation cachée.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** L’exception conserve ses propriétés tant que le consommateur la référence.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Aucune attente de reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune barrière.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Pas d’événement matériel déclenché.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Propriétés fixées par instance ; Value peut référencer un objet appartenant à l’appelant.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource empruntée détruite.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de mécanisme de publication interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Message dépend du code ; propriétés enregistrées ensuite.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucun calcul coûteux indépendant.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de vectorisation.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** L’exception doit être construite avant propagation.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Correspondances des neuf codes et constructeur conservés ; aucun gain mesuré.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Contrat de diagnostic, pas de helper matériel.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucune modification d’état invité.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Aucune continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de format de contexte modifié.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec applicable.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Pas de reset/restauration propre.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** N’acquiert aucune ressource externe ; ne détruit pas Value emprunté.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Peut retenir Value par contrat ; producteurs observés passent scalaires/noms, pas de session possédée ici.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Les producteurs l’utilisent sur erreurs/configurations invalides ; pas de contrôle de flux normal ajouté.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Fallback technique pour enum inconnu conservé ; App affiche Unexpected pour code inconnu, aucune traduction inventée.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de journal construit ici.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Pas de nouvelle validation du composant/paramètre ajoutée arbitrairement.
- **Les validations nécessaires sont-elles placées au bon niveau ?** Producteurs choisissent le code ; application traduit et présente.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Même type public, namespace, constructeur et propriétés ; appelants inchangés.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Ancien Chip.Error.Exception.cs retiré ; GetIdentifier défini une fois.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Aucune donnée d’implémentation de puce exposée.
- **La documentation décrit-elle le fonctionnement conservé ?** Renommage, déplacement de sélection et fallback conservé documentés ; aucun build/test exécuté.


## Fichier : Enums/Chip.Error.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : catégories de diagnostic communes.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Contrat logiciel, pas de registre matériel.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune machine ciblée.
- **Respecte-t-il les API publiques et le sens des dépendances ?** Enum indépendante, consommée par Chips et App.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** ChipException, producteurs de diagnostics et descripteur App utilisent le contrat.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Une seule enum commune.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Neuf catégories correspondent aux neuf traductions ; certaines catégories sans producteur courant restent le contrat public existant.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : ChipError.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Un seul groupe de catégories.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Pas de fragmentation.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Enum publique existante, valeurs implicites0..8 conservées.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Enums/Chip.Error.cs est à sa place.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Noms d’enum invariants ; aucune chaîne visible ajoutée.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Les neuf catégories ont des clés de traduction dans App, présentes dans00-Base et29langues.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Codes passés au constructeur ; switch local choisit Message puis App décrit Error.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Aucune couche ajoutée.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Pas de reroutage.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** Même enum pour tous les producteurs.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Neuf valeurs du contrat, pas de méthode.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucune méthode.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Aucun enchaînement.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de traitement fréquent.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Code lu directement, sans parsing de texte.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Aucune recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Ordre et valeurs0..8 inchangés.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** À la construction d’exception via les expressions compilées.
- **Cette granularité est-elle nécessaire ?** Oui.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Aucun lot utile.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Pas d’initialisation dynamique.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Aucun effet temporel.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Constantes, pas de recalcul.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Aucune relecture.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** Noms dérivés de l’enum, pas de copie littérale divergente.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Aucune notification.
- **Les états dérivés sont-ils invalidés précisément ?** Aucun cache.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Aucun accès RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** Aucun registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Pas de traduction d’adresse.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Aucune conversion.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucun buffer.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Enum convertie selon besoin du producteur, aucun changement.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de l’enum elle-même.
- **Les capacités et buffers sont-ils réutilisés correctement ?** Aucun buffer.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** Valeur enregistrée dans Error.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Aucun stockage mutable.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Aucune éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** Pas d’index de média.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de file.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.
- **Les données consommées sont-elles retirées exactement une fois ?** Pas de consommation.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pas de donnée en attente.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas d’attente.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle émulé.
- **Les reliquats et dépassements sont-ils conservés correctement ?** Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune barrière.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Aucun événement matériel.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Immuable, aucun état mutable partagé.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Aucun échange interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Switch du message dépend du code.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de travail parallèle.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de vectorisation.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** Code livré avec l’exception.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Enum inchangée, pas de renumérotation.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Aucun helper après déplacement de Get.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun effet.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Aucune continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Aucun contexte.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Pas d’initialisation runtime.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune référence mutable.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Ne lève pas d’exception.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Valeur inconnue conservée dans Error ; sélection technique existante et fallback App documentés.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Pas de contrôle dans l’enum.
- **Les validations nécessaires sont-elles placées au bon niveau ?** Validation des données métier chez producteurs, présentation chez App.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Enum/type/namespace inchangés.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Aucun doublon.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Contrat public conservé.
- **La documentation décrit-elle le fonctionnement conservé ?** Neuf catégories et traductions vérifiées statiquement ; aucun build/test.

## Réexamen demandé : utilité et coût du diagnostic commun

- [x] Examiner ChipException, ChipError, les13fichiers contenant ses constructions dans Chips et le traitement de localisation App ; consigner le bénéfice réel sans inventer un gain de calcul.

**Bloc2 — Le fichier et ses méthodes sont-ils effectivement utilisés ?** Oui : configuration, connexions matérielles, capture/restauration de contextes dans YM6046, R6785, SCU, LC8951, YGR019A, SMPC, Holly, ArrayPointer et banque de registres restante.

**Bloc18 — Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** ChipException ne journalise rien. Les constructions examinées sont conditionnées par une erreur et immédiatement levées. La localisation est effectuée dans Exception.Description.Functions.Describe après réception de l’exception, pas dans les accès matériels réussis.

**Bloc4 — Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Le diagnostic contient code, composant et paramètres, sans delegate ni service externe appelé depuis la puce. Les couches supérieures interprètent ces données.

Décision : conserver ce contrat d’erreur commun pour le diagnostic structuré et la traduction hors des puces. Il ne constitue pas une optimisation du calcul émulé et aucun gain de vitesse ne lui est attribué. Supprimer ce contrat supprimerait son utilité de diagnostic ou dupliquerait son interprétation ; ce bénéfice fonctionnel est distinct d’un gain de performances. Aucun build, test ou benchmark exécuté.

## Conclusion du réexamen des trois fichiers Diagnostics

- [x] Examiner Constants/Chip.Error.Identifiers.cs et ses références, en complément des contrats et sites d’erreur déjà examinés.

**Bloc2 — Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Les neuf identifiants sont référencés par ChipException.GetIdentifier. Ils correspondent aux valeurs du contrat ChipError et n’instancient aucun objet à chaque accès. Aucun identifiant inutilisé dans ce catalogue.

**Bloc3 — Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** ChipException et ChipError constituent le contrat transmis hors de Chips pour interprétation/localisation. ChipErrorIdentifiers est aussi public dans l’API existante, bien que ses références internes trouvées soient limitées à GetIdentifier ; aucune visibilité n’est modifiée sur la seule absence de consommateur local. Aucun détail d’une puce n’est exposé par ces identifiants.

**Bloc10 — Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Les identifiants sont des chaînes constantes nameof ; aucune résolution de ressources, delegate, collection ou formatage dans leurs lectures. L’objet exception et ses paramètres sont créés uniquement sur les branches d’erreur examinées.

Décision : conserver les trois fichiers pour leur responsabilité de diagnostic commun effectivement utilisée par plusieurs familles et par l’application. Ce service n’accélère pas le calcul invité ; son utilité est fonctionnelle et son traitement ne s’insère pas dans les accès réussis examinés. Aucun changement de code supplémentaire justifié par cette vérification ; aucune mesure ou validation d’exécution revendiquée. Réexamen de ces trois fichiers terminé statiquement ; le reste de Common demeure à traiter.

## Comparaison des consommateurs et non-consommateurs

- [x] Comparer les erreurs directes RF5C164/MOS6502, ChipException et MultithreadingException sur leur contenu et leur coût structurel.

| Chemin | Usage observé | Travail et données ajoutés | Décision |
|---|---|---|---|
| RF5C164.Context | ArgumentException pour taille/contexte invalide | Exception système directe avec nom de paramètre | Ne pas imposer une couche supplémentaire au seul motif de mutualisation |
| MOS6502 | ArgumentOutOfRangeException et InvalidOperationException pour arguments, mode ou phase invalides | Exception système directe | Les contrôles d’API ou invariants restent explicites chez leur propriétaire |
| ChipException | Erreurs matérielles/configuration/contexte identifiées par code et composant | Sélection d’identifiant et stockage de Error,Component,Parameter,Value lors de l’erreur ; localisation ensuite dans App | Contrat fonctionnel commun, aucun gain de calcul revendiqué |
| MultithreadingException | Erreurs du cycle de vie des sessions/workers | Définition du diagnostic et interface dédiée ; hérite d’InvalidOperationException | Contrat de service spécialisé, pas de fausse identité de puce |

Le motif de non-utilisation n’est donc pas nécessairement un retard d’optimisation : les informations transmises et les contrats d’exception diffèrent. Aucune construction de diagnostic n’est ajoutée aux branches réussies par cette comparaison. Répliquer ChipException dans chaque puce ne retirerait pas les données nécessaires à son contrat, tandis qu’imposer ce type à toute validation directe ajouterait des données sans nécessité établie. Conserver ce contrat n’est pas présenté comme une amélioration de vitesse. Aucun test/build/benchmark exécuté ; aucune modification fonctionnelle imposée aux non-consommateurs.
