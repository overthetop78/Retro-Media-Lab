# Audio / Common / Resampling

Nouvelle reprise intégrale demandée après correction du rangement. Aucun fichier racine C# ; ordre réel : Constants, Services, State, Tables. Les cinq sections sont reprises : données, contexte, service, tables et constantes sont rangés selon leur responsabilité. Les limites de la vérification statique restent indiquées dans chaque section.

Routes d’émulation limitées à SegaEmu et AcornEmu. Aucun build, test ou benchmark exécuté.

## Ordre de reprise

- [x] Reprendre Resampling et les routes décrites dans ce rapport.
  - [x] Constants.
    - [x] Vérifier `Constants/BandLimitedBuffer.Constants.cs`, ses constantes et leurs consommateurs et ses 96 questions ; actualiser ce rapport.
  - [x] Services.
    - [x] Extraire les champs privés vers `State/BandLimitedBuffer.State.cs`, corriger `Services/BandLimitedBuffer.cs` et reprendre ses 96 questions ainsi que ses routes.
  - [x] State.
    - [x] Reprendre `State/BandLimitedBuffer.Context.cs` et ses routes ; corriger source/rapport selon les défauts établis.
    - [x] Vérifier `State/BandLimitedBuffer.State.cs` et ses consommateurs ; écrire ses 96 réponses.
  - [x] Tables.
    - [x] Reprendre `Tables/BandLimitedBuffer.Tables.cs` et son consommateur ; actualiser les 96 réponses.

## 1. Constants/BandLimitedBuffer.Constants.cs

**Reprise du rangement vérifiée :** Déclarations regroupées ; DefaultRateFactor isole ensuite la même expression initiale, sans changer sa valeur.

### Bloc 1 — Responsabilité et emplacement

| Question | Réponse |
|---|---|
| **1.1 — Le fichier représente-t-il une responsabilité clairement définie ?** | Oui : paramètres fixes du filtre et du format de contexte. |
| **1.2 — Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** | Service audio commun, pas une machine. |
| **1.3 — Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** | Non. |
| **1.4 — Respecte-t-il les API publiques et le sens des dépendances ?** | Constantes privées du même type partiel ; aucune dépendance nouvelle. |

### Bloc 2 — Utilité réelle

| Question | Réponse |
|---|---|
| **2.1 — Le fichier et ses méthodes sont-ils effectivement utilisés ?** | Les constantes sont utilisées par le calcul, le buffer ou la sérialisation. |
| **2.2 — Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** | Les déclarations précédentes sont retirées des fichiers de traitement. |
| **2.3 — Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** | Aucune constante sans consommateur. |
| **2.4 — Les variantes et conditions de compilation ont-elles encore un consommateur ?** | Aucune compilation conditionnelle. |

### Bloc 3 — Découpage et nommage

| Question | Réponse |
|---|---|
| **3.1 — Le nom décrit-il précisément le contenu ?** | Oui : BandLimitedBuffer.Constants.cs. |
| **3.2 — Les méthodes regroupées travaillent-elles sur la même responsabilité ?** | Toutes décrivent les unités, dimensions ou identifiants fixes du rééchantillonneur. |
| **3.3 — Certains fichiers fragmentent-ils artificiellement une seule opération ?** | Un seul fichier de constantes, sans multiplier les classes porteuses. |
| **3.4 — Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** | Même namespace et même type partiel ; visibilité privée conservée. |
| **3.5 — Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** | Sous-dossier Constants, premier dossier de l’arborescence actuelle ; aucun fichier C# ne reste à la racine. |
| **3.6 — Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** | Oui : les déclarations sont ici, les coefficients sont dans Tables. |
| **3.7 — Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** | Aucun texte utilisateur ou diagnostic dans ce fichier. |

### Bloc 4 — Parcours complet des appels

| Question | Réponse |
|---|---|
| **4.1 — Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** | Les méthodes du type utilisent directement les constantes à la compilation. |
| **4.2 — Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** | Aucun wrapper ni conversion ajouté. |
| **4.3 — Une opération est-elle envoyée au mauvais composant, puis reroutée ?** | Aucun composant extérieur consulté. |
| **4.4 — Plusieurs chemins réalisent-ils la même opération différemment ?** | Le calcul et le contexte utilisent les mêmes déclarations. |
| **4.5 — Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** | Aucun callback. |

### Bloc 5 — Méthodes et traitements

| Question | Réponse |
|---|---|
| **5.1 — Les préconditions et effets sont-ils clairement identifiables ?** | Valeurs constantes, pas de précondition d’appel. |
| **5.2 — Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** | Aucune méthode. |
| **5.3 — Peut-on fusionner un enchaînement toujours exécuté ensemble ?** | Aucun enchaînement. |
| **5.4 — À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** | Aucune branche rare. |
| **5.5 — Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** | Aucun résultat de méthode ou recherche. |

### Bloc 6 — Boucles et progression

| Question | Réponse |
|---|---|
| **6.1 — Chaque boucle produit-elle une progression utile ?** | Aucune boucle dans ce fichier. |
| **6.2 — Recommence-t-elle un parcours déjà effectué ?** | Aucun parcours. |
| **6.3 — Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** | Aucune recherche. |
| **6.4 — Les bornes, sorties, reprises et compteurs sont-ils corrects ?** | BufferExtra conserve les 18 cases de marge ; TimeBits et DeltaBits gardent leurs valeurs 52 et 15. |
| **6.5 — Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** | Aucune liste. |

### Bloc 7 — Fréquence et regroupement du travail

| Question | Réponse |
|---|---|
| **7.1 — Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** | Constantes résolues dans les traitements consommateurs ; aucun appel supplémentaire. |
| **7.2 — Cette granularité est-elle nécessaire ?** | Pas de granularité d’exécution propre au fichier. |
| **7.3 — Peut-on préparer une fois puis traiter plusieurs éléments ?** | Les expressions constantes sont déjà évaluables à la compilation. |
| **7.4 — Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** | Aucune acquisition ou validation à déplacer. |
| **7.5 — Les frontières de lot préservent-elles les interactions matérielles attendues ?** | Aucun effet sur les frontières de lot. |

### Bloc 8 — Calculs et états redondants

| Question | Réponse |
|---|---|
| **8.1 — Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** | TimeUnit et DeltaUnit sont des expressions constantes, pas des recalculs par échantillon. |
| **8.2 — Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** | Aucun registre ou configuration. |
| **8.3 — Maintient-on plusieurs copies d’une information sans nécessité ?** | Une déclaration par constante ; les anciennes sont supprimées. |
| **8.4 — Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** | Aucune notification. |
| **8.5 — Les états dérivés sont-ils invalidés précisément ?** | Aucun état dérivé mutable. |

### Bloc 9 — Accès mémoire et bus

| Question | Réponse |
|---|---|
| **9.1 — La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** | Aucun accès RAM. |
| **9.2 — Les accès aux registres matériels conservent-ils leurs effets ?** | Aucun registre matériel. |
| **9.3 — Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** | ContextHeaderSize reste 32 ; les offsets du contexte ne changent pas. |
| **9.4 — Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** | Aucune lecture ou conversion introduite. |
| **9.5 — Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** | Aucun transfert. |

### Bloc 10 — Copies, conversions et allocations

| Question | Réponse |
|---|---|
| **10.1 — Existe-t-il des copies de buffers ou d’état évitables ?** | Aucune copie. |
| **10.2 — Les conversions de types, formats ou boutismes sont-elles répétées ?** | Aucune conversion exécutée par ce fichier. |
| **10.3 — Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** | Aucun objet, tableau ou delegate. |
| **10.4 — Les capacités et buffers sont-ils réutilisés correctement ?** | Aucun buffer possédé ici. |
| **10.5 — Un résultat peut-il être écrit directement dans sa destination finale ?** | Aucune donnée de sortie à produire. |

### Bloc 11 — Caches et réutilisation

| Question | Réponse |
|---|---|
| **11.1 — Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** | Aucun cache à clés. |
| **11.2 — Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** | Aucune reconstruction. |
| **11.3 — Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** | Constantes partagées immuables, sans copie d’état. |
| **11.4 — Les invalidations sont-elles trop larges ou trop fréquentes ?** | Aucune invalidation. |
| **11.5 — Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** | Aucune éviction. |
| **11.6 — Les index correspondent-ils aux éléments réellement disponibles ?** | Les consommations des constantes de dimension sont examinées dans les sections précédentes. |

### Bloc 12 — Files, FIFO et saturation

| Question | Réponse |
|---|---|
| **12.1 — Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** | Aucune FIFO. |
| **12.2 — Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** | Aucune saturation. |
| **12.3 — Les données consommées sont-elles retirées exactement une fois ?** | Aucune consommation. |
| **12.4 — Les données en attente conservent-elles leur ordre et leur durée de vie ?** | Aucune donnée en attente. |
| **12.5 — Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** | Aucune reprise ou attente. |

### Bloc 13 — Temps émulé et ordonnancement

| Question | Réponse |
|---|---|
| **13.1 — Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** | TimeBits et TimeUnit conservent l’unité de temps fixe ; aucun cycle débité. |
| **13.2 — Les reliquats et dépassements sont-ils conservés correctement ?** | Les reliquats restent gérés par _offset dans le traitement. |
| **13.3 — Recalcule-t-on inutilement les prochaines échéances ?** | Aucune échéance calculée ici. |
| **13.4 — Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** | Aucune barrière. |
| **13.5 — Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** | Aucun événement. |
| **13.6 — La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** | Aucun quantum imposé par le rangement. |

### Bloc 14 — Synchronisation et propriété

| Question | Réponse |
|---|---|
| **14.1 — Chaque état mutable appartient-il à la bonne instance ?** | Aucun état mutable. |
| **14.2 — Les puces restent-elles sur le thread machine dans le mode retenu ?** | Aucun thread choisi ou créé. |
| **14.3 — Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** | Aucun verrou. |
| **14.4 — Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** | Aucune ressource acquise. |
| **14.5 — Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** | Lecture de constantes uniquement. |

### Bloc 15 — Dépendances et possibilités de traitement groupé

| Question | Réponse |
|---|---|
| **15.1 — Quelles opérations dépendent réellement du résultat précédent ?** | TimeUnit dépend de TimeBits ; DeltaUnit dépend de DeltaBits. |
| **15.2 — Quelles opérations indépendantes sont inutilement sérialisées ?** | Aucune opération ordonnancée ici. |
| **15.3 — Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** | Aucun calcul SIMD à appliquer à des déclarations constantes. |
| **15.4 — Peut-on différer une publication jusqu’à sa consommation effective ?** | Aucune publication. |
| **15.5 — Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** | Types, noms, expressions et visibilité comparés à HEAD : inchangés. |

### Bloc 16 — Contrats des helpers et du dynarec

| Question | Réponse |
|---|---|
| **16.1 — Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** | Aucun helper dynarec. |
| **16.2 — Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** | Aucune déclaration d’effets IR. |
| **16.3 — Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** | Aucune continuation. |
| **16.4 — Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** | Aucun changement de contexte exécuté dans ce fichier. |
| **16.5 — Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** | Aucun repli interprété. |

### Bloc 17 — Cycle de vie et ressources

| Question | Réponse |
|---|---|
| **17.1 — Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** | Les constantes ne changent pas au reset ou à la restauration. |
| **17.2 — Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** | Aucune ressource à libérer. |
| **17.3 — Des caches sont-ils vidés alors que leur contenu reste valide ?** | Aucun cache vidé. |
| **17.4 — Un reset partiel détruit-il inutilement des ressources coûteuses ?** | Aucune allocation au reset. |
| **17.5 — Une ancienne référence peut-elle survivre à une reconfiguration ?** | Aucune référence de configuration. |

### Bloc 18 — Erreurs et diagnostics

| Question | Réponse |
|---|---|
| **18.1 — Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** | Aucune exception. |
| **18.2 — Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** | Aucun repli ou interception. |
| **18.3 — Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** | Aucun journal. |
| **18.4 — Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** | Aucun contrôle ajouté. |
| **18.5 — Les validations nécessaires sont-elles placées au bon niveau ?** | Les préconditions restent dans les méthodes propriétaires, pas dans les déclarations. |

### Bloc 19 — Cohérence après réorganisation

| Question | Réponse |
|---|---|
| **19.1 — Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** | Les consommateurs restent dans le même type ; aucun import ou accès public ajouté. |
| **19.2 — Les anciens chemins et doublons sont-ils effectivement retirés ?** | Déclarations retirées de Services/BandLimitedBuffer.cs et State/BandLimitedBuffer.Context.cs ; elles demeurent privées au même type. |
| **19.3 — Les contrats publics restent-ils cohérents et limités au nécessaire ?** | Aucune nouvelle API ; toutes les constantes restent privées. |
| **19.4 — La documentation décrit-elle le fonctionnement conservé ?** | Les 96 réponses et la comparaison de déclarations sont consignées ; aucun build, test ou benchmark exécuté. |

Rangement corrigé : Services pour le traitement, State pour le contexte, Tables pour les coefficients, Constants pour les constantes. Les parties du même type conservent le namespace propriétaire et leurs visibilités.
## 2. Services/BandLimitedBuffer.cs

**Reprise du rangement vérifiée :** préconditions numériques relues, constantes rangées dans Constants, calculs du filtre conservés. Dans la route SegaEmu, SoundUnit.SetOutputRate et les 16 boards publient leur cadence seulement après la réussite du paramétrage du buffer. GenesisPlusGXCS reste exclu.

**Évidence :** lecture des producteurs PSG, PWM, ADPCM, PCM, CD-DA et YX5200 ; clôture et consommation par SoundUnit. Aucun build, test ou benchmark exécuté. Les cas de préconditions ajoutés aux tests restent non exécutés.

### Bloc 1 — Responsabilité et emplacement

| Question | Réponse |
|---|---|
| **1.1 — Le fichier représente-t-il une responsabilité clairement définie ?** | Oui : opérations de configuration, accumulation et consommation du PCM ; les six champs privés sont maintenant dans State/BandLimitedBuffer.State.cs. |
| **1.2 — Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** | Service audio commun, indépendant des cartes et circuits concrets. |
| **1.3 — Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** | Non. |
| **1.4 — Respecte-t-il les API publiques et le sens des dépendances ?** | Oui : aucun appel vers une machine ; seules les données de sortie appartiennent à l’appelant. |

### Bloc 2 — Utilité réelle

| Question | Réponse |
|---|---|
| **2.1 — Le fichier et ses méthodes sont-ils effectivement utilisés ?** | SoundUnit, RF5C164, PSG, Sega3155641, PWM32X, CD-DA et YX5200 utilisent ce service. Les routes SegaEmu ont été examinées ; AcornEmu ne référence pas ce type. |
| **2.2 — Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** | GenesisPlusGXCS est hors périmètre et conserve son implémentation ; aucun doublon n’est supprimé dans cet émulateur. |
| **2.3 — Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** | Aucun champ inutile établi : intégrateurs, phase, facteur et buffers sont utilisés. |
| **2.4 — Les variantes et conditions de compilation ont-elles encore un consommateur ?** | Aucune branche de compilation dans ce fichier. |

### Bloc 3 — Découpage et nommage

| Question | Réponse |
|---|---|
| **3.1 — Le nom décrit-il précisément le contenu ?** | Oui : buffer de rééchantillonnage à bande limitée. |
| **3.2 — Les méthodes regroupées travaillent-elles sur la même responsabilité ?** | Les opérations du même buffer restent regroupées ; les données et le codec de contexte ont leurs fichiers State. |
| **3.3 — Certains fichiers fragmentent-ils artificiellement une seule opération ?** | ReadSamples transmet un cas public utile de MixSamples sans entrée additionnelle ; pas de second algorithme. |
| **3.4 — Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** | Oui : classe publique, champs privés, type commun accessible aux puces sans dépendance inverse. |
| **3.5 — Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** | Traitement dans Services, champs et contexte dans State, coefficients dans Tables, paramètres fixes dans Constants. |
| **3.6 — Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** | Constantes nommées dans Constants ; seules les opérations et préconditions restent dans le fichier de service. |
| **3.7 — Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** | Aucun libellé utilisateur ni log ajouté ; les nouvelles erreurs sont des ArgumentOutOfRangeException avec nom de paramètre invariant. |

### Bloc 4 — Parcours complet des appels

| Question | Réponse |
|---|---|
| **4.1 — Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** | Les producteurs ajoutent des deltas ; SoundUnit termine la production et consomme le lot. Les buffers additionnels sont fournis séparément par la board, sans accès à des types State privés. |
| **4.2 — Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** | SoundUnit prépare ses trois entrées possibles une fois au raccordement ; les callbacks avancent les producteurs additionnels avant MixSamples. Aucun nouveau wrapper ou détour de média ajouté. |
| **4.3 — Une opération est-elle envoyée au mauvais composant, puis reroutée ?** | Non : la machine assemble les sources et le service les mélange. |
| **4.4 — Plusieurs chemins réalisent-ils la même opération différemment ?** | ReadSamples et MixSamples utilisent le même intégrateur ; AddDelta et AddDeltaFast conservent leurs filtres distincts. Aucune mutualisation avec GenesisPlusGXCS. |
| **4.5 — Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** | Aucun callback dans le rééchantillonneur. |

### Bloc 5 — Méthodes et traitements

| Question | Réponse |
|---|---|
| **5.1 — Les préconditions et effets sont-ils clairement identifiables ?** | Défaut corrigé : SetRates refuse les fréquences nulles, négatives, non finies et les facteurs non représentables avant mutation. ClocksNeeded refuse les demandes négatives. |
| **5.2 — Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** | ReadSamples est la commodité sans mixage ; les autres méthodes ont des effets différents. |
| **5.3 — Peut-on fusionner un enchaînement toujours exécuté ensemble ?** | Clear doit rester distinct du changement de taux pour ne pas effacer arbitrairement l’audio en attente. |
| **5.4 — À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** | AddDeltaFast sépare déjà le filtrage rapide et AddDelta le filtre complet. |
| **5.5 — Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** | ClocksNeeded renvoie directement les cycles restant à produire ; MixSamples renvoie le nombre de frames consommées. |

### Bloc 6 — Boucles et progression

| Question | Réponse |
|---|---|
| **6.1 — Chaque boucle produit-elle une progression utile ?** | Oui : huit taps par delta ou count frames PCM, puis retrait du préfixe consommé. |
| **6.2 — Recommence-t-elle un parcours déjà effectué ?** | Le contrôle des disponibilités est effectué une fois avant le parcours des échantillons. |
| **6.3 — Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** | Les entrées de mixage sont additionnées pour chaque frame : chaque source contribue réellement. Pas de recherche de piste ou de registre. |
| **6.4 — Les bornes, sorties, reprises et compteurs sont-ils corrects ?** | Le filtre utilise 33 rangées de huit coefficients et une marge de 18 cases. Le format 52 bits fractionnaires impose une plage temporelle de moins de 4096 frames accumulées ; une capacité allouée plus grande ne supprime pas cette limite. Aucun support de lots arbitrairement grands n’est revendiqué. |
| **6.5 — Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** | La liste de mixage est déjà préparée par RebuildMixInputs et transmise comme Span. |

### Bloc 7 — Fréquence et regroupement du travail

| Question | Réponse |
|---|---|
| **7.1 — Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** | AddDelta/AddDeltaFast aux variations du signal ; lecture PCM par lot audio. |
| **7.2 — Cette granularité est-elle nécessaire ?** | Les contributions dépendent du temps de chaque variation ; la consommation est déjà groupée. |
| **7.3 — Peut-on préparer une fois puis traiter plusieurs éléments ?** | Les coefficients sont préparés statiquement et les buffers sont alloués au constructeur. |
| **7.4 — Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** | Oui : pas d’acquisition de handle ou validation de fréquence dans la boucle PCM. |
| **7.5 — Les frontières de lot préservent-elles les interactions matérielles attendues ?** | Le reliquat de temps est conservé après RemoveSamples ; les sources sont avancées jusqu’au même nombre de frames par SoundUnit. |

### Bloc 8 — Calculs et états redondants

| Question | Réponse |
|---|---|
| **8.1 — Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** | La conversion de fréquence reste dans SetRates, pas dans chaque tap. |
| **8.2 — Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** | Factor et offset sont lus pour calculer la position ; pas de nouveau cache de registre. |
| **8.3 — Maintient-on plusieurs copies d’une information sans nécessité ?** | Les deux buffers et les deux intégrateurs ont des fonctions distinctes ; aucune copie entre émulateurs n’est supprimée dans ce travail. |
| **8.4 — Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** | Les deltas nuls sont ignorés ; aucun événement de notification. |
| **8.5 — Les états dérivés sont-ils invalidés précisément ?** | La queue restante est déplacée puis la zone libérée est effacée ; aucun index de cache séparé. |

### Bloc 9 — Accès mémoire et bus

| Question | Réponse |
|---|---|
| **9.1 — La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** | Sans objet : aucune RAM ou traduction invitée. |
| **9.2 — Les accès aux registres matériels conservent-ils leurs effets ?** | Sans objet : aucun registre matériel. |
| **9.3 — Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** | Les opérations portent sur des indices de buffers locaux, pas des adresses de bus. |
| **9.4 — Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** | Aucune conversion de boutisme dans le parcours PCM ; sortie short directement dans la destination. |
| **9.5 — Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** | RemoveSamples utilise Span.CopyTo pour les préfixes recouvrants puis Clear sur la zone consommée. |

### Bloc 10 — Copies, conversions et allocations

| Question | Réponse |
|---|---|
| **10.1 — Existe-t-il des copies de buffers ou d’état évitables ?** | La copie du reliquat conserve la queue du filtre ; elle n’est pas une copie de l’intégralité de la machine. |
| **10.2 — Les conversions de types, formats ou boutismes sont-elles répétées ?** | Conversions fixes int/short au point de saturation ; pas de conversion par un format de fichier. |
| **10.3 — Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** | Aucune création explicite de liste, tableau ou delegate dans les parcours AddDelta/MixSamples. |
| **10.4 — Les capacités et buffers sont-ils réutilisés correctement ?** | Les deux tableaux readonly sont déclarés dans State mais alloués une fois par le constructeur du même type ; aucun nouvel objet ajouté par le découpage. |
| **10.5 — Un résultat peut-il être écrit directement dans sa destination finale ?** | Oui : PCM écrit directement dans output. |

### Bloc 11 — Caches et réutilisation

| Question | Réponse |
|---|---|
| **11.1 — Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** | Pas de cache associatif ; la table est constante et le buffer indexé par phase/temps. |
| **11.2 — Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** | Les impulsions en attente sont conservées avant intégration. |
| **11.3 — Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** | GenesisPlusGXCS conserve son stockage propre ; aucune mutualisation imposée à cet émulateur. |
| **11.4 — Les invalidations sont-elles trop larges ou trop fréquentes ?** | Aucune invalidation globale ; Clear est explicite et RemoveSamples retire le préfixe consommé. |
| **11.5 — Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** | Sans objet : aucune politique d’éviction. |
| **11.6 — Les index correspondent-ils aux éléments réellement disponibles ?** | Les indices forward/reverse couvrent les 264 coefficients fournis par Tables. |

### Bloc 12 — Files, FIFO et saturation

| Question | Réponse |
|---|---|
| **12.1 — Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** | Les routes machine fournissent un lot audio et une destination stéréo ; MixSamples vérifie disponibilités et destination. La production doit aussi respecter la capacité et la plage temporelle fixe documentées en 6.4. |
| **12.2 — Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** | La destination insuffisante est refusée ; la production doit respecter la capacité du buffer. Aucun mécanisme de perte silencieuse ajouté. |
| **12.3 — Les données consommées sont-elles retirées exactement une fois ?** | Oui : chaque buffer du mixage est retiré une fois ; RebuildMixInputs fournit des sources distinctes dans les routes examinées. |
| **12.4 — Les données en attente conservent-elles leur ordre et leur durée de vie ?** | Les queues et phases restent dans chaque instance ; les sources restent possédées par les puces/cartes qui les ont créées. |
| **12.5 — Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** | Le service n’a pas d’attente ni d’annulation ; Clear ou la restauration du contexte déterminent la reprise. |

### Bloc 13 — Temps émulé et ordonnancement

| Question | Réponse |
|---|---|
| **13.1 — Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** | EndFrame accumule les clocks converties une fois ; RemoveSamples retire seulement les frames lues. |
| **13.2 — Les reliquats et dépassements sont-ils conservés correctement ?** | La partie fractionnaire de _offset est conservée. |
| **13.3 — Recalcule-t-on inutilement les prochaines échéances ?** | ClocksNeeded calcule la demande courante ; aucun scheduler global. |
| **13.4 — Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** | Aucune attente ni barrière. |
| **13.5 — Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** | Les deltas sont placés à leur temps puis intégrés dans l’ordre des échantillons. |
| **13.6 — La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** | Le lot audio est consommé selon count, pas selon une taille de bloc CPU. |

### Bloc 14 — Synchronisation et propriété

| Question | Réponse |
|---|---|
| **14.1 — Chaque état mutable appartient-il à la bonne instance ?** | Six champs privés déplacés sans changer leurs types ni valeurs initiales. Le namespace et le type propriétaire sont identiques dans toutes les parties. |
| **14.2 — Les puces restent-elles sur le thread machine dans le mode retenu ?** | Aucun thread créé ni choisi par le service. |
| **14.3 — Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** | Aucun verrou ou opération atomique. |
| **14.4 — Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** | Aucune acquisition/libération répétée. |
| **14.5 — Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** | Le service exige une utilisation sérialisée par son propriétaire ; il ne publie pas de buffers entre threads. |

### Bloc 15 — Dépendances et possibilités de traitement groupé

| Question | Réponse |
|---|---|
| **15.1 — Quelles opérations dépendent réellement du résultat précédent ?** | Intégration et filtre passe-haut dépendent de l’échantillon précédent. |
| **15.2 — Quelles opérations indépendantes sont inutilement sérialisées ?** | Les composantes gauche/droite sont traitées dans le même lot ; aucune parallélisation imposée. |
| **15.3 — Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** | Aucune vectorisation ajoutée sans mesure. |
| **15.4 — Peut-on différer une publication jusqu’à sa consommation effective ?** | Pas de publication intermédiaire : la destination est remplie pendant la consommation du lot. |
| **15.5 — Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** | Arithmétique unchecked, saturation short et calculs de filtre du parcours valide conservés. Les modifications de cadence et de rangement ne changent pas ces calculs. |

### Bloc 16 — Contrats des helpers et du dynarec

| Question | Réponse |
|---|---|
| **16.1 — Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** | Sans objet : pas de helper natif ni d’IR. |
| **16.2 — Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** | Sans objet. |
| **16.3 — Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** | Sans objet. |
| **16.4 — Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** | Sans objet. |
| **16.5 — Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** | Sans objet : pas d’interpréteur. |

### Bloc 17 — Cycle de vie et ressources

| Question | Réponse |
|---|---|
| **17.1 — Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** | Clear remet phase et intégrateurs à zéro et efface les deltas ; la restauration recharge leur état complet. Le contexte parent sans FM est corrigé dans la section précédente. |
| **17.2 — Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** | Aucun handle, abonnement ou ressource graphique. |
| **17.3 — Des caches sont-ils vidés alors que leur contenu reste valide ?** | Clear est explicite, pas ajouté au changement de fréquence. |
| **17.4 — Un reset partiel détruit-il inutilement des ressources coûteuses ?** | Tableaux conservés au reset ; aucun état miroir ou réallocation introduit par le rangement. |
| **17.5 — Une ancienne référence peut-elle survivre à une reconfiguration ?** | Le mixage est raccordé par la carte ; aucune référence à une ancienne machine n’est créée par le service. |

### Bloc 18 — Erreurs et diagnostics

| Question | Réponse |
|---|---|
| **18.1 — Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** | Non : erreurs de précondition uniquement ; une configuration invalide est refusée avant mutation. |
| **18.2 — Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** | Aucun repli ou succès fabriqué ; aucune exception absorbée. |
| **18.3 — Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** | Aucun log. |
| **18.4 — Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** | SetRates valide la configuration une fois ; MixSamples valide les disponibilités par lot. |
| **18.5 — Les validations nécessaires sont-elles placées au bon niveau ?** | SetRates valide avant de changer son facteur ; SoundUnit et les 16 boards ne publient plus SampleRate/FrameRate avant cette validation. Les contrôles restent hors des boucles d’échantillons. |

### Bloc 19 — Cohérence après réorganisation

| Question | Réponse |
|---|---|
| **19.1 — Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** | API et namespace publics conservés ; fichiers déplacés et champs extraits dans la même classe partielle. Aucun consommateur n’importe le sous-dossier State comme API. |
| **19.2 — Les anciens chemins et doublons sont-ils effectivement retirés ?** | Anciennes déclarations de champs retirées du service ; aucun doublon de ces six champs. |
| **19.3 — Les contrats publics restent-ils cohérents et limités au nécessaire ?** | API conservée ; aucune dépendance nouvelle ou accès aux champs internes. |
| **19.4 — La documentation décrit-elle le fonctionnement conservé ?** | Les 96 réponses sont reprises pour cette passe. Comparaison source à HEAD : mêmes traitements hors des gardes numériques déjà ajoutées ; aucune compilation, test ou mesure de performance. |


## 3. State/BandLimitedBuffer.Context.cs

**Reprise du rangement vérifiée :** constantes déplacées dans `Constants/BandLimitedBuffer.Constants.cs`. Les constantes du contexte audio parent sont déplacées dans `SegaEmu/Audio/Constants/Sound.Unit.Constants.cs`. Deux messages anglais en dur du rééchantillonneur sont remplacés par les diagnostics standard des arguments .NET. Format et calculs conservés. Correction de la route SoundUnit : OutputContextSize n’appelle EnsureFm que si le matériel FM est présent. Les chemins des fichiers déjà examinés suivent maintenant leur responsabilité.

**Routes de contexte examinées :** `Emulators/SegaEmu/Audio/State/Sound.Unit.Output.Context.cs` → `SaveContext`, `CanLoadContext`, `LoadContext`. Le contexte parent valide tous ses buffers avant leur restauration. Les formats internes ne sont pas des accès mémoire invités. La recherche des références dans AcornEmu ne trouve aucun consommateur de ce type. La création des producteurs et le mélange restent à reprendre avec le fichier principal ; aucune validation globale de ces routes n’est revendiquée.

### Bloc 1 — Responsabilité et emplacement

| Question | Réponse |
|---|---|
| **1.1 — Le fichier représente-t-il une responsabilité clairement définie ?** | Oui : calcul de taille, sauvegarde, validation et restauration du contexte binaire ; les champs eux-mêmes sont dans State/BandLimitedBuffer.State.cs. |
| **1.2 — Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** | Service audio commun ; aucune puce ou machine concrète n’est référencée. |
| **1.3 — Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** | Non. |
| **1.4 — Respecte-t-il les API publiques et le sens des dépendances ?** | Oui : état privé, seuls ContextSize/SaveContext/CanLoadContext/LoadContext sont exposés. |

### Bloc 2 — Utilité réelle

| Question | Réponse |
|---|---|
| **2.1 — Le fichier et ses méthodes sont-ils effectivement utilisés ?** | Oui : Sound.Unit.Output.Context.cs sauvegarde, valide puis recharge le buffer principal et les entrées de mixage. |
| **2.2 — Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** | Aucun doublon de cette sérialisation dans le parcours SegaEmu examiné. |
| **2.3 — Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** | Non : capacité, facteur, phase, intégrateurs et deux buffers sont tous restaurés. |
| **2.4 — Les variantes et conditions de compilation ont-elles encore un consommateur ?** | Aucune compilation conditionnelle. |

### Bloc 3 — Découpage et nommage

| Question | Réponse |
|---|---|
| **3.1 — Le nom décrit-il précisément le contenu ?** | Oui : le fichier porte uniquement le contexte binaire de BandLimitedBuffer. |
| **3.2 — Les méthodes regroupées travaillent-elles sur la même responsabilité ?** | Les quatre opérations du même format restent dans un seul codec ; les données et le service sont séparés sans classe publique supplémentaire. |
| **3.3 — Certains fichiers fragmentent-ils artificiellement une seule opération ?** | Non : les appels de contrôle du format et de restauration ont des consommateurs distincts. |
| **3.4 — Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** | Oui : classe partielle propriétaire et champs privés. |
| **3.5 — Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** | Codec et champs dans State du composant ; les deux codecs du parent SoundUnit sont également déplacés dans Audio/State. |
| **3.6 — Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** | Signature et taille d’en-tête du rééchantillonneur et de son parent sont maintenant dans leurs fichiers de constantes. Les offsets sont les positions du format binaire. |
| **3.7 — Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** | Deux messages anglais du rééchantillonneur supprimés ; ArgumentException utilise son diagnostic standard .NET avec le paramètre state. Les messages anglais du contexte SoundUnit parent sont également remplacés par les diagnostics standard .NET, sans ajouter de texte à traduire. |

### Bloc 4 — Parcours complet des appels

| Question | Réponse |
|---|---|
| **4.1 — Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** | SoundUnit.SaveContext/LoadContext/RestoreOutputContext traversent Audio/State/Sound.Unit.Output.Context.cs, qui appelle directement l’API du rééchantillonneur et valide toutes ses entrées de mixage. |
| **4.2 — Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** | Non : le contexte parent appelle directement cette API. |
| **4.3 — Une opération est-elle envoyée au mauvais composant, puis reroutée ?** | Non. |
| **4.4 — Plusieurs chemins réalisent-ils la même opération différemment ?** | Les chemins Save et Load utilisent les mêmes offsets et le même ordre gauche/droite. |
| **4.5 — Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** | Aucun callback. |

### Bloc 5 — Méthodes et traitements

| Question | Réponse |
|---|---|
| **5.1 — Les préconditions et effets sont-ils clairement identifiables ?** | Oui : Span assez grand à l’écriture ; validation complète des bornes avant mutation à la lecture. |
| **5.2 — Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** | Non. |
| **5.3 — Peut-on fusionner un enchaînement toujours exécuté ensemble ?** | Non : valider sans charger est nécessaire au contrôle du contexte parent. |
| **5.4 — À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** | Aucun parcours audio fréquent dans ce fichier. |
| **5.5 — Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** | Oui : SaveContext et LoadContext renvoient le nombre d’octets consommés au contexte parent. |

### Bloc 6 — Boucles et progression

| Question | Réponse |
|---|---|
| **6.1 — Chaque boucle produit-elle une progression utile ?** | Oui : chaque itération écrit ou lit un entier puis avance l’offset de quatre octets. |
| **6.2 — Recommence-t-elle un parcours déjà effectué ?** | Non : un seul parcours par buffer. |
| **6.3 — Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** | Non. |
| **6.4 — Les bornes, sorties, reprises et compteurs sont-ils corrects ?** | Oui : deux tableaux de même longueur, taille totale vérifiée avant accès. |
| **6.5 — Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** | Non. |

### Bloc 7 — Fréquence et regroupement du travail

| Question | Réponse |
|---|---|
| **7.1 — Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** | Uniquement lors des captures/restaurations d’état. |
| **7.2 — Cette granularité est-elle nécessaire ?** | Oui, pas par échantillon ou instruction. |
| **7.3 — Peut-on préparer une fois puis traiter plusieurs éléments ?** | L’API traite déjà les deux tableaux en un lot. |
| **7.4 — Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** | Aucune acquisition de ressource ; les buffers restent ceux de l’instance. |
| **7.5 — Les frontières de lot préservent-elles les interactions matérielles attendues ?** | Oui : aucun avancement matériel pendant la sérialisation du contexte. |

### Bloc 8 — Calculs et états redondants

| Question | Réponse |
|---|---|
| **8.1 — Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** | La taille est dérivée directement de la capacité ; aucun état miroir ajouté. |
| **8.2 — Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** | Les mots de contrôle sont relus au chargement après validation ; contrôle rare, pas un chemin audio. |
| **8.3 — Maintient-on plusieurs copies d’une information sans nécessité ?** | Non : un seul facteur, une seule phase et les deux intégrateurs. |
| **8.4 — Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** | Aucune notification. |
| **8.5 — Les états dérivés sont-ils invalidés précisément ?** | Aucun cache dérivé dans ce fichier. |

### Bloc 9 — Accès mémoire et bus

| Question | Réponse |
|---|---|
| **9.1 — La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** | Sans objet : pas de RAM invitée ni de bus. |
| **9.2 — Les accès aux registres matériels conservent-ils leurs effets ?** | Sans objet : aucun registre matériel. |
| **9.3 — Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** | Offsets little-endian 0/4/8/16/24/28 puis tableaux à partir de 32, taille 32 + 8 × longueur ; aucune modification du format par le déplacement. |
| **9.4 — Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** | Non : chaque mot de contexte est écrit ou relu une fois ; aucune conversion via un flux intermédiaire. |
| **9.5 — Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** | Les entiers sont sérialisés explicitement pour garder un format indépendant du boutisme hôte. |

### Bloc 10 — Copies, conversions et allocations

| Question | Réponse |
|---|---|
| **10.1 — Existe-t-il des copies de buffers ou d’état évitables ?** | Aucun tableau intermédiaire dans le rééchantillonneur ; les onze mots du contexte SoundUnit parent utilisent désormais un ReadOnlySpan sur la pile au lieu d’un tableau alloué. |
| **10.2 — Les conversions de types, formats ou boutismes sont-elles répétées ?** | Conversions little-endian uniquement pendant Save/Load. |
| **10.3 — Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** | Aucun nouveau tableau dans le codec ; les onze mots du parent utilisent le span sur la pile conservé lors de cette reprise. |
| **10.4 — Les capacités et buffers sont-ils réutilisés correctement ?** | Oui : les tableaux existants sont remplis en place. |
| **10.5 — Un résultat peut-il être écrit directement dans sa destination finale ?** | Oui : écriture directe dans le Span fourni et lecture directe vers les champs. |

### Bloc 11 — Caches et réutilisation

| Question | Réponse |
|---|---|
| **11.1 — Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** | Sans objet : aucun cache. |
| **11.2 — Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** | Sans objet. |
| **11.3 — Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** | Sans objet. |
| **11.4 — Les invalidations sont-elles trop larges ou trop fréquentes ?** | Sans objet. |
| **11.5 — Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** | Sans objet. |
| **11.6 — Les index correspondent-ils aux éléments réellement disponibles ?** | Sans objet. |

### Bloc 12 — Files, FIFO et saturation

| Question | Réponse |
|---|---|
| **12.1 — Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** | Sans objet : pas de FIFO ni de producteur/consommateur. |
| **12.2 — Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** | Sans objet. |
| **12.3 — Les données consommées sont-elles retirées exactement une fois ?** | Les données du contexte ne sont pas retirées du rééchantillonneur lors de la sauvegarde. |
| **12.4 — Les données en attente conservent-elles leur ordre et leur durée de vie ?** | L’ordre des mots est fixe et identique dans Save et Load. |
| **12.5 — Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** | Une entrée refusée par CanLoadContext ne modifie aucun champ. |

### Bloc 13 — Temps émulé et ordonnancement

| Question | Réponse |
|---|---|
| **13.1 — Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** | Aucun cycle exécuté ; facteur et phase sont préservés. |
| **13.2 — Les reliquats et dépassements sont-ils conservés correctement ?** | Oui : la phase fractionnaire est enregistrée sur 64 bits. |
| **13.3 — Recalcule-t-on inutilement les prochaines échéances ?** | Aucune échéance calculée ici. |
| **13.4 — Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** | Aucune attente. |
| **13.5 — Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** | Aucun événement. |
| **13.6 — La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** | Sans objet : aucune exécution de bloc. |

### Bloc 14 — Synchronisation et propriété

| Question | Réponse |
|---|---|
| **14.1 — Chaque état mutable appartient-il à la bonne instance ?** | Champs privés du même type partiel ; aucun type ou champ interne rendu accessible au parent. |
| **14.2 — Les puces restent-elles sur le thread machine dans le mode retenu ?** | Aucun thread créé ; le propriétaire doit capturer/restaurer hors exécution concurrente. |
| **14.3 — Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** | Aucun verrou ou opération atomique. |
| **14.4 — Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** | Aucune acquisition de ressource. |
| **14.5 — Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** | Pas d’échange entre threads dans ces méthodes. |

### Bloc 15 — Dépendances et possibilités de traitement groupé

| Question | Réponse |
|---|---|
| **15.1 — Quelles opérations dépendent réellement du résultat précédent ?** | Le chargement dépend de la validation préalable ; les lectures des mots restent ordonnées. |
| **15.2 — Quelles opérations indépendantes sont inutilement sérialisées ?** | Pas de travail parallèle utile sur ce petit parcours de contexte. |
| **15.3 — Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** | Aucune transformation algorithmique nécessaire ; pas de gain de vectorisation revendiqué. |
| **15.4 — Peut-on différer une publication jusqu’à sa consommation effective ?** | Non : la restauration doit être effective avant reprise audio. |
| **15.5 — Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** | Les int32 sont conservés sans arrondi, écrêtage ou conversion flottante. |

### Bloc 16 — Contrats des helpers et du dynarec

| Question | Réponse |
|---|---|
| **16.1 — Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** | Sans objet : aucun helper natif ni IR. |
| **16.2 — Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** | Sans objet. |
| **16.3 — Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** | Sans objet. |
| **16.4 — Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** | Sans objet. |
| **16.5 — Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** | Sans objet. |

### Bloc 17 — Cycle de vie et ressources

| Question | Réponse |
|---|---|
| **17.1 — Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** | Le contexte reprend facteur, phase, intégrateurs et impulsions ; le parent ne crée plus de FM lorsqu’elle est absente. Le rangement ne change pas cette correction. |
| **17.2 — Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** | Aucun handle, abonnement ou mapping. |
| **17.3 — Des caches sont-ils vidés alors que leur contenu reste valide ?** | Aucun cache vidé à la restauration. |
| **17.4 — Un reset partiel détruit-il inutilement des ressources coûteuses ?** | Les tableaux sont réutilisés ; aucune réallocation. |
| **17.5 — Une ancienne référence peut-elle survivre à une reconfiguration ?** | La capacité encodée doit correspondre à celle de l’instance ; aucune ancienne référence chargée depuis le fichier. |

### Bloc 18 — Erreurs et diagnostics

| Question | Réponse |
|---|---|
| **18.1 — Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** | Non : exceptions seulement sur contexte invalide ou destination trop courte. |
| **18.2 — Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** | Le buffer refuse les contextes invalides avant mutation. La route parent ne provoque plus une erreur de FM absente lors de la seule demande de taille. |
| **18.3 — Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** | Aucun journal. |
| **18.4 — Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** | La vérification au chargement protège l’API même hors du contexte parent ; elle n’est pas dans le chemin courant. |
| **18.5 — Les validations nécessaires sont-elles placées au bon niveau ?** | Oui : signature, capacité, facteur non nul et phase dans la capacité sont vérifiés dans le propriétaire. |

### Bloc 19 — Cohérence après réorganisation

| Question | Réponse |
|---|---|
| **19.1 — Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** | Déplacements vers State effectués avec namespaces et API inchangés ; aucune référence à une classe de données interne ajoutée dans les appelants. |
| **19.2 — Les anciens chemins et doublons sont-ils effectivement retirés ?** | Les deux anciens fichiers de contexte SoundUnit ne restent pas à la racine Audio ; leur contenu est identique après déplacement. |
| **19.3 — Les contrats publics restent-ils cohérents et limités au nécessaire ?** | Oui : l’état interne reste privé ; API de contexte limitée au nécessaire. |
| **19.4 — La documentation décrit-elle le fonctionnement conservé ?** | Les 96 réponses sont reprises pour cette passe ; codec enfant et méthodes parent examinés. Aucun build, test ou benchmark exécuté. |


## 4. State/BandLimitedBuffer.State.cs

**Reprise du rangement vérifiée :** six champs extraits de Services, types et visibilités conservés. DefaultRateFactor conserve la valeur initiale 4294967296 ; les tableaux sont toujours affectés par le constructeur du même type.

### Bloc 1 — Responsabilité et emplacement

| Question | Réponse |
|---|---|
| **1.1 — Le fichier représente-t-il une responsabilité clairement définie ?** | Oui : les six champs privés du rééchantillonneur. |
| **1.2 — Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** | État du service commun ; aucun montage ou registre de puce. |
| **1.3 — Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** | Aucune particularité de machine. |
| **1.4 — Respecte-t-il les API publiques et le sens des dépendances ?** | Même type partiel, champs privés ; aucune API de données exposée. |

### Bloc 2 — Utilité réelle

| Question | Réponse |
|---|---|
| **2.1 — Le fichier et ses méthodes sont-ils effectivement utilisés ?** | Service et codec utilisent les deux tableaux, facteur, phase et intégrateurs. |
| **2.2 — Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** | Anciennes déclarations retirées de Services/BandLimitedBuffer.cs ; aucune copie miroir. |
| **2.3 — Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** | Tous les champs participent au rendu ou à sa reprise. |
| **2.4 — Les variantes et conditions de compilation ont-elles encore un consommateur ?** | Aucune condition de compilation. |

### Bloc 3 — Découpage et nommage

| Question | Réponse |
|---|---|
| **3.1 — Le nom décrit-il précisément le contenu ?** | Oui : State contient les données de l’instance. |
| **3.2 — Les méthodes regroupées travaillent-elles sur la même responsabilité ?** | Les champs décrivent une seule accumulation stéréo. |
| **3.3 — Certains fichiers fragmentent-ils artificiellement une seule opération ?** | Un fichier d’état unique ; aucun objet ou helper ajouté pour chaque champ. |
| **3.4 — Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** | Namespace propriétaire inchangé ; classe scellée et champs privés. |
| **3.5 — Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** | Dossier State avec le codec ; opérations dans Services et coefficients dans Tables. |
| **3.6 — Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** | Le facteur initial est défini par DefaultRateFactor dans Constants ; les autres champs commencent à zéro ou sont affectés par le constructeur. |
| **3.7 — Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** | Aucun texte ou diagnostic. |

### Bloc 4 — Parcours complet des appels

| Question | Réponse |
|---|---|
| **4.1 — Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** | Constructeur/Clear initialisent ; AddDelta/MixSamples modifient ; Context sauvegarde et restaure. |
| **4.2 — Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** | Aucun wrapper ni propriété de champ ajoutée. |
| **4.3 — Une opération est-elle envoyée au mauvais composant, puis reroutée ?** | Aucun appel à un autre composant dans le conteneur. |
| **4.4 — Plusieurs chemins réalisent-ils la même opération différemment ?** | Les deux canaux utilisent leurs tableaux distincts ; pas de seconde source d’état. |
| **4.5 — Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** | Aucun callback. |

### Bloc 5 — Méthodes et traitements

| Question | Réponse |
|---|---|
| **5.1 — Les préconditions et effets sont-ils clairement identifiables ?** | Les références de tableaux sont readonly et affectées par le constructeur du même type. |
| **5.2 — Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** | Aucune méthode dans le fichier. |
| **5.3 — Peut-on fusionner un enchaînement toujours exécuté ensemble ?** | Pas de traitement artificiellement séparé : les champs seuls sont déplacés. |
| **5.4 — À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** | Aucune branche rare. |
| **5.5 — Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** | SamplesAvailable reste calculé par le service depuis offset ; aucun compteur miroir stocké. |

### Bloc 6 — Boucles et progression

| Question | Réponse |
|---|---|
| **6.1 — Chaque boucle produit-elle une progression utile ?** | Aucune boucle dans le fichier. |
| **6.2 — Recommence-t-elle un parcours déjà effectué ?** | Aucun parcours. |
| **6.3 — Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** | Aucune recherche. |
| **6.4 — Les bornes, sorties, reprises et compteurs sont-ils corrects ?** | Les deux tableaux ont la même longueur ; les bornes sont établies au constructeur et au contrôle de contexte. |
| **6.5 — Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** | Aucune liste. |

### Bloc 7 — Fréquence et regroupement du travail

| Question | Réponse |
|---|---|
| **7.1 — Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** | Données conservées pendant la vie du buffer, réutilisées entre lots. |
| **7.2 — Cette granularité est-elle nécessaire ?** | Pas de reconstruction par sample. |
| **7.3 — Peut-on préparer une fois puis traiter plusieurs éléments ?** | Les tableaux sont préparés au constructeur. |
| **7.4 — Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** | Les champs ne changent pas de propriétaire. |
| **7.5 — Les frontières de lot préservent-elles les interactions matérielles attendues ?** | Factor, offset et intégrateurs conservent les reliquats entre lots. |

### Bloc 8 — Calculs et états redondants

| Question | Réponse |
|---|---|
| **8.1 — Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** | Le facteur initial est une constante ; SetRates le remplace seulement à la configuration. |
| **8.2 — Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** | Lecture directe des champs dans le service, sans service de réglages. |
| **8.3 — Maintient-on plusieurs copies d’une information sans nécessité ?** | Deux intégrateurs et deux tableaux nécessaires à la stéréo ; pas de duplication d’un même canal. |
| **8.4 — Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** | Aucune notification. |
| **8.5 — Les états dérivés sont-ils invalidés précisément ?** | Aucun cache dérivé dans State. |

### Bloc 9 — Accès mémoire et bus

| Question | Réponse |
|---|---|
| **9.1 — La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** | Tableaux locaux directs ; pas de bus invité. |
| **9.2 — Les accès aux registres matériels conservent-ils leurs effets ?** | Aucun registre matériel. |
| **9.3 — Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** | Types int[]/ulong/int conservés ; aucune conversion de largeur. |
| **9.4 — Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** | Aucune lecture ou écriture exécutée dans les déclarations, hors initialisation. |
| **9.5 — Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** | Le service utilise CopyTo/Clear ; ce fichier ne crée pas une autre route de transfert. |

### Bloc 10 — Copies, conversions et allocations

| Question | Réponse |
|---|---|
| **10.1 — Existe-t-il des copies de buffers ou d’état évitables ?** | Aucune copie ajoutée par l’extraction. |
| **10.2 — Les conversions de types, formats ou boutismes sont-elles répétées ?** | Aucune conversion nouvelle. |
| **10.3 — Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** | Aucun nouvel objet conteneur ; les champs restent sur l’instance existante. |
| **10.4 — Les capacités et buffers sont-ils réutilisés correctement ?** | Tableaux readonly réutilisés ; le codec remplit leur contenu sans changer leurs références. |
| **10.5 — Un résultat peut-il être écrit directement dans sa destination finale ?** | Le service écrit directement dans ces données privées. |

### Bloc 11 — Caches et réutilisation

| Question | Réponse |
|---|---|
| **11.1 — Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** | Pas de cache à clés. |
| **11.2 — Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** | Aucune traduction reconstruite. |
| **11.3 — Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** | Aucune deuxième copie des buffers. |
| **11.4 — Les invalidations sont-elles trop larges ou trop fréquentes ?** | Aucune invalidation. |
| **11.5 — Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** | Aucune éviction. |
| **11.6 — Les index correspondent-ils aux éléments réellement disponibles ?** | Pas d’index conservé séparément de la phase et de la capacité réelle. |

### Bloc 12 — Files, FIFO et saturation

| Question | Réponse |
|---|---|
| **12.1 — Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** | Les tableaux conservent les impulsions en attente ; leur consommation appartient au service. |
| **12.2 — Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** | Aucune politique de saturation ajoutée ici ; production soumise à la capacité et au format temporel du service. |
| **12.3 — Les données consommées sont-elles retirées exactement une fois ?** | State ne retire aucune donnée ; RemoveSamples réalise le retrait. |
| **12.4 — Les données en attente conservent-elles leur ordre et leur durée de vie ?** | Phase, impulsions et intégrateurs restent sur la même instance. |
| **12.5 — Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** | Clear ou LoadContext définissent la reprise ; aucune attente dans State. |

### Bloc 13 — Temps émulé et ordonnancement

| Question | Réponse |
|---|---|
| **13.1 — Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** | Aucun cycle débité dans les déclarations. |
| **13.2 — Les reliquats et dépassements sont-ils conservés correctement ?** | Offset conserve les fractions ; les intégrateurs conservent le niveau et le filtre entre lots. |
| **13.3 — Recalcule-t-on inutilement les prochaines échéances ?** | Aucune échéance calculée ici. |
| **13.4 — Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** | Aucune attente. |
| **13.5 — Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** | Aucun événement. |
| **13.6 — La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** | Aucune politique de quantum. |

### Bloc 14 — Synchronisation et propriété

| Question | Réponse |
|---|---|
| **14.1 — Chaque état mutable appartient-il à la bonne instance ?** | Chaque instance possède ses six champs ; aucune donnée mutable statique. |
| **14.2 — Les puces restent-elles sur le thread machine dans le mode retenu ?** | Aucun thread choisi ou créé ; le propriétaire doit sérialiser l’utilisation. |
| **14.3 — Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** | Aucun verrou ou atomique ajouté aux données locales. |
| **14.4 — Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** | Aucune acquisition/libération répétée. |
| **14.5 — Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** | Aucune publication inter-thread implicite. |

### Bloc 15 — Dépendances et possibilités de traitement groupé

| Question | Réponse |
|---|---|
| **15.1 — Quelles opérations dépendent réellement du résultat précédent ?** | Intégration et phase servent au sample suivant ; les champs ne sont pas indépendants dans le rendu. |
| **15.2 — Quelles opérations indépendantes sont inutilement sérialisées ?** | Aucun ordonnancement dans le fichier. |
| **15.3 — Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** | Aucune nouvelle représentation SIMD sans mesure. |
| **15.4 — Peut-on différer une publication jusqu’à sa consommation effective ?** | Aucune publication. |
| **15.5 — Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** | Même largeur et même valeur initiale ; DefaultRateFactor vaut 4294967296 comme l’expression précédente. |

### Bloc 16 — Contrats des helpers et du dynarec

| Question | Réponse |
|---|---|
| **16.1 — Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** | Aucun helper dynarec. |
| **16.2 — Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** | Aucune déclaration d’effets IR. |
| **16.3 — Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** | Aucune continuation. |
| **16.4 — Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** | Aucune sortie native. |
| **16.5 — Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** | Aucun repli interprété. |

### Bloc 17 — Cycle de vie et ressources

| Question | Réponse |
|---|---|
| **17.1 — Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** | Le constructeur affecte les tableaux puis Clear ; le codec restaure les mêmes champs. |
| **17.2 — Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** | Aucun handle, thread ou abonnement. |
| **17.3 — Des caches sont-ils vidés alors que leur contenu reste valide ?** | Aucun cache vidé. |
| **17.4 — Un reset partiel détruit-il inutilement des ressources coûteuses ?** | Les tableaux ne sont pas réalloués au reset. |
| **17.5 — Une ancienne référence peut-elle survivre à une reconfiguration ?** | Aucune référence extérieure ou d’ancienne machine conservée dans ces champs. |

### Bloc 18 — Erreurs et diagnostics

| Question | Réponse |
|---|---|
| **18.1 — Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** | Aucune exception dans les déclarations. |
| **18.2 — Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** | Aucune erreur interceptée. |
| **18.3 — Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** | Aucun journal. |
| **18.4 — Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** | Préconditions conservées dans service et codec, pas répétées par champ. |
| **18.5 — Les validations nécessaires sont-elles placées au bon niveau ?** | Le constructeur garantit les tableaux ; le codec valide son format avant mutation. |

### Bloc 19 — Cohérence après réorganisation

| Question | Réponse |
|---|---|
| **19.1 — Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** | Tous les consommateurs restent dans le même type ; aucun import d’un état public ajouté. |
| **19.2 — Les anciens chemins et doublons sont-ils effectivement retirés ?** | Les six déclarations ne restent plus dans Services ; un seul emplacement de définition. |
| **19.3 — Les contrats publics restent-ils cohérents et limités au nécessaire ?** | Aucun membre public ajouté ; readonly et private conservés. |
| **19.4 — La documentation décrit-elle le fonctionnement conservé ?** | Les 96 réponses sont consignées ; extraction et valeur initiale vérifiées statiquement. Aucun build, test ou benchmark. |
## 5. Tables/BandLimitedBuffer.Tables.cs

**Reprise du rangement vérifiée :** coefficients identiques à HEAD (comparaison source, blancs ignorés). Les 264 valeurs couvrent les 32 phases et leur interpolation : pour chacune des huit positions, les quatre index de `AddDelta` restent entre 0 et 263. Aucune mesure de performance revendiquée.

### Bloc 1 — Responsabilité et emplacement

| Question | Réponse |
|---|---|
| **1.1 — Le fichier représente-t-il une responsabilité clairement définie ?** | Oui : coefficients du filtre à bande limitée. |
| **1.2 — Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** | Données immuables du service commun de rééchantillonnage, sans connaissance de machine. |
| **1.3 — Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** | Non. |
| **1.4 — Respecte-t-il les API publiques et le sens des dépendances ?** | Oui : table privée du rééchantillonneur. |

### Bloc 2 — Utilité réelle

| Question | Réponse |
|---|---|
| **2.1 — Le fichier et ses méthodes sont-ils effectivement utilisés ?** | Oui : Steps est lu par AddDelta. |
| **2.2 — Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** | GenesisPlusGXCS est exclu : sa table propre est conservée. |
| **2.3 — Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** | Les 264 coefficients sont adressables par les 32 phases et leurs interpolations. |
| **2.4 — Les variantes et conditions de compilation ont-elles encore un consommateur ?** | Aucune condition de compilation. |

### Bloc 3 — Découpage et nommage

| Question | Réponse |
|---|---|
| **3.1 — Le nom décrit-il précisément le contenu ?** | Oui. |
| **3.2 — Les méthodes regroupées travaillent-elles sur la même responsabilité ?** | Une seule table, aucune méthode de traitement. |
| **3.3 — Certains fichiers fragmentent-ils artificiellement une seule opération ?** | Non : la table est séparée du traitement. |
| **3.4 — Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** | Oui : membre privé du type propriétaire. |
| **3.5 — Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** | Fichier dans Tables ; calcul dans Services ; données d’instance et codec dans State ; constantes dans Constants. |
| **3.6 — Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** | Oui : coefficients regroupés dans cette table. |
| **3.7 — Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** | Aucun texte utilisateur, message ou journal. |

### Bloc 4 — Parcours complet des appels

| Question | Réponse |
|---|---|
| **4.1 — Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** | Services/BandLimitedBuffer.cs, méthode AddDelta : huit itérations et quatre lectures de coefficients par itération ; AddDeltaFast garde sa méthode distincte sans table. |
| **4.2 — Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** | Accès direct au span, sans callback ni wrapper de conversion. |
| **4.3 — Une opération est-elle envoyée au mauvais composant, puis reroutée ?** | Non. |
| **4.4 — Plusieurs chemins réalisent-ils la même opération différemment ?** | AddDeltaFast utilise volontairement deux contributions sans cette table ; ce sont deux filtres distincts. |
| **4.5 — Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** | Aucun callback. |

### Bloc 5 — Méthodes et traitements

| Question | Réponse |
|---|---|
| **5.1 — Les préconditions et effets sont-ils clairement identifiables ?** | Les indices proviennent de la phase masquée sur cinq bits et du tap borné à huit. |
| **5.2 — Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** | Aucune méthode de transmission. |
| **5.3 — Peut-on fusionner un enchaînement toujours exécuté ensemble ?** | Sans objet : données uniquement. |
| **5.4 — À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** | Aucune branche rare dans la table. |
| **5.5 — Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** | Le span est récupéré une fois avant la boucle de AddDelta. |

### Bloc 6 — Boucles et progression

| Question | Réponse |
|---|---|
| **6.1 — Chaque boucle produit-elle une progression utile ?** | La table ne contient aucune boucle ; la boucle du consommateur applique huit taps. |
| **6.2 — Recommence-t-elle un parcours déjà effectué ?** | Non. |
| **6.3 — Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** | Aucune recherche : indexation directe. |
| **6.4 — Les bornes, sorties, reprises et compteurs sont-ils corrects ?** | Les quatre formules de AddDelta ont été revérifiées pour phase 0..31 et tap 0..7 : indices 0..263. |
| **6.5 — Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** | Non. |

### Bloc 7 — Fréquence et regroupement du travail

| Question | Réponse |
|---|---|
| **7.1 — Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** | Lecture à chaque delta non nul du chemin AddDelta. |
| **7.2 — Cette granularité est-elle nécessaire ?** | Oui, les contributions dépendent de la phase du delta. |
| **7.3 — Peut-on préparer une fois puis traiter plusieurs éléments ?** | Les coefficients sont déjà précalculés. |
| **7.4 — Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** | Le span est conservé pendant les huit itérations. |
| **7.5 — Les frontières de lot préservent-elles les interactions matérielles attendues ?** | Aucune frontière temporelle dans cette table immuable. |

### Bloc 8 — Calculs et états redondants

| Question | Réponse |
|---|---|
| **8.1 — Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** | Aucun coefficient recalculé. |
| **8.2 — Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** | Aucun registre ni configuration. |
| **8.3 — Maintient-on plusieurs copies d’une information sans nécessité ?** | La table propre à GenesisPlusGXCS est conservée, cet émulateur est hors périmètre. |
| **8.4 — Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** | Aucune notification. |
| **8.5 — Les états dérivés sont-ils invalidés précisément ?** | Aucun état dérivé mutable. |

### Bloc 9 — Accès mémoire et bus

| Question | Réponse |
|---|---|
| **9.1 — La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** | Pas de RAM invitée : données internes du filtre. |
| **9.2 — Les accès aux registres matériels conservent-ils leurs effets ?** | Aucun registre matériel. |
| **9.3 — Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** | 264 valeurs ; plage des indices vérifiée de 0 à 263. |
| **9.4 — Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** | Les mêmes coefficients servent directement aux canaux gauche et droit. |
| **9.5 — Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** | Pas de transfert de média ni de RAM. |

### Bloc 10 — Copies, conversions et allocations

| Question | Réponse |
|---|---|
| **10.1 — Existe-t-il des copies de buffers ou d’état évitables ?** | Aucune copie explicite dans le consommateur. |
| **10.2 — Les conversions de types, formats ou boutismes sont-elles répétées ?** | Les short sont promus en int pour les produits ; aucun changement de boutisme. |
| **10.3 — Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** | La propriété expose un ReadOnlySpan de constantes ; aucun new tableau dans le chemin source. Allocation JIT non mesurée. |
| **10.4 — Les capacités et buffers sont-ils réutilisés correctement ?** | Données immuables partagées. |
| **10.5 — Un résultat peut-il être écrit directement dans sa destination finale ?** | Les contributions sont écrites directement dans les buffers gauche et droit. |

### Bloc 11 — Caches et réutilisation

| Question | Réponse |
|---|---|
| **11.1 — Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** | Pas de cache à clés. |
| **11.2 — Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** | La table précalculée est directement consultée. |
| **11.3 — Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** | Aucune suppression ou mutualisation dans GenesisPlusGXCS. |
| **11.4 — Les invalidations sont-elles trop larges ou trop fréquentes ?** | Aucune invalidation. |
| **11.5 — Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** | Aucune éviction. |
| **11.6 — Les index correspondent-ils aux éléments réellement disponibles ?** | Les 264 valeurs couvrent exactement les indices des quatre lectures. |

### Bloc 12 — Files, FIFO et saturation

| Question | Réponse |
|---|---|
| **12.1 — Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** | Pas de file dans ce fichier. |
| **12.2 — Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** | Pas de file dans ce fichier. |
| **12.3 — Les données consommées sont-elles retirées exactement une fois ?** | Pas de file dans ce fichier. |
| **12.4 — Les données en attente conservent-elles leur ordre et leur durée de vie ?** | Pas de file dans ce fichier. |
| **12.5 — Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** | Pas de file dans ce fichier. |

### Bloc 13 — Temps émulé et ordonnancement

| Question | Réponse |
|---|---|
| **13.1 — Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** | Aucun débit de cycles dans la table. |
| **13.2 — Les reliquats et dépassements sont-ils conservés correctement ?** | Aucun reliquat dans la table ; les positions restent gérées par BandLimitedBuffer. |
| **13.3 — Recalcule-t-on inutilement les prochaines échéances ?** | Aucune échéance calculée. |
| **13.4 — Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** | Aucune attente. |
| **13.5 — Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** | La table ne publie aucun événement. |
| **13.6 — La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** | Aucun quantum. |

### Bloc 14 — Synchronisation et propriété

| Question | Réponse |
|---|---|
| **14.1 — Chaque état mutable appartient-il à la bonne instance ?** | Table immuable, aucun état mutable partagé. |
| **14.2 — Les puces restent-elles sur le thread machine dans le mode retenu ?** | Aucun thread créé ni sélectionné. |
| **14.3 — Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** | Aucun verrou. |
| **14.4 — Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** | Aucune ressource acquise. |
| **14.5 — Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** | Lecture seule ; aucun protocole de publication mutable. |

### Bloc 15 — Dépendances et possibilités de traitement groupé

| Question | Réponse |
|---|---|
| **15.1 — Quelles opérations dépendent réellement du résultat précédent ?** | Le résultat dépend de la phase et de la valeur du delta dans le consommateur. |
| **15.2 — Quelles opérations indépendantes sont inutilement sérialisées ?** | Aucune opération ordonnancée dans la table. |
| **15.3 — Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** | Aucun changement SIMD proposé sans mesure. |
| **15.4 — Peut-on différer une publication jusqu’à sa consommation effective ?** | Aucune publication. |
| **15.5 — Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** | Coefficients et arithmétique conservés ; aucune nouvelle approximation. |

### Bloc 16 — Contrats des helpers et du dynarec

| Question | Réponse |
|---|---|
| **16.1 — Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** | Aucun helper dynarec ; la table fournit uniquement des coefficients. |
| **16.2 — Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** | Aucun helper dynarec ; la table fournit uniquement des coefficients. |
| **16.3 — Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** | Aucun helper dynarec ; la table fournit uniquement des coefficients. |
| **16.4 — Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** | Aucun helper dynarec ; la table fournit uniquement des coefficients. |
| **16.5 — Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** | Aucun helper dynarec ; la table fournit uniquement des coefficients. |

### Bloc 17 — Cycle de vie et ressources

| Question | Réponse |
|---|---|
| **17.1 — Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** | Les coefficients ne changent pas au reset ou à la restauration. |
| **17.2 — Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** | Aucun handle, abonnement ou mapping. |
| **17.3 — Des caches sont-ils vidés alors que leur contenu reste valide ?** | Aucun cache vidé. |
| **17.4 — Un reset partiel détruit-il inutilement des ressources coûteuses ?** | Aucune ressource recréée. |
| **17.5 — Une ancienne référence peut-elle survivre à une reconfiguration ?** | Aucune référence mutable de configuration. |

### Bloc 18 — Erreurs et diagnostics

| Question | Réponse |
|---|---|
| **18.1 — Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** | Aucune exception. |
| **18.2 — Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** | Aucune interception ni repli. |
| **18.3 — Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** | Aucun journal. |
| **18.4 — Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** | Aucune validation répétée. |
| **18.5 — Les validations nécessaires sont-elles placées au bon niveau ?** | Bornes établies par les masques et la boucle de AddDelta ; pas de contrôle ajouté par coefficient. |

### Bloc 19 — Cohérence après réorganisation

| Question | Réponse |
|---|---|
| **19.1 — Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** | La table reste privée au même type ; son déplacement ne demande aucun import dans les consommateurs. |
| **19.2 — Les anciens chemins et doublons sont-ils effectivement retirés ?** | Aucun doublon retiré dans GenesisPlusGXCS ; son état antérieur est restauré. |
| **19.3 — Les contrats publics restent-ils cohérents et limités au nécessaire ?** | API inchangée, table privée. |
| **19.4 — La documentation décrit-elle le fonctionnement conservé ?** | Les 96 réponses sont reprises pour cette passe ; 264 valeurs identiques à HEAD et indices contrôlés. Aucun test, build ou benchmark exécuté. |


