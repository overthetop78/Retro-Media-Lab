# Directive de nettoyage de fichier

**Très Important**: le code des fichiers , des routes et des fichiers rattachés ne doivent pas etre considéré comme juste ou fonctionnel. Il ne faut donc jamais adapter le fichier à traiter pour qu'il soit fonctionnel avec les autres fichiers attachés mais considérer que les fichiers attachés sont eux aussi à vérifier et à corriger. Il est donc possible que le fichier à traiter soit fonctionnel mais que les fichiers attachés ne le soient pas, ou inversement, ou les deux. 

Pour chaque fichier, documenter dans un rapport unique en markdown les questions posées ci-dessous, les défauts trouvés et les corrections appliquées. Le rapport doit être lisible et compréhensible par un développeur qui n’a pas participé à la vérification. Il doit permettre de comprendre rapidement les problèmes rencontrés et les solutions apportées. Il n'est pas utilise de répondre aux questions qui ne sont pas pertinentes pour le fichier traité. Si le fichier est correct et ne nécessite aucune correction, ou que le fichier est supprimé, ne pas faire toutes les questions, s'arreter directement en notant que le fichier est correct ou supprimé. (ainsi que les fichiers attachés).

**Pour chaque défaut trouvé** donc à chaque question ou tu trouves un défaut, appliquer directement la correction au fichier et aux appels concernés. Découper et ranger les fichiers pour faciliter leur lecture et leur maintenance : constantes dans les fichiers de constantes, enums dans leurs fichiers dédiés, contrats et services à leur place. Fusionner les méthodes presque identiques dont les différences peuvent être exprimées par quelques paramètres, afin d’alléger le code et d’éviter les traitements redondants, sans dégrader la vitesse d'exécution.

# Vérification des fichiers

Pour chaque fichier, la vérification doit couvrir **le fichier, ses appelants et les méthodes réellement traversées**, jusqu’aux puces ou services concernés.

1. **Responsabilité et emplacement**
   - Le fichier représente-t-il une responsabilité clairement définie ?
   - Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?
   - Contient-il des comportements propres à d’autres machines qui devraient être séparés ?
   - Respecte-t-il les API publiques et le sens des dépendances ?

2. **Utilité réelle**
   - Le fichier et ses méthodes sont-ils effectivement utilisés ?
   - Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?
   - Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?
   - Les variantes et conditions de compilation ont-elles encore un consommateur ?

3. **Découpage et nommage** **[IMPERATIF]** 
   - Le nom décrit-il précisément le contenu ?
   - Les méthodes regroupées travaillent-elles sur la même responsabilité ?
   - Certains fichiers fragmentent-ils artificiellement une seule opération ?
   - Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?
   - Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?
   - Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?
   - Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?

4. **Parcours complet des appels**
   - Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?
   - Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?
   - Une opération est-elle envoyée au mauvais composant, puis reroutée ?
   - Plusieurs chemins réalisent-ils la même opération différemment ?
   - Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?

5. **Méthodes et traitements**
   - Les préconditions et effets sont-ils clairement identifiables ?
   - Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?
   - Peut-on fusionner un enchaînement toujours exécuté ensemble ?
   - À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?
   - Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?

6. **Boucles et progression**
   - Chaque boucle produit-elle une progression utile ?
   - Recommence-t-elle un parcours déjà effectué ?
   - Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?
   - Les bornes, sorties, reprises et compteurs sont-ils corrects ?
   - Une liste est-elle reparcourue pour retrouver une information déjà disponible ?

7. **Fréquence et regroupement du travail**
   - Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?
   - Cette granularité est-elle nécessaire ?
   - Peut-on préparer une fois puis traiter plusieurs éléments ?
   - Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?
   - Les frontières de lot préservent-elles les interactions matérielles attendues ?

8. **Calculs et états redondants**
   - Recalcule-t-on une valeur dont les entrées n’ont pas changé ?
   - Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?
   - Maintient-on plusieurs copies d’une information sans nécessité ?
   - Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?
   - Les états dérivés sont-ils invalidés précisément ?

9. **Accès mémoire et bus**
   - La RAM ordinaire emprunte-t-elle un chemin direct approprié ?
   - Les accès aux registres matériels conservent-ils leurs effets ?
   - Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?
   - Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?
   - Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?

10. **Copies, conversions et allocations**
    - Existe-t-il des copies de buffers ou d’état évitables ?
    - Les conversions de types, formats ou boutismes sont-elles répétées ?
    - Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?
    - Les capacités et buffers sont-ils réutilisés correctement ?
    - Un résultat peut-il être écrit directement dans sa destination finale ?

11. **Caches et réutilisation**
    - Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?
    - Recherche-t-on les données ou traductions existantes avant de les reconstruire ?
    - Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?
    - Les invalidations sont-elles trop larges ou trop fréquentes ?
    - Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?
    - Les index correspondent-ils aux éléments réellement disponibles ?

12. **Files, FIFO et saturation**
    - Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?
    - Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?
    - Les données consommées sont-elles retirées exactement une fois ?
    - Les données en attente conservent-elles leur ordre et leur durée de vie ?
    - Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?

13. **Temps émulé et ordonnancement**
    - Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?
    - Les reliquats et dépassements sont-ils conservés correctement ?
    - Recalcule-t-on inutilement les prochaines échéances ?
    - Des barrières logicielles imposent-elles des sorties ou attentes évitables ?
    - Les événements sont-ils délivrés au bon moment et dans le bon ordre ?
    - La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?

14. **Synchronisation et propriété**
    - Chaque état mutable appartient-il à la bonne instance ?
    - Les puces restent-elles sur le thread machine dans le mode retenu ?
    - Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?
    - Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?
    - Les échanges entre threads ont-ils une publication et une consommation clairement définies ?

15. **Dépendances et possibilités de traitement groupé**
    - Quelles opérations dépendent réellement du résultat précédent ?
    - Quelles opérations indépendantes sont inutilement sérialisées ?
    - Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?
    - Peut-on différer une publication jusqu’à sa consommation effective ?
    - Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?

16. **Contrats des helpers et du dynarec**
    - Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?
    - Des effets trop larges détruisent-ils inutilement les valeurs conservées ?
    - Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?
    - Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?
    - Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?

17. **Cycle de vie et ressources**
    - Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?
    - Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?
    - Des caches sont-ils vidés alors que leur contenu reste valide ?
    - Un reset partiel détruit-il inutilement des ressources coûteuses ?
    - Une ancienne référence peut-elle survivre à une reconfiguration ?

18. **Erreurs et diagnostics**
    - Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?
    - Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?
    - Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?
    - Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?
    - Les validations nécessaires sont-elles placées au bon niveau ?

19. **Cohérence après réorganisation**
    - Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?
    - Les anciens chemins et doublons sont-ils effectivement retirés ?
    - Les contrats publics restent-ils cohérents et limités au nécessaire ?
    - La documentation décrit-elle le fonctionnement conservé ?

