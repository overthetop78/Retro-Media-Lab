# Common / Checksums

**État courant : noyau Common supprimé à la demande utilisateur ; calculs privés chez AIC010, ACB4000 et RTL8139. Les sections antérieures conservent la trace de l’examen avant retrait.**

Revue statique des sources courantes après le commit de worktree `2b2cb4b93e`. Aucun build, test ou benchmark exécuté. Aucun gain de performance revendiqué.

## Corrections et limites

- Trois constantes privées séparées du traitement ; classe/namespace et API conservés.
- FillTable : exception de taille corrigée pour transmettre table comme nom de paramètre, avec message standard .NET.
- AdvanceByte conservé. FillTable utilise désormais les entrées déjà calculées et ne contient plus de boucle interne. Tables détenues par les appelants, aucun cache global ajouté.
- Routes examinées : AIC010/Modules/Ecc (table par polynôme) et AcornEmu/ACB4000/Codecs/Acb4000.ErrorCheck.cs (table par défaut et variante directe).
- Les tests existants AIC010/ACB4000 n’ont pas été exécutés ; aucune validation fonctionnelle ou de performance nouvelle.

## Ordre de travail

- [x] Examiner chaque source et ses routes ; répondre aux19blocs/96questions.
  - [x] Vérifier et corriger `Constants/Crc32.Msb.Constants.cs`.
  - [x] Vérifier et corriger `Services/Crc32.Msb.cs`.

## Fichier : Constants/Crc32.Msb.Constants.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : largeur et positions de bits du calcul MSB32.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Service commun logiciel.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucune valeur de machine ni polynôme imposé.
- **Respecte-t-il les API publiques et le sens des dépendances ?** Constantes privées de la classe propriétaire.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Trois constantes consommées par FillTable et AdvanceByte.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Déclarations déplacées, pas dupliquées.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** BitsPerByte8,HighByteShift24,HighBit0x80000000 tous utilisés.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : constantes de Crc32Msb.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Largeur d’octet, position haute et bit de test liés au même calcul.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Pas de fichier par constante.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Classe partielle publique pour rejoindre le service ; membres privés.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Common/Checksums/Constants.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Valeurs8/24/0x80000000 isolées ici.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Référencées par les trois méthodes du service.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Aucun appel.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Aucun routage.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** Une déclaration par constante.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Valeurs compile-time seulement.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Aucune méthode.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Aucun enchaînement local.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Aucun traitement fréquent.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Aucun calcul runtime.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** Aucun parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Aucune recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Valeurs inchangées de largeur32 et octet8.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Utilisation compilée dans les expressions.
- **Cette granularité est-elle nécessaire ?** Aucune granularité runtime propre.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Aucun lot.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Pas d’initialisation dynamique.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Aucun effet temporel.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Constantes de compilation.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Aucune relecture.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** Aucune copie d’état.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Aucune notification.
- **Les états dérivés sont-ils invalidés précisément ?** Aucun cache.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Aucun accès RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** Aucun registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Valeurs représentent largeur/position du calcul, pas adresses mémoire.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Aucune conversion ajoutée.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Aucun transfert.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Aucune copie.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Types int/uint conservés.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation.
- **Les capacités et buffers sont-ils réutilisés correctement ?** Aucun buffer.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** Valeurs substituées par le compilateur.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Aucun stockage mutable.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Aucune éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** BitsPerByte définit domaine256.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de file.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.
- **Les données consommées sont-elles retirées exactement une fois ?** Pas de consommation.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pas de données en attente.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas d’attente.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle.
- **Les reliquats et dépassements sont-ils conservés correctement ?** Aucun reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune barrière.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Aucun événement.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Constantes immuables, aucun état partagé mutable.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Aucun échange interthread.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Aucune opération runtime.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de travail parallèle.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de vectorisation.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** Pas de publication.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Noms/types/valeurs strictement conservés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Aucun helper.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun effet.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Aucune continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Aucun contexte.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Pas d’initialisation runtime.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource détenue.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Aucun cache.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune référence.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Aucune exception.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucune erreur traitée.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Aucun contrôle.
- **Les validations nécessaires sont-elles placées au bon niveau ?** Valeurs du même algorithme, pas de configuration externe.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Même classe/namespace ; trois références de noms résolues dans partial.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Anciennes déclarations du service retirées.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Constantes restent privées.
- **La documentation décrit-elle le fonctionnement conservé ?** Déplacement seul documenté, aucune mesure ni test exécuté.


## Fichier : Services/Crc32.Msb.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Oui : construire une table de résidus et avancer un contrôle MSB par octet.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Service commun logiciel, aucune puce physique inventée.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucun comportement propre à une machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** Chips indépendant ; seuls tableaux et entiers sont utilisés.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** AIC010 appelle FillTable/AdvanceByte table ; AcornEmu ACB4000 utilise table et variante polynôme.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Deux variantes utiles : table réutilisée et calcul direct pour polynôme variable, pas de duplication abandonnée.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Tous les paramètres utilisés ; trois constantes déplacées dans Constants.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune compilation conditionnelle.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Oui : Crc32Msb précise largeur et ordre des bits.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Construction de table et avance portent sur le même contrôle.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Un seul service ; constantes séparées, pas de découpage par méthode.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Même namespace et classe publique statique ; constantes restent privées via partial.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Déplacé dans Common/Checksums/Services.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Trois constantes de largeur/position/bit sont dans Constants.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** ArgumentException standard avec paramName table remplace message littéral table ; aucun texte utilisateur ajouté.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** FillTable à création/changement de polynôme ; AdvanceByte par octet du champ dans AIC010 et ACB4000.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Appels statiques directs, aucun wrapper ajouté.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Aucun reroutage machine depuis le service.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** Même helper générique pour les deux consommateurs, polynôme fourni par propriétaire.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** FillTable exige tableau non nul de256entrées ; AdvanceByte table suppose cette table préparée.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Méthodes calculent effectivement les résidus.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Calcul direct utile au polynôme occasionnel, pas fusionné dans le chemin table.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Construction isolée du traitement fréquent par octet.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Résidu retourné directement au consommateur.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** FillTable initialise l’entrée0 puis calcule255entrées depuis les précédentes ; la variante AdvanceByte sans table conserve8itérations par octet.
- **Recommence-t-elle un parcours déjà effectué ?** Pas de reconstruction par octet chez AIC010 : EnsureByteTable conserve table et polynôme.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** La boucle interne de FillTable a été retirée ; chaque entrée dépend de celle d’indice divisé par2, déjà disponible.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Index table cast byte, domaine0..255 ; FillTable garantit longueur256.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Aucune liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Table construite à initialisation ou changement de polynôme ; avance par octet.
- **Cette granularité est-elle nécessaire ?** Granularité conforme aux consommateurs série de champs.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Les consommateurs parcourent déjà leurs spans ; pas d’API de lot ajoutée sans besoin.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Table réutilisée pendant tout le champ.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Ordre d’octets et résidu conservés.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Table évite les8étapes de la variante directe pour usage répété.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de lecture répétée de configuration dans le helper.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** Résidu porté par appelant, table seule dérivée du polynôme.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** AIC010 recalcule seulement si _byteTableValid faux ou polynôme changé ; ACB4000 table statique du polynôme par défaut.
- **Les états dérivés sont-ils invalidés précisément ?** Invalidation appartient au propriétaire, pas de cache global dans Common.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas d’accès RAM invité.
- **Les accès aux registres matériels conservent-ils leurs effets ?** Aucun registre touché par Common ; AIC010 met ensuite à jour son syndrome.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Table256uint et index byte ; décalages sur32bits, ordre MSB, aucune réflexion ni XOR final ajouté.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Lecture d’une entrée table par octet.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de copie ni transfert de média dans Common.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** FillTable écrit dans le tableau fourni ; aucune copie.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Conversions byte/uint nécessaires aux index/décalages.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de tableau/delegate dans ce service.
- **Les capacités et buffers sont-ils réutilisés correctement ?** Tables allouées et possédées par les consommateurs, réutilisées.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** Résultat table écrit directement, résidu retourné directement.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Clé de table = polynôme chez AIC010 ; ACB4000 table du polynôme par défaut.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** EnsureByteTable évite reconstruction si même polynôme ; variante ACB directe pour autre polynôme.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de cache partagé caché dans Common.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** AIC010 invalide au changement de taps ; mécanisme existant conservé.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Aucune éviction logicielle.
- **Les index correspondent-ils aux éléments réellement disponibles ?** Index dérivé d’un byte, table de256entrées.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de file.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.
- **Les données consommées sont-elles retirées exactement une fois ?** Chaque AdvanceByte traite un octet, pas de consommation cachée.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** L’appelant conserve l’ordre et la durée de vie du tableau.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Aucune attente ni annulation propre.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle émulé débité par Common.
- **Les reliquats et dépassements sont-ils conservés correctement ?** Résidu détenu par appelant, aucun temps stocké.
- **Recalcule-t-on inutilement les prochaines échéances ?** Aucune échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune barrière.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Appelant détermine ordre des octets/effets matériels.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Taille de table n’est pas quantum d’exécution.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Aucun état mutable global ; tableau fourni appartient au consommateur.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread créé ni sélectionné.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource externe acquise.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Le propriétaire doit éviter de remplir une table pendant lecture ; aucune publication interthread ajoutée.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Résidu suivant dépend de l’octet et résidu précédents.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** La construction réutilise les entrées précédentes :255mises à jour dépendantes, sans parallélisme ni synchronisation ajoutés.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Aucune optimisation SIMD ajoutée.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** Résidu requis immédiatement par le consommateur.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Corps de calcul conservés textuellement ; mêmes types et décalages, aucun gain revendiqué.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** FillTable écrit le tableau ; AdvanceByte le lit ou utilise polynôme, sans effet caché.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun état invité invalidé.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Aucune continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Aucun changement de contexte dans Common.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Ce calcul fixe n’utilise pas dynarec.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Pas de cycle de vie propre ; table préparée par propriétaire.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle/session possédé.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Common ne vide aucun cache.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de réallocation au reset de Common, qui n’existe pas.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune référence conservée par le service.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Exceptions uniquement pour table nulle ou taille invalide à préparation.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas d’erreur avalée ni fallback silencieux dans Common.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Pas de contrôle coûteux ajouté par octet ; tables des deux consommateurs correctement dimensionnées.
- **Les validations nécessaires sont-elles placées au bon niveau ?** Dimension validée à construction ; choix polynôme et programmation matérielle chez propriétaire.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Même namespace/type/signatures, appels AIC010/ACB4000 inchangés.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Ancien fichier racine remplacé par Services et Constants.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Pas de constante exposée ni nouvelle API.
- **La documentation décrit-elle le fonctionnement conservé ?** Rapport décrit comportement conservé, exception corrigée et limites ; tests existants des consommateurs identifiés, aucun exécuté.

## Réexamen demandé : intérêt du service commun

- [x] Examiner Crc32.Msb.cs, ses constantes et les consommateurs AIC010/ACB4000 ; consigner le travail évité et la décision.

**Bloc2 — Le fichier et ses méthodes sont-ils effectivement utilisés ?** Oui : AIC010.Ecc.cs appelle AdvanceByte avec sa table ; ACB4000.ErrorCheck.cs utilise les variantes table et polynôme.

**Bloc7 — Peut-on préparer une fois puis traiter plusieurs éléments ?** Oui : AIC010.EnsureByteTable conserve une table256entrées et ne la reconstruit que si Polynomial change. La variante par table remplace les8itérations bit à bit de la variante sans table par un index et des opérations entières. Le coût de préparation reste hors du traitement de chaque octet tant que le polynôme reste stable.

**Bloc4 — Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Le chemin commun est une méthode statique sur des entiers et un tableau fourni par son propriétaire ; aucun objet de registre, delegate, verrou ou copie de tampon ajouté. Le code cible pourrait reproduire cette même expression, sans travail algorithmique de moins établi par cet examen. Aucune affirmation d’inlining ou de gain temporel mesuré.

Décision : conserver ce noyau commun ; le polynôme, l’état de syndrome et la durée de vie du cache restent chez leurs consommateurs. Bénéfice algorithmique du chemin tabulé identifié ; aucun test, benchmark ou build exécuté lors de ce réexamen. Les autres dossiers Common restent à examiner selon la demande.

## Reprise complète demandée : préparation de table

- [x] Modifier Services/Crc32.Msb.cs : construire chaque entrée à partir de celle d’indice divisé par2, au lieu de huit étapes indépendantes par entrée.
- [x] Consigner la justification algébrique, le travail retiré et les limites sans test.

**Bloc6 — Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Ancienne préparation :256entrées multipliées par8étapes de division. Nouvelle préparation : initialisation de l’entrée0 puis255mises à jour depuis une entrée antérieure. La boucle interne est supprimée ; aucun changement du stockage256uint ni d’AdvanceByte.

Justification : F(v) est le résultat de huit étapes MSB depuis v décalé de24bits. Pour v pair dans un octet, F(2n) est une étape appliquée à F(n) ; la linéarité donne F(2n+1)=F(2n) XOR F(1), et F(1)=polynomial. L’indice n=v>>1 est toujours inférieur à v ; son entrée est déjà calculée. L’entrée0 est explicitement réinitialisée, donc le contenu antérieur du tableau ne participe pas au résultat. Le polynôme reste fourni par le consommateur.

Bénéfice logique : suppression des2048itérations internes de l’ancienne préparation au profit de255mises à jour indexées. Ce n’est pas un facteur de vitesse chronométré ; le coût des nouvelles lectures de table et des opérations entières n’est pas mesuré. Aucun test, build ou benchmark exécuté.

## Doublon de préparation RTL8139 identifié

- [x] Créer Network/Realtek/RTL8139/Constants/Rtl8139.Crc.Constants.cs : longueur de table et polynôme réseau existants.
- [x] Modifier Rtl8139.Crc.Functions.cs : utiliser FillTable dans CreateNetCrc32Table ; conserver NetCrc32 par paquet inchangé.

RTL8139 utilisait la même construction MSB de256entrées par8étapes avec le polynôme réseau. Il utilise maintenant la préparation commune réduite ; l’inversion des bits et la mise à jour par paquet restent strictement inchangées. Le tableau est toujours détenu par RTL8139 et créé une fois dans son champ statique. Aucun callback, copie de paquet ou appel supplémentaire dans sa boucle par octet.

Les consommateurs actuels du noyau sont AIC010, ACB4000 et RTL8139. Son intérêt algorithmique est la préparation tabulée et la réutilisation de cette préparation ; son emplacement commun ne rend pas à lui seul un appel plus rapide que la même expression locale. Aucun test/build/benchmark exécuté.

## Vérification finale du code courant Checksums

- [x] Vérifier les bornes de FillTable et la réutilisation des tables dans les trois consommateurs actuels.

FillTable refuse null et toute longueur différente de256 avant la première écriture. L’entrée0 est initialisée ; pour chaque indice1..255, l’indice lu value>>1 est dans0..127 et inférieur à value : aucune ancienne valeur du tableau n’est utilisée. Toutes les valeurs de polynôme restent acceptées, y compris0 ; les opérations sur uint conservent leur troncature32bits. AdvanceByte par table garde un index byte borné à0..255 ; il exige la table préparée de son propriétaire. Les trois constantes privées sont utilisées et ne décrivent aucune puce.

AIC010 emploie le chemin tabulé uniquement pour le mode32bits compatible ; Clear, DisableFeedback et les autres longueurs gardent leur chemin bit à bit. Sa table est reconstruite seulement si nécessaire. ACB4000 conserve une table statique pour son polynôme habituel et la variante directe pour un autre polynôme. RTL8139 conserve sa table statique et son inversion des bits par paquet ; seule la construction dupliquée a été remplacée.

Conclusion statique sur ces deux fichiers et leurs routes identifiées : noyau générique conservé, construction redondante optimisée, préparation RTL8139 dupliquée retirée. Le gain logique concerne le travail de préparation et le chemin tabulé ; aucun gain global Acorn ni FPS revendiqué. Aucun test/build exécuté. La vérification des autres dossiers Common reste à faire dans l’ordre ; ils ne sont pas déclarés terminés par cette conclusion.

## Comparaison des non-consommateurs demandée

- [x] Examiner Wd177x.Crc.cs, Intel8271.ErrorCode.Crc.Functions.cs et Lc8951.Edc.Tables.cs ; comparer leur contrat à Crc32Msb.

| Composant | Traitement observé | Motif de non-utilisation de Crc32Msb | Comparaison du travail |
|---|---|---|---|
| WD177x | CRC16 MSB, polynôme fixe0x1021 ; Add utilise un repliement arithmétique | Largeur16bits et polynôme fixe, pas le contrat32bits | Add ne boucle pas par bit et ne consulte pas de table ; pas de conclusion de vitesse contre un autre format |
| Intel8271 | CRC16 par table ushort[256] | Largeur16bits | Même principe de table précalculée, formule16bits distincte ; pas de motif pour imposer le noyau32bits |
| LC8951 EDC | Table uint construite par décalages à droite et bit faible | Orientation opposée au MSB commun | Table de même nombre d’entrées, autre récurrence ; remplacement direct incorrect |
| RTL8139 | Table CRC32 MSB avec polynôme réseau fixe ; bits des octets inversés dans la boucle réseau | Ancienne préparation dupliquée, pas de différence dans sa construction de table | Préparation dupliquée remplacée par FillTable ; boucle réseau maintenue sans appel supplémentaire |

Ces cas montrent pourquoi l’absence d’appel commun ne signifie pas automatiquement une mauvaise puce. Le chemin CRC16 spécialisé WD177x est déjà groupé par octet, mais ne calcule pas le même format. Aucune hiérarchie de vitesse entre formats différents n’est affirmée. Le noyau32bits commun ne reçoit aucun sélecteur de largeur/orientation qui ajouterait des branches à chaque octet pour absorber ces variantes. Aucun test/build/benchmark exécuté.

## Retrait demandé du noyau commun

- [x] Replacer les seules méthodes utilisées dans des helpers privés des propriétaires AIC010.Ecc.Byte.cs, Acb4000.ErrorCheck.cs et Rtl8139.Crc.Functions.cs ; retirer les imports communs dans leurs4fichiers consommateurs.
- [x] Supprimer les2fichiers Common/Checksums après recherche de références src/tests.

Décision finale remplaçant les décisions de conservation précédentes : noyau Common retiré. Algorithmes optimisés conservés dans les propriétaires sous types privés, seulement avec les méthodes utilisées. Aucun nouveau raccordement commun. Aucun test/build ni gain temporel affirmé.

### Rangement final des constantes locales

- [x] Déplacer les constantes des3helpers privés vers les fichiers Constants de leurs propriétaires, retirer la constante HighByteShift inutilisée dans le helper RTL8139.

- [x] Nettoyer les espaces de fin de ligne laissés dans `Aic010.Ecc.Byte.cs`, `Rtl8139.Crc.Functions.cs` et `Acb4000.ErrorCheck.cs` lors de la localisation du CRC ; aucun changement de calcul.
