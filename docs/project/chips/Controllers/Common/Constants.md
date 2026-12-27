# Controllers / Common / Constants

Valeurs du contrat de signaux de lecteur. Revue statique, sans build, test ni benchmark.

## Ordre de travail

- [x] Examiner les constantes associées à la revue des interfaces.
  - [x] Documenter les 19 blocs/96 questions de `Constants/Drive.Signal.Constants.cs` et corriger les défauts constatés dans ce fichier et ses routes.

## Fichier : Constants/Drive.Signal.Constants.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : valeurs par défaut de position non précisée pour les signaux de lecteur.

- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Constantes internes du contrat commun IDriveSignals.

- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune valeur propre à une machine ou à une puce.

- **Respecte-t-il les API publiques et le sens des dépendances ?** Valeurs intégrées aux paramètres optionnels publics sans exposer la classe interne.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** IDriveSignals et les deux implémentations de tests utilisent ces constantes.

- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Défauts en brut retirés du contrat et des deux implémentations ; relais privé SDK ne redéfinit plus de valeurs optionnelles.

- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Deux constantes de types différents pour secteur int et bloc long.

- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : constantes des signaux de lecteur.

- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Valeurs par défaut du même appel Seek.

- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Deux constantes regroupées, pas de fichier par valeur.

- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Classe et membres internes dans Controllers.Common.Constants.

- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Fichier de constantes distinct des interfaces.

- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Valeurs -1 et -1L isolées et nommées.

- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Le compilateur insère les défauts lorsque le consommateur omet secteur ou bloc logique.

- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Aucun helper exécuté ni conversion d’objet.

- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Aucun routage.

- **Plusieurs chemins réalisent-ils la même opération différemment ?** Même définition pour contrat et implémentations de tests ; pas de copie d’état.

- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Constantes de compilation signifiant adresse non précisée.

- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucune méthode.

- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Aucun enchaînement.

- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Aucun traitement fréquent.

- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Valeurs substituées à la compilation.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle.

- **Recommence-t-elle un parcours déjà effectué ?** Aucun parcours.

- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Aucune recherche.

- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Valeurs représentables dans int et long ; mêmes défauts qu’avant.

- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Utilisation à la compilation des appels avec arguments omis.

- **Cette granularité est-elle nécessaire ?** Pas de travail par appel pour consulter une constante.

- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Aucun lot.

- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Aucune initialisation dynamique.

- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Aucun effet temporel.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Aucun recalcul.

- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Aucun registre relu.

- **Maintient-on plusieurs copies d’une information sans nécessité ?** Une définition par défaut, pas d’état mutable partagé.

- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Aucune notification.

- **Les états dérivés sont-ils invalidés précisément ?** Aucun cache.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Aucun accès RAM.

- **Les accès aux registres matériels conservent-ils leurs effets ?** Aucun effet de registre.

- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Position non précisée, pas une adresse physique mappée.

- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Aucune lecture répétée.

- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie.

- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Types int et long correspondants aux paramètres du contrat.

- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation.

- **Les capacités et buffers sont-ils réutilisés correctement ?** Aucun buffer.

- **Un résultat peut-il être écrit directement dans sa destination finale ?** Valeurs directement intégrées aux appels.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.

- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction.

- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Aucun état stocké.

- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune invalidation.

- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Aucune éviction.

- **Les index correspondent-ils aux éléments réellement disponibles ?** Pas de table indexée.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de file.

- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.

- **Les données consommées sont-elles retirées exactement une fois ?** Aucune consommation ici.

- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Aucune donnée en attente.

- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Aucune reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité.

- **Les reliquats et dépassements sont-ils conservés correctement ?** Aucun reliquat.

- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance.

- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune attente.

- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Aucun événement.

- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Constantes immuables partageables, pas d’état de puce global.

- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread.

- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.

- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource.

- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Aucune publication mutable.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Aucune dépendance d’exécution entre les deux valeurs.

- **Quelles opérations indépendantes sont inutilement sérialisées ?** Aucune sérialisation.

- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de calcul dynamique à vectoriser.

- **Peut-on différer une publication jusqu’à sa consommation effective ?** Aucune publication.

- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Valeurs et types publics des paramètres conservés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Aucun helper avec effets.

- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun effet natif déclaré.

- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Aucune continuation.

- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Aucun contexte natif.

- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Aucun état à initialiser ou restaurer.

- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource.

- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucun cache.

- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Aucune allocation au reset.

- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune référence de ressource.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Aucune exception.

- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucun repli.

- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.

- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Aucun contrôle dynamique.

- **Les validations nécessaires sont-elles placées au bon niveau ?** Valeurs fixes de contrat ; pas de validation d’adresse dans ces déclarations.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Alias explicites ajoutés à l’interface et aux deux fichiers de tests amis de Chips.

- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Défauts en brut retirés des trois déclarations concernées.

- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Classe interne ; valeurs effectives des paramètres publics toujours -1.

- **La documentation décrit-elle le fonctionnement conservé ?** Constantes isolées sans changement d’exécution ; aucun build/test ni gain de vitesse annoncé.

## Contrôle de couverture

- [x] Modifier `docs/project/chips/Controllers/Common/Constants.md` avec la correspondance des fichiers actuels et des questions, après contrôle des références et du diff.

Un fichier actuel, documenté par les 19 blocs/96 questions dans l’ordre exact. Valeurs effectives et types des paramètres optionnels conservés.

Contrôle de diff sans erreur sur le périmètre modifié ; aucun build, test ou benchmark exécuté.
