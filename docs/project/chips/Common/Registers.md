# Common / Registers

État courant : **deux fichiers**, `Constants/Register16.Constants.cs` et `Contracts/Register16.cs`. L’infrastructure RegisterBank/ModuleRegister/HardwareRegister est supprimée. Le helper réservé à AICA est localisé dans AICA. Les sections antérieures sont conservées comme historique de l’examen et des décisions remplacées. Aucun build, test ou benchmark exécuté.

## Choix de responsabilité actuel

Register16 est un contrat valeur de deux octets avec accès au mot et à ses deux octets. RF5C164, MCE, LC8951 et les raccordements Mega CD le consomment. Il ne contient ni accès matériel, ni cache, ni dispatch, ni delegate. Ses masques sont les mêmes opérations qu’un ushort découpé directement ; aucun gain de temps par rapport à ce ushort n’est affirmé. Ne pas le confondre avec l’infrastructure de banque supprimée.

SH-4 possède maintenant les tableaux et accès directs de ses banques. Holly possède son tableau de contexte et ses descriptions compactes propres aux registres 32 bits ; le stockage ordinaire ne traverse plus les handlers génériques. Les callbacks d’effets matériels restent chez leurs propriétaires.

## Corrections et limites

- Classes de registre et de banque réparties entre Services, State et Constants ; Register16 dans Contracts. Types, namespaces, callbacks et conversions conservés.
- Dimension de banque validée positive et offset maximal calculé en ulong avant allocation, évitant le débordement uint du contrôle précédent.
- Messages anglais de validation remplacés par erreurs système/ChipException ; traces d’accès invalides exprimées par identifiants techniques et formats centralisés.
- Masques et layout Register16 nommés, valeurs et disposition mémoire conservées. Aucun gain de performances mesuré. Aucun build, test ou benchmark exécuté.

## Ordre de travail

- [x] Examiner tous les fichiers, racine puis sous-dossiers alphabétiques ;19blocs/96questions par fichier.
  - [x] Vérifier et corriger `Constants/Register.Bank.Constants.cs`.
  - [x] Vérifier et corriger `Constants/Register.Diagnostics.Constants.cs`.
  - [x] Vérifier et corriger `Constants/Register16.Constants.cs`.
  - [x] Vérifier et corriger `Contracts/Register16.cs`.
  - [x] Vérifier et corriger `Services/Hardware.Register.cs`.
  - [x] Vérifier et corriger `Services/Module.Register.cs`.
  - [x] Vérifier et corriger `Services/Register.Bank.Access.cs`.
  - [x] Vérifier et corriger `Services/Register.Bank.Configuration.cs`.
  - [x] Vérifier et corriger `Services/Register.Bank.cs`.
  - [x] Vérifier et corriger `Services/Register.Memory.cs`.
  - [x] Vérifier et corriger `State/Hardware.Register.State.cs`.
  - [x] Vérifier et corriger `State/Register.Bank.State.cs`.

Suite : Common/Runtime.

## Fichier : `Services/Hardware.Register.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : accès 8/16/32bits à un registre par callbacks.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun, sans être une puce.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucun comportement propre à une machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Type interne utilisé par ModuleRegister puis RegisterBank ; pas de dépendance vers Emulation.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Oui : ModuleRegister est utilisé par banques SH4 et Holly.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas d’ancienne implémentation conservée après déplacement.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Les six callbacks correspondent aux trois tailles dans les deux sens.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante conditionnelle.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : registre à gestionnaires de lecture/écriture.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Les méthodes configurent et utilisent les mêmes gestionnaires.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : État séparé sans multiplier les fichiers par largeur.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Type interne partiel, mêmes signatures et namespace.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Corrigé : méthodes dans Services, delegates dans State, formats dans Constants.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Largeurs exprimées par sizeof ; formats de trace isolés ; messages anglais de taille retirés au profit des exceptions système.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Aucun texte humain ajouté : identifiant InvalidRegister, noms Read/Write et données techniques sont invariants.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : RegisterBank sélectionne ModuleRegister ; Read/Write du registre appelle le callback configuré par SH4 ou Holly. Fréquence non mesurée.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Les adaptateurs génériques de configuration existent ; aucun gain théorique revendiqué ni changement non mesuré de ce chemin.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Non : le callback appartient au propriétaire ayant configuré la banque.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Les trois largeurs sont traitées par le même switch ; pas d’implémentation concurrente.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Les callbacks conservent leurs effets ; aucun verrou ajouté autour d’eux.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Tailles acceptées : byte, ushort, uint ; autres tailles refusées.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Les entrées génériques convertissent vers les entrées de taille explicite ; elles restent utilisées.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Pas de fusion expérimentale sans mesure du chemin critique.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Accès invalides et diagnostics restent isolés dans leurs handlers par défaut.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Read retourne directement le résultat converti à la largeur demandée.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Aucune recherche imbriquée.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Sélection finie de trois tailles ; conversion tronquée explicite conservée.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Par accès de registre ; configuration des handlers lors de l’initialisation.
- **Cette granularité est-elle nécessaire ?** : Oui : callbacks peuvent avoir des effets observables par accès.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Configuration préparée une fois ; accès réutilisent les delegates.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Aucune reconstruction de handler à chaque Read/Write.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Aucun regroupement des effets de registres sans preuve de leur indépendance.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Pas de calcul de registre mis en cache arbitrairement.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Le handler n’est appelé qu’une fois par lecture.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Chaque largeur possède son handler, car les effets peuvent différer.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Les handlers changent uniquement pendant configuration.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun cache de valeur qui masquerait un effet matériel.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Ce service ne traite pas la RAM ordinaire.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Les callbacks de lecture/écriture sont conservés sans remplacer un effet par un accès brut.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Largeurs 1/2/4 conservées ; la banque propriétaire choisit le registre.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Pas de lecture répétée ; adaptations de largeur conservées.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Pas de transfert par bloc sur des registres à effets.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucun buffer copié.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Conversions génériques et troncatures existantes conservées ; aucune optimisation non mesurée.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Les delegates sont créés à la configuration ; pas à chaque accès réussi.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Handlers stockés pour réutilisation.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Le résultat du callback est rendu directement.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé de traduction.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Handlers existants réutilisés.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de régions stockées.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Pas d’invalidation de code.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : La taille sélectionne le bon handler.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Une taille invalide lève ArgumentOutOfRangeException.
- **Les données consommées sont-elles retirées exactement une fois ?** : Pas de données de file à retirer.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Les delegates restent retenus par le registre.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Pas de mécanisme de saturation.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle débité ici.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : L’ordre des appels et effets de callbacks reste celui du consommateur.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Handlers propres à chaque registre.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Le consommateur conserve la propriété d’exécution ; aucun thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucun verrou ajouté à l’accès local.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Les delegates ne sont pas acquis/libérés par accès.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Pas de protocole multithread créé arbitrairement ; configuration et accès suivent le propriétaire.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Les callbacks peuvent dépendre de l’accès précédent.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de sérialisation supplémentaire.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Pas de SIMD sur des callbacks à effets ; pas de promesse de gain.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Une écriture ne peut être différée arbitrairement.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Troncatures byte/ushort et uint inchangées.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Chaque Read/Write déclenche le handler de sa taille ; accès invalide lit zéro ou n’écrit rien.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucune déclaration IR ici.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Aucune continuation ni réexécution de callback.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun contexte natif modifié.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli interprété ajouté.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Constructeur initialise les six handlers invalides ; configuration les remplace.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Pas de ressource native ; delegates libérés avec leur propriétaire.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Pas de reset implicite.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Une ancienne instance garde ses propres handlers ; aucune migration de références introduite.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Tailles invalides seulement : exception ; accès matériel non configuré reste non fatal comme auparavant.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Accès invalide conserve zéro/absence d’écriture et sa trace ; aucune nouvelle exception matérielle.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Trace seulement dans les handlers invalides ; chemin d’accès configuré inchangé.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Les switches vérifient les tailles de leurs entrées distinctes.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Oui : taille au service ; décodage et effets au propriétaire.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Même type et namespace ; classes consommatrices n’ont pas à changer.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Ancien Hardware.Register.cs supprimé après déplacement ; pas de doublon.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Type toujours interne, aucune nouvelle API publique.
- **La documentation décrit-elle le fonctionnement conservé ?** : Oui : déplacements, diagnostics techniques et limites statiques consignés ; aucun build/test/benchmark.


## Fichier : `Services/Register.Bank.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : construire une banque de registres et gérer son initialisation, reset et fin de vie.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun utilisé par les banques internes SH4 et Holly.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune sélection de machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Types internes, dérivations dans les puces ; aucune dépendance vers Emulation.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Oui : banques SH4 et Holly dérivent de RegisterBank.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de banque concurrente conservée après déplacement.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Masque, base, tableau de valeurs et handlers ont tous des consommateurs.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Option pinned utilisée par le contrôleur cache/TLB SH4 ; non supprimée.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : fichier principal du cycle de vie de banque.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Méthodes de configuration et d’accès séparées du cycle de vie.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Les traitements complets restent dans leur fichier ; pas de fichier par largeur.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Même classe interne partielle et visibilité des membres.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Corrigé : Services, State et Constants selon responsabilité.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Masque par défaut et alignement isolés ; erreurs de taille structurées ; traces d’accès deviennent techniques.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Aucun nouveau texte humain : erreurs système et ChipException localisées par l’application ; identifiants de trace invariants.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Constructeurs des banques SH4 et Holly ; Initialize/Reset depuis leurs propriétaires. Fréquence non mesurée.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : ModuleRegister est la représentation de chaque emplacement ; aucun nouveau wrapper ajouté.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Pas de matériel routé au mauvais propriétaire.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Constructeur prépare les handlers ; Initialize les remplace lors d’une nouvelle configuration, Reset vide seulement les valeurs.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Aucun callback exécuté par le constructeur ou Reset.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Corrigé : size strictement positif et offset maximal calculé en ulong avant allocation.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Reset effectue réellement Array.Clear ; Initialize remplace les handlers ; Terminate est un point de cycle de vie virtuel.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Les appels de cycle de vie ne sont pas toujours simultanés ; aucune fusion.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Validation de géométrie reste au constructeur, hors accès fréquent.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Aucun résultat retourné par le cycle de vie.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Constructeur et Initialize avancent un index jusqu’au nombre d’emplacements.
- **Recommence-t-elle un parcours déjà effectué ?** : Ils servent à des moments distincts ; aucun gain présumé en supprimant Initialize sans examiner les redéfinitions.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Boucles linéaires, pas de recherche imbriquée.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : size positif et calcul ulong évitent l’acceptation d’une taille extrême après débordement32bits.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucun parcours pour retrouver une information déjà indexée.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Construction et réinitialisation de configuration ; Reset lors du reset matériel.
- **Cette granularité est-elle nécessaire ?** : Pas de travail par instruction dans ce fichier.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Une banque prépare ses handlers avant les accès.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Tableaux et masque vivent pendant la banque ; Initialize conserve le tableau de valeurs.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Reset garde sa distinction avec reconfiguration des callbacks.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Les handlers sont réinitialisés seulement par le cycle de configuration existant.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Masque et base mémorisés readonly.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Tableau de valeurs et tableau de handlers servent des données distinctes.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Reset efface uniquement les valeurs ; Initialize remplace la configuration.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun cache natif invalidé par cette modification.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : RAM ordinaire non concernée : banque de registres.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Les callbacks restent gérés par les méthodes d’accès, non remplacés par des lectures brutes.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Même masque et base ; contrôle de dimension rendu non débordant.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Array.Clear traite les valeurs en bloc.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Le reset utilise déjà l’effacement de tableau existant.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucune copie de tableau au reset.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion de format.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Tableaux et ModuleRegister sont alloués à la construction/Initialize, pas à chaque accès.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Le tableau Registers demeure stable, y compris pour le cas pinned.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Les valeurs sont remises à zéro directement dans Registers.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Aucune clé de traduction.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Handlers conservés entre accès.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Valeurs et handlers ne sont pas un stockage dupliqué de même rôle.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Initialize remplace les handlers à la demande du propriétaire.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Un ModuleRegister pour chaque entrée du tableau ; dimension validée avant allocation.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Aucune FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Une géométrie invalide est refusée avant allocation, pas tronquée.
- **Les données consommées sont-elles retirées exactement une fois ?** : Pas de file consommée.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Les handlers retiennent le tableau propriétaire.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Pas de saturation à reprendre.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Reset et Initialize sont demandés par la puce propriétaire.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : État par banque ; tableaux non statiques.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Aucun thread créé ; propriétaire conservé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Pas de verrou ajouté au registre local.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Tableau pinned ne change pas d’adresse à chaque Initialize.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Ce service ne crée pas une politique multithread ; l’exclusivité relève du propriétaire.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Allocation des valeurs précède création des ModuleRegister qui y font référence.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de sérialisation globale.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Array.Clear déjà utilisé pour le lot de valeurs.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Reset reste observable immédiatement selon le contrat existant.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Valeurs initiales et reset zéro conservés ; aucune sémantique matérielle inventée.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Les effets du cycle de vie restent création, configuration et effacement.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Pas de déclaration IR.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Aucune continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun changement de contexte natif implicite.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli interprété.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Constructeur, Initialize et Reset conservent leurs effets distincts.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Uniquement objets gérés ; Terminate virtuel ne possède pas de ressource dans cette base.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache de code vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Reset ne détruit ni tableau ni handlers ; comportement conservé.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Initialize remplace les ModuleRegister mais leur tableau sous-jacent reste le même ; aucun nouveau mécanisme de migration.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Exceptions pour géométrie invalide, hors chemin d’accès normal.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Dimension extrême refusée avant une allocation invalide ; pas de fallback silencieux.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun journal dans ce fichier ; traces d’accès sont dans Access.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Validation de géométrie faite une fois au constructeur.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Oui : dimension générique au service, comportement des registres à la puce.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Même type, namespace et membres ; les dérivations ne changent pas.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Ancien Register.Bank.cs retiré après déplacement ; pas de double membre.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Interne comme auparavant ; aucune exposition nouvelle.
- **La documentation décrit-elle le fonctionnement conservé ?** : Oui : contrôle de taille, découpage et diagnostics consignés ; aucun build/test ni gain mesuré.


## Fichier : `Services/Register.Memory.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : lire/écrire une valeur alignée dans un stockage de registres déjà fourni.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun interne.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune connaissance d’AICA dans le helper.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Les effets matériels restent dans AICA ; le helper ne les remplace pas.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Oui : AicaMemory et les traitements de registres d’interruption AICA l’utilisent.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de lecteur de média ou ancien chemin dupliqué.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Pointeur, adresse et valeur servent directement.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune compilation conditionnelle.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : stockage mémoire des registres.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Les deux méthodes sont complémentaires.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Deux expressions dans un même fichier ; aucun découpage supplémentaire.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Type interne, même namespace.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Déplacé dans Services.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : L’alignement est dérivé de sizeof(T), pas d’une valeur matérielle en brut.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : AicaMemory.ReadRegisterInternal/WriteRegisterInternal et AicaInterrupts l’appellent pour le stockage ; nombre d’accès non mesuré.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Accès pointeur direct ; aucun wrapper ajouté.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : AICA traite ses effets puis utilise le stockage ; pas de reroutage matériel.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Read et Write partagent la même formule d’alignement.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Aucun callback dans le helper.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Pointeur valide et espace suffisant fournis par AICA ; types d’accès entiers utilisés par ses routes.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Aucune simple transmission : accès direct.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Pas de fusion lecture/écriture.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Aucun cas rare ajouté.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Lecture rend directement T.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Aucune recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Alignement vers le bas selon sizeof(T), inchangé ; AICA borne son adresse avant appel.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Par accès de stockage de registre.
- **Cette granularité est-elle nécessaire ?** : Oui : effets spécifiques gérés par AICA selon chaque accès.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Pas de regroupement qui déplacerait les effets.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Le pointeur de stockage est réutilisé.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Aucune frontière matérielle changée.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Pas de cache de registre.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Une seule lecture ou écriture de stockage.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Aucun état détenu par le helper.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Aucune notification.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun état dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Accès direct au stockage, pas au bus de RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Oui : AICA conserve ses branches MIDI, moniteur, DSP et écritures de contrôle autour de ces appels.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Masque d’adresse effectué par AICA ; helper aligne vers le bas, comme auparavant.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Pas de répétition ni conversion de format.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Pas de transfert par bloc sur les accès à effets.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucun buffer copié.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Lecture native de T, sans conversion ajoutée.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Aucune allocation.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Stockage emprunté réutilisé.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Écriture directe à destination.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Pas de reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de région dupliquée.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Pas d’invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Adresse alignée fournie directement au pointeur.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de file.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Pas de saturation.
- **Les données consommées sont-elles retirées exactement une fois ?** : Pas de donnée de file consommée.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Pas de données en attente.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Pas de reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : L’ordre d’accès reste celui d’AICA.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Helper sans état ; stockage appartient à AICA.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Aucun thread créé ni sélectionné.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucun verrou ajouté à l’accès.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Le helper ne possède pas le pointeur.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : La synchronisation du propriétaire reste nécessaire et n’est pas remplacée ici.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Les effets autour de l’accès restent dans la puce.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de sérialisation supplémentaire.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Pas de vectorisation arbitraire d’un accès de registre.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : L’écriture est immédiate.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Bits et alignement inchangés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Read/Write correspondent à un accès pointeur de T ; aucun effet IR annoncé.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet IR.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Pas de continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun changement de contexte.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Aucune initialisation ni destruction propre.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Le pointeur est emprunté ; jamais libéré par le helper.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Aucun reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Aucune référence conservée après appel.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Aucune exception comme flux local.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucun catch ni repli ; pointeur et bornes relèvent du propriétaire.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun journal.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Pas de validation répétée dans ce helper de stockage.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Les routes AICA bornent l’adresse et traitent les effets ; aucun nouveau contrôle chaud ajouté sans mesure.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Même type et namespace ; les appelants ne changent pas.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Ancien fichier racine retiré ; imports inutiles supprimés.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Type toujours interne.
- **La documentation décrit-elle le fonctionnement conservé ?** : Oui :2corps inchangés,96réponses ; aucun test/build ni gain annoncé.


## Fichier : `Services/Module.Register.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : relier un registre à son emplacement dans un tableau de valeurs.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun interne, pas un module physique de puce.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune connaissance de machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Même propriétaire RegisterBank ; pas de dépendance vers Emulation.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Oui : RegisterBank crée un ModuleRegister par emplacement.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Aucune seconde implémentation conservée.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Les captures module, addressMask et baseAddress déterminent le stockage ; mask et orMask déterminent l’écriture.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Renommé Module.Register.cs pour correspondre au type ModuleRegister.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Les méthodes configurent les accès au même stockage.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Le constructeur primaire conserve ses captures ; aucune classe d’état distincte créée pour trois paramètres capturés.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Type interne scellé ; HardwareRegister est un service commun, pas une autre puce.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Déplacé dans Services.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Tailles dérivées de sizeof(uint) ; masques fournis par le propriétaire.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : RegisterBank appelle les méthodes de configuration ; les callbacks sont ensuite appelés par HardwareRegister. Fréquence non mesurée.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : La configuration ajoute les delegates existants ; aucune nouvelle couche introduite.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Le tableau est celui de la banque appelante.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : ReadOnly, WriteOnly et ReadWrite configurent des directions différentes.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Les callbacks ne rappellent pas la banque ; ils accèdent directement à son tableau.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : La banque fournit tableau, masque, base et adresse de registre valides.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Les méthodes installent réellement un accès ; pas de simple renommage d’appel.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : ReadWrite configure les deux directions dans une seule opération.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : La configuration est séparée des accès fréquents.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : ReadModule retourne directement la valeur de l’emplacement.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Indice calculé directement.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Soustraction unchecked et masque conservés pour les miroirs de la banque.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Configuration à l’initialisation ; callbacks par accès de registre.
- **Cette granularité est-elle nécessaire ?** : Oui : effets de stockage par accès.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Callbacks préparés une fois puis réutilisés.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Le tableau de valeurs reste celui de la banque.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Aucun regroupement déplaçant un effet de registre.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Indice recalculé par accès comme auparavant ; aucune optimisation non mesurée introduite.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Une seule lecture du tableau.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Aucune copie de tableau ; module est une référence capturée.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Écriture effectuée seulement au callback demandé.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun cache dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Stockage direct de registre ; pas de route RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Les registres à effets spécifiques utilisent les handlers particuliers de leur puce ; ce service couvre le stockage configuré.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Indice = ((address-base)&mask)/sizeof(uint), conservé.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune lecture répétée ; une écriture masquée.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert par bloc imposé.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucune copie de buffer.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion ajoutée.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Delegates créés à la configuration, pas à chaque lecture/écriture.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Tableau emprunté et réutilisé.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : WriteModule écrit directement dans sa destination.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé de traduction.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Handlers réutilisés.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de stockage dupliqué.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Aucune invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : La banque valide l’emplacement au moment de la configuration.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Pas de saturation.
- **Les données consommées sont-elles retirées exactement une fois ?** : Pas de données de file consommées.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Les callbacks conservent les captures pendant leur vie.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Aucun mécanisme d’annulation.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : L’ordre reste celui des accès du propriétaire.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Captures propres à chaque ModuleRegister.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Aucun thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucun verrou ajouté au stockage local.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Tableau non acquis/libéré par accès.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : La banque et la puce propriétaire assurent la coordination ; aucune politique ajoutée ici.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : L’écriture dépend du data, mask et orMask de configuration.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de sérialisation globale.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Pas de SIMD sur un registre individuel.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Écriture immédiate.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Formule (data & mask) | orMask inchangée.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Lecture et écriture correspondent au tableau ciblé.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet IR déclaré.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Pas de continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun changement de contexte.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Créé par banque ; configuration rétablie par Initialize existant.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucune ressource externe ; tableau emprunté jamais détruit par ModuleRegister.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Aucun reset implicite.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Ancien handler remplacé lors de la reconfiguration ; référence au tableau reste celle de sa banque.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Pas d’exception comme contrôle normal.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucun catch ni repli.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun log.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : La sélection de l’emplacement reste dans RegisterBank ; tailles dans HardwareRegister.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Responsabilités de validation conservées, pas de contrôle chaud ajouté sans mesure.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Même type et namespace ; consommateur RegisterBank inchangé.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Ancien Register.Module.cs retiré après déplacement ; imports inutiles supprimés.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Type interne, aucun nouvel accès public.
- **La documentation décrit-elle le fonctionnement conservé ?** : Oui :96réponses, méthodes conservées ; aucun build/test ni gain de performance annoncé.


## Fichier : `Contracts/Register16.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : valeur16bits avec accès à ses octets haut et bas.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Contrat commun réutilisable.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune connaissance de machine ou d’AICA.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Type public de données, sans dépendance vers Emulation.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Oui : LC8951, RF5C164, MCE et routes MegaCd ; tests existants de taille et d’octets.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Le type du fork GenesisPlusGXCS reste distinct et hors modification.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Word, Low, High et conversions ont des consommateurs.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : Register16 décrit sa largeur.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Accès aux deux octets d’une même valeur.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Le petit type reste entier dans un fichier de contrat.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Type public et namespace conservés.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Déplacé dans Contracts ; constantes dans Constants.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Masques, décalage d’octet et Pack nommés, mêmes valeurs.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Puces et raccordements utilisent le type pour adresses, compteurs et valeurs16bits. Fréquence non mesurée.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Accès de propriété et conversions existants, pas de nouveau wrapper.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucune opération envoyée à une puce.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Low et High modifient des portions distinctes du même Word.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Aucun callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Setter Low conserve l’octet haut ; setter High conserve l’octet bas.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Les propriétés réalisent les masques nécessaires.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Les accès aux deux octets doivent rester indépendants.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Aucun cas rare incorporé.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Conversions rendent Word ou un Register16 directement.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Aucune recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Masques0xff/0xff00 et décalage8 inchangés.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Par accès de valeur ; aucune politique de fréquence.
- **Cette granularité est-elle nécessaire ?** : Accès direct à une petite valeur.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Pas de travail à regrouper.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Constantes résolues à la compilation.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Aucun effet matériel déplacé.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Pas d’état dérivé conservé.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Low/High lisent Word directement.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Un seul stockage Word ; les propriétés ne dupliquent pas ses octets.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Setter modifie seulement la portion demandée.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun cache.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Le type n’accède à aucune RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun registre matériel déclenché par lui-même.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Accès aux bits logique, indépendant du boutisme mémoire ; layout séquentiel Pack1 conservé.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune copie de buffer ; masques identiques.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Petit type valeur, copies usuelles16bits.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Conversions explicites internes et opérateurs implicites conservés.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Aucune allocation de référence sur les accesseurs.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Aucun buffer.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Setter écrit directement Word.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Pas de reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de stockage dupliqué.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Pas d’invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Aucun index.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de file.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Pas de saturation.
- **Les données consommées sont-elles retirées exactement une fois ?** : Pas de consommation de file.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Pas de données en attente.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Pas de reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : L’ordre des accès est celui du propriétaire.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Chaque valeur possède Word ; aucun champ mutable statique.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Aucun choix de thread.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Pas de verrou ajouté au type valeur.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Aucune ressource acquise.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Synchronisation éventuelle du tableau propriétaire hors de ce contrat.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Chaque setter conserve la moitié opposée du Word courant.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Aucune sérialisation ajoutée.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Pas de SIMD utile sur cet accesseur isolé.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Modification immédiate de Word.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Troncatures et conservation des bits inchangées.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Aucun effet IR déclaré.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucune valeur IR détruite.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Pas de continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun contexte exécutif.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Valeur par défaut zéro ; aucune initialisation matérielle imposée.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucune ressource externe.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Aucun reset implicite.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Aucune référence objet dans ce type.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Aucune exception dans les accesseurs.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucun catch.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun log.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Aucun contrôle redondant.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : La valeur16bits suffit à borner les accesseurs.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Même type public et namespace ; consommateurs inchangés.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Ancien fichier racine retiré ; aucun second type ajouté.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Layout, Word, Low/High et opérateurs conservés.
- **La documentation décrit-elle le fonctionnement conservé ?** : Oui :96réponses ; test existant non exécuté, aucun build ni gain revendiqué.


## Fichier : `Constants/Register.Bank.Constants.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : les deux masques communs de banque.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune référence à une machine ou une puce.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Constantes internes du service ; aucun accès à Emulation.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Oui : constructeur et accès de RegisterBank.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de seconde définition conservée aux anciens emplacements.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Toutes les constantes sont référencées.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : fichier de constantes dédié.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Les valeurs appartiennent au même rôle.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Valeurs regroupées, pas de fichier par constante.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Classe interne dans le namespace Common.Registers.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui, Constants.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Oui : DefaultAddressMask =255 et AlignmentMask =3.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Consommateurs : constructeur et accès de RegisterBank ; fréquence non mesurée.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Constantes résolues sans couche d’appel.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucun reroutage.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Les consommateurs réutilisent ces définitions.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Aucun callback dans les constantes.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Valeurs fixes : DefaultAddressMask =255 et AlignmentMask =3.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Aucune méthode.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Aucun enchaînement à fusionner.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Aucun cas rare exécuté ici.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Aucune recherche à refaire.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Aucune recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Valeurs identiques à celles remplacées.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Aucune exécution par instruction dans ce fichier.
- **Cette granularité est-elle nécessaire ?** : Définitions immuables.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Réutilisées par tous leurs consommateurs.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Aucune acquisition par lot.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Aucun effet matériel déplacé.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Pas de calcul dynamique.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de lecture répétée d’état.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Définitions centralisées.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Aucune notification.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun état dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucun accès RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun effet de registre dans les déclarations.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Les consommateurs conservent leurs calculs ; valeurs inchangées.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune lecture/écriture ici.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucun buffer copié.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion dynamique dans les déclarations.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Pas d’objet créé à chaque accès par ce fichier.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Constantes réutilisées.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Aucun résultat à copier.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé de cache.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Pas de reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de région dupliquée.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Pas d’invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Aucun index dynamique.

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
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement matériel.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Deux constantes uint, sans état mutable.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Aucun choix de thread.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucun verrou.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Aucune acquisition de ressource.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Pas d’échange mutable entre threads.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Pas de dépendance de calcul séquentiel.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de sérialisation.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Aucun calcul SIMD à ajouter.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Aucune publication différée.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Valeurs inchangées ; aucun effet matériel nouveau.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Aucun effet IR déclaré.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucune valeur IR détruite.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Pas de continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun contexte exécutif.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Aucun cycle de vie dynamique.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucun handle, mapping ou abonnement.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Aucun reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Aucune référence de configuration.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Pas d’exception construite ici.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucun catch.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun journal exécuté ici ; formats seulement.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Aucun contrôle dynamique.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Validation dans les consommateurs, pas dans les constantes.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Consommateurs référencent la même classe interne.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Valeurs en brut retirées des emplacements concernés.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Aucune API publique ajoutée.
- **La documentation décrit-elle le fonctionnement conservé ?** : Oui :96réponses ; aucune compilation, exécution ni mesure.


## Fichier : `Constants/Register.Diagnostics.Constants.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : les deux formats techniques des traces d’accès invalides.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune référence à une machine ou une puce.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Constantes internes du service ; aucun accès à Emulation.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Oui : handlers invalides de HardwareRegister et contrôles d’accès de RegisterBank.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de seconde définition conservée aux anciens emplacements.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Toutes les constantes sont référencées.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : fichier de constantes dédié.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Les valeurs appartiennent au même rôle.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Valeurs regroupées, pas de fichier par constante.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Classe interne dans le namespace Common.Registers.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui, Constants.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Oui : formats à quatre arguments pour Read et cinq pour Write.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Formats de données et identifiants techniques invariants ; aucun texte humain à traduire.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Consommateurs : handlers invalides de HardwareRegister et contrôles d’accès de RegisterBank ; fréquence non mesurée.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Constantes résolues sans couche d’appel.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucun reroutage.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Les consommateurs réutilisent ces définitions.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Aucun callback dans les constantes.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Valeurs fixes : formats à quatre arguments pour Read et cinq pour Write.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Aucune méthode.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Aucun enchaînement à fusionner.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Aucun cas rare exécuté ici.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Aucune recherche à refaire.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Aucune recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Valeurs identiques à celles remplacées.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Aucune exécution par instruction dans ce fichier.
- **Cette granularité est-elle nécessaire ?** : Définitions immuables.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Réutilisées par tous leurs consommateurs.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Aucune acquisition par lot.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Aucun effet matériel déplacé.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Pas de calcul dynamique.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de lecture répétée d’état.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Définitions centralisées.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Aucune notification.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun état dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucun accès RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun effet de registre dans les déclarations.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Les consommateurs conservent leurs calculs ; valeurs inchangées.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune lecture/écriture ici.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucun buffer copié.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion dynamique dans les déclarations.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Pas d’objet créé à chaque accès par ce fichier.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Constantes réutilisées.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Aucun résultat à copier.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé de cache.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Pas de reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de région dupliquée.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Pas d’invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Aucun index dynamique.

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
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement matériel.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Deux chaînes constantes, sans état mutable.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Aucun choix de thread.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucun verrou.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Aucune acquisition de ressource.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Pas d’échange mutable entre threads.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Pas de dépendance de calcul séquentiel.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de sérialisation.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Aucun calcul SIMD à ajouter.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Aucune publication différée.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Valeurs inchangées ; aucun effet matériel nouveau.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Aucun effet IR déclaré.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucune valeur IR détruite.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Pas de continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun contexte exécutif.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Aucun cycle de vie dynamique.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucun handle, mapping ou abonnement.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Aucun reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Aucune référence de configuration.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Pas d’exception construite ici.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucun catch.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun journal exécuté ici ; formats seulement.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Aucun contrôle dynamique.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Validation dans les consommateurs, pas dans les constantes.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Consommateurs référencent la même classe interne.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Valeurs en brut retirées des emplacements concernés.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Aucune API publique ajoutée.
- **La documentation décrit-elle le fonctionnement conservé ?** : Oui :96réponses ; aucune compilation, exécution ni mesure.


## Fichier : `Constants/Register16.Constants.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : le layout et les masques du contrat Register16.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune référence à une machine ou une puce.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Constantes internes du service ; aucun accès à Emulation.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Oui : layout et accesseurs Low/High de Register16.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de seconde définition conservée aux anciens emplacements.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Toutes les constantes sont référencées.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : fichier de constantes dédié.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Les valeurs appartiennent au même rôle.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Valeurs regroupées, pas de fichier par constante.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Classe interne dans le namespace Common.Registers.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui, Constants.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Oui : Pack1, décalage8, masque bas255, masque haut65280.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Consommateurs : layout et accesseurs Low/High de Register16 ; fréquence non mesurée.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Constantes résolues sans couche d’appel.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucun reroutage.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Les consommateurs réutilisent ces définitions.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Aucun callback dans les constantes.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Valeurs fixes : Pack1, décalage8, masque bas255, masque haut65280.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Aucune méthode.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Aucun enchaînement à fusionner.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Aucun cas rare exécuté ici.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Aucune recherche à refaire.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Aucune recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Valeurs identiques à celles remplacées.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Aucune exécution par instruction dans ce fichier.
- **Cette granularité est-elle nécessaire ?** : Définitions immuables.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Réutilisées par tous leurs consommateurs.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Aucune acquisition par lot.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Aucun effet matériel déplacé.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Pas de calcul dynamique.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de lecture répétée d’état.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Définitions centralisées.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Aucune notification.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun état dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucun accès RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun effet de registre dans les déclarations.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Les consommateurs conservent leurs calculs ; valeurs inchangées.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune lecture/écriture ici.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucun buffer copié.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion dynamique dans les déclarations.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Pas d’objet créé à chaque accès par ce fichier.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Constantes réutilisées.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Aucun résultat à copier.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé de cache.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Pas de reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de région dupliquée.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Pas d’invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Aucun index dynamique.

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
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement matériel.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Quatre constantes intégrales, sans état mutable.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Aucun choix de thread.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucun verrou.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Aucune acquisition de ressource.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Pas d’échange mutable entre threads.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Pas de dépendance de calcul séquentiel.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de sérialisation.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Aucun calcul SIMD à ajouter.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Aucune publication différée.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Valeurs inchangées ; aucun effet matériel nouveau.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Aucun effet IR déclaré.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucune valeur IR détruite.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Pas de continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun contexte exécutif.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Aucun cycle de vie dynamique.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucun handle, mapping ou abonnement.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Aucun reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Aucune référence de configuration.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Pas d’exception construite ici.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucun catch.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun journal exécuté ici ; formats seulement.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Aucun contrôle dynamique.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Validation dans les consommateurs, pas dans les constantes.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Consommateurs référencent la même classe interne.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Valeurs en brut retirées des emplacements concernés.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Aucune API publique ajoutée.
- **La documentation décrit-elle le fonctionnement conservé ?** : Oui :96réponses ; aucune compilation, exécution ni mesure.


## Fichier : `Services/Register.Bank.Access.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : sélectionner et accéder aux emplacements d’une banque32bits.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune adresse de puce codée ici.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : API interne ; handlers configurés par le propriétaire.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Oui : banques SH4 et Holly.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Aucune seconde version après extraction.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Tous les paramètres déterminent adresse, taille ou valeur.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : accès de RegisterBank.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Sélection, lecture et écriture sont regroupées.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Les méthodes restent complètes.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Même classe interne partielle.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui, Services.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Masque d’alignement et formats de trace isolés.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Traces techniques invariantes ; messages d’exception système.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Routes SH4/Holly vers banque puis ModuleRegister/HardwareRegister ; fréquence non mesurée.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Index et sélection sont directs ; aucune nouvelle couche.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Pas de reroutage matériel.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : GetValue/SetValue sont du stockage interne ; Read/Write déclenchent les handlers.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Les handlers conservent leurs effets et sont invoqués une fois.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Banque à emplacements uint ; Read/Write exigent adresse alignée4, taille valide et index disponible.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : GetRegisterIndex centralise la formule ; pas de wrapper sans calcul.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Les entrées génériques sont utilisées ; aucune fusion expérimentale sans mesure.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Diagnostics invalides isolés des accès réussis.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Index calculé une fois par Read/Write.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Accès indexé, sans scan.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Index borné avant handler ; accès non aligné retourne zéro ou n’écrit rien, comme auparavant.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Par accès de registre.
- **Cette granularité est-elle nécessaire ?** : Oui : callbacks peuvent avoir des effets.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Pas de regroupement sans preuve d’indépendance.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Handlers configurés avant les accès.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Aucun effet déplacé ou différé.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Pas de cache arbitraire de valeur.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Un handler par accès.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Tableau de valeurs distinct des handlers.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Écriture effectuée seulement sur demande valide.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun cache dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Ce service ne route pas la RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Read/Write conservent les callbacks ; GetValue/SetValue restent des accès internes explicites.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Même soustraction unchecked, masque puis division4 ; alignement4 conservé. Cette géométrie ne couvre pas tous les plans de registres possibles.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Pas de lecture répétée ; conversions de largeur conservées.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Pas de bloc sur les accès à effets.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucun buffer copié.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Conversions génériques existantes conservées.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Pas d’objet créé explicitement dans le parcours réussi ; traces seulement sur accès invalides.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Tableaux et handlers réutilisés.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Écritures directes ou callbacks directs selon le point d’entrée.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Handlers existants réutilisés.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de région dupliquée.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Pas d’invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Index contrôlé avant accès au tableau des handlers.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Accès hors banque diagnostiqué ; pas d’écrasement d’un autre emplacement hors masque prévu.
- **Les données consommées sont-elles retirées exactement une fois ?** : Pas de données de file consommées.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Pas de données en attente.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Pas de saturation à reprendre.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Ordre des handlers conservé.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : État de la banque propriétaire.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Aucun thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucun verrou ajouté au registre local.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Références stables entre configuration et accès.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Le propriétaire assure son exclusivité ; aucune politique de threading introduite.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Effets des callbacks potentiellement dépendants.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de sérialisation supplémentaire.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Pas de SIMD sur des accès observables individuels.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Les écritures restent immédiates.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Troncatures et retour zéro sur accès invalide inchangés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Read/Write appellent les handlers de la taille demandée.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet IR déclaré ici.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Aucune continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun changement de contexte.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Pas d’initialisation nouvelle dans Access.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucune ressource détenue par ces méthodes.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Aucun reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Aucune référence de handler rendue par lecture ordinaire ; GetRegister reste interne.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Exceptions pour configuration/adresse invalide dans GetRegister ; Read/Write conservent leurs diagnostics non fatals.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Pas de nouveau fallback ; comportement d’accès invalide conservé.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Traces techniques uniquement sur erreurs d’accès ; aucune chaîne construite sur le parcours réussi.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Index et alignement vérifiés au niveau banque ; largeur au handler.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Oui pour le contrat de banque32bits ; pas présenté comme accès universel à tout plan de registres.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Même type, namespace et signatures.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Méthodes retirées du fichier racine original.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Aucune visibilité élargie.
- **La documentation décrit-elle le fonctionnement conservé ?** : Oui :96réponses ; aucune compilation, exécution ni mesure.


## Fichier : `Services/Register.Bank.Configuration.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : configurer les handlers des emplacements de banque.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune adresse ni comportement de puce fixé ici.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Type interne, callbacks fournis par les propriétaires.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Oui : initialisations de banques SH4 et Holly.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de configuration parallèle ajoutée.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Paramètres sélectionnent adresse, taille, callbacks ou masques.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : configuration de RegisterBank.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Méthodes de configuration rassemblées.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Les variantes typées courtes restent avec leurs méthodes génériques.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Même propriétaire interne partiel.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui, Services.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Défauts0 et uint.MaxValue représentent masque neutre ; tailles dérivées des types.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Initialisations des banques → ces méthodes → ModuleRegister/HardwareRegister ; pas de fréquence mesurée.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Wrappers typés réutilisent les méthodes génériques ; pas de logique dupliquée.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Pas de reroutage.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Les variantes de tailles utilisent le même mécanisme.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : La configuration capture les callbacks, elle ne les exécute pas.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Adresse disponible et taille prise en charge ; callbacks requis fournis par la puce.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Wrappers8/16/32 servent l’API typée existante et centralisent le traitement.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Pas de fusion supprimant la différence ReadOnly, WriteOnly ou handlers combinés.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Cette configuration reste hors du chemin d’accès répété.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : GetRegister est appelé une fois dans les méthodes qui configurent plusieurs aspects.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Sélection indexée.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : GetRegister borne l’emplacement ; HardwareRegister valide la largeur.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : À l’initialisation/configuration, pas par instruction.
- **Cette granularité est-elle nécessaire ?** : Oui : préparer les accès.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Handlers préparés une fois pour les accès suivants.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Configuration conservée jusqu’au prochain Initialize.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Les effets restent dans les callbacks du propriétaire.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Pas de calcul invité.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Registre sélectionné une fois pour les configurations multiples.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Aucun tableau de valeurs dupliqué.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Callbacks remplacés à la configuration.
- **Les états dérivés sont-ils invalidés précisément ?** : Pas de cache dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucun accès RAM ordinaire.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Handlers particuliers conservés ; SetWriteHandler prépare aussi une lecture du stockage comme auparavant.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Adresse interprétée selon la banque32bits ; pas d’extension implicite au plan AICA.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Pas de lecture/écriture matérielle durant cette configuration.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucun buffer copié.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Conversions adaptées au type par HardwareRegister.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Delegates créés pendant configuration ; pas à chaque accès réussi.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Le tableau et les emplacements de banque sont réutilisés.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Handlers stockés directement dans le registre sélectionné.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Handlers existants réutilisés après configuration.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de région dupliquée.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Initialize reconstruit les handlers selon le cycle existant.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : GetRegister valide l’index disponible.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de file.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Configuration invalide refusée ; pas de saturation.
- **Les données consommées sont-elles retirées exactement une fois ?** : Pas de données consommées.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Les callbacks restent retenus par leur emplacement.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Pas de reprise de file.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Ordre d’installation des handlers conservé.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Configuration propre à chaque banque.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Aucun thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucun verrou ajouté ; propriétaire responsable de son exclusivité.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Pas d’acquisition par accès.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : La configuration n’est pas rendue simultanée arbitrairement avec l’exécution.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Sélection de l’emplacement avant installation des handlers.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de sérialisation globale.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Pas de SIMD à ajouter.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Configuration doit être visible avant les accès du propriétaire.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Masques et effets des callbacks conservés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Aucun effet IR déclaré.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucune valeur IR détruite.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Pas de continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun contexte natif modifié implicitement.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Initialize prépare des emplacements neufs avant cette configuration.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Objets gérés, pas de ressource native détenue par ces méthodes.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache natif vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Pas de reset ajouté.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Une reconfiguration remplace les callbacks de la direction concernée ; comportement existant conservé.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Exceptions seulement pour usage invalide.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucun catch ni repli.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun log.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : La banque valide l’emplacement, le handler valide sa taille.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Chaque validation reste auprès du propriétaire du contrat.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Signatures et namespace conservés ; consommateurs inchangés.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Méthodes retirées du fichier racine original.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Aucune visibilité élargie.
- **La documentation décrit-elle le fonctionnement conservé ?** : Oui :96réponses ; aucun test/build ni gain annoncé.


## Fichier : `State/Hardware.Register.State.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : état privé de HardwareRegister.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune information de puce ou machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : État limité au propriétaire partiel.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Oui : constructeur, Read/Write et SetReadHandler/SetWriteHandler.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de double état conservé.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Champs utilisés : six delegates de lecture et écriture8/16/32bits.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : fichier d’état du propriétaire.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Champs d’une seule responsabilité.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Regroupés sans fichier par champ.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Même namespace ; mêmes visibilités.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui, State.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Pas de valeur matérielle en brut dans ces déclarations.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Utilisation par constructeur, Read/Write et SetReadHandler/SetWriteHandler ; fréquence non mesurée.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : La classe partielle n’ajoute pas d’appel.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Pas de reroutage.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Un seul ensemble d’état.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Callbacks installés puis déclenchés par le propriétaire ; aucun appel dans les déclarations.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : État initial établi par le constructeur du propriétaire.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Aucune méthode dans ce fichier.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Aucun enchaînement à fusionner.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Aucun traitement fréquent.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Références stockées directement.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Aucune recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Types et dimensions inchangés.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste parcourue ici.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Déclarations par instance ; utilisation aux accès et à la configuration.
- **Cette granularité est-elle nécessaire ?** : Pas d’initialisation par instruction.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : État réutilisé.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Pas d’acquisition par lot.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Aucun effet matériel déplacé.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Pas de calcul invité.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de lecture répétée dans les déclarations.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Stockage et handlers ont des rôles distincts.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Changements effectués par le propriétaire.
- **Les états dérivés sont-ils invalidés précisément ?** : Pas de cache dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucune route RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Les handlers gardent les effets configurés.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Masque et base appartiennent à la banque ; pas de calcul dans les déclarations.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune conversion mémoire ici.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucun buffer copié.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Pas d’allocation par accès dans ce fichier.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : État conservé pendant la vie du propriétaire.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Destination déjà possédée.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé de traduction.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Handlers réutilisés.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de région dupliquée.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Aucune invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : La banque possède ses emplacements disponibles.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Pas de saturation.
- **Les données consommées sont-elles retirées exactement une fois ?** : Pas de consommation de file.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Références retenues par le propriétaire.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Pas de reprise de file.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement matériel.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Chaque registre possède ses propres handlers privés.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Aucun choix de thread.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucun verrou ajouté aux champs locaux.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Pas d’acquisition/libération par accès.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : La puce propriétaire assure sa synchronisation ; aucune publication concurrente inventée.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Les opérations utilisent l’état du propriétaire.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Aucune sérialisation globale.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Aucun calcul SIMD.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Pas de publication différée ici.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Types et valeurs inchangés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Aucun effet IR déclaré.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucune valeur IR détruite.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Pas de continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun contexte exécutif.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Les handlers par défaut sont installés au constructeur ; les setters remplacent la direction et la taille configurées.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Pas de ressource native déclarée.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé par ce fichier.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Pas de reset dans les déclarations.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Les références restent dans le propriétaire ; aucune migration ajoutée.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Aucune exception dans les déclarations.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucun catch.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun journal.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Aucun contrôle dynamique répété.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Validation par les méthodes du propriétaire.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Même propriétaire partiel ; imports nécessaires conservés.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Champs retirés du fichier Services original.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Aucune visibilité élargie.
- **La documentation décrit-elle le fonctionnement conservé ?** : Oui :96réponses ; aucune compilation, exécution ni mesure.


## Fichier : `State/Register.Bank.State.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : état privé de RegisterBank.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune information de puce ou machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : État limité au propriétaire partiel.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Oui : constructeur, Initialize/Reset, configuration et accès.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de double état conservé.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Champs utilisés : tableau des handlers, masque, adresse de base et tableau des valeurs.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : fichier d’état du propriétaire.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Champs d’une seule responsabilité.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Regroupés sans fichier par champ.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Même namespace ; mêmes visibilités.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui, State.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Pas de valeur matérielle en brut dans ces déclarations.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Utilisation par constructeur, Initialize/Reset, configuration et accès ; fréquence non mesurée.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : La classe partielle n’ajoute pas d’appel.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Pas de reroutage.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Un seul ensemble d’état.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Callbacks installés puis déclenchés par le propriétaire ; aucun appel dans les déclarations.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : État initial établi par le constructeur du propriétaire.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Aucune méthode dans ce fichier.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Aucun enchaînement à fusionner.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Aucun traitement fréquent.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Références stockées directement.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Aucune recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Types et dimensions inchangés.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste parcourue ici.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Déclarations par instance ; utilisation aux accès et à la configuration.
- **Cette granularité est-elle nécessaire ?** : Pas d’initialisation par instruction.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : État réutilisé.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Pas d’acquisition par lot.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Aucun effet matériel déplacé.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Pas de calcul invité.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de lecture répétée dans les déclarations.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Stockage et handlers ont des rôles distincts.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Changements effectués par le propriétaire.
- **Les états dérivés sont-ils invalidés précisément ?** : Pas de cache dérivé.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucune route RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Les handlers gardent les effets configurés.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Masque et base appartiennent à la banque ; pas de calcul dans les déclarations.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune conversion mémoire ici.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucun buffer copié.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Pas d’allocation par accès dans ce fichier.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : État conservé pendant la vie du propriétaire.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Destination déjà possédée.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé de traduction.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Handlers réutilisés.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de région dupliquée.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Aucune invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : La banque possède ses emplacements disponibles.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Pas de saturation.
- **Les données consommées sont-elles retirées exactement une fois ?** : Pas de consommation de file.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Références retenues par le propriétaire.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Pas de reprise de file.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement matériel.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Chaque banque possède ses tableaux ; masque et base sont readonly.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Aucun choix de thread.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucun verrou ajouté aux champs locaux.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Pas d’acquisition/libération par accès.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : La puce propriétaire assure sa synchronisation ; aucune publication concurrente inventée.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Les opérations utilisent l’état du propriétaire.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Aucune sérialisation globale.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Aucun calcul SIMD.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Pas de publication différée ici.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Types et valeurs inchangés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Aucun effet IR déclaré.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucune valeur IR détruite.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Pas de continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun contexte exécutif.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Registers reste stable ; Initialize remplace les handlers et Reset efface seulement les valeurs.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Pas de ressource native déclarée.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé par ce fichier.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Pas de reset dans les déclarations.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Les références restent dans le propriétaire ; aucune migration ajoutée.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Aucune exception dans les déclarations.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucun catch.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun journal.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Aucun contrôle dynamique répété.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Validation par les méthodes du propriétaire.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Même propriétaire partiel ; imports nécessaires conservés.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Champs retirés du fichier Services original.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Aucune visibilité élargie.
- **La documentation décrit-elle le fonctionnement conservé ?** : Oui :96réponses ; aucune compilation, exécution ni mesure.


## Remplacement demandé des banques

- [x] Remplacer les banques SH4 et Holly par leurs accès directs.
  - [x] Modifier Sh4.Module.Registers.Contracts.cs : détacher Sh4ClockGeneratorRegisters de RegisterBank.
  - [x] Créer Constants/Sh4.Clock.Register.Constants.cs : géométrie et masques du générateur d’horloge.
  - [x] Créer State/Sh4.Clock.Register.State.cs : conserver les5uint de restauration.
  - [x] Modifier Sh4.Clock.Generator.Registers.cs : dispatch direct, mêmes tailles, troncatures, masques et diagnostics.

Générateur d’horloge SH4 : les5valeurs de contexte sont conservées ; accès directs sans ModuleRegister ni delegates. Vérification statique en cours ; aucun build/test ni gain mesuré. Les autres banques restent à remplacer.

### Correction de la frontière de validation du générateur d’horloge

- [x] Modifier Sh4.Clock.Generator.Registers.cs : vérifier la taille seulement pour une adresse alignée appartenant à la banque, comme dans RegisterBank avant remplacement. Les accès hors banque restent diagnostiqués sans exception de taille.

Correction identifiée par comparaison statique avec RegisterBank.Read/Write : contrôle d’index puis alignement avant la sélection de taille. Aucun test exécuté.

Utilité du remplacement : les cinq registres d’horloge ont des droits et masques fixes, sans callback matériel personnalisé. Leur accès direct retire les cinq ModuleRegister et leurs delegates de cette instance. Cette réduction de structures est établie dans le code ; le gain de temps et les FPS ne sont pas mesurés. Le stockage uint[5] utilisé par la restauration reste identique.

### Suppression de RegisterBank : banque User Break SH4

- [x] Créer Constants/Sh4.User.Break.Register.Constants.cs : géométrie et masques existants.
- [x] Créer State/Sh4.User.Break.Register.State.cs : conserver uint[9] du contexte.
- [x] Modifier Sh4.User.Break.Registers.cs : remplacer les handlers par dispatch direct.
- [x] Modifier Sh4.Module.Registers.Contracts.cs : retirer la dérivation de cette banque.

Les9descriptions de registres proviennent des SetReadWrite existants ; mêmes tailles et masques, même tableau de contexte. Cette banque ne dépend plus de RegisterBank. Les autres consommateurs restent à remplacer avant suppression des fichiers communs. Aucun build/test exécuté.

### Suppression de RegisterBank : RTC SH4

- [x] Créer Constants/Sh4.Rtc.Register.Constants.cs : géométrie, reset et masques existants.
- [x] Créer State/Sh4.Rtc.Register.State.cs : conserver uint[16].
- [x] Modifier Sh4.Real.Time.Clock.Registers.cs : dispatch direct, premier registre en lecture seule et reset du contrôle2à9.
- [x] Modifier Sh4.Module.Registers.Contracts.cs : retirer la dérivation RTC.

RTC détachée de RegisterBank :16emplacements de contexte, mêmes tailles et masques, premier registre sans écriture, contrôle2initialiséà9. Aucun test/build exécuté ni gain mesuré. Les banques restantes ne sont pas encore remplacées.

## Bilan structurel du remplacement partiel

Les trois banques SH4 déjà détachées contiennent5+9+16=30emplacements. Leur ancienne base allouait un ModuleRegister par emplacement dans le constructeur, puis les remplaçait dans Initialize. Les nouveaux propriétaires gardent uniquement leurs tableaux uint de contexte et leur dispatch direct :30objets de registre et3tableaux de références sont retirés de la représentation simultanée de ces trois banques. Les nouvelles méthodes de lecture/écriture ne passent plus par leurs delegates de stockage. Ce constat est une comparaison de source, pas un relevé d’allocations instrumenté ni un gain de temps mesuré. Les banques restantes utilisent encore l’ancienne infrastructure.

## Vérification de l’intérêt des services Common demandée

- [x] Comparer chaque service au traitement direct chez ses consommateurs et consigner son bénéfice, son coût et la décision justifiée.
  - [x] Modifier le rapport Common/Checksums.md : relever travail évité et travail ajouté, distinguer bénéfice logique et résultat mesuré, puis corriger ou retirer les couches sans avantage justifié avec leurs consommateurs.
  - [x] Modifier le rapport Common/Diagnostics.md : relever travail évité et travail ajouté, distinguer bénéfice logique et résultat mesuré, puis corriger ou retirer les couches sans avantage justifié avec leurs consommateurs.
  - [x] Modifier le rapport Common/Dynarec.md : relever travail évité et travail ajouté, distinguer bénéfice logique et résultat mesuré, puis corriger ou retirer les couches sans avantage justifié avec leurs consommateurs.
  - [x] Modifier le rapport Common/Memory.md : relever travail évité et travail ajouté, distinguer bénéfice logique et résultat mesuré, puis corriger ou retirer les couches sans avantage justifié avec leurs consommateurs.
  - [x] Modifier le rapport Common/Multithreading.md : relever travail évité et travail ajouté, distinguer bénéfice logique et résultat mesuré, puis corriger ou retirer les couches sans avantage justifié avec leurs consommateurs.
  - [x] Modifier le rapport Common/Registers.md : relever travail évité et travail ajouté, distinguer bénéfice logique et résultat mesuré, puis corriger ou retirer les couches sans avantage justifié avec leurs consommateurs.
  - [x] Modifier le rapport Common/Runtime.md : relever travail évité et travail ajouté, distinguer bénéfice logique et résultat mesuré, puis corriger ou retirer les couches sans avantage justifié avec leurs consommateurs.
  - [x] Modifier le rapport Common/Timing.md : relever travail évité et travail ajouté, distinguer bénéfice logique et résultat mesuré, puis corriger ou retirer les couches sans avantage justifié avec leurs consommateurs.

## Retrait de RegisterBank : interruptions SH-4

- [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Constants/Sh4.Interrupt.Register.Constants.cs` avec la géométrie, les masques et les formats de diagnostic existants.
- [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/State/Sh4.Interrupt.Register.State.cs` avec le tableau uint[5] de restauration et la référence au contrôleur.
- [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interrupt.Controller.Registers.cs` pour lire/écrire directement les registres et préserver les notifications.
- [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Module.Registers.Contracts.cs` pour retirer la déclaration dérivée de RegisterBank devenue inutile.

**Bloc 4 — Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Oui : cinq ModuleRegister et leurs handlers décrivent des offsets fixes. Remplacer leur dispatch par un switch local, sans modifier la taille du tableau sauvegardé, les tailles d’accès autorisées ni les effets des écritures. Aucun gain de temps mesuré.

Représentation : cinq objets ModuleRegister et leur tableau de références retirés ; le tableau uint[5] est conservé. Lectures/écritures 16 bits, registre D lu à zéro et non inscriptible, contrôle 0x8000 | (valeur & 0x4380), priorité B masquée 0xfff0, autres priorités 16 bits. Aucun test/build exécuté.

## Retrait de RegisterBank : contrôleur de bus SH-4

- [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Constants/Sh4.Bus.Register.Constants.cs` : offsets, masques, valeurs de reset et diagnostics de la banque existante.
- [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/State/Sh4.Bus.Register.State.cs` : conserver uint[19], plateforme et sélection du raccordement du port A au reset.
- [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Bus.State.Controller.cs` : dispatch direct, tailles/droits/masques identiques ; conserver lecture câble et appels BoardId.
- [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Module.Registers.Contracts.cs` : supprimer la déclaration dérivée devenue inutile.

**Bloc 4 — Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Les offsets et tailles sont fixes. Les 19 ModuleRegister et leur tableau de références peuvent être retirés au profit du tableau de contexte et d’un dispatch local ; préserver les trois trous, le registre RFCR en lecture seule et les handlers spécifiques du port A. Aucun gain temporel mesuré.

Les lecteurs et rédacteurs machine continuent d’appeler Read/Write ; la sauvegarde conserve exactement uint[19]. Le choix port arcade/standard reste pris au reset, comme les anciens handlers. Aucun build/test exécuté.

- [x] Compléter `Constants/Sh4.Bus.Register.Constants.cs` et modifier `Sh4.Bus.State.Controller.cs` : nommer les valeurs du port A et calculer une seule fois les deux champs bas utilisés par sa lecture, sans changer la table de résultats.

**Bloc 8 — Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Le contrôle et les données du port A sont masqués une fois chacun. Table conservée : contrôle 8 → 3 ; B → 3 sauf données 2 ; C → 3 uniquement pour données 2 ; autres → 0, puis ajout des bits câble. Comparaison statique, sans exécution.

## Retrait de RegisterBank : timers SH-4

- [x] Créer `Constants/Sh4.Timer.Register.Constants.cs`, `State/Sh4.Timer.Register.State.cs` et `Tables/Sh4.Timer.Interrupt.Table.cs` sous `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/` : déplacer les constantes, états et correspondances existants ; ajouter le tableau de contexte uint[12].
- [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Timer.Register.Access.cs` : dispatch direct vers le stockage et les méthodes existantes des trois canaux.
- [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Timer.Registers.cs` : retirer l’installation de handlers et l’héritage des opérations de banque ; conserver les calculs, échéances et sérialisation des timers.
- [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Module.Registers.Contracts.cs` : retirer la déclaration dérivée RegisterBank(12).

**Bloc 9 — Les accès aux registres matériels conservent-ils leurs effets ?** Les compteurs doivent appeler ReadCounterRegister/WriteCounter ; le démarrage doit appeler WriteStart et les contrôles WriteControl. Seuls les rechargements et le registre de sortie utilisent un stockage direct. Conserver les callbacks de capture et le tableau de contexte ; ne pas modifier la politique du scheduler.

Les douze objets de registre et leurs handlers sont retirés. Les méthodes de calcul de compteur, masquage de contrôle, interruptions, callbacks planifiés et Serialize/Deserialize restent inchangées. Aucun test/build exécuté.

## Retrait de RegisterBank : ports série SH-4

- [x] Créer `Constants/Sh4.Serial.Register.Constants.cs` et `State/Sh4.Serial.Register.State.cs` dans SH4 : géométrie, masques, reset et uint[8] du port SCI.
- [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Serial.Communication.Registers.cs` : accès directs SCI, registre de réception en lecture seule et trou conservés.
- [x] Créer `Constants/Sh4.Serial.Fifo.Register.Constants.cs` et `State/Sh4.Serial.Fifo.Register.State.cs` dans SH4 : géométrie, reset, propriétaire et uint[10] SCIF.
- [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Serial.Fifo.Registers.cs` : dispatch direct vers les méthodes existantes de Sh4SerialFifoPort, sans changer FIFOs, baudrate ou interruptions.
- [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Serial.Registers.cs` : retirer les deux banques extraites ; conserver le port série et ses raccordements.
- [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Module.Registers.Contracts.cs` : retirer les deux déclarations dérivées de RegisterBank.

**Bloc 9 — Les accès aux registres matériels conservent-ils leurs effets ?** SCI stocke ses valeurs locales. SCIF doit conserver les appels au port pour mode, débit, contrôle, émission, lecture/réinitialisation du statut, réception, compte de FIFO et broches. Les accès directs ne doivent pas remplacer ces appels par des lectures/écritures du tableau.

Les dix-huit ModuleRegister et leurs deux tableaux de références sont retirés. SCI conserve uint[8], SCIF uint[10] ; les parcours de restauration lisent/écrivent toujours ces tableaux. Les méthodes du port, FIFO, interruptions et scheduler ne sont pas modifiées. Aucun test/build exécuté.

## Retrait de RegisterBank : DMA SH-4

- [x] Créer `Constants/Sh4.Dma.Register.Constants.cs`, `State/Sh4.Dma.Register.State.cs` et `Tables/Sh4.Dma.Interrupt.Table.cs` dans SH4 : déplacer les valeurs utilisées, l’état et la table ; conserver uint[17].
- [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Dma.Register.Access.cs` : lectures 32 bits directes ; écritures de contrôle via WriteChannelControl et masques de compte/opération conservés.
- [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Dma.Registers.cs` : supprimer installation des handlers et appels à la banque ; conserver les transferts et retirer le double test identique de Channel2ScheduleId à l’arrêt.
- [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Dma.Registers.Contracts.cs` après déplacement du constructeur/propriétaires et retrait de l’héritage ; retirer les constantes sans lecteur OperationMask/AddressError.

**Bloc 9 — Les accès aux registres matériels conservent-ils leurs effets ?** Les contrôles des quatre canaux restent envoyés à WriteChannelControl. Les comptes sont masqués à 24 bits et DMAOR à 0x8307 ; ne pas remplacer les contrôles par un simple stockage ni modifier le traitement des transferts.

Les dix-sept objets de registre sont retirés ; tableau, service du canal 2, transferts et appels au contrôleur d’interruptions conservés. Comparaison statique des anciens SetReadWrite/SetWriteHandler32 et du dispatch direct ; aucun test/build exécuté.

## Retrait de RegisterBank : cache/TLB SH-4

- [x] Créer `Constants/Sh4.Cache.Register.Constants.cs` et `State/Sh4.Cache.Register.State.cs` dans SH4 : géométrie/masques et propriétaires ; conserver uint[18] épinglé.
- [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Cache.Register.Access.cs` : dispatch direct avec les deux accès byte, les trous et les registres de version en lecture seule.
- [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Cache.Tlb.Controller.cs` et `.Contracts.cs` : retirer l’héritage et les handlers ; conserver les méthodes MMU/cache/queues et le pointeur PTEH stable.
- [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Module.Registers.Contracts.cs` : retirer l’import Common.Registers sans usage après remplacement des banques et les lignes vides laissées par leurs déclarations.

**Bloc 9 — Les accès aux registres matériels conservent-ils leurs effets ?** PTEH, MMUCR, CCR et QACR doivent continuer à exécuter leurs méthodes existantes. La mémoire de la banque reste épinglée, car le chemin MMU conserve un pointeur PTEH au-delà du bloc fixed. Un tableau ordinaire serait incorrect.

Les dix-huit ModuleRegister sont retirés ; le tableau épinglé uint[18] et les méthodes d’effets MMU/cache/queues sont conservés. Plus aucune classe SH-4 ne dérive de Common.Registers.RegisterBank. Aucun test/build exécuté.

## Retrait du helper Common réservé à AICA

- [x] Déplacer `src/RetroMediaLab.Chips/Common/Registers/Services/Register.Memory.cs` vers `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Registers/Aica.Register.Memory.cs` ; nommer le type interne AicaRegisterMemory dans le namespace AICA.
- [x] Modifier `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Aica.Memory.Registers.cs` et `Aica.Interrupts.cs` : appeler AicaRegisterMemory et retirer les imports Common.Registers.

**Bloc 2 — Le fichier et ses méthodes sont-ils effectivement utilisés ?** Le helper pointeur Common RegisterMemory n’est utilisé que par AicaMemory et Aica. Les types imbriqués homonymes de M68000/SH1 sont des MemoryManager distincts, pas ses consommateurs. Aucune raison de conserver ce helper AICA dans Common ; déplacer son code sans ajouter de couche ni changer son alignement.

## Retrait de RegisterBank : banque Holly

- [x] Créer `src/RetroMediaLab.Chips/Controllers/NEC/Holly/Enums/Holly.Register.Access.Flags.cs`, `Constants/Holly.Register.Access.Constants.cs` et `State/Holly.Register.State.cs` : descriptions compactes de droits, masques et callbacks des seuls effets matériels ; conserver uint[0x540].
- [x] Modifier `src/RetroMediaLab.Chips/Controllers/NEC/Holly/Services/Registers/Holly.Registers.cs` et créer `Holly.Registers.Storage.cs`, `Holly.Registers.Configuration.cs` dans ce dossier : remplacer l’héritage par accès uint natifs, stockage direct et configuration locale.
- [x] Modifier `Holly.Registers.Initialize.cs`, les installations de callbacks dans G1/G2/Maple/Pvr/Interrupts et `Services/SystemBus/Holly.System.Bus.Read.cs` : retirer les paramètres génériques/taille toujours uint sans changer les adresses, masques, callbacks et phases de raccordement.
- [x] Modifier `Constants/Holly.Register.Constants.cs` et `Services/Registers/Holly.Registers.Access.cs` : retirer les imports Common.Registers sans usage.
- [x] Supprimer `src/RetroMediaLab.Chips/Common/Registers/Services/Hardware.Register.cs`, `Module.Register.cs`, `Register.Bank.cs`, `Register.Bank.Access.cs`, `Register.Bank.Configuration.cs`, `State/Hardware.Register.State.cs`, `State/Register.Bank.State.cs`, `Constants/Register.Bank.Constants.cs` et `Constants/Register.Diagnostics.Constants.cs` après retrait du dernier consommateur.

**Bloc 10 — Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** L’ancienne banque crée 0x540 objets ModuleRegister, puis les recrée à Initialize. Les handlers de stockage ajoutent des delegates de conversion et d’accès au tableau. La représentation locale conserve une description valeur par emplacement et le tableau de contexte ; les accès ordinaires ne passent plus par un delegate. Les callbacks d’effets matériels restent installés aux mêmes étapes, notamment le choix du banc secondaire d’interruptions au reset dur. Aucun gain de temps mesuré.

Contexte et ordre d’installation des handlers conservés. Les contrôles d’adresse et d’alignement restent avant l’accès, les masques/OR s’appliquent aux seules écritures de stockage. Neuf fichiers de l’ancienne infrastructure supprimés ; Register16 et ses constantes restent distincts. Aucun build/test exécuté.
