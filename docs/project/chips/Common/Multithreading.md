# Common / Multithreading

Audit statique terminé, référence de worktree `2b2cb4b93e`. **24fichiers courants documentés sur24**. Aucun build, test ou benchmark exécuté.

## Corrections réalisées et limites

- Catalogue renommé selon sa responsabilité. Messages humains déplacés dans les ressources ; diagnostic technique MT000x et LocalizationKey conservés. App traite IMultithreadingDiagnostic. Quatre clés traduites par le script Argos existant, présentes une fois dans30catalogues ; aucune clé locale étrangère à la tâche supprimée. Aucun build/test exécuté.

- Protection d’époque ajoutée aux sessions du groupe : une ancienne copie de session ne peut plus fermer une session suivante du même enregistrement. Vérification statique des transitions ; aucun test exécuté.
- Cycle de vie, commandes, dispatch, pause, signaux et état du worker séparés sans modifier leurs algorithmes. État de ManagedExecution placé dans State ; imports ExceptionServices rétablis dans les fichiers extraits.

## Ordre de travail

- [x] Examiner tous les fichiers, racine puis sous-dossiers alphabétiques ;19blocs/96questions par fichier.
  - [x] Vérifier et corriger `Constants/Multithreading.Error.Catalog.cs`.
  - [x] Vérifier et corriger `Contracts/Execution.Work.Result.cs`.
  - [x] Vérifier et corriger `Contracts/IExecution.Participant.cs`.
  - [x] Vérifier et corriger `Contracts/IExecution.Work.cs`.
  - [x] Vérifier et corriger `Contracts/IMultithreading.Diagnostic.cs`.
  - [x] Vérifier et corriger `Contracts/Multithreading.Error.Definition.cs`.
  - [x] Vérifier et corriger `Diagnostics/Multithreading.Exception.cs`.
  - [x] Vérifier et corriger `Enums/Execution.Worker.State.cs`.
  - [x] Vérifier et corriger `Enums/Multithreading.Error.Code.cs`.
  - [x] Vérifier et corriger `Services/Execution.Group.cs`.
  - [x] Vérifier et corriger `Services/Execution.Group.Registration.cs`.
  - [x] Vérifier et corriger `Services/Execution.Group.Session.cs`.
  - [x] Vérifier et corriger `Services/Execution.Worker.Commands.cs`.
  - [x] Vérifier et corriger `Services/Execution.Worker.cs`.
  - [x] Vérifier et corriger `Services/Execution.Worker.Dispatch.cs`.
  - [x] Vérifier et corriger `Services/Execution.Worker.Execution.cs`.
  - [x] Vérifier et corriger `Services/Execution.Worker.Pause.cs`.
  - [x] Vérifier et corriger `Services/Execution.Worker.Signals.cs`.
  - [x] Vérifier et corriger `Services/Managed.Execution.cs`.
  - [x] Vérifier et corriger `Services/Multithreading.Error.Factory.cs`.
  - [x] Vérifier et corriger `Services/Owner.Command.Scope.cs`.
  - [x] Vérifier et corriger `State/Execution.Group.State.cs`.
  - [x] Vérifier et corriger `State/Execution.Worker.State.cs`.
  - [x] Vérifier et corriger `State/Managed.Execution.State.cs`.

Suite : Common/Registers.

## Fichier : `Constants/Multithreading.Error.Catalog.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : catalogue des quatre diagnostics de coordination.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun de multithreading.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucun choix machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Oui : définition interne et clés de traduction, aucune dépendance de Chips vers App.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Les quatre entrées sont sélectionnées par MultithreadingErrors et utilisées par groupes/workers.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de catalogue concurrent.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Messages anglais C# retirés après création des ressources ; Id et LocalizationKey restent utilisés.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Quatre codes réellement consommés.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Renommé Multithreading.Error.Catalog.cs selon son contenu.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Oui : définitions immuables des diagnostics.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Pas de fichier par message ; définition et factory restent leurs propriétaires liés.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Catalogue interne, interface IMultithreadingDiagnostic publique prévue pour consommateurs.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui : Constants.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : IDs et clés isolés ; textes humains dans Errors.resx.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Quatre clés traduites par script Argos existant dans30catalogues ; App traite désormais IMultithreadingDiagnostic.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Groupe/worker/scope → factory → exception ; App lit interface/clé.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Pas de dépendance inverse vers localisation App.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Erreur n’est plus laissée au fallback générique de l’App.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Quatre erreurs convergent vers le même contrat de diagnostic.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Aucun callback dans le catalogue.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Définitions immuables, code connu requis par factory.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Pas de méthode relais.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Catalogue groupé, pas nouvelle abstraction.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Création d’exception seulement sur erreur.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : La clé est fournie directement au consommateur.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Sélection factory par enum.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Un ID et une clé par erreur.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Création des définitions à initialisation ; lecture lors d’erreur.
- **Cette granularité est-elle nécessaire ?** : Pas par instruction invitée.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Entrées réutilisées.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Aucune ressource native.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Aucune frontière temporelle modifiée.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Pas de reconstruction du texte dans Chips.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de registre.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Copie anglaise retirée du code, texte conservé dans ressources source et langues.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Aucune notification.
- **Les états dérivés sont-ils invalidés précisément ?** : Pas d’état de cache.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucun accès RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Aucune adresse.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune copie de buffer.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Définitions valeurs avec deux chaînes stables.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Traduction consommée par App, pas conversion mémoire.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Pas de nouvelle allocation sur exécution normale ; erreurs sur chemin exceptionnel.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Catalogue réutilisé.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Aucun buffer final.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Clés de traduction uniques et présentes.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Entrées existantes réutilisées.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de stockage de code.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Aucune invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Aucune éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Enum factory couvre les quatre définitions.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Pas de saturation.
- **Les données consommées sont-elles retirées exactement une fois ?** : Pas de consommation destructive.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Données immuables.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Aucune reprise propre.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement invité.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Catalogue sans état mutable.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Pas de thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucun verrou.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Aucune ressource native.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Lecture partagée sans mutation exposée.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Factory sélectionne la définition avant exception.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de travail indépendant.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Pas de calcul vectorisable.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Pas de publication différée.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun effet invité.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Pas de helper dynarec.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet élargi.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Aucune continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun contexte choisi.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Aucun reset.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucun handle.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Pas de reset machine.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Aucune référence à une machine conservée.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Exceptions pour usage invalide, pas contrôle normal.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucune erreur transformée en réussite.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Exception.Message conserve un code technique MT000x ; plus de texte anglais C# pour ces quatre diagnostics.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Clés et ressources contrôlées par lecture XML ; aucune exécution UI revendiquée.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Chips fournit code/clé, App assure traduction via son mécanisme existant.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Factory, définition et App raccordées ; sourceanglais uniquement dans ressources.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Ancien nom de fichier retiré ; champ InvariantMessage sans autre lecteur supprimé.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : IMultithreadingDiagnostic conservée ; exception reste InvalidOperationException.
- **La documentation décrit-elle le fonctionnement conservé ?** : Catalogue et120entrées de ressources vérifiés statiquement ; aucun build/test/benchmark.


## Fichier : `Contracts/Execution.Work.Result.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : résultat immuable d’un lot exécuté.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Contrat commun de multithreading.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune unité machine imposée.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Oui : Executed et Interrupted seulement.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : ManagedExecution, worker et machines consomment ce résultat.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de compteur de durée hôte dupliqué.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Deux champs réellement utilisés.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : Execution.Work.Result.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Oui : quantité exécutée et interruption du même lot.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Petit contrat, pas de découpage supplémentaire.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Public readonly record struct, visibilité adaptée.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui : Contracts.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Aucune valeur brute métier.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Implémentation Execute produit ; ManagedExecution/worker contrôlent ; WaitCompletion retourne.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Pas de wrapper.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucun reroutage.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Même résultat pour work géré et worker.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Aucun callback dans le contrat.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Budget et unité définis par IExecutionWork ; résultat doit rester au plus budget.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Aucune méthode relais.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Aucun traitement à fusionner.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Aucun traitement ici.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Compteurs retournés directement, pas nouvelle mesure au consommateur.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Pas de recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : ManagedExecution et worker rejettent Executed>budget.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Un résultat par lot, pas instruction.
- **Cette granularité est-elle nécessaire ?** : Oui.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Le lot peut être une tâche de rendu ou une quantité CPU selon propriétaire.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Valeur locale puis publication worker.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Aucune frontière matérielle décidée par ce type.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Quantité calculée par le travail, pas recalculée par worker.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de registre.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Interrupted ne duplique pas Executed : peut signaler fin anticipée.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Publication après Execute.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun état de cache.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucun accès RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Aucune adresse.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune copie de CPU.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Petite valeur, pas de buffer.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Pas d’objet de résultat requis sur tas.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Champ worker réutilisé entre lots consommés.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Retour direct au propriétaire.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Aucune reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Aucun stockage de code.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Pas d’invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Aucune éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Pas d’index.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Worker publie un résultat par génération, pas une FIFO dans ce contrat.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Dispatch/Wait assurent absence d’écrasement d’un résultat non consommé.
- **Les données consommées sont-elles retirées exactement une fois ?** : WaitCompletion marque la génération consommée une fois.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Résultat conservé dans worker jusqu’à consommation.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Interrupted distingue interruption, quantité déjà exécutée conservée.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Executed représente unités du travail, pas nécessairement cycles.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Quantité partielle retournée, pas inventée par le contrat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente propre.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement invité.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Budget n’est pas défini par taille d’un bloc natif.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Valeur immuable après construction.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Pas de thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Publication sous verrou du worker, pas de verrou dans record.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Aucune ressource.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : WaitCompletion lit la valeur publiée sous même verrou.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Travail avant construction de résultat.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de parallélisme ajouté.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Pas de calcul vectorisable.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Publication seulement après Execute.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun effet invité calculé ici.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Pas de helper dynarec.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet élargi.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Interruption conserve la quantité, ne rejoue pas le lot.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun contexte choisi.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Aucune ressource persistante.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucun handle.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Pas de reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Pas de référence de machine retenue.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Pas d’exception dans le record.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucune erreur avalée.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun log.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Budget contrôlé par les deux exécuteurs, pas par un constructeur ignorant le budget.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Unité définie par le propriétaire du travail.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Worker, ManagedExecution et machines utilisent le même contrat.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Pas de doublon créé.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : API publique courte conservée.
- **La documentation décrit-elle le fonctionnement conservé ?** : Résultat et validation statiques consignés ; aucune exécution réalisée.


## Fichier : `Contracts/IExecution.Participant.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : demander une sortie coopérative sans attendre.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Contrat commun de coordination.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune unité machine imposée.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Oui : interface sans dépendance de puce.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : NativeRuntime et ManagedExecution implémentent ; groupe/worker demandent sortie.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de protocole d’arrêt parallèle ajouté.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Une seule méthode utilisée.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : IExecution.Participant.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Responsabilité unique.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Pas de découpage supplémentaire.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Interface publique, contrat de consommateur explicite.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui : Contracts.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Aucune valeur brute.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Commentaire développeur seulement, pas texte utilisateur.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : ExecutionGroup et worker signalent ; implémentation choisit son drapeau de sortie.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : L’interface évite accès aux états internes du participant.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucun reroutage machine.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Même demande pour les participants enregistrés.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : RequestExit ne doit pas attendre sa propre exécution, documenté.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Demande non bloquante ; fin attendue par propriétaire de coordination.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Aucun relais inutile dans le contrat.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Ne pas fusionner signal et attente.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Aucun traitement ici.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Aucun résultat.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Pas de recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Aucune borne locale.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Une demande lors de pause/arrêt/exclusivité, pas par instruction.
- **Cette granularité est-elle nécessaire ?** : Oui.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Une demande peut arrêter un lot entier.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Aucune acquisition dans le contrat.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Implémentation choisit ses points coopératifs.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Aucun recalcul.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de registre.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Pas d’état stocké.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Signal seulement lorsque coordonnateur le demande.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucune invalidation imposée par interface.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucun accès RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Aucune adresse.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune copie.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucune copie.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Pas d’allocation imposée.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Aucun buffer.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Aucun résultat binaire.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Aucune reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Aucun stockage.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Aucune invalidation directe.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Aucune éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Pas d’index.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : L’interface ne promet pas une file de demandes.
- **Les données consommées sont-elles retirées exactement une fois ?** : Signal de sortie peut être regroupé par implémentation.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Participant reste retenu pendant signalisation par coordonnateur.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Interruption est coopérative, pas destruction du thread.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Signal ne doit pas attendre ; attente séparée.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement invité imposé.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : État appartient au participant, pas au groupe.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Appel possible depuis autre thread, sans transfert d’instance.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Synchronisation interne appartient à l’implémentation ; dynarec utilise drapeau atomique.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Pas de ressource acquise.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Publication du signal puis consommation par exécution propriétaire.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Signal avant attente d’inactivité.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Aucun travail indépendant dans le contrat.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Pas de calcul vectorisable.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Signal immédiat, fin différée jusqu’au point coopératif.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun effet invité calculé ici.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Le dynarec implémente par ExecutionStorage.Signal, sans fuite de son contexte.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet élargi.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Ne rejoue aucune instruction.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucune politique de CPU/machine.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Pas d’état propre.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucun handle.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Pas de reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Coordonnateur maintient la vie du participant lors du signal.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Aucune exception définie comme flux normal.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Erreurs d’implémentation remontées par coordonnateur.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun log.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Contrat non bloquant documenté ; groupe protège contre attente de sa propre session.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Politique de fin chez groupe/worker, pas dans la puce.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : NativeRuntime, ManagedExecution et groupe conservent leurs appels.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Pas de doublon créé.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : API publique minimale conservée.
- **La documentation décrit-elle le fonctionnement conservé ?** : Signal/attente distingués ; aucune exécution réalisée.


## Fichier : `Contracts/IExecution.Work.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : exécuter un lot borné et permettre sa sortie/fermeture.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Contrat commun de travail programmable, pas une puce.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune unité machine fixée.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Oui : hérite du signal coopératif et IDisposable, sans référence de machine.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : ManagedExecution implémente ; ExecutionWorker et machines l’utilisent.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de protocole d’exécution parallèle concurrent.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Budget, token, résultat et Dispose utilisés.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : IExecution.Work.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Oui : exécution et durée de vie du travail.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Pas de découpage supplémentaire.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Interface publique, contrat de consommateur.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui : Contracts.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Aucune valeur brute.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Commentaire développeur, aucun texte utilisateur.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Factory crée le travail sur worker ; worker appelle Execute ; finally appelle Dispose.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Interface masque les détails des puces et de leurs budgets.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucun reroutage machine.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Même contrat pour adaptateurs gérés et travaux spécialisés.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : RequestExit reste non bloquant, attente chez worker/groupe.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Budget non nul précisé, déjà exigé par les exécuteurs ; unités définies par implémentation.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Aucun relais inutile.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Ne pas fusionner Execute et RequestExit, appels sur moments/threads différents.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Aucun traitement ici.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : ExecutionWorkResult conserve la quantité réellement exécutée.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Pas de recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Exécuteurs vérifient Executed<=budget.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Un lot par Execute.
- **Cette granularité est-elle nécessaire ?** : Oui.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Permet grouper une quantité de travail fournie par machine.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Ressources conservées par travail entre lots.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Propriétaire choisit budgets/échéances, pas le service commun.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Aucun recalcul.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de registre.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Pas d’état stocké par interface.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Aucune notification.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucune invalidation imposée.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucun accès RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Aucune adresse.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune copie.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucune copie.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Pas d’allocation imposée par signature.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Pas de buffer imposé.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Retour valeur direct.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Aucune reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Aucun stockage.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Aucune invalidation directe.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Aucune éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Pas d’index.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de FIFO imposée.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Worker refuse écrasement d’un lot/résultat en attente.
- **Les données consommées sont-elles retirées exactement une fois ?** : Un lot est associé à sa génération.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Travail reste vivant pendant Execute.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Token et RequestExit permettent interruption coopérative, quantité conservée.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Unité dépend du travail, pas nécessairement cycle CPU.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Quantité partielle renvoyée.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance décidée par interface.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Execute ne doit pas attendre sa propre exclusivité.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement invité imposé.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Budget distinct de taille d’un bloc compilé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : État appartient au travail.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Worker crée/exécute/détruit son travail sur thread propriétaire.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Synchronisation interne selon contrat, pas verrou dans interface.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Ressources gardées entre lots.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Résultat publié après retour d’Execute.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Exécution avant résultat, fin avant Dispose.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de parallélisme ajouté par l’interface.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Pas de SIMD imposé.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Pas de publication propre.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun calcul invité.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Adaptateur machine peut appeler puce interprète ou dynarec.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet élargi.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Interruption ne signifie pas rejouer le travail déjà fait.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Choix du moteur indépendant de ce contrat.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun interpréteur présenté comme compilation native.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Dispose après fin des exécutions.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Worker appelle work.Dispose dans son finally, sur son thread.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé par interface.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Pas de reset machine imposé.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : La même instance n’est pas exécutée simultanément par le worker.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Erreurs remontées par l’exécuteur.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucune erreur transformée en résultat réussi.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun log.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Budget contrôlé aux points d’entrée et résultat à sortie.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Propriétaire du travail définit unités ; coordonnateur vérifie limites génériques.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Signatures conservées, commentaire clarifie le budget existant.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Pas de doublon créé.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : API publique courte conservée.
- **La documentation décrit-elle le fonctionnement conservé ?** : Cycle propriétaire et résultat consignés ; aucune exécution réalisée.


## Fichier : `Contracts/IMultithreading.Diagnostic.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : exposer code, clé de localisation et arguments d’un diagnostic.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Contrat commun pour consommateurs de multithreading.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune connaissance machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Oui : Chips ne référence pas l’application ; App consomme l’interface publique.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : MultithreadingException implémente ; App la traite désormais.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de catalogue public dupliqué.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Trois propriétés consommées ou prévues par le contrat ; Arguments vide pour les quatre erreurs actuelles.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : IMultithreading.Diagnostic.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Oui : métadonnées d’une erreur.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Interface courte, pas de nouvelle couche.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Public uniquement pour contrat consommateur, implémentation reste interne.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui : Contracts.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : IDs/clés dans catalogue, pas textes dans interface.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Quatre clés présentes dans30catalogues, consommées via interface.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Factory crée exception ; App cherche l’interface dans sa chaîne.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Pas d’accès aux internes groupe/worker.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Pas de reroutage machine.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Même mécanisme de localisation que diagnostic dynarec.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Aucun callback dans interface.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Clé doit correspondre aux ressources ; quatre valeurs actuelles vérifiées.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Propriétés exposent données distinctes.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Pas de traitement à fusionner.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Métadonnées lues seulement lors d’erreur.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Clé fournie directement au consommateur.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Pas de recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Arguments actuels Array.Empty, aucune indexation.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Pas de liste mutable exposée par implémentation.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Lors d’un diagnostic, pas exécution native.
- **Cette granularité est-elle nécessaire ?** : Oui.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Une description par exception.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Aucune ressource.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Aucun effet temporel.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Pas de recalcul.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de registre.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Pas de copie du texte traduit dans le contrat.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Aucune notification.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucune invalidation.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucun accès RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Aucune adresse.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune copie.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Pas de copie de buffer.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Localisation chez App seulement.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Implémentation réutilise Array.Empty pour arguments.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Métadonnées immuables.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Aucun buffer final.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : LocalizationKey représente le message, DiagnosticId son identifiant technique.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Définitions existantes réutilisées.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Aucun stockage de code.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Pas d’invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Aucune éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Pas d’index de cache.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Pas de saturation.
- **Les données consommées sont-elles retirées exactement une fois ?** : Pas de consommation destructive.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Exception conserve sa définition.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Aucune reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Contrat de données sans état mutable imposé.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Pas de thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucun verrou.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Aucune ressource.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Lecture des métadonnées après publication de l’exception.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Exception créée avant description.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de travail indépendant.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Pas de calcul vectorisable.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Pas de publication différée.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun effet invité.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Pas de helper dynarec.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet élargi.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Aucune continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun contexte choisi.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Pas d’état à reset.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucun handle.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Pas de reset machine.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Pas de référence de machine dans implémentation actuelle.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : L’interface décrit une erreur, pas un contrôle de flux.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : App ne masque pas l’exception, il fournit son texte traduit.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Pas de log dans interface ; code technique invariant disponible.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Ressources vérifiées séparément du mécanisme d’exécution.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Traduction reste chez consommateur applicatif.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Exception et nouvelle branche App utilisent les mêmes propriétés.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Pas de doublon créé.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Seule interface publique, détails catalogue/exception internes.
- **La documentation décrit-elle le fonctionnement conservé ?** : Raccordement et ressources consignés ; aucune exécution UI.


## Fichier : `Contracts/Multithreading.Error.Definition.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : paire immuable ID/clé d’un diagnostic.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Détail interne du composant commun.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Non.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Oui : catalogue et exception internes.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Quatre valeurs créées par catalogue, lues par exception.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de définition concurrente.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : InvariantMessage retiré au raccordement de traduction ; deux champs restants utilisés.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : Multithreading.Error.Definition.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Oui : identité et localisation de la même erreur.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Contrat court, pas de nouveau découpage.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Readonly record struct interne.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui : Contracts.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Valeurs concrètes restent au catalogue, textes dans ressources.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Clés traduites dans30catalogues, pas de message humain en C#.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Catalogue construit ; exception expose les propriétés via interface.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Pas de wrapper.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucun reroutage machine.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Toutes les erreurs utilisent la même définition.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Aucun callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Définitions internes fournies par catalogue fixe ; pas d’entrée utilisateur.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Aucune méthode relais.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Aucun traitement à fusionner.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Aucun traitement ici.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : ID/clé conservés directement.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Pas de recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Aucune borne locale.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Initialisation du catalogue puis création d’exception.
- **Cette granularité est-elle nécessaire ?** : Pas sur travail normal.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Définitions réutilisées.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Aucune ressource.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Aucun temps matériel.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Pas de recalcul.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de registre.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Plus de copie du texte anglais dans la définition.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Aucune notification.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucune invalidation.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucun accès RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Aucune adresse.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune copie de CPU.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Deux références de chaînes immuables.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Valeur record, pas de buffer.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Catalogue conserve les définitions.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Aucun résultat binaire.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Clé de traduction stable, pas clé de code.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Définitions réutilisées.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Aucun stockage de code.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Pas d’invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Aucune éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Pas d’index.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Pas de saturation.
- **Les données consommées sont-elles retirées exactement une fois ?** : Pas de consommation.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Données immuables.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Aucune reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Pas d’état mutable partagé.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Pas de thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucun verrou.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Aucune ressource.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Lecture immuable.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Définition sélectionnée avant exception.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de travail indépendant.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Pas de SIMD utile.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Pas de publication différée.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun effet invité.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Pas de helper dynarec.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet élargi.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Aucune continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun contexte choisi.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Aucun reset.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucun handle.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Pas de reset machine.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Pas de référence de machine retenue.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Aucune exception dans la définition.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucune erreur avalée.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Pas de log ni texte humain dans la donnée.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Catalogue fixe vérifié, pas de validation dynamique inutile par lecture.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Traduction confiée au consommateur.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Catalogue et exception adaptés aux deux champs.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : InvariantMessage retiré sans autre lecteur.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Type interne conservé.
- **La documentation décrit-elle le fonctionnement conservé ?** : Définition et ressources consignées ; aucune exécution réalisée.


## Fichier : `Diagnostics/Multithreading.Exception.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui après découpage : exception de coordination et métadonnées de diagnostic.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Implémentation interne du service commun.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune connaissance machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Oui : implémente uniquement le contrat public de diagnostic.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Factory crée ; groupe/worker propagent ; App consomme l’interface.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Factory extraite, pas de second type d’exception.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Définition, Id, clé et arguments utilisés.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Renommé Multithreading.Exception.cs.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Exception séparée de la sélection des codes.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Deux types entiers extraits sans fragmentation de méthode.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Exception interne sealed ; interface publique prévue.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Exception dans Diagnostics, factory dans Services.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Plus de texte humain en C# ; message technique=Id.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : App localise par clé, quatre clés dans30catalogues.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Services → factory → exception → consommateur applicatif.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Pas de dépendance vers App depuis exception.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucun reroutage machine.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Toutes les erreurs de coordination utilisent ce type.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Aucun callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Définition fournie par factory interne.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Propriétés exposent données distinctes.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Pas de traitement à fusionner.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Création seulement en erreur.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Arguments réutilise Array.Empty.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Pas de recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Aucune indexation d’arguments.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Pas de liste mutable.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Seulement lors d’erreur.
- **Cette granularité est-elle nécessaire ?** : Pas sur travail normal.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Un objet pour le diagnostic.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Aucune ressource native.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Aucune frontière temporelle.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Id/clé conservés sans recalcul.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de registre.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Texte humain pas dupliqué dans exception.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Aucune notification.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucune invalidation.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucun accès RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Aucune adresse.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune copie de CPU.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Deux références de chaînes via définition.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Traduction chez App.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Objet Exception sur erreur seulement ; Array.Empty réutilisé.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Pas de buffer.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Aucun résultat binaire.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : LocalizationKey stable, pas clé de code.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Définition catalogue réutilisée.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Aucun stockage de code.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Pas d’invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Aucune éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Pas d’index.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Pas de saturation.
- **Les données consommées sont-elles retirées exactement une fois ?** : Pas de consommation destructive.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Exception conserve sa définition.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Erreur propagée, pas reprise de travail automatique.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement invité.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Métadonnées immuables.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Pas de thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucun verrou.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Aucune ressource.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Exception peut être rapportée par ExceptionDispatchInfo sans partager état invité.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Définition avant exception.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de travail indépendant.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Pas de SIMD utile.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Pas de publication différée.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun effet invité.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Pas de helper dynarec.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet élargi.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Aucune continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun contexte choisi.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Aucun reset.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucun handle.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Pas de reset machine.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Pas de référence de machine détenue.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Type reste InvalidOperationException pour compatibilité des captures.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucune erreur transformée en réussite.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Message technique invariant MT000x ; texte humain traduit par interface.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Définitions internes fixes, pas de validation dynamique redondante.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Exception porte le diagnostic ; App choisit la langue.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Factory et App utilisent le même type/interface après extraction.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Ancien fichier à deux types supprimé, corps conservés.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Implémentation interne, contrat public inchangé.
- **La documentation décrit-elle le fonctionnement conservé ?** : Découpage et traduction consignés ; aucune exécution réalisée.


## Fichier : `Enums/Execution.Worker.State.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : états observables du cycle de vie d’un worker.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Contrat commun.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune unité machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Oui : enum public, sans accès aux internes du worker.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : ExecutionWorker.State produit les valeurs ; Dreamcast.IsAlive teste les états terminaux.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de seconde machine d’état ajoutée.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Toutes les valeurs sont retournées par State.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : Execution.Worker.State.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Une responsabilité.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Enum dans fichier dédié.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Public byte, valeurs conservées.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui : Enums.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Valeurs d’énumération, pas constantes éparpillées.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Pas de texte utilisateur : valeurs utilisées par logique, aucun affichage direct trouvé.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Worker publie snapshot ; consommateur teste fin de vie.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Pas de wrapper.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucun reroutage machine.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Une source d’état public.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Aucun callback dans enum.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : State est un instantané, pas autorisation atomique d’appeler Dispatch.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Aucune méthode relais.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Aucun traitement à fusionner.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Aucun traitement ici.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Valeur retournée directement.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Pas de recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Ordre des valeurs inchangé, pas format d’état modifié.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : À consultation de State, pas instruction invitée.
- **Cette granularité est-elle nécessaire ?** : Oui.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Aucune préparation.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Aucune ressource.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Aucun calibrage de machine.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Pas d’état stocké par enum.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de registre.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Projection des flags du worker, pas second état mutable.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Snapshot calculé sous verrou.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun cache.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucun accès RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Aucune adresse.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune copie.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Petite valeur.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Aucune allocation.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Pas de buffer.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Aucun résultat binaire.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Aucune reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Aucun stockage.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Pas d’invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Aucune éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Pas d’index.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : La validité des demandes reste aux méthodes du worker.
- **Les données consommées sont-elles retirées exactement une fois ?** : Pas de consommation.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Pas de données en attente dans enum.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : États Pausing/Stopping décrivent transitions, pas destruction immédiate.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente propre.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement invité.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Valeur immutable copiée au consommateur.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Pas de thread créé par enum.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Worker.State protège sa lecture par _gate.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Aucune ressource.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Le consommateur reçoit un snapshot, sans référence aux flags privés.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Lecture des flags avant valeur.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de travail indépendant.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Pas de calcul vectorisable.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Publication du snapshot à la demande.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun effet invité.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Pas de helper dynarec.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet élargi.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Aucune continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun moteur sélectionné.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Created à initialisation, Disposed en fin selon worker.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucun handle.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Pas de reset machine imposé.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : États terminaux testés par le consommateur.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Aucune exception dans enum.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucune erreur avalée.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun log.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Méthodes du worker valident leurs transitions, pas le seul snapshot.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Enum décrit, worker contrôle.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Worker et Dreamcast conservent leurs usages.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Pas de doublon créé.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Enum public inchangé.
- **La documentation décrit-elle le fonctionnement conservé ?** : Valeurs et consommateurs vérifiés statiquement ; aucune exécution réalisée.


## Fichier : `Enums/Multithreading.Error.Code.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : catégories internes d’erreurs de coordination.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Détail commun du mécanisme de diagnostic.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune unité machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Oui : factory interne seule sélectionne le catalogue.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Groupes, worker et scope utilisent les quatre codes.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de catalogue concurrent.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Session, ExclusiveReentry, Registrations et WorkerState ont leurs consommateurs.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : Multithreading.Error.Code.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Une responsabilité.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Enum dans fichier dédié.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Interne byte, valeurs1à4conservées.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui : Enums.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Valeurs d’énumération, pas constantes éparpillées.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Pas de texte utilisateur : factory traduit le code en ID/clé.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Services transmettent un code à MultithreadingErrors.Create.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Pas de wrapper.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucun reroutage machine.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Sélection unique des définitions par factory.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Aucun callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Code connu requis ; factory rejette les valeurs non définies.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Aucune méthode relais.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Aucun traitement à fusionner.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Aucun traitement ici.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Valeur retournée directement.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Pas de recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Valeurs1à4conservées, aucune renumérotation.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : À création d’erreur seulement.
- **Cette granularité est-elle nécessaire ?** : Pas sur travail normal.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Catalogue réutilisé.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Aucune ressource.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Aucun calibrage de machine.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Pas d’état stocké par enum.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de registre.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Pas de second état mutable.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Aucune notification.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun cache.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucun accès RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Aucune adresse.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune copie.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Petite valeur.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Aucune allocation.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Pas de buffer.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Aucun résultat binaire.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Aucune reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Aucun stockage.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Pas d’invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Aucune éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Pas d’index.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Pas de saturation.
- **Les données consommées sont-elles retirées exactement une fois ?** : Pas de consommation.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Pas de données en attente.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Aucune reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente propre.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement invité.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Valeur interne immutable.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Pas de thread créé par enum.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucun verrou.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Aucune ressource.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Lecture partagée sans mutation.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Code sélectionné avant construction de l’exception.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de travail indépendant.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Pas de calcul vectorisable.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Publication du snapshot à la demande.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun effet invité.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Pas de helper dynarec.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet élargi.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Aucune continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun moteur sélectionné.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Aucun état à initialiser/reset.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucun handle.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Pas de reset machine imposé.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Pas de référence de machine retenue.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Aucune exception dans enum ; valeur inconnue rejetée par factory.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucune erreur avalée.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun log.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Sélection validée par factory, pas contrôle répété sur chaque opération.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Enum catégorise ; catalogue porte Id/clé.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Factory et services conservent leurs usages.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Pas de doublon créé.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Enum interne inchangé.
- **La documentation décrit-elle le fonctionnement conservé ?** : Quatre valeurs et consommateurs vérifiés statiquement ; aucune exécution réalisée.


## Fichier : `Services/Execution.Group.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui après découpage : enregistrer les participants et organiser une exclusivité.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Coordination commune ; machine fournit les participants.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune cadence ni puce choisie.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : API publique de groupe ; inscriptions/sessions restent ses types propriétaires.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : NativeRuntime/ManagedExecution et machines utilisent groupe et inscriptions.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de groupe global ajouté.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Champs extraits dans State, tous consommés.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : Execution.Group pour opérations du groupe.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Inscription, session et état extraits dans leurs fichiers.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Types entiers conservés, pas de fragmentation d’une méthode.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Même groupe public partiel, types imbriqués conservés.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Services pour opérations, State pour champs privés.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Codes d’erreur dans enum/catalogue.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Diagnostics raccordés aux ressources des30langues.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Machines demandent WithStoppedExecutions ; participants entrent/quittent via registration.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Signal coopératif puis attente, pas accès direct aux puces.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucun reroutage machine.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Une exclusivité par groupe.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : RequestExit et action appelés hors _gate ; références de signal protègent la durée de vie.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Refuse exclusivité depuis sa propre session active et réentrée exclusive.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Register ajoute contrôle de doublon et propriété.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Ne pas fusionner demande de sortie et attente.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Création des inscriptions reste hors chemin des instructions.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Registration retournée directement.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Attentes conditionnelles sous Monitor avec réévaluation ; chaque signal est rendu en finally.
- **Recommence-t-elle un parcours déjà effectué ?** : Scan des membres à inscription/exclusivité, pas par instruction.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Doublons de participant vérifiés par scan froid ; aucun nouvel index non mesuré.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Requests dimensionné par _active sous le même verrou que les changements d’activité.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Liste des demandes capturée une fois avant appels externes.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Entrée/sortie par lot, exclusivité sur demande propriétaire.
- **Cette granularité est-elle nécessaire ?** : Pas par instruction invitée.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Une exclusivité arrête les participants actifs ensemble.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Registration conservée entre sessions.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Action commence seulement quand actifs zéro et aucune nouvelle entrée autorisée.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Compteur d’actifs conservé.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de registre.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : SignalReferences distinct de Active : protège un callback même après fin d’exécution.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Pulse sur transitions utiles.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucune politique d’invalidation de code imposée.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucun accès RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Aucune cartographie imposée.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune copie de CPU.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Action propriétaire peut appliquer ses changements, sans détail matériel dans groupe.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Requests copie seulement références des participants actifs.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Tableau alloué à exclusivité, pas à chaque instruction.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Ensemble d’inscriptions conservé.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Aucun buffer final.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé de code.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Inscriptions réutilisées.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Aucun stockage de code.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Le groupe demande sortie, n’invalide pas des caches lui-même.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Aucune éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : _members et _active protégés par même verrou.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de FIFO de travail dans groupe.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Exclusivités concurrentes attendent, pas écrasement.
- **Les données consommées sont-elles retirées exactement une fois ?** : Chaque session rend une activité ; epoch corrige les copies anciennes.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Références de signal empêchent désinscription pendant callback.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Entrée en attente annulable ; cancellation registration libérée hors verrou.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance choisie.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Refuse attente de sa propre session ; RequestExit hors verrou, attente ensuite.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement invité imposé.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Exclusivité indépendante de taille de bloc.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : État privé par groupe.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Ne crée aucun thread ; participants exécutés sur leurs propriétaires.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : _gate protège membres, actifs, exclusivité et références de signaux.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Inscriptions stables ; sessions valeurs sans handle natif.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Action exécutée sous exclusivité logique, sans conserver le verrou pendant callback.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Signal puis fin des sessions puis action, enfin libération d’exclusivité.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de parallélisme ajouté.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Pas de calcul vectorisable.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : L’exclusivité n’est levée qu’au finally.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun effet invité calculé.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : NativeRuntime participe par son signal générique.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet helper élargi.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Action ne rejoue pas le travail des participants.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Mapping et budgets restent décidés par machine.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Groupe refusé à Dispose tant que membres/activité/exclusivité existent.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Registration et cancellation ont leurs finally ; aucun participant emprunté détruit par groupe.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Pas de reset machine imposé.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Corrigé : session1copiée ne peut fermer session2 ; Leave compare son epoch, rend la copie périmée sans modifier _active.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Exceptions pour usage invalide ou action/signal en erreur.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Tous les signaux tentés ; erreurs propagées ; exclusivité libérée en finally.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun log.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Gardes de réentrée empêchent deadlock connu ; epoch protège un autre invariant.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Groupe protège coordination ; participant assure sortie coopérative.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Group/Registration/Session/State gardent même propriétaire ; deux appels Leave adaptés à epoch.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Corps extraits puis correction ciblée d’identité ; pas de doublon.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : API publique conservée, aucun détail de puce ajouté.
- **La documentation décrit-elle le fonctionnement conservé ?** : Trace statique : Enter1→copie1→Leave1→Enter2→Leavecopie1 ignoré→Leave2 ; aucun test ou coût mesuré.


## Fichier : `Services/Execution.Group.Registration.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : vie d’une inscription et entrée/sortie de ses sessions.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Module propriétaire d’ExecutionGroup.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune unité machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Oui : même type public imbriqué, détails internes au groupe.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : NativeRuntime/ManagedExecution et groupe l’utilisent.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de seconde inscription créée pour un même participant.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : OwnerThread, Active, refs de signal et epoch ont des rôles distincts.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui après extraction : Execution.Group.Registration.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Oui : activité et désinscription de ce participant.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Pas de découpage supplémentaire de ses méthodes.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Type imbriqué public, état privé/interne au groupe.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui : Services.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Codes d’erreur dans enum ; epoch0 indique aucune entrée acquise.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Diagnostics par clés traduites, pas de texte brut.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Register crée ; propriétaire Enter ; Session Leave ; Dispose retire.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Bail protège activité et durée de signal, pas wrapper vide.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucun reroutage machine.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Toutes les sorties passent par Leave(epoch).
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Callback token réveille Monitor ; libération hors gate évite deadlock.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Enter sur thread d’origine, inactive, non fermante, groupe vivant ; exclusivité propre refusée.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Enter/Leave modifient compteur réel.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Signal et attente distincts ; pas de fusion.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Cancellation registration créée seulement si attente exclusive annulable.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Session retourne epoch réellement acquis.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Attente while réévalue exclusivité, annulation et fermeture.
- **Recommence-t-elle un parcours déjà effectué ?** : Pas de parcours par instruction.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Scan des inscriptions pendant attente sert contrôle d’une session active du même propriétaire.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Compteurs/epoch checked avant adoption ; vie protégée par gate.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Pas de liste pour retrouver son inscription.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Une entrée par lot, inscription conservée.
- **Cette granularité est-elle nécessaire ?** : Oui.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Une activité protège le lot entier.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Callback temporaire seulement pour attente d’entrée.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Annulation peut quitter l’attente sans exécution.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Epoch conservé pour identifier session.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de registre.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Epoch et Active distincts : Activity seule ne protège pas contre copie ancienne.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Pulse lors de Leave.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun cache de code.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucun accès RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Aucune adresse.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune copie de CPU.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Pas de copie de buffer.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Session valeur ; callback token seulement si nécessaire.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Inscription et participant conservés.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Pas de buffer final.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Inscription réutilisée entre lots.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Aucun stockage de code.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Pas d’invalidation propre.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Aucune éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : _members conserve seulement inscriptions vivantes.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Enter déjà actif refusé, pas double activité.
- **Les données consommées sont-elles retirées exactement une fois ?** : Leave(epoch) ne rend que session active correspondante.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : SignalReferences garde participant vivant jusqu’à fin du callback.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Fermeture d’inscription en attente détectée au réveil ; annulation rend attente interruptible.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Refuse attente de sa propre exclusivité ou session active ; cancellation dispose hors verrou.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement invité.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : État appartient au participant enregistré dans ce groupe.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Enter/Leave vérifient propriétaire ; Dispose inactive peut retirer sous verrou.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Gate nécessaire pour activité, exclusivité et désinscription.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Inscription stable ; pas de réinscription par instruction.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Callback publie Pulse sous gate, waiter réévalue sa condition.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Vérifications puis epoch/compteur adoptés ; Leave correspondant avant nouvelle activité.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de parallélisme ajouté.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Pas de calcul vectorisable.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Signal de fin d’activité publié par Pulse.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun effet invité calculé.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : NativeRuntime utilise l’inscription par contrat public.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet élargi.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Ancien bail ne ferme plus une session nouvelle.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucune politique de moteur/puce.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : _closing interdit nouvelles entrées ; Dispose attend fin des signaux avant retrait.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Callback token libéré en finally hors gate ; rollback rend enteredEpoch.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Pas de reset machine imposé.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Epoch1 périmé ignoré pendant epoch2 ; groupe fermé rend le vieux bail inoffensif.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Erreurs d’usage ou annulation, pas contrôle normal par instruction.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Cancellation non masquée ; erreurs de groupe restent visibles.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun log.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Epoch protège identité, OwnerThread protège propriétaire : contrôles différents.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Groupe assure exclusivité ; inscription assure activité et fermeture.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Enter, rollback et Session.Dispose adaptés à Leave(epoch).
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Type retiré du fichier groupe initial, pas de doublon.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : API publique Enter/Dispose conservée ; epoch privé.
- **La documentation décrit-elle le fonctionnement conservé ?** : Trace des sessions vérifiée statiquement ; aucun test ou coût mesuré.


## Fichier : `Services/Execution.Group.Session.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : bail temporaire d’activité d’une inscription.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Module interne du groupe, contrat public de consommation.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Non.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Oui : rend sa propre inscription, pas accès aux puces.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Enter retourne Session ; runtime et exécuteur la libèrent par using.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de bail propriétaire concurrent.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Registration et epoch utilisés à Dispose.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui après extraction : Execution.Group.Session.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Une responsabilité.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Petit ref struct distinct de l’inscription persistante.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Type public imbriqué, constructeur interne.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui : Services.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Aucune valeur brute métier.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Registration.Enter crée ; using de NativeRuntime/ManagedExecution dispose.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Dispose transmet l’identité nécessaire.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucun reroutage machine.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Toutes les restitutions vont à Leave(epoch).
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Aucun callback dans Session.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Bail créé après entrée réussie ; default ne détient rien.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Dispose modifie réellement l’activité via propriétaire.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Ne pas fusionner vie temporaire et inscription.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Aucun traitement rare.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Pas de résultat à recalculer.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Pas de recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Epoch distingue les entrées successives.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Une session par lot exécuté.
- **Cette granularité est-elle nécessaire ?** : Oui.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Protège tout le lot.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Inscription persistante réutilisée.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Fin du lot rend l’activité avant exclusivité.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Aucun recalcul.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de registre.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Epoch local identifie le bail ; celui de registration identifie l’entrée courante.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Pas de notification propre.
- **Les états dérivés sont-ils invalidés précisément ?** : Pas de cache.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucun accès RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Aucune adresse.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune copie de CPU.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Pas de copie de buffer.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Ref struct, pas d’objet de bail sur tas.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Inscription existante utilisée.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Aucun buffer final.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Aucune reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Aucun stockage.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Pas d’invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Aucune éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Pas d’index.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Pas de saturation.
- **Les données consommées sont-elles retirées exactement une fois ?** : Dispose annule sa référence après Leave ; vie active rendue au plus une fois par epoch.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Registration reste retenue tant que le bail la référence.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Bail default ou périmé sans activité ne modifie pas une nouvelle session.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente propre.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement invité.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Chaque copie conserve son epoch immuable.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Leave impose propriétaire ; pas de thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Verrou dans registration, pas de verrou additionnel.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Pas de réinscription par lot.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Leave publie fin d’activité sous gate.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Entrée réussie avant bail ; restitution après travail.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de travail indépendant.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Pas de calcul vectorisable.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Pas de publication différée.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun effet invité.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Pas de helper dynarec.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet élargi.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Un ancien bail ne rejoue ni ne ferme une entrée nouvelle.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun contexte choisi.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Default vide ; Dispose rend le bail puis détache registration.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucun handle natif ; une seule décrémentation autorisée par epoch.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Pas de reset machine.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Corrigé : copie de session1 ignorée après ouverture de session2.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Mauvais thread reste une erreur ; la référence locale n’est pas annulée si Leave échoue.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucune erreur de propriétaire masquée.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun log.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Epoch et référence nulle protègent deux cas distincts.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Registration protège l’activité effective.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Constructeur et Leave raccordés avec epoch, appels publics using inchangés.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Type extrait sans doublon.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : API publique inchangée, champ privé ajouté.
- **La documentation décrit-elle le fonctionnement conservé ?** : Trace statique des copies périmées consignée ; aucun test ou coût mesuré.


## Fichier : `Services/Execution.Worker.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : démarrage, état observable et arrêt du worker.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun ; la machine fournit le travail et décide de son usage.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Non : aucune sélection de machine ni de puce.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Oui : factory IExecutionWork, méthodes publiques du worker et diagnostic générique.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Oui : les propriétaires créent le worker, le démarrent et le ferment ; State expose son état.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de second cycle de vie dans ce fichier après extraction des responsabilités.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Les variables launched, thread et failure servent aux reprises et au nettoyage après erreur.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante conditionnelle dans ce fichier.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : fichier principal du cycle de vie ExecutionWorker.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Oui après extraction des commandes, dispatch, pause, signaux et boucle propriétaire.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Non : chaque fichier conserve un traitement entier ; les classes partielles n’ajoutent aucun appel.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Oui : même classe publique ; helpers et état restent privés.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Corrigé : services dans Services et champs dans State.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Les diagnostics passent par MultithreadingErrors ; aucun message utilisateur brut ajouté.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Oui : WorkerState dispose des ressources traduites dans les trente catalogues d’erreurs.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Le propriétaire appelle Start une fois ; RequestStop demande l’arrêt ; Stop et Dispose attendent la terminaison. Aucun nombre d’appels mesuré.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : La factory crée le travail sur son thread propriétaire ; aucun wrapper ajouté par le découpage.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Non : le worker ne choisit pas le composant exécuté.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : RequestStop est non bloquant ; Stop et Dispose rejoignent le thread. Ces contrats sont distincts.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Stop refuse le thread propriétaire et les commandes propriétaires ; SignalExit est exécuté hors verrou.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Oui : Start refuse une instance déjà démarrée ou arrêtée ; Stop refuse l’auto-attente.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Dispose ajoute la garantie de marquage disposed dans finally ; RequestStop ne rejoint pas.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Non : fusionner RequestStop et Stop retirerait leur différence de contrat.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Les agrégations d’erreurs et Join interrompu appartiennent à l’arrêt occasionnel.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : State fournit directement un instantané ; aucune recherche secondaire imposée.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Start attend ready ; BeginStop retire les commandes ; JoinStopped attend effectivement la fin.
- **Recommence-t-elle un parcours déjà effectué ?** : Non : aucun parcours de données émulées.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : La seule file parcourue est celle des commandes à annuler.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Oui statiquement : Join reprend après interruption puis restitue cette interruption ; Start nettoie après lancement échoué.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Non : la file est vidée par TryDequeue.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : À la création, à la consultation de State et à l’arrêt ; pas par instruction.
- **Cette granularité est-elle nécessaire ?** : Oui pour le cycle de vie.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Le thread et le travail vivent pendant plusieurs budgets ; aucune recréation à chaque lot.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Oui : Start n’est exécuté qu’une fois et la boucle réutilise le travail.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : La machine fixe les budgets ; ce fichier ne déplace aucune frontière matérielle.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : State lit les indicateurs sous verrou ; aucun calcul lourd répété.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Les champs nécessaires sont lus pour établir un instantané cohérent.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : launched distingue le thread effectivement lancé du seul objet Thread ; ce n’est pas une copie inutile.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : BeginStop publie l’arrêt puis réveille les attentes.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun cache dérivé dans ce fichier ; les indicateurs sont protégés par le même verrou.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Sans objet : aucune RAM émulée ici.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun accès aux registres matériels.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Aucune traduction d’adresse.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune lecture ou conversion de données émulées.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert mémoire dans ce fichier.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucune copie de buffer.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion de format ou boutisme.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Thread est créé au démarrage ; les exceptions agrégées sont réservées aux erreurs.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Le même thread et les mêmes champs servent durant toute la vie du worker.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : State est calculé directement ; aucune structure intermédiaire allouée.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Aucune clé de cache.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Aucune reconstruction de traduction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Aucun stockage de régions.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Aucune invalidation de code.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Aucune éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Aucun index de données ; les commandes sont retirées de leur file.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : BeginStop annule les commandes en attente ; les producteurs et consommateurs utilisent _gate.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : L’arrêt ne transforme pas les commandes abandonnées en réussite : elles reçoivent OperationCanceledException.
- **Les données consommées sont-elles retirées exactement une fois ?** : Oui : TryDequeue retire chaque commande annulée une fois.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Les commandes conservent leur objet jusqu’à publication de Completed et Failure.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Une instance arrêtée ne redémarre pas ; une nouvelle instance appartient au propriétaire.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun débit de cycles ici.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Les budgets et résultats appartiennent au dispatch, sans modification dans ce découpage.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance matérielle recalculée.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : L’attente de ready et Join garantissent respectivement initialisation et destruction ; pas de barrière par instruction.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : L’arrêt est publié avant signalisation ; les attentes sont réveillées après annulation des commandes.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucune taille de bloc ni quantum fixés ici.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Oui : état et thread appartiennent à chaque ExecutionWorker.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : La machine choisit d’utiliser ce worker ; le travail est créé et détruit sur son propriétaire.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Les verrous protègent les échanges entre propriétaire et appelants ; ils ne sont pas supprimés comme prétendument locaux.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Le thread n’est pas acquis puis libéré à chaque budget.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Oui : _gate et les réveils Monitor publient ready, arrêt et résultat ; State reste un instantané.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Il faut initialiser avant exécution, demander la sortie avant rejoindre, puis terminer le nettoyage.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Les autres workers ne sont pas sérialisés par un verrou global.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Aucun calcul vectorisable dans ce cycle de vie.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : La demande d’arrêt doit être visible immédiatement aux attentes.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun calcul matériel ni arrondi modifié ; corps des méthodes conservés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Les méthodes déclarent leurs effets de démarrage, arrêt et destruction ; aucune lecture mémoire cachée.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet IR déclaré ici.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : L’échec de Start après lancement passe par Stop ; il ne relance pas le travail.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : La sortie coopérative est nécessaire pour rejoindre le propriétaire.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli interprété ; le travail fourni décide de son moteur.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Oui statiquement : Start est unique, BeginStop annule l’attente et Stop rejoint ; aucun reset ni restauration implicite.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : MainLoop libère le travail dans son finally propriétaire ; Stop rejoint même après une erreur de signalisation.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé ici.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Aucun reset partiel ni recréation automatique.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : L’instance arrêtée ne réutilise pas un ancien thread pour une nouvelle configuration.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Non : les exceptions décrivent les usages invalides et échecs.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Non : erreurs de travail et nettoyage sont propagées, éventuellement agrégées ; interruption de Join réémise après terminaison.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun journal dans le chemin courant.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Les contrôles de Stop et Dispose protègent leur entrée publique respective contre l’auto-attente.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Oui : cycle de vie vérifié au worker ; politique matérielle laissée à la machine.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Même classe et namespace : aucun appelant ne change ; les sept fichiers conservent le même propriétaire.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Les membres extraits ne restent pas dupliqués dans le fichier principal.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Oui : aucun nouveau point d’entrée public pour exposer les détails internes.
- **La documentation décrit-elle le fonctionnement conservé ?** : Oui : extraction et limites de validation consignées ; aucune compilation, exécution ni mesure réalisée.


## Fichier : `Services/Execution.Worker.Commands.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : transmettre une commande au thread propriétaire puis attendre sa fin.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun de coordination.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Non : le callback est fourni par la machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Oui : Action<IExecutionWork> utilise le contrat public, sans connaître de puce.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Oui : Dreamcast, Saturn et ThirtyTwoX appellent InvokeOwner.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Aucune seconde implémentation dans la classe après extraction.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Tous les champs consultés servent à la commande ou à son attente.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune compilation conditionnelle.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : commandes du worker.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Oui : une méthode complète, sans partage artificiel de ses étapes.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Non : préparation, attente et remontée d’erreur restent ensemble.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Classe partielle ExecutionWorker, même visibilité publique ; OwnerCommand reste privé.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui, dans Services.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Les erreurs génériques passent par les diagnostics existants et les exceptions système.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Le diagnostic WorkerState est traduit dans les trente catalogues.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Les routes trouvées servent au contrôle Dreamcast, aux CPU Saturn, à son SCSP et aux signaux ThirtyTwoX ; fréquence non mesurée.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Le callback permet d’exécuter sur le propriétaire ; il ne constitue pas un reroutage matériel.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Non : IExecutionWork est celui du worker visé par la machine.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Le mode direct des machines et InvokeOwner répondent à deux propriétaires d’exécution différents.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : RejectExecution et IsOwnerThread interdisent la réentrance qui attendrait sa propre commande.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Action non nulle, worker prêt, non arrêté, appelant distinct du propriétaire.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Non : InvokeOwner possède l’enregistrement, la sortie coopérative et l’attente.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Les étapes forment déjà une méthode complète.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : L’agrégation des erreurs n’est exécutée qu’après échec.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : La méthode ne retourne qu’après achèvement ou terminaison ; aucun sondage ultérieur nécessaire.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : L’attente progresse lors de Completed ou _finished.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours répété d’une collection.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Aucun scan : une commande est ajoutée puis surveillée directement.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Une interruption d’attente est mémorisée ; l’attente continue pour ne pas abandonner une commande encore active.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Non : l’objet command est conservé directement.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Par commande propriétaire, pas par instruction.
- **Cette granularité est-elle nécessaire ?** : Oui : une commande peut effectuer une opération complète choisie par la machine.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : La machine peut fournir une action groupée ; aucun découpage imposé.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : L’action est stockée une fois ; le travail n’est pas recréé.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : CancelPending retire le lot non commencé et SignalExit demande la sortie du lot actif avant la commande.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Pas de calcul de données émulées.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Les états nécessaires sont relus sous verrou au réveil, car ils peuvent changer.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : L’objet command contient le résultat d’achèvement partagé ; ce n’est pas une copie de l’état invité.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : PulseAll suit l’enregistrement ; la sortie est signalée après libération du verrou.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun état de cache dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucune RAM émulée accessible dans ce fichier.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Les effets matériels de l’action restent sous la responsabilité de son propriétaire.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Aucun calcul d’adresse.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune conversion mémoire.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert à regrouper ici.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucune copie de buffer ou contexte invité.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Un OwnerCommand est alloué par commande ; nécessaire pour suivre chaque attente simultanée. Aucun gain mesuré ni suppression spéculative.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : La file est réutilisée ; les commandes terminées sont retirées par le consommateur.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Completed et Failure sont écrits directement dans la commande attendue.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Aucune clé de cache.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Pas de traduction reconstruite.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de régions de code stockées.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Pas d’invalidation dans cette méthode.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : La référence de commande évite une recherche par index.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Ajout sous _gate ; retrait par MainLoop ou BeginStop sous le même verrou.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Aucun écrasement silencieux ; chaque appel attend sa propre commande. Pas de limite arbitraire ajoutée.
- **Les données consommées sont-elles retirées exactement une fois ?** : TryDequeue retire chaque objet une fois dans les traitements consommateurs.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : FIFO d’enregistrement ; chaque appel conserve la référence jusqu’à publication de son résultat.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Arrêt annule les commandes en attente ; échec du worker réveille les appelants et remonte une erreur.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Pas de comptage de cycles.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : CancelPending conserve un résultat interrompu pour le budget annulé ; aucune consommation fictive ici.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Pas d’échéance calculée.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : L’attente est nécessaire au contrat synchrone ; aucun verrou n’entoure l’action elle-même.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : La commande est enregistrée avant SignalExit ; MainLoop la traite après restitution de l’exécution active.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucune confusion entre bloc natif et budget.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Oui : file et résultat appartiennent à cette instance.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : La machine sélectionne le worker ; MainLoop exécute l’action sur son propriétaire.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Le verrou protège réellement des échanges entre threads.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Pas de changement de propriétaire du travail ; l’action est envoyée au propriétaire existant.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Completed, Failure et _finished sont observés sous _gate ; les producteurs réveillent les attentes.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : L’action attend la fin du lot actif ; l’appelant attend ensuite la fin de l’action.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Des instances différentes ont des verrous différents.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Aucun calcul SIMD dans cette coordination.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : L’achèvement doit être publié immédiatement pour libérer l’appelant.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun calcul matériel ni format modifié.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : L’action peut modifier le travail ; cette méthode n’invente aucun effet mémoire IR.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Pas de déclaration d’effets dynarec ici.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Les commandes ne sont pas relancées après une interruption d’attente ; elles restent suivies jusqu’à leur terme.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : SignalExit prépare une commande propriétaire ; aucun changement de contexte matériel imposé.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli interprété.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : EnsureReady refuse une instance non prête ; _stopping interdit une nouvelle commande.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : La commande ne possède pas le travail ; elle ne le détruit pas. MainLoop en garde la responsabilité.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Aucun reset implicite.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : La méthode ne rend pas une référence de travail à conserver hors de l’action ; les captures de l’appelant restent sa responsabilité.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Non : les exceptions correspondent à un défaut d’usage, une interruption ou l’échec du travail.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Non : signalisation, action, worker et interruption d’attente sont remontés, éventuellement agrégés.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun log construit.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Les contrôles de préparation et d’achèvement couvrent deux instants séparés par un traitement concurrent.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Oui : disponibilité au worker ; validité de l’opération matérielle à l’action fournie.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Import System.Runtime.ExceptionServices rétabli dans ce fichier et dans Pause ; méthode et appelants gardent leur signature.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : L’ancienne méthode n’est plus dupliquée dans Execution.Worker.cs.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Aucun nouveau contrat public ; même InvokeOwner.
- **La documentation décrit-elle le fonctionnement conservé ?** : Oui : fonctionnement statique et correction d’import consignés ; aucun build ni test exécuté.


## Fichier : `Services/Execution.Worker.Dispatch.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : soumettre un budget, attendre son résultat et annuler un lot non commencé.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune politique propre à une machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Contrats ExecutionWorkResult et ExecutionWorker, sans accès à une puce.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Oui : Dreamcast, Saturn et ThirtyTwoX utilisent Dispatch puis WaitCompletion.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Non : une seule implémentation dans les fichiers partiels.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : budget, sequence et les indicateurs sont tous utilisés.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante conditionnelle.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : dispatch et consommation du travail.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Oui : cycle complet d’un lot soumis.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Non : trois opérations cohérentes dans le même fichier.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Même namespace et classe partielle ; CancelPending privé.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui, Services.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Zéro représente l’absence d’exécution ; WorkerState utilise le catalogue existant.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Oui pour le diagnostic ; les exceptions système gardent leurs messages système.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Saturn transmet cycles ; Dreamcast et ThirtyTwoX soumettent aussi des unités de travail égales à1. Aucun nombre d’appels mesuré.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Le contrat accepte des unités choisies par le travail ; aucune conversion superflue.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucune redirection vers une autre puce.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Les budgets distincts correspondent aux contrats des travaux ; ils ne sont pas assimilés arbitrairement à des cycles.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : RejectExecution interdit l’appel depuis une commande propriétaire ; WaitCompletion refuse le propriétaire.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Dispatch exige budget non nul, worker disponible et aucun résultat restant.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Chaque méthode a un effet propre ; aucune simple chaîne de transmission.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Non : soumission et attente doivent rester séparées pour exécuter plusieurs workers en parallèle.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Aucun traitement exceptionnel de machine incorporé.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Dispatch retourne la séquence à fournir à WaitCompletion.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : La boucle attend résultat ou fin du worker.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours de collection.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Aucun scan ni recherche imbriquée.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Séquence incrémentée en checked ; attente refusée pour une séquence étrangère, consommée ou un second attendant.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Non : résultat conservé directement.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Par budget décidé par la machine.
- **Cette granularité est-elle nécessaire ?** : Le service ne réduit pas le budget à une instruction.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Oui : le budget peut couvrir plusieurs unités du travail.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Le worker et le travail sont réutilisés ; ce fichier ne les recrée pas.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Aucune frontière matérielle choisie par le service.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Aucun calcul de données émulées répété.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Les conditions de disponibilité sont lues sous verrou, puis peuvent évoluer lors de l’attente.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : _sequence et _consumedSequence distinguent travail courant et résultat déjà consommé.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : PulseAll suit une nouvelle demande ; les consommateurs sont réveillés par les publications correspondantes.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun cache dérivé ; les indicateurs changent sous _gate.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucun accès RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun accès aux registres.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Aucun mapping d’adresse.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune conversion mémoire.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Seule la petite valeur ExecutionWorkResult est copiée pour restitution.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucun format ni boutisme converti.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Aucune allocation explicite sur le chemin normal de ces trois méthodes.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Champs et synchronisation sont réutilisés.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Le résultat est placé dans _result puis retourné ; aucun buffer intermédiaire.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé de cache.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Pas de reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de régions recouvrantes.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Pas d’invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : La séquence correspond au seul lot courant.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Un seul lot en attente, en exécution ou résultat non consommé ; Dispatch refuse d’écraser cet état.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Une nouvelle soumission invalide lève une erreur ; elle ne remplace pas silencieusement le lot précédent.
- **Les données consommées sont-elles retirées exactement une fois ?** : WaitCompletion met _resultReady à false puis mémorise la séquence consommée.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Un seul lot stocké ; le résultat reste disponible jusqu’à sa consommation.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : CancelPending publie (0,true) ; l’appelant peut consommer cette interruption avant toute nouvelle soumission autorisée.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Le service ne débite pas de cycles ; il restitue les unités déclarées par le travail.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Une annulation avant exécution restitue zéro ; aucune unité fictive.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance calculée.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Le verrou protège la publication ; l’attente porte sur la fin d’un lot, pas chaque instruction.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Les commandes en attente empêchent un nouveau Dispatch ; aucun dépassement de leur ordre.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Le budget reste une limite de travail ; aucune taille de bloc natif imposée.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Tous les champs appartiennent à cette instance.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : La machine choisit l’emploi du worker.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Les champs sont partagés entre appelant et propriétaire : le verrou est nécessaire.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Aucune acquisition du travail à chaque lot.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Soumission et consommation sous _gate ; _waiting est remis à false en finally.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Il faut consommer le résultat précédent avant une nouvelle soumission.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Les machines peuvent soumettre à plusieurs workers avant d’attendre leurs résultats ; les routes Saturn et ThirtyTwoX le font.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Aucun calcul vectorisable ici.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Le résultat doit être publié pour débloquer l’attente.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun résultat matériel ni arrondi modifié.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Les effets sont l’enregistrement d’un budget et la restitution de son exécution.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet IR déclaré.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Une interruption d’attente libère _waiting sans déclarer le résultat consommé ; une attente ultérieure peut encore le prendre.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : L’annulation du lot non commencé évite une exécution après une demande propriétaire ou d’arrêt.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli interprété.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : EnsureReady protège la soumission ; l’arrêt réveille l’attente et fournit résultat ou échec.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucune ressource native possédée ici.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Aucun reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : La séquence et la vérification disposed empêchent d’assimiler un ancien résultat à une nouvelle opération.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Non : les erreurs signalent un contrat non respecté.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : _failure est propagé ; une fin sans résultat n’est pas transformée en réussite.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun log.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Les contrôles de soumission et de consommation portent sur des moments différents.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Oui : budget et séquence au service ; sens des unités au travail et à la machine.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Signatures et namespace inchangés ; appelants repérés dans les trois machines.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Les trois méthodes ne restent pas dupliquées dans le fichier principal.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Oui : deux entrées publiques, helper privé.
- **La documentation décrit-elle le fonctionnement conservé ?** : Oui :96réponses consignées ; aucune exécution ni mesure de performance.


## Fichier : `Services/Execution.Worker.Execution.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : boucle exécutée par le thread propriétaire.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun ; le travail concret provient de la machine.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Non : aucune sélection de machine ou moteur.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Oui : factory, IExecutionWork et commande interne.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : MainLoop est le point d’entrée Thread créé par Start.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Aucune seconde boucle propriétaire conservée dans Execution.Worker.cs.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Tous les locaux participent à l’exécution ou au nettoyage.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : exécution du worker.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Oui : initialisation, boucle et finally de son propriétaire.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Non : conserver le finally avec la boucle rend sa propriété explicite.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : MainLoop reste privée dans la même classe partielle.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui, Services.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Erreurs via InvalidState et exceptions capturées ; aucun message utilisateur brut.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : WorkerState traduit ; les erreurs du travail restent celles du composant concerné.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Un thread appelle MainLoop une fois ; chaque itération prend une commande ou un lot. Nombre d’itérations non mesuré.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : IExecutionWork est nécessaire pour fournir un travail générique ; aucun wrapper ajouté au lot.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Non : l’instance work est celle créée sur ce propriétaire.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Commandes et lots ont des contrats distincts ; ils ne doublent pas la même opération.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : OwnerCommandScope protège les commandes contre une attente réentrante de leur propre worker.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : La factory doit produire un travail non nul ; Execute ne doit pas dépasser budget.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Non : la méthode pilote réellement l’état, l’attente et les erreurs.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : La boucle et sa destruction restent réunies ; pas de fusion avec l’API appelante.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : La capture d’erreur et le nettoyage sont hors du déroulement réussi d’un lot.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Execute rend le nombre réellement exécuté et son interruption ; pas de recalcul générique.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Chaque tour retire une commande ou prend un lot ; sinon Monitor.Wait bloque.
- **Recommence-t-elle un parcours déjà effectué ?** : Pas de nouveau parcours de file pour retrouver une commande.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Queue.Dequeue prend la commande en tête ; aucun scan.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Arrêt vérifié avant toute sélection ; résultats dépassant budget refusés.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste reparcourue.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Par commande ou budget, jamais par instruction dans ce service.
- **Cette granularité est-elle nécessaire ?** : Le travail choisit sa granularité interne.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Oui : une factory pour toute la vie, des lots successifs sur le même travail.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : La source d’annulation est réutilisée tant qu’elle n’a pas été annulée.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : La machine fixe les échéances et le travail restitue sa sortie coopérative.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Pas de calcul invité répété.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Les états d’attente doivent être relus après réveil concurrent.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Le local work conserve la propriété ; _work publie seulement la référence pour SignalExit.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Les publications suivent création, sélection, achèvement et fermeture.
- **Les états dérivés sont-ils invalidés précisément ?** : Pas de cache dérivé ; les indicateurs sont actualisés sous _gate.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucun accès RAM imposé par MainLoop.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Les effets matériels appartiennent à Execute et aux commandes.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Aucune adresse traduite.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune conversion mémoire.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Le service fournit un budget et laisse le travail grouper ses accès.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucune copie de contexte ou buffer.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucun boutisme converti.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Une CancellationTokenSource est créée au premier lot puis après annulation ; les lots ordinaires la réutilisent.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : La source retirée est disposée hors verrou ; travail et file sont réutilisés.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Le résultat est publié directement dans _result.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé de code.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Pas de traduction reconstruite.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de cache natif possédé ici.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Pas d’invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : La file fournit directement la prochaine commande.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : La sélection des commandes et du seul lot pending est protégée par _gate.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Aucun écrasement du lot : Dispatch interdit une nouvelle soumission avant consommation.
- **Les données consommées sont-elles retirées exactement une fois ?** : La commande est retirée avant exécution puis son résultat publié une fois en finally.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Les commandes sont FIFO et prioritaires sur un lot ; une pause autorise encore les commandes propriétaires.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : BeginStop annule les commandes restantes ; tous les appelants sont réveillés après fermeture.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : MainLoop ne débite pas de cycles ; il vérifie uniquement Executed <= budget.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Le résultat de Execute est conservé tel quel.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune prochaine échéance calculée ici.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Attente sans travail, pendant pause ou pendant signaux actifs ; pas de barrière par instruction.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Les signaux doivent finir avant de lancer un autre lot, évitant qu’un ancien signal atteigne le suivant.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Execute peut restituer une interruption ; le lot n’est pas assimilé à un bloc indivisible.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : État par worker ; travail créé sur son propriétaire.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Oui : toute exécution et destruction de work restent sur ce même thread.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Les verrous publient les échanges ; Execute et Action sont exécutés hors verrou.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Le travail ne change pas de propriétaire entre lots.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Résultat, Completed, Failure et fin sont publiés sous _gate puis PulseAll.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : La factory précède tout travail ; la restitution précède un nouveau lot.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Des workers distincts restent indépendants ; aucun verrou global dans MainLoop.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : La vectorisation relève du travail concret, pas de cette boucle.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Chaque fin de commande ou lot doit réveiller son appelant.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Pas de modification d’arrondi ou de saturation ; aucun calcul matériel ajouté.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Le service demande Execute avec budget et token, puis vérifie son résultat.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet IR déclaré ici.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Une commande n’est pas répétée si elle échoue : son erreur est enregistrée, puis la boucle continue.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : La sortie coopérative permet les commandes et l’arrêt ; aucun fallback imposé.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun appel à un interpréteur ; le moteur appartient au travail.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : La factory publie ready ; tout échec mène au finally et à une fin observable.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : work.Dispose est exécuté sur son propriétaire ; la source d’annulation est libérée dans un finally imbriqué.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache du travail effacé arbitrairement par le service.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Aucun reset implicite.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : _work est retiré après la fin des signaux ; aucun signal restant ne conserve le travail pendant sa destruction.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Non : exceptions pour échecs et violations de contrat.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Les erreurs de commande sont rendues à l’appelant ; celles du travail et du nettoyage sont mémorisées dans _failure.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun journal sur chaque lot.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Le contrôle du résultat appartient au consommateur du contrat Execute, pas à une répétition de son calcul.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Oui : bornage au service, comportement matériel au travail.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : MainLoop reste la cible de Thread ; imports requis présents.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : L’ancienne copie dans Execution.Worker.cs est retirée.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Méthode privée ; aucun détail du travail exposé.
- **La documentation décrit-elle le fonctionnement conservé ?** : Oui :96réponses ; validation statique uniquement, aucun résultat de performance annoncé.


## Fichier : `Services/Execution.Worker.Pause.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : pause et reprise des lots.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune fréquence, puce ou machine sélectionnée.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Oui : même API du worker, sans accès direct au travail depuis l’appelant.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Pause et Resume font partie du contrôle du worker et sont utilisées par son propriétaire.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de seconde implémentation de ces deux méthodes.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : threadId et _pauseThreadId empêchent une attente récursive ; tous les autres états servent aux transitions.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune compilation conditionnelle.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : pause du worker.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Oui : deux transitions complémentaires.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Non : leurs traitements restent entiers.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Même classe partielle ; API publique conservée.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui, Services.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Zéro identifie l’absence de propriétaire de pause ; diagnostics existants pour usage invalide.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Diagnostic WorkerState traduit ; aucune chaîne utilisateur ajoutée.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Le propriétaire demande une pause avant une opération exigeant restitution, puis Resume pour permettre de nouveaux lots. Fréquence non mesurée.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : SignalExit réalise la sortie coopérative ; pas de wrapper matériel.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucun reroutage matériel.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Pause ne détruit pas le travail ; Stop le termine. Ces chemins ne sont pas interchangeables.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : OwnerCommandScope, IsOwnerThread et _pauseThreadId empêchent les auto-attentes identifiées.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Worker prêt, appelant distinct de son propriétaire, pas d’arrêt en cours.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Non : Pause attend réellement la restitution ; Resume publie son autorisation.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Les deux opérations sont déclenchées à des moments distincts ; les fusionner supprimerait la pause.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Les erreurs sont collectées hors du déroulement normal.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Pas de recherche à refaire après Pause ; la restitution a déjà été attendue.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Une première boucle attend une autre transition de pause ; la seconde attend travail, commande et signaux actifs.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours de données invitées.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Aucun scan de collection.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Les réveils revérifient ready ; le finally efface _pausing et son propriétaire même après erreur.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : À la demande de pause/reprise, pas à chaque instruction.
- **Cette granularité est-elle nécessaire ?** : Oui pour le contrôle propriétaire.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Les lots suivants réutilisent le même travail.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Aucune réinitialisation de la puce ou du moteur à la reprise.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : La sortie est coopérative ; la machine décide quand demander la pause.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Pas de calcul invité.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Les conditions sont relues après réveil car elles sont concurrentes.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : _paused conserve l’interdiction des lots ; _pausing représente la transition en cours. Les deux ne sont pas redondants.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : PulseAll suit l’entrée et la fin de transition ainsi que Resume.
- **Les états dérivés sont-ils invalidés précisément ?** : Pas de cache dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucune RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun registre matériel.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Aucune adresse.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune conversion mémoire.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucune copie de contexte.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucun boutisme.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Aucune allocation explicite sur une pause réussie ; erreurs agrégées seulement sur échec.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Le travail et sa synchronisation restent réutilisés.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Pas de buffer de sortie.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de cache indexé.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Pas de reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de région dupliquée.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Aucune invalidation du code lors de Pause.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Aucun index.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : CancelPending annule uniquement le lot non commencé ; les commandes restent sous le contrôle de MainLoop.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Pas d’écrasement de résultat ; Dispatch reste interdit pendant la pause.
- **Les données consommées sont-elles retirées exactement une fois ?** : Aucune consommation directe de commande dans Pause.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Les commandes propriétaires sont encore autorisées par MainLoop pendant une pause ; leur ordre de file est conservé.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Resume retire _paused ; un lot annulé doit d’abord voir son résultat consommé selon le contrat du dispatch.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Le lot pending annulé reçoit zéro unité interrompue ; le lot actif rend son résultat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance matérielle recalculée.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : L’attente assure la fin du travail actif ; pas de barrière par instruction.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : La pause est publiée avant SignalExit ; aucun nouveau lot ne peut commencer pendant cette transition.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucune taille de bloc fixée ; l’exécution active est invitée à restituer sa session.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Les états de pause appartiennent à chaque worker.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : La machine commande ; le travail ne change pas de thread.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Les verrous protègent des appelants concurrents ; SignalExit se fait hors verrou.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : La pause ne libère ni ne recrée le travail.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : La transition et son propriétaire sont publiés sous _gate ; le finally réveille tous les attenteurs.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Resume doit attendre la fin d’une transition Pause ; la restitution dépend du travail actif.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Les autres instances ne partagent pas ce verrou.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Aucun calcul SIMD.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : La publication de la pause doit précéder la demande de sortie.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun calcul matériel ni arrondi modifié.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Les effets sont l’interdiction/reprise des lots et une demande de sortie coopérative.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Pas d’effet IR déclaré.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Le lot actif n’est pas recommencé par Pause ; son résultat reste celui de Execute.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : La sortie est requise par l’appel de pause ; pas de changement arbitraire du contexte invité.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli interprété.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Pause attend la restitution et Resume refuse un arrêt ou une pause encore en transition.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucune ressource détruite par Pause/Resume ; _pausing est nettoyé en finally.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : La pause ne réalise aucun reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Aucune nouvelle instance ni référence de travail créée pendant Resume.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Pas d’exception comme parcours normal.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Erreurs de signalisation et interruptions sont réémises ; une défaillance du worker est propagée.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun log.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Les contrôles après attente sont nécessaires puisque le worker peut s’être arrêté.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Oui : transitions au service ; état matériel au travail.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Import System.Runtime.ExceptionServices rétabli après extraction ; signatures inchangées.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Les méthodes ne sont plus dupliquées dans le fichier principal.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Oui : aucun nouvel accès aux états internes.
- **La documentation décrit-elle le fonctionnement conservé ?** : Oui :96réponses ; aucune compilation, exécution ni mesure.


## Fichier : `Services/Execution.Worker.Signals.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : signaler la sortie du lot actif.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune connaissance de machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Oui : IExecutionWork.RequestExit et token d’annulation.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Appelé par arrêt, pause et commande propriétaire.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Aucun doublon après extraction.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : work et cancellation retiennent les objets visés pendant le signal ; _signals protège cette durée.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : signaux de sortie du worker.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Une seule opération complète.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Non : le finally reste avec le signal qu’il protège.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : SignalExit privé, même classe et namespace.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui, Services.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Erreur via AddFailure ; aucun message utilisateur brut.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Les exceptions du travail conservent leurs diagnostics ; aucun nouveau texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Pause, Stop, RequestStop et InvokeOwner demandent la sortie ; aucun relevé d’appels mesuré.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Token et RequestExit correspondent à deux contrats de sortie du même travail, pas à une copie de calcul.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucun reroutage vers une autre puce.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Les demandeurs partagent cette méthode.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Cancel peut appeler des callbacks ; Cancel et RequestExit sont donc exécutés hors _gate.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Ne fait rien sans exécution active ; sinon retient les références avant appel.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Non : méthode responsable de la protection et des deux demandes.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Les deux demandes et le finally doivent rester ensemble.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Les erreurs sont collectées séparément pour tenter RequestExit même si Cancel échoue.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Pas de recherche ultérieure ; références capturées sous verrou.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours répété.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Aucun scan.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Compteur incrémenté en checked et décrémenté en finally.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : À une demande de sortie, pas à chaque instruction.
- **Cette granularité est-elle nécessaire ?** : Oui : signal coopératif ponctuel.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : La machine peut demander la sortie de son lot entier.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Aucune création ou initialisation du travail.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : MainLoop attend la fin des signaux avant tout nouveau lot.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Pas de calcul invité.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : _executing et _work sont lus ensemble sous verrou.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Les locaux retiennent les références pendant l’appel ; _signals représente leur utilisation extérieure.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Pas de signal si aucun lot actif.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun cache ; le compteur est publié sous _gate.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucun accès RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Aucune adresse.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune conversion mémoire.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucune copie de buffer ou contexte.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Pas d’objet créé sur le chemin réussi ; allocations seulement lors d’agrégation d’erreurs.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Token source et travail sont empruntés au worker.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Aucun résultat de données.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Pas de reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de stockage dupliqué.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Aucune invalidation de code.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Aucun index.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de file locale ; _signals compte les appels actifs.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Le checked évite un débordement silencieux du compteur.
- **Les données consommées sont-elles retirées exactement une fois ?** : Chaque prise de référence est relâchée par son finally.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Les références restent valides jusqu’au décrément.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Les attenteurs sont réveillés même après une erreur de Cancel ou RequestExit.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Le travail restituera ses unités exécutées ; le signal ne les calcule pas.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : MainLoop doit attendre _signals ==0 avant réutilisation ou destruction.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Un ancien signal ne peut ainsi être reporté sur le lot suivant.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Pas de taille de bloc imposée.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Compteur, token et travail sont propres à cette instance.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : La demande traverse un contrat coopératif ; l’exécution reste sur le propriétaire.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Le verrou protège les références ; les callbacks sont hors verrou.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Le travail n’est pas détruit ni transféré par ce fichier.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : MainLoop observe _signals sous le même verrou ; PulseAll publie la fin du signal.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : La capture des références précède leur utilisation ; leur libération suit les deux tentatives.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Les autres workers n’utilisent pas ce verrou.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Aucun calcul vectorisable.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : La fin doit être publiée pour débloquer pause, boucle et destruction.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun calcul matériel ni arrondi.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : RequestExit doit demander une restitution coopérative ; le token représente l’annulation du lot.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet IR.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Pas de répétition d’instruction ; la demande ne réexécute pas le lot.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Sortie explicitement demandée par le propriétaire du worker.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli interprété.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Le signal ne démarre que si work est publié et exécuté.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Il ne dispose pas les objets empruntés ; le finally restitue seulement sa protection _signals.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Aucun reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : MainLoop attend les signaux avant de retirer _work et de disposer le travail.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Exceptions seulement sur échec.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Les deux erreurs possibles sont conservées et remontées ; RequestExit est tenté malgré l’échec de Cancel.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun log.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : La vérification d’exécution évite un signal sans cible ; pas de validation matérielle dupliquée.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Oui : durée de vie au worker, mécanisme de sortie au travail.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Même méthode privée ; imports complets.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Ancienne copie retirée du principal.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Aucun nouvel accès public.
- **La documentation décrit-elle le fonctionnement conservé ?** : Oui :96réponses, examen statique uniquement.


## Fichier : `Services/Managed.Execution.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : adapter des callbacks gérés au contrat IExecutionWork et à un groupe d’exécution optionnel.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucun choix de machine ou puce.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Oui : callbacks et ExecutionGroup ; aucune dépendance vers Emulation.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Oui : routes SegaEmu Dreamcast, Saturn, ThirtyTwoX, MegaCd et AcornEmu BbcMaster Turbo/Master512.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Aucune seconde implémentation équivalente identifiée dans ce service.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Tous les callbacks servent ; dispose et group sont facultatifs par contrat.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune condition de compilation.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : exécution gérée.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Les méthodes exécutent et protègent la même instance de travail.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Les callbacks restent ensemble ; seuls les champs passent dans State.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Même type public ; état et EnsureOwner privés.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Corrigé : champs dans State/Managed.Execution.State.cs, méthodes dans Services.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Les violations utilisent MultithreadingErrorCode.Session ; aucun texte utilisateur brut.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Session est traduit dans les trente catalogues d’erreurs.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Les machines construisent l’adaptateur dans leur factory ; le worker appelle Execute par budget, RequestExit sur demande et Dispose à la fin.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Les delegates sont le contrat d’adaptation existant ; pas de nouvelle couche ajoutée.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Le callback vise le travail choisi par la machine, pas une puce sélectionnée ici.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Exécution avec ou sans groupe utilise la même méthode et le même callback.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : _running refuse une exécution récursive ; OwnerCommandScope interdit l’exécution depuis une commande propriétaire.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Execute exige propriétaire correct, instance ouverte et budget non nul.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : RequestExit transmet le signal après vérification de durée de vie ; il est nécessaire au contrat IExecutionParticipant.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Le signal doit pouvoir arriver pendant Execute ; il ne peut être fusionné avec lui.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : L’annulation de l’entrée est isolée avant le début du travail.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Le callback retourne son nombre exécuté ; le service contrôle sa borne.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle locale.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours répété.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Aucune recherche imbriquée.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : La session using est rendue à chaque sortie ; _running est remis à false en finally.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Par budget, sans hypothèse sur son unité.
- **Cette granularité est-elle nécessaire ?** : La machine fixe la granularité du callback.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Les callbacks sont capturés une fois, réutilisés pour plusieurs budgets.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : L’adaptateur et son enregistrement vivent pendant toute leur instance.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Le groupe autorise l’exclusivité entre sessions ; la machine garde les budgets et les échéances matérielles.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Aucun calcul invité répété.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Le token est vérifié avant et après l’entrée car celle-ci peut attendre.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : _running représente une exécution active ; _disposed la fin de vie : états distincts.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Le groupe reçoit les entrées/sorties de session, pas une notification par instruction.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun cache dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucun accès RAM imposé par l’adaptateur.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Les effets matériels sont dans le callback appartenant à leur propriétaire.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Aucun mapping.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune conversion mémoire.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Le callback peut traiter un lot sans fractionnement imposé ici.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucune copie de contexte invité.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucun boutisme.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Pas d’objet créé explicitement dans le parcours Execute normal ; session valeur. Les delegates sont fournis au constructeur.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Enregistrement et callbacks réutilisés.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Le résultat du callback est retourné directement.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Aucune clé de cache.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Pas de reconstruction de traduction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de régions stockées.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Aucune invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Aucun index.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de file locale.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : La réentrance est refusée au lieu d’écraser un état actif.
- **Les données consommées sont-elles retirées exactement une fois ?** : La session using est rendue une fois pour cet appel.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Le résultat est retourné au propriétaire appelant.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Annulation avant le début rend (0,true) ; une annulation pendant le callback relève de son contrat de restitution.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle débité par l’adaptateur ; Executed ne doit pas dépasser budget.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Le résultat réel est conservé ; zéro est réservé à l’entrée annulée sans travail commencé.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance recalculée.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : L’entrée dans le groupe n’attend que son exclusivité ; aucun verrou par instruction.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : La session est acquise avant le callback puis rendue avant sa prochaine exclusivité.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Le service ne fixe ni taille de bloc natif ni quantum matériel.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : État et callbacks propres à chaque instance.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Execute et Dispose exigent le thread de construction ; RequestExit peut être demandé depuis un autre thread selon le contrat.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Les champs propriétaires n’ont pas de verrou ajouté ; la signalisation reste le contrat distinct.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : L’enregistrement est créé une fois ; seule la session est acquise par budget.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Le worker protège la durée de vie pendant RequestExit ; le groupe protège ses sessions.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Il faut entrer dans le groupe avant le callback et en sortir après.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Les adaptateurs distincts ne partagent pas de verrou local.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : La vectorisation relève du callback.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Le résultat peut être restitué directement ; aucune publication intermédiaire.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Algorithme, arrondis et effets du callback inchangés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Le résultat déclare les unités exécutées ; le service refuse un dépassement.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucune déclaration IR générique.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Seule l’attente d’entrée annulée est convertie en interruption sans travail ; une erreur du callback n’est pas assimilée à cette entrée.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Le groupe coordonne l’exclusivité ; aucune restauration ou recompilation implicite.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli interprété : le callback fourni réalise le travail.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Le constructeur capture le propriétaire ; Dispose refuse une exécution active.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : L’enregistrement est retiré puis le callback de destruction est invoqué ; _disposed est fixé en finally.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé par l’adaptateur.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Aucun reset implicite.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Les callbacks restent privés ; aucune réaffectation à une autre configuration.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Non : seule l’annulation de l’attente est une exception attendue par le contrat du groupe.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Seule OperationCanceledException liée au token avant travail devient (0,true) ; les autres erreurs remontent.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun journal.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Le worker et l’adaptateur contrôlent chacun leur contrat public ; aucune recherche ou calcul invité répété.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Oui : propriétaire et budget à l’adaptateur, sens matériel au callback.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Type et namespace inchangés ; déplacement des champs sans modification des méthodes.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Champs retirés du fichier Services ; aucune double déclaration.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Oui : mêmes Execute, RequestExit et Dispose, aucun état rendu public.
- **La documentation décrit-elle le fonctionnement conservé ?** : Oui :96réponses ; aucune compilation, aucun test ni gain de performance annoncé.


## Fichier : `Services/Multithreading.Error.Factory.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : construire le diagnostic correspondant à un code.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune sélection de machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Factory interne, catalogue interne, contrat diagnostic public séparé.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Oui : groupe, sessions, worker et ManagedExecution l’utilisent.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de factory parallèle.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Les quatre codes correspondent aux erreurs de ces consommateurs.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : factory d’erreurs multithreading.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Une seule méthode de construction.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Non : catalogue, définition et exception ont des rôles distincts.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Type et méthode internes ; namespace du service.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui, Services.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Définitions dans Constants/Multithreading.Error.Catalog.cs.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Les quatre clés sont présentes dans les trente catalogues d’erreurs.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Appelée lors des erreurs de session, réentrance exclusive, enregistrements et état worker ; nombre non mesuré.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Le switch sélectionne directement la définition ; pas de chaîne de conversions.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Non.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Les consommateurs utilisent la même factory.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Aucun callback ni réentrance dans cette méthode.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Code valide exigé ; retourne une nouvelle exception.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : La méthode sélectionne réellement le diagnostic.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Pas de fusion avec chaque appelant : elle éviterait alors moins bien la duplication du catalogue.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : La construction d’erreur est déjà séparée des traitements réussis.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : L’exception contient directement sa définition.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Aucune recherche imbriquée.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Switch exhaustif sur les quatre codes ; valeur inconnue refusée.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Uniquement sur erreur.
- **Cette granularité est-elle nécessaire ?** : Oui.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Aucune préparation par lot nécessaire.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Définitions constantes réutilisées.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Aucune interaction matérielle.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Pas de calcul invité.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Une sélection de code.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Pas de copie de catalogue.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Création seulement lorsque l’erreur est déclenchée.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun cache dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Sans objet : aucune RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Aucune adresse.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune conversion mémoire.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucun buffer copié.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion de format.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Une exception par erreur ; aucune allocation sur le chemin réussi des appelants.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Catalogue réutilisé.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : L’exception est créée directement à retourner.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé de cache.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Pas de reconstruction de code.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de région dupliquée.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Pas d’invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Chaque code valide correspond à une définition.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de file.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Pas de saturation.
- **Les données consommées sont-elles retirées exactement une fois ?** : Pas de données consommées.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Pas de données en attente.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Pas de reprise de file.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Aucune attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement matériel.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Aucun état mutable partagé dans la factory.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Aucun changement de thread.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Pas de verrou nécessaire.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Aucune ressource matérielle.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : La nouvelle exception appartient à l’appelant.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Sélection de la définition puis construction.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Aucune sérialisation.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Aucun calcul SIMD.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Aucune publication différée.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun effet matériel.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Le seul effet est la création du diagnostic.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet IR.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Aucune continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun changement de contexte.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Pas de cycle de vie matériel.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucun handle, abonnement ou mapping.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Aucun reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Aucune référence à une configuration.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Les appelants ne l’utilisent pas sur leur chemin réussi.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Code inconnu refusé par ArgumentOutOfRangeException, pas remplacé silencieusement.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun journal.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Validation du code placée dans la sélection centrale.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Oui : factory responsable de son domaine de codes.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Même type interne et namespace depuis son extraction.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Ancienne factory retirée du fichier Diagnostics/Multithreading.Errors.cs.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Oui : aucun nouvel accès public.
- **La documentation décrit-elle le fonctionnement conservé ?** : Oui :96réponses ; aucune compilation ni exécution.


## Fichier : `Services/Owner.Command.Scope.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : empêcher une exécution ou attente réentrante pendant une commande propriétaire.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun interne.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune connaissance de machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Oui : mécanisme interne utilisé par Multithreading et l’entrée d’exécution Dynarec de la même assembly.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Enter a un seul usage : using dans MainLoop ; RejectExecution protège les entrées d’exécution et de coordination.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de garde concurrent équivalent ajouté.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : _active et _ownerThreadId servent au contrôle de portée.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : ThreadStatic est requis pour isoler les threads ; aucune compilation conditionnelle.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : portée d’une commande propriétaire.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Oui : entrée, rejet et sortie de cette portée.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Un drapeau et son bail de quelques lignes forment un seul mécanisme ; pas de sous-fichier artificiel ajouté.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Type et Scope internes ; aucun accès extérieur au module.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui, Services.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Erreur via WorkerState, sans message brut.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Diagnostic déjà traduit dans les trente catalogues.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : MainLoop ouvre une portée par commande ; plusieurs entrées publiques rejettent la réentrance tant qu’elle reste active.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Un simple test thread-local ; aucun delegate supplémentaire.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Pas de reroutage.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Le garde est réutilisé par les entrées communes au lieu d’être dupliqué dans chaque puce.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Le callback peut appeler d’autres API ; RejectExecution refuse les auto-attentes concernées.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Enter refuse une portée déjà active ; Dispose exige portée active et thread propriétaire.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Les méthodes réalisent des transitions distinctes, pas de simple transmission.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Le using doit entourer l’action ; Enter et Dispose ne peuvent être fusionnés.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : L’erreur reste hors du chemin normal.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Scope contient directement le propriétaire, sans recherche.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Aucune recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Drapeau ouvert par Enter puis fermé par Dispose au seul usage using actuel.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Par commande propriétaire et vérification d’entrée ; pas par instruction.
- **Cette granularité est-elle nécessaire ?** : Oui : garde de réentrance.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : La portée couvre l’action entière.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Le garde thread-local ne crée aucun objet par commande.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Ne fixe aucune frontière matérielle.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Aucun calcul invité.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Un test du drapeau thread-local par entrée protégée.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Le propriétaire conservé dans Scope vérifie le thread de sortie.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Le drapeau change seulement à l’entrée/sortie de commande.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun cache dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucune RAM émulée.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Aucune adresse.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune conversion mémoire.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucun buffer copié.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Scope est un ref struct ; pas d’allocation explicite.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Pas de buffer ; drapeau réutilisé.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Bail retourné directement.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Pas de reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de stockage de code.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Pas d’invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Aucun index.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de file.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Une entrée imbriquée est refusée, pas empilée silencieusement.
- **Les données consommées sont-elles retirées exactement une fois ?** : Le seul usage actuel dispose le bail une fois par using.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Le bail ne traverse pas de file ni d’await.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Le finally implicite du using referme le garde si l’action échoue.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente dans le garde.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement matériel.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Drapeau propre à chaque thread ; propriétaire enregistré dans le bail.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : La commande reste sur le thread propriétaire.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucun verrou sur ce drapeau thread-local.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Scope ne possède aucune ressource externe.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Aucun partage inter-thread voulu ; Dispose sur un autre thread est refusé.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : La fermeture suit nécessairement l’entrée.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Les autres threads ont leur propre drapeau.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Aucun calcul vectorisable.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : La publication est locale et immédiate.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun effet matériel.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Le garde refuse l’entrée dans une exécution depuis une commande déjà active.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet IR déclaré.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Aucune reprise d’instruction.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Il empêche une entrée réentrante ; ne force aucune sortie de contexte invité.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli interprété.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Le using de MainLoop rétablit _active après succès ou erreur.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Pas de handle ni abonnement ; le bail referme le drapeau.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Aucun reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Scope n’est ni stocké ni rendu à un consommateur public ; aucun usage actuel de copie conservée pour une portée suivante.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Exception seulement sur usage invalide.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucune erreur avalée.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun journal.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Les vérifications portent sur les entrées distinctes susceptibles de réentrance.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Oui : garde commun au lieu d’un choix spécifique à une puce.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Usage unique de Enter et entrées RejectExecution identifiés ; aucun changement requis.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Pas de doublon retiré artificiellement.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Garde et bail restent internes ; aucun nouveau contrat.
- **La documentation décrit-elle le fonctionnement conservé ?** : Oui :96réponses consignées ; aucune exécution réalisée.


## Fichier : `State/Execution.Group.State.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : état privé d’ExecutionGroup.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucun comportement de machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Aucune API interne rendue publique.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Les six champs sont utilisés par groupe, enregistrements et sessions.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas d’ancien état parallèle conservé.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Aucun champ sans usage dans les méthodes examinées.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : état du groupe.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Tous les champs appartiennent à ce groupe.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Extraction des champs sans séparer les opérations du groupe.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Même classe publique partielle ; champs privés.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui, State.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Initialisation booléenne et compteurs nuls : états initiaux du mécanisme, pas de paramètres matériels bruts.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Aucun texte visible dans ce fichier.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Champs utilisés par Register, WithStoppedExecutions, Dispose et les objets internes Registration/Session.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Aucune couche d’appel ajoutée.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Pas de reroutage.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Les opérations partagent le même état, pas deux implémentations.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Aucun callback dans les déclarations ; le groupe appelle les participants hors verrou.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : État initial : aucun membre actif, pas d’exclusivité, instance ouverte.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Aucune méthode dans ce fichier.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Sans objet.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Aucun traitement fréquent.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Pas de résultat calculé ici.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : HashSet utilisé par les méthodes du propriétaire, sans scan ici.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Compteurs modifiés par les sessions sous verrou ; déclarations inchangées.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste parcourue ici.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : À la création ; champs utilisés aux entrées/sorties de sessions.
- **Cette granularité est-elle nécessaire ?** : Pas de travail par instruction.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Un groupe sert à plusieurs sessions.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Verrou et ensemble créés une fois.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : La machine fixe les frontières d’exclusivité.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : _active évite de recompter les sessions actives.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de lecture répétée dans les déclarations.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : _exclusive et _exclusiveThreadId distinguent possession et propriétaire ; pas de copie du même sens.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Les méthodes du groupe publient sous _gate.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun cache dérivé dans ce fichier.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucune RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Aucune adresse.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune conversion.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucun buffer copié.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Un objet verrou et un HashSet par groupe, pas par instruction.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Ensemble réutilisé pendant la vie du groupe.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Pas de destination de calcul.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Registration est l’identité des membres.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Pas de reconstruction de code.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de région dupliquée.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Aucune invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Ensemble correspond aux enregistrements encore ouverts.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de FIFO ; ensemble de membres.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Pas de saturation arbitraire ajoutée.
- **Les données consommées sont-elles retirées exactement une fois ?** : Les enregistrements sont retirés par leur propriétaire une fois.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Le groupe garde les membres pendant leur enregistrement.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Annulation des entrées traitée par Registration, pas dans les déclarations.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : _active permet d’attendre la restitution des sessions sans les recompter.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Exclusivité publiée sous verrou avant demande de sortie.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Oui : tous les champs sont d’instance.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Le groupe coordonne, il ne déplace aucune puce.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : _gate protège les échanges réels entre threads.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Pas de création par session du verrou ou de l’ensemble.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Compteur et exclusivité observés sous _gate.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Exclusivité exige _active ==0 avant l’action.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Des groupes distincts restent indépendants.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Pas de calcul vectorisable.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : L’exclusivité doit être visible avant de bloquer de nouvelles entrées.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun effet matériel.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Aucun effet IR dans les champs.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucune valeur IR détruite.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : L’état sert à rendre les sessions ; aucune continuation de CPU.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : L’exclusivité est demandée par le propriétaire, pas imposée ici.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : État initial cohérent, fermeture vérifiée par le groupe.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Le groupe ne détruit pas les participants empruntés ; leurs propriétaires les ferment.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Aucun reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Dispose refuse les membres ou opérations encore présents.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Aucune exception dans les déclarations.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucun masquage d’erreur.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun log.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Pas de contrôle dupliqué dans ce fichier.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Validation dans les méthodes du propriétaire.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Même propriétaire partiel et namespace.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Les champs sont retirés du fichier Services original.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Tous les champs restent privés.
- **La documentation décrit-elle le fonctionnement conservé ?** : Oui :96réponses ; aucun build ni test.


## Fichier : `State/Execution.Worker.State.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : état privé et commande interne du worker.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune information de machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Aucun état rendu accessible à une puce.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Tous les champs sont utilisés par les méthodes du worker examinées.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Aucune ancienne copie laissée dans le fichier principal.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Aucun champ inutilisé identifié ; pending, executing et resultReady décrivent trois phases différentes.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : état d’ExecutionWorker.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Même propriétaire pour la file, le thread et les transitions.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Pas de sous-fichier par indicateur ; l’état est regroupé.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : OwnerCommand privé ; ses champs internal restent enfermés dans un type privé.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui, State.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Initialiseurs de mécanisme ; aucun réglage matériel brut.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Les méthodes Start, Dispatch, WaitCompletion, Pause, Resume, InvokeOwner, MainLoop et SignalExit utilisent cet état.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Aucun appel ajouté par la classe partielle.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucun reroutage.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Un seul ensemble de champs partagé par les méthodes du propriétaire.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : OwnerCommand conserve l’action ; MainLoop la déclenche hors _gate.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : L’état initial ne contient ni thread lancé ni travail publié ni résultat.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Aucune méthode de transmission ici.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Pas d’opération à fusionner.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Aucun traitement exceptionnel dans les déclarations.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : _result et les séquences évitent une recherche par identifiant.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Queue ne nécessite pas de scan pour prendre la commande suivante.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Les séquences sont incrémentées en checked dans Dispatch ; _signals en checked dans SignalExit.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Pas de recherche dans les déclarations.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Création des champs une fois par worker.
- **Cette granularité est-elle nécessaire ?** : Aucune allocation de champ par instruction.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Un worker conserve son travail entre les lots.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : File et verrou réutilisés.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Les budgets sont fournis par la machine ; aucune valeur imposée.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Les indicateurs mémorisent la progression réelle au lieu de la reconstruire en parcourant la file.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de lecture répétée dans le fichier d’état.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : _work publie le travail ; le local MainLoop en possède la durée de vie. _sequence et _consumedSequence ont des rôles distincts.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Les méthodes mettent les indicateurs à jour aux transitions.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun cache calculé séparément.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucune RAM émulée stockée ici.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Aucun mapping.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune conversion mémoire.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucun buffer invité copié.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Verrou et file créés par instance ; OwnerCommand par commande, pas par instruction.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : La file et le résultat valeur sont réutilisés.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Les résultats sont écrits dans leurs champs finaux.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé de code.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Pas de traduction reconstruite.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de régions dupliquées.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Aucune invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Les séquences identifient le seul lot courant, pas un cache extensible.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : File de commandes distincte du seul lot pending.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Dispatch refuse de remplacer un lot ou résultat non consommé.
- **Les données consommées sont-elles retirées exactement une fois ?** : MainLoop ou BeginStop retire chaque commande ; Completed conserve son issue pour l’appelant.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Chaque appelant conserve l’objet de commande jusqu’à son achèvement.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Les états d’arrêt et de pause permettent la restitution prévue sans écraser un résultat.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : _budget contient des unités du travail, pas obligatoirement des cycles.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : _result conserve les unités effectivement rendues.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance calculée ici.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : _signals empêche un ancien signal de chevaucher le lot suivant.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Les transitions sont publiées par les méthodes sous _gate.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucune taille de bloc natif dans cet état.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Oui : tous les champs sont d’instance.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Le thread appartient au worker choisi par la machine.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Le verrou est nécessaire pour ces champs partagés ; pas de verrou global ajouté.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : La référence de travail reste stable jusqu’à destruction propriétaire.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Completed, Failure et résultat sont publiés sous _gate.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Les transitions doivent respecter création, exécution, restitution, arrêt.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Les autres workers conservent leurs propres champs et verrou.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Aucun calcul SIMD.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Les résultats doivent être publiés avant réveil des attenteurs.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun résultat matériel modifié par l’extraction.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Pas de déclaration IR.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Pas de destruction de valeurs IR.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Les séquences protègent la consommation ; pas de continuation d’instruction.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun changement de contexte matériel imposé.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun moteur interprété stocké arbitrairement.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : État initial et transitions conservés.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : _thread est rejoint par Stop ; _work et la source sont détruits dans MainLoop.finally.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Aucun reset implicite.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Les références sont retirées après fin des signaux ; l’instance ne redémarre pas après arrêt.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Les champs d’échec ne constituent pas un contrôle de flux normal.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : ExceptionDispatchInfo conserve l’échec pour sa propagation.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun journal.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Aucun contrôle dans les déclarations.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Les méthodes du propriétaire assurent les validations.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Même propriétaire partiel ; imports System, Threading, Collections.Generic et ExceptionServices présents.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Déclarations retirées du fichier principal.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Aucun champ public ; OwnerCommand reste privé.
- **La documentation décrit-elle le fonctionnement conservé ?** : Oui :96réponses ; aucune compilation ni exécution.


## Fichier : `State/Managed.Execution.State.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : état privé de l’adaptateur ManagedExecution.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune information de machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Callbacks privés fournis par leur propriétaire.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Tous les champs sont utilisés par constructeur, Execute, RequestExit ou Dispose.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Aucune copie conservée dans Services.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : execute, requestExit et dispose ont des rôles distincts ; group facultatif laisse registration nulle.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : état de ManagedExecution.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Champs d’une seule instance.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Pas de sous-fichier par callback ; regroupement cohérent.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Même type public partiel ; tous les champs privés.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui, State.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Identifiant de thread obtenu à la construction, aucune fréquence arbitraire.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Le service utilise ces champs pendant ses entrées publiques.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Aucun wrapper ajouté.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Pas de reroutage matériel.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Un seul callback d’exécution par instance.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Les callbacks sont appelés par le service, avec garde de propriétaire pour Execute et Dispose.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Callbacks requis validés au constructeur ; dispose facultatif.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Aucune méthode dans ce fichier.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Sans objet.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Aucun traitement occasionnel dans les déclarations.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Pas de résultat calculé ici.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Aucune recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Identifiant de propriétaire fixé à la construction.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Initialiseurs exécutés une fois par instance.
- **Cette granularité est-elle nécessaire ?** : Aucune initialisation par instruction.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Les mêmes callbacks servent aux budgets suivants.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Enregistrement réutilisé pendant la vie du travail.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : La machine fixe budgets et groupe.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Pas de calcul invité.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Identifiant du propriétaire mémorisé.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : _running et _disposed représentent activité et durée de vie, pas deux copies équivalentes.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Les méthodes modifient ces indicateurs aux transitions.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun état de cache dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucune RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Aucune adresse.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune conversion.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucune copie de buffer ou contexte.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Pas d’objet créé par ces déclarations à chaque budget ; callbacks reçus au constructeur.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Enregistrement et callbacks réutilisés.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Aucune destination de calcul.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Pas de reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de stockage dupliqué.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Aucune invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Aucun index.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de file.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : La réentrance est contrôlée par _running.
- **Les données consommées sont-elles retirées exactement une fois ?** : L’enregistrement est détaché lors de Dispose.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Les callbacks restent retenus pour toute la vie de l’instance.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Aucune file à reprendre.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle compté dans l’état.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat enregistré arbitrairement.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : _registration sert à la coordination facultative du groupe.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement matériel.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Oui : état propre à l’instance.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : _ownerThreadId capture le thread de construction ; le service contrôle Execute et Dispose.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucun verrou ajouté aux champs propriétaires.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : L’enregistrement n’est pas créé et détruit à chaque budget.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : RequestExit est le callback de signalisation distinct ; le worker protège sa durée de vie.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : L’état initial précède toute exécution et fermeture.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Les instances ne partagent pas ces champs.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Aucun calcul SIMD.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Aucune publication de données ici.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun effet matériel.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Pas de déclaration IR.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Pas de valeurs IR détruites.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : _running empêche une exécution récursive.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucune restauration ou recompilation demandée par ces champs.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Le callback peut être natif ou géré selon le propriétaire ; aucun repli imposé.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Champs initialisés une fois ; le service assure leur fermeture.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : L’enregistrement est retiré ; le callback dispose est exécuté par son propriétaire.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Aucun reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Aucune réaffectation des callbacks readonly à une nouvelle configuration.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Aucune exception dans les déclarations.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucun masquage d’erreur.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun journal.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Aucun contrôle dupliqué.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Les validations restent dans les méthodes du service.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Même propriétaire partiel ; imports System et Threading présents.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Les champs ont été retirés du fichier Services.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Tous les champs restent privés.
- **La documentation décrit-elle le fonctionnement conservé ?** : Oui :96réponses ; aucune compilation ni exécution.


## Utilité et coût comparés aux appels directs

- [x] Compléter `docs/project/chips/Common/Multithreading.md` avec les routes Acorn/Sega, le coût de Dispatch et la réutilisation des ressources.

**Bloc 2 — Le fichier et ses méthodes sont-ils effectivement utilisés ?** ExecutionWorker est consommé par BBC Master Turbo, Master512, ThirtyTwoX et le producteur Dreamcast. ManagedExecution adapte leurs callbacks au contrat de travail ; il ne choisit pas les puces ni les budgets.

**Bloc 4 — Plusieurs chemins réalisent-ils la même opération différemment ?** ThirtyTwoX appelle directement RunProcessor lorsque `_useCpuOwnerWorkers` est faux. En mode workers, la board fournit les échéances et délègue à deux propriétaires persistants. L’appel direct évite les verrous et réveils mais n’exécute pas ces deux propriétaires en parallèle. Aucune supériorité de vitesse du mode workers ne peut être déduite de sa seule existence.

**Bloc 10 — Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Dispatch écrit budget/séquence/drapeau sous le verrou existant, sans créer de Task ni de thread par lot. MainLoop réutilise CancellationTokenSource tant qu’elle n’a pas été annulée ; le résultat est une structure. Les commandes propriétaires ont leur propre objet de synchronisation ; ne pas assimiler leur coût à chaque instruction invitée.

**Bloc 17 — Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** MainLoop dispose le travail sur son propriétaire dans finally, puis sa source d’annulation. Stop signale la sortie puis rejoint le thread dans finally. La board reste responsable de demander l’arrêt et de libérer ses autres ressources.

**Décision.** Conserver le mécanisme partagé de propriété, coordination, arrêt et commandes, effectivement raccordé à plusieurs machines Acorn/Sega. Il ajoute un coût par lot comparé à un appel direct ; aucun gain universel de calcul ni FPS n’est affirmé. Ne pas imposer des workers aux machines qui n’ont pas de travail parallèle. Aucun nouveau changement de politique machine, test, build ou benchmark.
