# Common / Memory

Audit statique terminé, référence de worktree `2b2cb4b93e`. **6fichiers courants documentés sur6**, plus3fichiers retirés de Chips. Aucun build, test ou benchmark exécuté.

## Corrections réalisées et limites

- Services mémoire rangés dans Services ; MemoryBurst32 dans Contracts ; constantes dans Constants. Types/namespaces conservés pour ces déplacements internes.
- Déclaration partielle vide et six helpers Reversed sans appel src/tests supprimés.
- Load/Save de représentation mémoire déplacés vers Saturn/Hardware/Memory/Services/Saturn.Memory.Image.cs ; modes nommés dans une enum séparée.14appels de production et5appels de test raccordés. Aucun lien inverse de Chips vers Emulation.
- Test permanent déplacé vers tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/Saturn.Memory.Image.Tests.cs ; données et assertions conservées, aucune exécution.
- Constantes1/16nommées pour le word-swapped, valeurs inchangées. Aucun gain de performance revendiqué.


- ArrayPointer déplacé dans Services/Array.Pointer.cs ; namespace et type conservés. Trois diagnostics anglais remplacés par InvalidOperationException avec ChipException intérieur, en réutilisant les deux clés déjà présentes dans30fichiers de langues. Exception extérieure préservée. Aucun build, test ou benchmark.

## Ordre de travail

- [x] Examiner tous les fichiers, racine puis sous-dossiers alphabétiques ;19blocs/96questions par fichier.
  - [x] Vérifier et corriger `Services/Array.Pointer.cs`.
  - [x] Vérifier et corriger `Services/Byte.Page.Map.cs`.
  - [x] Vérifier et corriger `Services/Memory.Access.Big.Endian.cs`.
  - [x] Supprimé `Memory.Access.cs`.
  - [x] Supprimé `Memory.Access.Reversed.cs`.
  - [x] Déplacé hors Chips `Memory.Access.Stream.cs` vers `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Hardware/Memory/Services/Saturn.Memory.Image.cs`.
  - [x] Vérifier et corriger `Services/Memory.Access.Word.Swapped.cs`.
  - [x] Vérifier et corriger `Contracts/Memory.Burst32.cs`.
  - [x] Vérifier et corriger `Constants/Memory.Constants.cs`.

Suite : Common/Multithreading (composant suivant).

## Fichier : `Services/Array.Pointer.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : curseur typé emprunté sur un buffer, sans propriété de stockage.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service mémoire commun, pas une puce.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucun comportement propre à une machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Oui : Span/Memory et diagnostic commun, aucune dépendance vers Emulation.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Utilisé par accès mémoire communs, puces et cartouches SegaEmu.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de pointeur propriétaire concurrent.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Le booléen raw distingue le constructeur privé en octets ; sa valeur ne participe pas aux accès.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Constructeurs Span, tableau et Memory ont leurs consommateurs.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Renommé Array.Pointer.cs selon la convention à points.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Oui : vues, casts et arithmétique du même curseur.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Pas de découpage supplémentaire de ce petit ref struct.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Type public et namespace Common.Memory conservés.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Déplacé dans Common/Memory/Services.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Trois textes anglais retirés ; tailles dérivées de Unsafe.SizeOf<T>, pas de valeur magique.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Diagnostics communs réutilisés ; deux clés vérifiées dans les30fichiers de langues, aucune nouvelle traduction à produire.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Accès communs et consommateurs SegaEmu manipulent le curseur ; aucun chargement de média dans ce type.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Constructeurs adaptent réellement Span/Memory sans copie.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucun reroutage machine.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Tous les accès utilisent _bytes et une position en octets.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Aucun callback ni delegate.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Types contenant références gérées refusés ; accès borné par Slice ; Memory disponible seulement pour vue byte gérée.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Constructeurs conservent les différences de durée de vie et d’accès Memory.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Cast et arithmétique ont des unités différentes, à conserver.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Diagnostic sur erreur seulement, pas d’appel applicatif sur accès valide.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Indexer retourne une référence directe.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Pas de recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Arithmétique d’index/position checked sur accès et déplacement ; soustraction conserve son contrat de différence typée.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Utilisé dans les chemins mémoire ; opérations simples sur vues empruntées.
- **Cette granularité est-elle nécessaire ?** : Oui.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Bytes expose un span contigu pour traitements par blocs.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Vue conservée par ref struct, pas acquisition répétée.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Aucun effet matériel implicite.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Taille dépend de T ; aucun nouvel état dérivé.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de registre matériel relu.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Memory complémentaire au Span uniquement pour retrouver la vue byte gérée.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Aucune notification.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucune invalidation de code dans ce curseur.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Référence directe au buffer.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Les effets matériels restent dans les consommateurs, pas simulés par ce curseur.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Positions stockées en octets ; opérateurs en éléments ; Cast conserve la position en octets.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Pas de conversion numérique au Cast.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Bytes permet d’utiliser les opérations groupées existantes.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucune copie des octets.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Cast réinterprète les mêmes bits ; Memory<T> vers Memory<byte> seulement quand T est byte.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : ref struct, pas d’objet curseur sur le tas ; diagnostics créés seulement en erreur.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Stockage de l’appelant réutilisé.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Indexer écrit directement par ref T.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Aucune reconstruction de données.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Vue n’est pas une copie de stockage.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Pas d’invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Aucune éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Pas d’index de cache.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Accès hors bornes rejeté par Span, pas écrasement silencieux.
- **Les données consommées sont-elles retirées exactement une fois ?** : Le curseur ne consomme pas destructivement le buffer.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Span/Memory maintiennent leurs références pendant la vue.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Aucun protocole de saturation.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Le buffer reste emprunté ; position appartient à chaque copie du curseur.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Aucun thread créé ; ref struct limite les échappements.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucun verrou ajouté aux accès.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Aucun pin ni handle acquis ici.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Le consommateur assure ses synchronisations de buffer partagé.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Déplacement avant accès ; Cast ne déplace pas les octets.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de parallélisme ajouté.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Les opérations groupées sont offertes par Bytes, pas un SIMD inventé ici.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Pas de publication d’effet différée.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Accès et arithmétique conservés ; seules erreurs et emplacement modifiés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Ce n’est pas un helper dynarec.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet élargi.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Aucune continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun changement de contexte.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Vue construite puis abandonnée sans détruire le stockage.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucun handle propriétaire ni ressource à libérer.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Pas de reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Vue empruntée doit respecter la durée de vie du buffer ; aucune migration de propriétaire.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Exceptions seulement pour usage invalide.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Type extérieur InvalidOperationException conservé ; diagnostic intérieur reconnu par ExceptionChain de l’App.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Plus aucun texte anglais en dur pour ces trois diagnostics.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Contrôle de type au constructeur/cast, bornes au moment d’accès : obligations distinctes.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Diagnostic commun au niveau service, traduction au niveau App.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Namespace et type inchangés ; consommateurs ne dépendent pas du nom de fichier.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Ancien ArrayPointer.cs supprimé par déplacement, pas de doublon.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Aucune nouvelle API ; exception extérieure préservée.
- **La documentation décrit-elle le fonctionnement conservé ?** : Déplacement et diagnostics décrits ; aucune mesure de vitesse ni exécution.


## Fichier : `Services/Byte.Page.Map.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : adapter des fenêtres Memory<byte> en curseurs et notifier leur remplacement.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service mémoire commun.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune particularité de machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Oui : buffers empruntés et callback fourni par leur propriétaire.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Boards SegaEmu, cartouche SMS et MCE l’utilisent.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de table d’adresses native concurrente.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Pages et callback ont leurs consommateurs.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Callback optionnel utilisé par mappings Z80 ; absent pour vues partagées sans notification ici.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Renommé Byte.Page.Map.cs.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Oui : accès et remplacement de fenêtres.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Fichier court, pas de séparation supplémentaire.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Type public et namespace conservés.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Déplacé dans Services.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Pas de valeur brute métier.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Aucun texte brut utilisateur.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Boards/cartouches et MCE accèdent par index ; SMS lit aussi Pages pour sa mémoire native.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Le wrapper convertit le curseur et fournit une notification réelle.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucun reroutage machine.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Toutes les écritures via indexeur utilisent la même comparaison.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Callback Z80 vérifié : incrémente sa version de mapping, après remplacement.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Tableau de fenêtres fourni par propriétaire ; index valide requis.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Constructeur simple configure l’absence de callback, pas un duplicateur.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Accès et notification appartiennent à la même opération.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Comparaison évite callback inutile.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Getter retourne une vue directe.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Accès indexé, pas scan.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Bornes vérifiées par tableau et Memory.Slice du curseur.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Getter lors d’accès aux fenêtres ; setter lors de remapping.
- **Cette granularité est-elle nécessaire ?** : Oui.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Chaque Memory représente une fenêtre contiguë.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Tableau partagé conservé sans recopie.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Notification du propriétaire après publication de la nouvelle fenêtre.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Equals évite notifier une fenêtre inchangée.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de registre relu.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Pages est le tableau emprunté partagé avec le propriétaire, pas une copie à synchroniser.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Callback seulement si fenêtre différente.
- **Les états dérivés sont-ils invalidés précisément ?** : Propriétaire Z80 utilise sa version pour actualiser les mappings natifs.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Buffers accessibles directement par leur vue.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Effets de registres restent chez les consommateurs.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Memory conserve offset/longueur exacts fournis par ArrayPointer.Memory.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune copie des octets.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Fenêtres contiguës exposées aux chemins directs.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucune copie de buffer.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Conversion vers curseur sans copie.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Getter produit un ref struct ; setter ne crée pas de buffer.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Tableau et mémoires existants réutilisés.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Remplacement écrit directement la case partagée.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé de code ici.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Fenêtre identique réutilisée.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de stockage dupliqué.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Notification ciblée sur changement réel via indexeur.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Aucune éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Tableau représente les fenêtres effectivement fournies.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Index invalide produit erreur standard.
- **Les données consommées sont-elles retirées exactement une fois ?** : Pas de consommation destructive.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Buffers restent sous la responsabilité de l’appelant.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Callback en erreur propagé après remplacement, pas fausse réussite.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Callback synchrone après remplacement.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Le tableau reste emprunté ; wrapper conserve le callback.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Pas de thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucun verrou ajouté aux données du propriétaire.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Pas de pin/handle acquis.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Le propriétaire assure sa synchronisation et ses modifications directes de Pages.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Nouvelle fenêtre calculée puis comparée, assignée et notifiée.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de parallélisme ajouté.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Pas de calcul vectorisable.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Notification pas différée.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun calcul invité.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Pas de helper dynarec ; notification de mapping fournie par machine.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet élargi.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Aucune continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun choix de contexte machine.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Wrapper construit une fois ; fenêtres remplacées selon propriétaire.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucune ressource possédée à libérer.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Pas de purge arbitraire.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Pas de reset machine imposé.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Les références sont des vues empruntées, pas une migration de stockage.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Exceptions standard pour index/vue invalide, pas contrôle normal.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Callback non avalé.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun log.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Le tableau contrôle index, le curseur contrôle sa vue : validations distinctes.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Politique de mapping chez propriétaire.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Namespace/type inchangés ; tous les consommateurs conservent leurs appels.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Ancien BytePageMap.cs retiré par déplacement.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Pages reste l’API de tableau partagé existante ; pas de copie imposée.
- **La documentation décrit-elle le fonctionnement conservé ?** : Corps déplacé à l’identique ; test existant seulement consulté, aucune exécution/mesure.


## Fichier : `Services/Memory.Access.Big.Endian.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : lire/écrire des valeurs8/16/32bits en ordre big-endian dans un span.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun, sans connaissance de puce.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Non.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Oui : Span et BinaryPrimitives uniquement.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Utilisé notamment par VDP1/VDP2 pour leur RAM.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de parseur de média ni de bus concurrent.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Les six opérations sont consommées.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Octet/mot/long ont leurs usages.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Nom précis, signatures indiquent ushort/uint.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Oui : accès big-endian.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Pas de découpage par taille inutile.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Type public partiel et namespace conservés.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Déplacé dans Services.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Tailles dérivées des types BinaryPrimitives ; import IO inutilisé retiré.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Aucun texte brut ; erreurs standard de bornes.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Consommateurs fournissent buffer et adresse ; exemples VDP1/VDP2.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : BinaryPrimitives réalise réellement le boutisme.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucune adresse renvoyée à un média.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Une lecture/écriture par taille.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Aucun callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Adresse et largeur doivent tenir dans le span ; vérifications BCL.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Méthodes encapsulent le boutisme, pas de simple relais sans sémantique.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Lectures et écritures restent indépendantes.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Pas de cas rare matériel dans le helper.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Valeur retournée directement.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Accès direct.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Index négatif après conversion uint/int rejeté ; tailles contrôlées par BinaryPrimitives.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Par accès logique du consommateur.
- **Cette granularité est-elle nécessaire ?** : Oui.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Les traitements par blocs restent ailleurs.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Aucune acquisition.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Le consommateur conserve sa cartographie et ses effets matériels.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Pas de recalcul.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de registre.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Aucun état stocké.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Aucune notification.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucune invalidation.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Accès direct au span RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Ce helper ne remplace pas un registre à effets de bord.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Ordre BE explicite ; aucun masque ou miroir de machine inventé.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Une lecture/écriture contiguë de taille exacte.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Pas de boucle par octet ajoutée.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucune copie de buffer.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Boutisme traité par primitive existante.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Aucune allocation gérée dans ces méthodes.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Buffer de l’appelant utilisé.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Écriture directe à destination.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Aucune reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Aucun stockage.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Aucune invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Aucune éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Pas d’index de cache.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Débordement de span rejeté, pas tronqué.
- **Les données consommées sont-elles retirées exactement une fois ?** : Pas de consommation destructive.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Buffer reste emprunté.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Aucun protocole de saturation.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Méthodes sans état ; buffer appartient à l’appelant.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Aucun thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucun verrou ajouté.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Aucune ressource.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Propriétaire assure accès concurrents éventuels.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Adresse avant accès ; aucune autre dépendance.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de parallélisme ajouté.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Primitive BCL conservée, aucune nouvelle optimisation revendiquée.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Écriture immédiate.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Valeurs et ordre des octets conservés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Pas de helper dynarec déclaré ici.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet élargi.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Aucune continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun contexte choisi.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Aucun état à initialiser.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucun handle.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Pas de reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Aucune référence persistante.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Erreurs de bornes standard seulement.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucun retour zéro de remplacement.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun log.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Bornes vérifiées par span/BinaryPrimitives ; le masquage d’adresse reste au propriétaire.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Ne pas adapter ce service générique à un éventuel wrapping propre à une puce.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Type/namespace/méthodes inchangés ; consommateurs conservent leurs appels.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Ancien fichier racine retiré par déplacement.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : API publique inchangée.
- **La documentation décrit-elle le fonctionnement conservé ?** : Corps conservés, import inutilisé retiré ; aucun test/performance exécuté.


## Fichier : `Memory.Access.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Aucune responsabilité d’exécution : fichier vide supprimé.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Déclaration d’un service commun déjà portée par ses autres parties.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Non.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Type public conservé dans les autres fichiers, dépendances inchangées.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Aucune méthode ni membre dans ce fichier.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Fragment vide de la classe partielle, supprimé.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Aucun paramètre/champ/calcul.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Le nom générique ne portait aucun contenu propre.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Aucune méthode.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Oui : fragment artificiel supprimé.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Namespace/type corrects mais déclaration redondante.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Fichier vide retiré ; opérations rangées par responsabilité.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Aucune valeur ni texte.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Aucun appel ne dépend de cette déclaration vide ; les appels visent les méthodes des autres parties.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Sans objet : déclaration partielle vide, aucune implémentation.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Sans objet : déclaration partielle vide, aucune implémentation.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Recommence-t-elle un parcours déjà effectué ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Sans objet : déclaration partielle vide, aucune implémentation.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Cette granularité est-elle nécessaire ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Sans objet : déclaration partielle vide, aucune implémentation.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les états dérivés sont-ils invalidés précisément ?** : Sans objet : déclaration partielle vide, aucune implémentation.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Sans objet : déclaration partielle vide, aucune implémentation.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Sans objet : déclaration partielle vide, aucune implémentation.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Sans objet : déclaration partielle vide, aucune implémentation.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les données consommées sont-elles retirées exactement une fois ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Sans objet : déclaration partielle vide, aucune implémentation.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Sans objet : déclaration partielle vide, aucune implémentation.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Sans objet : déclaration partielle vide, aucune implémentation.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Sans objet : déclaration partielle vide, aucune implémentation.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Sans objet : déclaration partielle vide, aucune implémentation.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Sans objet : déclaration partielle vide, aucune implémentation.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Aucun état ni ressource.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucun handle.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Aucun reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Aucune référence détenue.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Aucune exception.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucune erreur masquée.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun log.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Aucun contrôle.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Aucune validation d’exécution dans cette déclaration.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Type et méthodes publics restent définis dans les autres parties.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Déclaration vide supprimée sans doublon.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Aucune API retirée.
- **La documentation décrit-elle le fonctionnement conservé ?** : Suppression et96réponses consignées ; aucune exécution réalisée.


## Fichier : `Memory.Access.Reversed.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Ancienne responsabilité : accès dans un buffer à disposition inversée suivant le boutisme hôte.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Ancien service commun, sans puce propriétaire.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune particularité de machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Méthodes internes, sans consommateur trouvé.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Non : recherche des six noms dans src/tests, déclarations seules.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Chemin abandonné, supprimé ; Stream garde sa propre conversion distincte.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Les six méthodes ne servaient plus.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante consommée.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Le nom décrivait la disposition, mais fichier inutilisé.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Six accès cohérents, tous sans appel.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Pas de nouveau découpage ; suppression complète.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : API interne retirée sans appelant.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Fichier sans usage supprimé.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Imports inutilisés disparus avec le fichier ; aucune valeur nouvelle.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Aucun texte brut.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Aucun appelant trouvé dans src/tests.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Aucune route active.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucun reroutage actif.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Stream n’utilisait pas ces méthodes.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Aucun callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Les anciens accès reposaient sur Span/BitConverter ; parcours retiré.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Pas de relais à conserver.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Aucun enchaînement consommé.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Aucun chemin actif à optimiser.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Aucun résultat consommé.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Pas de recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Contrôles de span appartenaient aux méthodes retirées.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Jamais dans les sources examinées.
- **Cette granularité est-elle nécessaire ?** : Aucune granularité active.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Aucun lot actif.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Aucune acquisition.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Aucune interaction matérielle modifiée.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Aucun calcul consommé.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de registre.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Pas d’état stocké.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Aucune notification.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucune invalidation.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Pas d’accès actif.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Ancienne formule d’adresse inversée retirée avec le chemin non utilisé.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucun accès actif répété.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Aucun transfert actif.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Pas de buffer possédé.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Anciennes conversions inutilisées retirées.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Aucune allocation active.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Aucun tampon à conserver.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Aucune destination active.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Aucune reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Aucun stockage.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Aucune invalidation.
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
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Aucun état mutable.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Pas de thread.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucune synchronisation.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Aucune ressource.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Aucun échange.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Aucune dépendance active.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Aucun calcul indépendant actif.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Aucune optimisation proposée sur du code sans usage.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Aucune publication.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucun comportement invité consommé changé.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Aucun helper dynarec.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet élargi.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Aucune continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun changement de contexte.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Aucun état à initialiser.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucun handle.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Pas de reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Aucune référence détenue.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Anciennes erreurs standard sans appel actif.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucune erreur masquée par suppression d’un chemin utilisé.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun log.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Aucun contrôle actif retiré.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Aucun validateur consommé retiré.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Aucun appelant à modifier après recherche globale src/tests.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Six méthodes et fichier retirés, pas de doublon.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Aucune méthode publique supprimée.
- **La documentation décrit-elle le fonctionnement conservé ?** : Suppression et absence d’appels consignées ; aucune exécution/mesure.


## Fichier : `Memory.Access.Stream.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : chargement/sauvegarde de buffers dans la représentation mémoire attendue par Saturn.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Corrigé : déplacé hors Chips vers Saturn/Hardware/Memory/Services/Saturn.Memory.Image.cs.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucun autre émulateur consommateur de production trouvé.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Aucune lecture de fichier dans Chips après déplacement ; service Saturn reçoit un Stream déjà fourni, sans parser de format média.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : 14appels de production Saturn et5appels de test raccordés.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de lecteur média concurrent ; adaptation de disposition mémoire existante conservée.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Trois modes numériques devenus enum séparée SaturnMemoryImageLayout.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Linear/WordSwapped en production ; Reversed reste couvert par le test permanent existant.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Renommé Saturn.Memory.Image.cs avec type SaturnMemoryImage interne.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Load/Save travaillent sur la même représentation mémoire.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Enum isolée dans Enums/Saturn.Memory.Image.Layout.cs.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Namespace et visibilité rattachés au propriétaire Saturn, plus à Chips.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Services dans Hardware/Memory de Saturn ; tests dans LocalEmulationTests qui référence Sega.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Modes1/2/3 nommés, plus de sélecteur int brut dans les appels.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Aucun nouveau texte utilisateur ; IOException conduit au résultat false existant.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : SaturnMemory : BIOS/SH1/MPEG/BUP ; SaturnCartridge : ROM et sauvegardes.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Les appelants fournissent flux et buffer ; aucune nouvelle couche de média.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Le traitement n’est plus envoyé au projet Chips.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Même service pour tous les buffers Saturn concernés.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Aucun callback dans le service.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Load exige flux avec Length/Position, capacité suffisante et layout admis ; Save valide layout/longueur selon mode.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Pas de relais vide : permutations et lecture complète réelles.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Lecture et adoption regroupées pour préserver mémoire si lecture échoue.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Cas WordSwapped/Reversed isolés dans leurs branches.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Bool de résultat utilisé par les chargements/sauvegardes Saturn.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Permutation par paire ou Reverse groupé.
- **Recommence-t-elle un parcours déjà effectué ?** : Un passage de lecture puis conversion, rôles distincts.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Pas de scan imbriqué.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Longueur vérifiée avant cast int ; octet impair WordSwapped exige place complémentaire.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune recherche d’information déjà disponible.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Au chargement ou à la sauvegarde, pas instruction CPU.
- **Cette granularité est-elle nécessaire ?** : Oui.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : ReadExactly puis transformation par buffer complet.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Flux emprunté conservé pendant l’opération.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Mémoire cible modifiée seulement après lecture complète réussie.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Longueur capturée une fois.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de registre.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Buffer temporaire protège contre mutation partielle en cas de lecture échouée.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Pas de notification de code ici ; propriétaire décide chargement/reset.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucun état de cache maintenu.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Chargement en RAM/ROM fournie par Saturn.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun registre matériel lu directement.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Linear copie, WordSwapped échange par paire selon hôte, Reversed inverse placement selon hôte.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Pas de parser de média ; flux déjà choisi par le propriétaire.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : CopyTo/Reverse et écriture de span utilisés.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Load alloue un buffer pour atomicité vis-à-vis du buffer cible ; Save converti copie pour ne pas modifier la source.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Conversions conservées, aucune nouvelle approximation.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Allocations sur chargement/sauvegarde seulement, coût non mesuré.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Aucun cache temporaire permanent ajouté.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Save Linear ou hôte BE écrit directement le span.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Aucune reconstruction de code.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Pas de stockage permanent dupliqué.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Aucune invalidation dans ce service.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Aucune éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Pas d’index.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Capacité insuffisante retourne false avant mutation mémoire.
- **Les données consommées sont-elles retirées exactement une fois ?** : Octets chargés une fois, permutations déterministes.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Buffers temporaires locaux.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : IOException de lecture retourne false sans copie dans la cible ; sortie peut avoir été partiellement écrite si erreur d’écriture.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente d’un arrêt natif dans ce service.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement invité.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Buffers et flux appartiennent aux appelants.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Aucun thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucun verrou ajouté.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Aucun stream fermé par le service emprunteur.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Chargement demandé par propriétaire, pas publication concurrente implicite.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Lecture complète avant adoption ; permutation avant écriture sauvegardée.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de parallélisme ajouté.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Primitives de span conservées ; aucune optimisation SIMD annoncée.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Adoption mémoire différée jusqu’à lecture réussie.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Octets conservés, cas impairs existants préservés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Aucun helper dynarec.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet invité élargi.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Aucune continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun contexte CPU choisi.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli interprété.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Service statique sans état persistant.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Flux empruntés non détruits ; tests existants les ferment par using.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Pas de reset machine imposé.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Aucun flux ou buffer conservé après retour.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : IOException traduite en false selon contrat existant ; autres erreurs de flux restent visibles.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Save(null) conserve le succès sans sortie optionnelle existant ; aucun nouveau fallback.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun log.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Validations capacité/layout avant conversion.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : IO rattachée au propriétaire Saturn, pas au circuit intégré.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : 14appels et5appels de test raccordés ; FriendAssembly LocalEmulationTests déjà existante.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Ancienne partie Stream retirée de Chips ; test déplacé, pas supprimé.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Plus de public Load/Save dans Chips ; service interne Saturn, aucun lien inverse vers Emulation.
- **La documentation décrit-elle le fonctionnement conservé ?** : Algorithmes conservés et enum nommée ; test permanent déplacé avec données/assertions conservées ; aucun build/test exécuté.


## Fichier : `Services/Memory.Access.Word.Swapped.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : accéder à des octets logiques dans une mémoire représentée par mots16bits natifs.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun, sans connaissance de puce.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Non.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Oui : Span et BitConverter, sans dépendance machine.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Utilisé par les mémoires Saturn et autres buffers à représentation par mots.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de parseur de média ni de bus concurrent.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Les six opérations sont consommées.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Octet/mot/long ont leurs usages.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Nom précis, signatures indiquent ushort/uint.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Oui : accès word-swapped.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Pas de découpage par taille inutile.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Type public partiel et namespace conservés.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Déplacé dans Services.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : WordBits et masque d’octet isolés dans Memory.Constants ; imports BinaryPrimitives/IO inutilisés retirés.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Aucun texte brut ; erreurs standard de bornes.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Consommateurs fournissent buffer et adresse ; exemples VDP1/VDP2.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : BitConverter lit les mots natifs ; rotation des deux mots pour les longs sur hôte little-endian.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucune adresse renvoyée à un média.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Une lecture/écriture par taille.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Aucun callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Adresse/largeur dans le span ; disposition en mots16bits fournie par le propriétaire.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Méthodes encapsulent le boutisme, pas de simple relais sans sémantique.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Lectures et écritures restent indépendantes.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Pas de cas rare matériel dans le helper.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Valeur retournée directement.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Accès direct.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Index négatif après conversion uint/int rejeté ; tailles contrôlées par BinaryPrimitives.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Par accès logique du consommateur.
- **Cette granularité est-elle nécessaire ?** : Oui.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Les traitements par blocs restent ailleurs.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Aucune acquisition.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Le consommateur conserve sa cartographie et ses effets matériels.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Pas de recalcul.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de registre.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Aucun état stocké.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Aucune notification.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucune invalidation.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Accès direct au span RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Ce helper ne remplace pas un registre à effets de bord.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Octet address XOR1 sur hôte LE ; mot natif16 ; long permuté par16bits sur hôte LE. Pas de masque de machine ajouté.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Une lecture/écriture contiguë de taille exacte.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Pas de boucle par octet ajoutée.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucune copie de buffer.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Permutation dépend du boutisme hôte, conforme aux buffers préparés par SaturnMemoryImage.WordSwapped.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Aucune allocation gérée dans ces méthodes.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Buffer de l’appelant utilisé.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Écriture directe à destination.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Aucune reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Aucun stockage.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Aucune invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Aucune éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Pas d’index de cache.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Débordement de span rejeté, pas tronqué.
- **Les données consommées sont-elles retirées exactement une fois ?** : Pas de consommation destructive.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Buffer reste emprunté.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Aucun protocole de saturation.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : Aucun quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Méthodes sans état ; buffer appartient à l’appelant.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Aucun thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucun verrou ajouté.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Aucune ressource.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Propriétaire assure accès concurrents éventuels.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Adresse avant accès ; aucune autre dépendance.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de parallélisme ajouté.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Primitive BCL conservée, aucune nouvelle optimisation revendiquée.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Écriture immédiate.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Constantes remplacent seulement les valeurs1et16 ; aucun changement de bits.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Pas de helper dynarec déclaré ici.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet élargi.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Aucune continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun contexte choisi.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Aucun état à initialiser.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucun handle.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Pas de reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Aucune référence persistante.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Erreurs de bornes standard seulement.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucun retour zéro de remplacement.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun log.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Bornes vérifiées par span/BinaryPrimitives ; le masquage d’adresse reste au propriétaire.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Ne pas adapter ce service générique à un éventuel wrapping propre à une puce.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Type/namespace/méthodes inchangés ; consommateurs conservent leurs appels.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Ancien fichier racine retiré par déplacement.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : API publique inchangée.
- **La documentation décrit-elle le fonctionnement conservé ?** : Déplacement et constantes équivalentes ; aucune exécution/mesure.


## Fichier : `Contracts/Memory.Burst32.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : bloc de transfert de32octets.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Contrat commun de données, pas puce autonome.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Aucune politique machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Oui : SH4→ISh4MemoryMap→DreamcastMemoryMap→API Holly→module graphique interne.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : Utilisé par store queues, DMA graphique et interfaces Holly.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de buffer concurrent.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Champ _byte requis par InlineArray, pas un champ mort.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Usage réel en transferts32octets.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Memory.Burst32 décrit la taille fixe.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Une seule responsabilité de données.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Pas de découpage supplémentaire.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Type public commun, champ privé.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Déplacé dans Contracts.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Taille isolée dans ChipMemoryConstants.BurstBytes.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : SH4 et Holly échangent le contrat via routes machine.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Pas de wrapper d’exécution dans ce type.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucun appel entre puces dans la structure.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Les transferts utilisent le même type.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Aucun callback dans le contrat.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Structure InlineArray de byte, taille32.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Aucune méthode relais.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Aucun traitement à fusionner.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Aucun traitement ici.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : sizeof du contrat utilisable par consommateurs.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Pas de recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : InlineArray fixe le nombre d’éléments ; bornes de pointeur relèvent des consommateurs unsafe.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Unité de transfert choisie par ses utilisateurs.
- **Cette granularité est-elle nécessaire ?** : Oui : correspond aux bursts/store queues existants.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Permet transfert d’un bloc complet.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Pas de ressource acquise.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Ordonnancement et effets restent aux puces/machine.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Taille compile-time.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de registre.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Pas d’état dérivé.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Aucune notification.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucune invalidation.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Contrat de données contiguës, pas route de RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Effets de registres chez consommateurs.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : 32octets, pas dépendance à la taille de pointeur hôte.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune conversion.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : Type utilisé pour copies natives groupées.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Type valeur, copie explicite lorsqu’un consommateur la demande.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Aucune allocation de tas imposée par le type.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Peut résider dans span, pile ou buffer existant.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Données écrites directement dans le bloc.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Aucune reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Aucun stockage caché.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Aucune invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** : Aucune éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** : Pas d’index de cache.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** : Ne représente pas une FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** : Saturation chez propriétaire, pas dans le contrat.
- **Les données consommées sont-elles retirées exactement une fois ?** : Aucune consommation propre.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** : Bloc reste sous responsabilité de son propriétaire.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** : Aucune reprise propre.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** : Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** : Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** : Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : 32octets n’est pas un quantum temporel.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : État appartient au buffer consommateur.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Aucun thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucune synchronisation ajoutée.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Aucun handle.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Propriétaire assure publication du transfert.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Aucun calcul dépendant.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de parallélisme ajouté.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Bloc peut être copié par primitives existantes, pas de nouveau SIMD.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Aucune publication propre.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Aucune modification de bits.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Aucun helper dynarec.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet élargi.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Aucune continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun contexte choisi.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Type valeur sans cycle de vie propriétaire.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucun handle.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Pas de reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Aucune référence gérée contenue dans le bloc.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Aucune exception dans le type.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucune erreur avalée.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun log.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Validation de longueur par consommateurs ; pas de garde inutile ajoutée au contrat.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Structure fixe seulement.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : Namespace/type/attribut inchangés, interfaces et routes conservent leurs appels.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Ancien fichier racine retiré par déplacement.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : API publique inchangée.
- **La documentation décrit-elle le fonctionnement conservé ?** : Corps déplacé à l’identique ; aucune exécution/mesure.


## Fichier : `Constants/Memory.Constants.cs`

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** : Oui : constantes de taille et permutation de la mémoire commune.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** : Service commun, sans puce.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** : Non.
- **Respecte-t-il les API publiques et le sens des dépendances ?** : Oui : valeurs partagées internes, pas dépendance vers Emulation.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** : BurstBytes utilisé par InlineArray ; WordBits et masque par accès word-swapped.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** : Pas de table concurrente.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** : Trois constantes toutes consommées.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** : Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** : Oui : Memory.Constants.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** : Oui : tailles et masque du composant.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** : Petit fichier de constantes, aucun découpage supplémentaire.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** : Classe internal, même namespace Common.Memory.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** : Oui : Constants.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** : Toutes les valeurs sont isolées ici ;16et1dérivés de sizeof(ushort).
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** : Aucun texte.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** : Attribut MemoryBurst32 et MemoryAccess.WordSwapped consomment les valeurs.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** : Pas de wrapper.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** : Aucun reroutage.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** : Sources uniques pour ces valeurs.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** : Aucun callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** : Constantes compile-time positives.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** : Aucune méthode relais.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** : Aucun traitement à fusionner.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** : Aucun traitement.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** : Valeurs directement intégrées aux consommateurs.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** : Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** : Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** : Pas de recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** : Burst32, mot16bits, masque1 constants.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** : Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** : Compile-time, pas calcul par accès.
- **Cette granularité est-elle nécessaire ?** : Oui.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** : Aucune préparation runtime.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** : Aucune ressource.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** : Aucun temps matériel défini.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** : Pas de recalcul.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** : Pas de registre.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** : Pas d’état mutable.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** : Aucune notification.
- **Les états dérivés sont-ils invalidés précisément ?** : Aucune invalidation.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** : Aucun accès RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** : Aucun registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** : Valeurs décrivent taille/rotation, pas cartographie de machine.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** : Aucune conversion ici.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** : BurstBytes décrit l’unité de bloc existante.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** : Aucune copie.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** : Aucune conversion.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** : Aucune allocation.
- **Les capacités et buffers sont-ils réutilisés correctement ?** : Pas de tampon.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** : Aucun résultat binaire.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** : Pas de clé.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** : Aucune reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** : Aucun stockage mutable.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** : Aucune invalidation.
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
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** : Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** : Aucun événement.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** : 32octets n’est pas une durée.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** : Pas d’état mutable.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** : Pas de thread.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** : Aucune synchronisation.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** : Aucune ressource.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** : Lecture partagée sans mutation.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** : Aucune dépendance de calcul runtime.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** : Pas de travail à paralléliser.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** : Pas de SIMD à ajouter.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** : Aucune publication.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** : Valeurs16et1équivalentes aux anciens littéraux.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** : Aucun helper dynarec.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** : Aucun effet élargi.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** : Aucune continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** : Aucun contexte choisi.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** : Aucun repli.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** : Aucun reset.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** : Aucun handle.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** : Aucun cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** : Pas de reset machine.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** : Aucune référence détenue.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** : Aucune exception.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** : Aucune erreur avalée.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** : Aucun log.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** : Valeurs contrôlées par leurs expressions constantes.
- **Les validations nécessaires sont-elles placées au bon niveau ?** : Pas de validateur supplémentaire.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** : InlineArray et helpers word-swapped référencent ces constantes.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** : Pas de doublon créé.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** : Classe interne non exposée aux machines.
- **La documentation décrit-elle le fonctionnement conservé ?** : Trois usages vérifiés ; aucune exécution/mesure.


## Comparaison des chemins directs et des primitives communes

- [x] Compléter `docs/project/chips/Common/Memory.md` avec les consommateurs, les alternatives et les limites de chaque primitive conservée.

**Bloc 2 — Le fichier et ses méthodes sont-ils effectivement utilisés ?** `MemoryAccess` est appelé notamment par VDP1/VDP2 et le renderer Saturn. `BytePageMap` est utilisé par MCE, SmsCartridge et les boards Sega (Master System, Mega Drive, Mega CD, etc.). `MemoryBurst32` intervient dans les contrats de transfert SH-4/Holly et les raccordements Dreamcast. `ArrayPointer` fournit des vues utilisées par plusieurs familles de composants ; aucun buffer n’est copié par sa construction.

**Bloc 4 — Plusieurs chemins réalisent-ils la même opération différemment ?** SH-4 (`Sh4.Cache.cs`) et AICA DSP (`Aica.Dsp.Compilation.Memory.cs`) utilisent directement BinaryPrimitives en petit-boutiste. VDP1/VDP2 ont des mémoires grand-boutistes ou word-swapped. Ce ne sont pas des remplacements équivalents : conserver le format de stockage et les effets propres au propriétaire. Les helpers grand-boutistes ne réduisent pas le nombre de lectures par rapport à BinaryPrimitives écrit directement ; aucun gain de vitesse dû à leur emplacement Common n’est établi.

**Bloc 9 — La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Les helpers MemoryAccess lisent/écrivent le Span reçu, sans dispatch par objet de registre, callback ou recherche de mapping supplémentaire. BytePageMap retourne une vue du tableau partagé ; son callback est réservé au remplacement d’une fenêtre différente. Les boards transmettent NativeZ80MappingChanged, qui incrémente leur version de mapping. Ne pas supprimer cette notification en la confondant avec un coût par octet.

**Bloc 10 — Existe-t-il des copies de buffers ou d’état évitables ?** ArrayPointer conserve une vue ; MemoryBurst32 est un InlineArray de 32 octets utilisé par valeur ou pointeur. Le remplacer par un tableau alloué modifierait la représentation des contrats et ajouterait une allocation. BytePageMap partage intentionnellement les Memory<byte>[] de son appelant. Aucun clone n’est ajouté.

**Décision et limites.** Conserver les primitives de vues et les contrats de transfert pour leurs usages constatés. Les helpers MemoryAccess apportent une convention d’accès partagée, sans avantage temporel démontré sur l’appel direct équivalent. Aucune autre puce n’est forcée à les utiliser ; aucun gain universel ni classement de vitesse sans mesure n’est revendiqué. Aucun test, build ou benchmark exécuté.
