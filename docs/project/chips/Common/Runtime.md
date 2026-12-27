# Common / Runtime

Audit statique en cours, référence de worktree `2b2cb4b93e`. **2fichiers entièrement documentés sur3**. Aucun build, test ou benchmark exécuté.

## Ordre de travail

- [x] Examiner tous les fichiers, racine puis sous-dossiers alphabétiques ;19blocs/96questions par fichier.
  - [x] Vérifier et corriger `Services/Native.Literal.Accessor.cs`.
  - [x] Vérifier et corriger `Constants/Native.Literal.Constants.cs`.
  - [x] Retirer `Contracts/Native.Literal.Accessor.Contracts.cs` avec le service Common et localiser ses deux delegates chez leurs propriétaires.

État courant : les trois sources Common/Runtime sont supprimées ; accesseurs Debug localisés chez M68000 et VDP. Les réponses antérieures décrivent l’examen avant retrait.


## Fichier : `Services/Native.Literal.Accessor.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : construire un accesseur de table littérale immuable à partir de son getter.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun générique ; aucun composant matériel sélectionné.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Non : les getters M68000 et VDP sont fournis par leurs consommateurs ; aucune adresse ou instruction de ces puces dans le service.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Oui : réflexion et émission IL restent dans le service ; les tables restent chez leurs propriétaires.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Oui : Cpu68000LiteralAccess.InstructionMap et VdpLiteralAccess.AttributeTable appellent Create sous DEBUG.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Le getter original reste la référence et le chemin utilisé si Create retourne null ; ce mécanisme préexistant est conservé.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Les paramètres, contrôles de signature et vérification du contenu servent à accepter uniquement le getter attendu.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : DEBUG correspond aux deux consommateurs ; le service est absent sans ce symbole.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Renommé Native.Literal.Accessor.cs selon la convention à points.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Oui : Create examine puis construit un seul accesseur.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Les étapes de Create restent ensemble ; seul le delegate et les constantes sont séparés.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Même type générique interne et namespace ; classe partielle, aucun accès public ajouté.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Méthode dans Services, delegate dans Contracts, valeurs dans Constants.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Opcodes, offsets, attributs RVA et nom technique sont maintenant isolés dans Native.Literal.Constants.cs.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Aucun message utilisateur ni journal ; le nom de méthode générée est un identifiant technique invariant.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Les initialisations statiques Cpu68000LiteralAccess.InstructionMap et VdpLiteralAccess.AttributeTable appellent Create une fois pour leur champ ; les getters de tables réutilisent ensuite le delegate. Aucun nombre d’accès mesuré.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Réflexion et comparaison du contenu sont à la création ; le getter courant appelle seulement le delegate retenu ou le getter original.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Non : le service reçoit MethodInfo ; il ne choisit ni puce ni table.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Les deux consommateurs utilisent le même mécanisme générique, avec ushort pour M68000 et uint pour VDP.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Le getter accepté doit être statique, sans paramètres, renvoyer ReadOnlySpan<T> et correspondre à la séquence IL contrôlée. Les getters originaux restent chez leurs propriétaires.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Create refuse une signature incompatible ou un runtime sans code dynamique ; il ne retourne le delegate construit qu’après comparaison des octets avec le getter original.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Aucune méthode qui ne fait que transmettre les arguments dans ce service.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Examen du getter, émission IL et contrôle de contenu sont déjà regroupés dans Create.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Le traitement occasionnel de création reste séparé des accès fréquents aux tables.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Le delegate retourné est conservé dans un champ static readonly par chacun des deux consommateurs ; la réflexion n’est pas répétée à chaque lecture.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : La boucle initiale avance offset pour chaque opcode Nop rencontré.
- **Recommence-t-elle un parcours déjà effectué ?** : La comparaison du contenu parcourt les deux spans une fois à la création ; pas à chaque utilisation.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Pas de recherche imbriquée dans une boucle ; les tokens sont résolus directement par le module source.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : La longueur exacte du corps est contrôlée avant les accès aux offsets de tokens ; les valeurs extraites gardent les mêmes offsets1et6 et longueur11 qu’avant classement.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste reparcourue pour retrouver le getter ; son delegate est conservé par le consommateur.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Create intervient à l’initialisation statique des deux consommateurs ; le delegate est ensuite réutilisé par leurs getters.
- **Cette granularité est-elle nécessaire ?** : La réflexion reste à la création, pas à chaque accès de table.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Oui : un accesseur est préparé pour servir les lectures suivantes.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Signature, tokens et contenu sont vérifiés une fois lors de Create.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Aucun effet matériel ni frontière de lot émulé : lecture de données littérales immuables.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Les consommateurs conservent le delegate ; ils ne reconstruisent pas la méthode pour chaque lecture.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Aucun registre ou réglage matériel lu par ce service.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : La méthode dynamique référence le champ RVA existant ; elle ne crée pas une deuxième table de données.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Création déclenchée par l’initialisation du champ static readonly du consommateur.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun cache de données mutables ni invalidation matérielle à gérer ici.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Le service ne traite pas la RAM émulée ; il accède à une table immuable du programme hôte.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun accès de registre matériel ; les tables restent sous la responsabilité de leurs composants.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Le corps IL est contrôlé avant résolution des tokens ; opcodes et offsets nommés conservent leurs valeurs précédentes.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : La comparaison des octets est limitée à la création ; aucune comparaison répétée par le getter retenu.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : SequenceEqual compare directement les spans ; aucun transfert matériel à regrouper.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : GetILAsByteArray crée le petit tableau du corps IL à la création ; aucune copie de la table RVA conservée.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : MemoryMarshal.AsBytes crée une vue des deux spans pour comparaison ; pas de conversion élément par élément ajoutée.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : DynamicMethod, ILGenerator et delegates sont créés à la préparation, pas dans le getter courant.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Le delegate conservé est réutilisé ; pas de buffer mutable partagé.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : La méthode générée retourne directement le span du champ existant.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de cache indexé par clé dans Create ; chaque consommateur conserve son accesseur de table.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : L’accesseur existant est réutilisé par le champ static readonly du consommateur ; Create ne tient pas de cache global concurrent.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Les données restent dans le champ RVA original ; aucune deuxième table conservée.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Aucune invalidation : seuls les champs statiques readonly RVA correspondant au getter accepté sont utilisés.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Aucune éviction ni reconstruction périodique prévue.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Les tokens résolus appartiennent au module de la méthode source ; aucun index de table invité dans ce service.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Aucune file, FIFO ou producteur asynchrone.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Aucun mécanisme de saturation.
- **Les données consommées sont-elles retirées exactement une fois ?** : Aucune consommation de file.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Le delegate conservé référence la méthode générée ; aucune donnée en attente.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Pas de reprise après saturation ou annulation dans ce service.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle émulé compté.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat ni dépassement de budget.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance matérielle.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Aucune barrière ou attente d’exécution ajoutée ; préparation lors de l’initialisation statique du consommateur.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement matériel délivré.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Le service ne définit ni bloc invité ni quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Create ne maintient aucun état mutable partagé ; variables locales par création et accesseur retenu par chaque consommateur.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Le service ne crée pas de thread et ne choisit pas le propriétaire d’une puce.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucun verrou ou opération atomique ajouté aux accès de table.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Le delegate est préparé une fois par champ consommateur ; pas d’acquisition et libération par lecture.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Aucune file inter-thread ; publication par les champs static readonly des consommateurs, données référencées immuables.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Les vérifications de signature et du corps précèdent la résolution puis la création du delegate.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Aucune sérialisation globale ; chaque création utilise ses variables locales.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Pas de calcul matériel à vectoriser ; SequenceEqual est déjà utilisé pour comparer les spans à la préparation.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Le delegate est publié seulement après le contrôle du contenu.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun calcul flottant, saturation ou effet matériel modifié par ce service.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : La méthode émise contient ldtoken, appel du CreateSpan validé, puis ret ; elle lit le champ RVA source.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucune déclaration d’effets IR du Dynarec commun dans ce service de tables hôtes.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Aucune continuation invitée ni effet matériel rejoué.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun contexte invité changé ; aucune sortie de bloc émulé.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Le retour au getter original est le contrat préexistant si l’accesseur facultatif ne peut être créé ; ce n’est pas un repli d’instructions invitées vers un interpréteur.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Création à l’initialisation du consommateur ; aucun reset matériel dans le service.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Objets gérés DynamicMethod et delegates ; aucun handle ou ressource IDisposable détenu par Create.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé à la réinitialisation d’une puce.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Aucune destruction ou reconstruction du delegate au reset matériel.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Pas de référence à une configuration machine ; le delegate vise les métadonnées et le champ source de son getter.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Les exceptions filtrées concernent seulement la préparation facultative, pas chaque lecture de table.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Les exceptions prévues rendent null, conformément au contrat existant ; les autres exceptions restent propagées. Ce comportement est conservé, pas ajouté pour masquer un défaut nouveau.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun journal dans le service ; nom de méthode générée construit seulement à la création.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Signature, forme IL, attributs RVA et égalité du contenu vérifient des conditions distinctes.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Les contrôles sont placés à la préparation ; aucun contrôle de table répété dans le getter généré.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Type et namespace conservés ; consommateurs M68000 et VDP continuent de référencer NativeLiteralAccessor<T>.Getter et Create.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Ancien NativeLiteralAccessor.cs retiré après déplacement ; service, constantes et contrat ont des chemins distincts.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Tous les types restent internes ; aucune API de puce ou service public ajoutée.
- **La documentation décrit-elle le fonctionnement conservé ?** : Les réponses décrivent le fonctionnement conservé et le classement. Aucun build, test ou benchmark exécuté ; aucun gain de vitesse affirmé.


## Travaux ajoutés à la suite

- [x] Remplacer les indirections évitables des banques SH4 et Holly, à la suite du fichier commun en cours.
  - [x] Modifier les fichiers de registres SH4 concernés et leurs déclarations pour employer des accès directs, en conservant tailles, miroirs, masques, effets et stockage de restauration.
  - [x] Modifier les fichiers Holly concernés pour employer des accès directs, en conservant droits, masques, callbacks matériels et contexte.
  - [x] Supprimer les fichiers de banque communs devenus sans consommateurs seulement après raccordement complet.
  - [x] Actualiser les rapports des composants sur les changements réellement effectués ; ne pas attribuer les FPS globaux à ces accès sans mesure.

La demande actuelle reste sans test ni compilation. Les relevés Dreamcast sont des résultats de machine complète ; les facteurs CPU différents ne constituent pas une comparaison à travail identique.

## Fichier : `Constants/Native.Literal.Constants.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : constantes décrivant la forme IL du getter accepté.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun générique.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucun opcode invité, adresse de puce ou choix de machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Constantes internes du service Runtime.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Toutes sont référencées par NativeLiteralAccessor.Create.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de deuxième définition conservée dans Create.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Opcodes, offsets, attributs et fragments de nom ont un usage.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Même garde DEBUG que le service et ses consommateurs.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : Native.Literal.Constants.cs.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Valeurs du même mécanisme regroupées.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Pas de fichier par opcode.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Classe interne non générique ; aucune visibilité accrue.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui, Constants.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Oui : opcodes, tailles, offsets, attributs RVA et nom technique sont isolés.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Identifiants techniques invariants ; aucun texte utilisateur.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Create utilise ces constantes lors de sa préparation ; pas de compteur mesuré.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Aucune couche d’appel pour une constante.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucun reroutage.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Une seule définition commune aux getters acceptés.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Aucun callback dans les constantes.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Valeurs fixes de la séquence IL contrôlée.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Aucune méthode.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Aucune chaîne à fusionner.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Aucun traitement fréquent.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Offsets définis directement.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Aucune recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Offsets de token1et6, appel5, longueur11 inchangés.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Pas d’exécution propre aux déclarations.
- **Cette granularité est-elle nécessaire ?** : Valeurs résolues dans le consommateur.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Constantes réutilisées.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Aucune acquisition par lot.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Aucune interaction matérielle.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Pas de calcul dynamique.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Aucune lecture de configuration.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Valeurs centralisées.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Aucune notification.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun état dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucun accès RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun registre matériel.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Tailles de token et offsets dérivés de sizeof(int) et sizeof(byte).
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune conversion mémoire ici.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucune copie de buffer.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion dynamique.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Pas d’allocation par accès.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Constantes réutilisées.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Aucun résultat à recopier.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé de cache.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Pas de reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de région dupliquée.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Pas d’invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Offsets constants du corps IL, pas d’index invité.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de file.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Pas de saturation.
- **Les données consommées sont-elles retirées exactement une fois ?** : Pas de consommation.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Pas de données en attente.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Pas de reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Aucune attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Aucun état mutable.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Aucun choix de thread.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucun verrou.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Aucune ressource.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Aucun échange mutable.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Pas de dépendance séquentielle.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de sérialisation.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Aucun calcul SIMD à ajouter.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Aucune publication différée.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun effet matériel.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Aucun effet IR invité.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucune valeur IR détruite.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Aucune continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun contexte invité.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Aucun cycle de vie dynamique.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucun handle ni abonnement.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Aucun reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Aucune référence de configuration.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Aucune exception créée ici.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucun catch.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun journal exécuté ici.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Aucun contrôle dynamique répété.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Validation dans Create.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Create référence ces constantes dans le même namespace.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Anciennes valeurs brutes correspondantes retirées de Create.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Classe toujours interne.
- **La documentation décrit-elle le fonctionnement conservé ?** : Valeurs conservées ; aucun build, test ou gain mesuré.


## Retrait du helper Common à deux consommateurs

- [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Cpu68000.Debug.Literal.Access.cs` et `Execution/Constants/Cpu68000.Literal.Constants.cs` : localiser l’accesseur Debug de la table ushort, conserver les vérifications IL et l’accès à la table immuable existante.
- [x] Créer `src/RetroMediaLab.Chips/Video/Sega/VDP/Services/Vdp.Debug.Literal.Access.cs` et `Constants/Vdp.Literal.Constants.cs` : localiser l’accesseur Debug de la table uint avec les mêmes vérifications.
- [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Cpu68000.DebugLiteralAccess.cs` et `src/RetroMediaLab.Chips/Video/Sega/VDP/Vdp.DebugLiteralAccess.cs` après intégration dans les fichiers renommés.
- [x] Supprimer `src/RetroMediaLab.Chips/Common/Runtime/Services/Native.Literal.Accessor.cs`, `Constants/Native.Literal.Constants.cs` et `Contracts/Native.Literal.Accessor.Contracts.cs` après retrait des deux consommateurs.

**Bloc 2 — Le fichier et ses méthodes sont-ils effectivement utilisés ?** Deux consommateurs uniquement, tous deux sous DEBUG : l’accesseur M68000 et l’accesseur VDP. Leurs chemins Release ne passent pas par ce service. Les autres puces utilisant directement leurs tableaux n’exigent pas cette émission IL.

**Bloc 4 — Plusieurs chemins réalisent-ils la même opération différemment ?** Chaque consommateur conserve son getter original et sa table littérale. Le helper prépare un DynamicMethod une seule fois pour éviter les options JIT du module Debug ; il ne crée ni ne recalcule la table par instruction. Localiser ce travail chez ses deux propriétaires, sans prétendre qu’un changement de dossier accélère le code.

Les types des tables, getters originaux, données RVA, conditions DEBUG et vérifications restent identiques. Aucun lecteur Release modifié. Common/Runtime supprimé ; aucun build/test ni gain temporel annoncé.
