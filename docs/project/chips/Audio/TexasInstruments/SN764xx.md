# Audio / Texas Instruments / SN764xx

Reprise statique effectuée pour les 11 fichiers et leurs routes : 209 blocs et 1 056 questions exactes avec réponse, dans l’ordre des dossiers. Aucun build, test ou benchmark exécuté.

`Sn764xx` est un modèle logiciel de famille, sans référence physique précise fixée. Les profils `Discrete` et `Integrated` sélectionnent des différences de synthèse ; ce ne sont pas des références de puces. SegaEmu utilise `Discrete` pour les SG-1000 et SC-3000 ; les montages à PSG intégré passent par l’API du VDP. Le modèle autonome concret `SN76489A` est distinct et rangé au même niveau.

Référence de montage : [MAME SG-1000](https://github.com/mamedev/mame/blob/master/src/mame/sega/sg1000.cpp) identifie un SN76489AN sur les cartes décrites. Cela ne transforme pas le modèle familial logiciel en une émulation vérifiée de ce boîtier.

## Ordre de travail

- [x] Reprendre les 11 fichiers et leurs routes.
  - [x] Vérifier et corriger `src/RetroMediaLab.Chips/Audio/TexasInstruments/SN764xx/Constants/Sn764xx.Constants.cs` et ses routes ; reprendre les19blocs/96questions.
  - [x] Vérifier et corriger `src/RetroMediaLab.Chips/Audio/TexasInstruments/SN764xx/Enums/Sn764xx.Profile.cs` et ses routes ; reprendre les19blocs/96questions.
  - [x] Vérifier et corriger `src/RetroMediaLab.Chips/Audio/TexasInstruments/SN764xx/Services/Sn764xx.cs` et ses routes ; reprendre les19blocs/96questions.
  - [x] Vérifier et corriger `src/RetroMediaLab.Chips/Audio/TexasInstruments/SN764xx/Services/Sn764xx.Registers.cs` et ses routes ; reprendre les19blocs/96questions.
  - [x] Vérifier et corriger `src/RetroMediaLab.Chips/Audio/TexasInstruments/SN764xx/Services/Audio/Sn764xx.Audio.cs` et ses routes ; reprendre les19blocs/96questions.
  - [x] Vérifier et corriger `src/RetroMediaLab.Chips/Audio/TexasInstruments/SN764xx/Services/Audio/Sn764xx.Noise.cs` et ses routes ; reprendre les19blocs/96questions.
  - [x] Vérifier et corriger `src/RetroMediaLab.Chips/Audio/TexasInstruments/SN764xx/Services/Audio/Sn764xx.Timing.cs` et ses routes ; reprendre les19blocs/96questions.
  - [x] Vérifier et corriger `src/RetroMediaLab.Chips/Audio/TexasInstruments/SN764xx/Services/Audio/Sn764xx.Tone.cs` et ses routes ; reprendre les19blocs/96questions.
  - [x] Vérifier et corriger `src/RetroMediaLab.Chips/Audio/TexasInstruments/SN764xx/State/Sn764xx.Context.cs` et ses routes ; reprendre les19blocs/96questions.
  - [x] Vérifier et corriger `src/RetroMediaLab.Chips/Audio/TexasInstruments/SN764xx/State/Sn764xx.State.cs` et ses routes ; reprendre les19blocs/96questions.
  - [x] Vérifier et corriger `src/RetroMediaLab.Chips/Audio/TexasInstruments/SN764xx/Tables/Sn764xx.Tables.cs` et ses routes ; reprendre les19blocs/96questions.

## Fichier : Constants/Sn764xx.Constants.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Constantes du modèle de synthèse familial Sn764xx.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Modèle logiciel partagé de famille, sans puce physique précise fixée ; ce fichier n’est pas une autre puce.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Pas de fréquence ou modèle de machine dans ces constantes ; paramètres de profils logiciels.
- **Respecte-t-il les API publiques et le sens des dépendances ?** Aucun accès à une autre puce ni à Emulation.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Constantes utilisées par synthèse, registres, construction et codec ; usages vérifiés.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Deux constantes de masques ne servaient qu’à fabriquer une distance : supprimées avec cette représentation intermédiaire.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Correction : la distance de taps est fixée directement à construction, sans reconversion du masque à chaque lot.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune variante conditionnelle.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Sn764xx.Constants indique qu’il s’agit des valeurs du modèle de famille.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Dimensions, masques, phases et offsets du même propriétaire.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Un fichier partagé par les partials, sans classe de constantes publique auxiliaire.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Constantes privées sauf ContextSize, nécessaire au contrat public de sauvegarde.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Fichier dans Constants ; SN76489A autonome reste un dossier frère.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Dimensions et offsets nommés ; signature historique conserve le format168octets, pas un lecteur de versions anciennes ajouté.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte utilisateur/log.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Utilisation dans Write, Configure, progression des tons/bruit et contexte.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Constantes sans wrapper ; correspondance masque→distance devenue inutile retirée.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Les machines ne peuvent pas importer les constantes privées ; ContextSize est une valeur du contrat public.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** Profils de famille partagent les mêmes dimensions et offsets.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans le fichier.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Dimensions/masques nommés ; limite de multiplicateur dérivée des types existants.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de méthode.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Pas de chaîne de méthodes à fusionner.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Aucun traitement périodique propre au fichier.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Valeurs directement disponibles.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle dans le fichier.
- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** 4voies dont3tons,8registres,2sorties par voie ; atténuation4bits et période10bits.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Constantes évaluées à compilation.
- **Cette granularité est-elle nécessaire ?** Aucun travail par échantillon ajouté.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Offsets et dimensions préparés pour tous les lots.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Aucune acquisition.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Aucune frontière temporelle modifiée.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Expressions dérivées partagées ; pas de recalcul des mêmes offsets à chaque accès.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de lecture de configuration.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** Distance retenue une seule fois dans l’instance au lieu d’un masque reconverti.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Pas de notification.
- **Les états dérivés sont-ils invalidés précisément ?** Pas de cache mutable.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas de RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** Masques de Write et format du contexte partagés.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Offsets calculés avec sizeof(int), ContextSize168 ; valeurs de profils inchangées.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas d’accès ajouté.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Les helpers du contexte traitent les tableaux bornés ; pas de média.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Pas de conversion exécutée par le fichier.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Pas d’allocation par constante.
- **Les capacités et buffers sont-ils réutilisés correctement ?** Dimensions des tableaux d’instance partagées.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** Pas de buffer de sortie possédé par le fichier.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache ou clé.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Deux constantes de masques inutiles retirées.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** Indices correspondent à4voies,8registres et16atténuations.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.
- **Les données consommées sont-elles retirées exactement une fois ?** Pas de consommation.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pas de file.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** InputClockDivider16 exprime l’unité du modèle ; multiplicateur fourni par le montage.
- **Les reliquats et dépassements sont-ils conservés correctement ?** Relatifs de clocks dans l’état, pas dans les constantes.
- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance calculée ici.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Valeurs et phases des profils conservées.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** ContextSize n’est pas un quantum temporel.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Constantes immuables partagées ; phases par instance.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucune synchronisation.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource externe.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication mutable.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Offsets et limites dépendent d’autres constantes.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de parallélisme.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD applicable.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** Pas de publication.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Distance1pourDiscrete et3pourIntegrated conservée après suppression de la correspondance intermédiaire ; aucune modification de récurrence.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de helper natif.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun effet déclaré.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Signature et taille de contexte inchangées.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Synthèse à logique fixe ; pas de faux dynarec.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Constructeur/reset/codec consomment les mêmes limites.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de ressource recréée.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune référence mutable.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception dans le fichier.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucun repli.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Bornes partagées entre constructeur et codec ; pas de nouveau contrôle par lot.
- **Les validations nécessaires sont-elles placées au bon niveau ?** La borne du multiplicateur protège les produits préexistants ; pas de nouvelle valeur arbitraire introduite.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Constructeur, état et bruit actualisés ensemble ; aucun masque obsolète utilisé.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** _noiseBitMask et ses deux constantes retirés ; pas d’alias ajouté.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** ContextSize reste le seul membre public de ce fichier de constantes, comme contrat de buffer.
- **La documentation décrit-elle le fonctionnement conservé ?** 96réponses reprises ; modèle familial non confondu avec la référence matérielle SN76489A ; aucun build/test ni gain de vitesse annoncé.

## Fichier : Enums/Sn764xx.Profile.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Sélection du profil logiciel de synthèse.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Modèle familial sans référence physique précise ; l’enum ne décrit pas une puce autonome supplémentaire.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucun nom de machine dans les profils.
- **Respecte-t-il les API publiques et le sens des dépendances ?** Aucune référence vers une autre puce.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Constructeur, état, codec, SoundUnit SegaEmu et tests utilisent ce type.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas d’enum concurrente du même rôle.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Les deux valeurs ont des usages de comportement et tests ; seule Discrete est sélectionnée par SegaEmu pour le modèle familial.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Profile indique une configuration logicielle, pas une référence matérielle.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Un seul enum de profils.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Pas de classe ou fichier auxiliaire ajouté.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Namespace corrigé vers SN764xx.Enums, type public car paramètre du constructeur.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Déplacé de Contracts vers Enums ; ancien dossier vide supprimé.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Valeurs0/1 rendues explicites pour conserver le format des contextes.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Noms invariants de code ; XML indique qu’ils ne sont pas des références physiques.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Profil fourni à construction, conservé dans l’instance puis vérifié au chargement du contexte.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Aucun wrapper.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** La machine choisit un profil ; le modèle n’appelle aucun autre circuit.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les deux valeurs passent par le même constructeur et les mêmes générateurs.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans l’enum.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Deux seules valeurs acceptées au constructeur ; codes du contexte doivent correspondre à l’instance.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de méthode.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Pas de traitement à fusionner.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de branche machine dans l’enum.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Pas de recherche.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle.
- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Codes explicites0et1, valeurs inconnues rejetées par le constructeur.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Lecture à construction et capture/restauration.
- **Cette granularité est-elle nécessaire ?** Configuration stable par instance.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Profil retenu et dérivés préparés une seule fois.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Aucune acquisition.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Pas de frontière temporelle modifiée.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Dérivés du profil calculés au constructeur, pas dans l’enum.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de configuration relue ici.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** Type conservé pour identifier le contexte ; paramètres dérivés servent aux pas rapides.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Aucune notification.
- **Les états dérivés sont-ils invalidés précisément ?** Profil readonly, aucune invalidation.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas de RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** Pas d’effet de registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Valeurs sérialisées0/1 conservées.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de lecture/écriture ajoutée.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Conversion vers int seulement dans le codec existant.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de l’enum.
- **Les capacités et buffers sont-ils réutilisés correctement ?** Même instance de synthèse réutilisée.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** Pas de buffer.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Profil fait partie de la compatibilité du contexte.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Pas de reconstruction.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Aucun stockage mutable dupliqué.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Aucune éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** Pas de tableau indexé par une valeur non validée.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.
- **Les données consommées sont-elles retirées exactement une fois ?** Pas de consommation.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pas de file.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Pas d’événement.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Valeur immutable de chaque instance.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucune synchronisation.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Aucune ressource.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication mutable.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Dérivés du profil déterminés à construction.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de parallélisme.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD applicable.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** Pas de publication.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Valeurs numériques et branches de comportement conservées.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de helper natif.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun effet déclaré.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Contexte vérifie le profil avant chargement.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Profil fixé à construction ; restauration refuse celui d’un autre profil.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de recréation de ressource.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune référence à une autre instance.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception dans l’enum.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Pas de repli.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Pas de journal.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Validation dans le constructeur et la compatibilité du contexte.
- **Les validations nécessaires sont-elles placées au bon niveau ?** Valeurs explicites évitent une réorganisation implicite du format.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Imports source, tests et alias PsgType SegaEmu corrigés vers Enums.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Ancien fichier/dossier Contracts retirés.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Paramètre public toujours du même enum, déplacé dans son namespace approprié.
- **La documentation décrit-elle le fonctionnement conservé ?** 96réponses reprises ; deux profils conservés, aucun build/test exécuté.

## Fichier : Services/Sn764xx.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Construction et reset du modèle de synthèse.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Modèle logiciel de famille, sans puce physique précise fixée.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Profils de comportement mais aucune cartographie, fréquence ou machine codée en dur.
- **Respecte-t-il les API publiques et le sens des dépendances ?** Aucun appel à une autre puce ; BandLimitedBuffer est un service générique de sortie emprunté.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** SoundUnit SegaEmu construit Discrete pour SG-1000/SC-3000 ; Integrated a des usages de tests.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Le modèle concret SN76489A à bus/READY est distinct ; aucune équivalence matérielle déclarée.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Champs et paramètres consommés ; distance de taps désormais déterminée une fois au constructeur.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Profils validés ; pas de compilation conditionnelle.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Sn764xx signale une famille, pas une référence physique inventée.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Construction et reset ; champs readonly déplacés vers State.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Un constructeur partagé ; pas de nouvelle couche de sélection machine.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Namespace de famille, classe publique et champs privés.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Service dans Services ; tous les champs privés réunis dans State ; enum dans Enums.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Dimensions et limites via Constants ; reset silencieux déterministe documenté.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Commentaires XML non visibles ; aucun message de log ou d’erreur personnalisé.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Construction une fois par moteur, reset sur commande propriétaire.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Entrée directe vers Reset après validation.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Le modèle ne connaît pas la machine ni le VDP ; ce dernier possède son propre module intégré.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** Deux profils rejoignent les mêmes méthodes et utilisent des paramètres dérivés stables.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Pas de callback vers une autre puce ; sortie via le buffer générique emprunté.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Buffer non nul, multiplicateur valide et profil connu ; reset initialise les tableaux.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de relais vide.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Paramétrage des différences regroupé à construction plutôt que dans les pas.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de cas machine dans le chemin courant.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Dérivés readonly évitent des décisions répétées de profil.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Boucles bornées aux4voies.
- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours des canaux inutilisé sans rôle : chaque phase est initialisée.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche imbriquée.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Dimensions constantes ; multiplicateur validé avant produit checked du ratio.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Construction/reset occasionnels, pas par sample.
- **Cette granularité est-elle nécessaire ?** Initialisation stable.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Table et paramètres de profil préparés une fois.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Buffer et tableaux conservés pendant la vie du modèle.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Reset remet une origine relative et états déterministes, pas une mise sous tension matérielle exacte.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Profil transformé en période zéro, largeur du bruit et distance de taps une fois.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de lecture répétée de configuration par le constructeur.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** Dérivés readonly servent au chemin courant et compatibilité du contexte.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Aucune notification.
- **Les états dérivés sont-ils invalidés précisément ?** Reset réinitialise deltas/phases, sans reconstruire la table.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas de RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** Registres reset à silence ; aucune opération de média.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Dimensions du modèle et ratio de clocks cohérents avec les constantes.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas d’accès ajouté par déplacement des champs.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Array.Clear pour stockage contigu existant.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie de buffer.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Paramètres convertis une fois en ratio/configuration.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Tableaux alloués à construction ; aucune allocation nouvelle au reset.
- **Les capacités et buffers sont-ils réutilisés correctement ?** Stockage réutilisé.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** Initialisation en place.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Profil/ratio sont conditions de chargement du contexte.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Table Volumes partagée.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Masque intermédiaire supprimé ; distance retenue directement.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation globale.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** 4voies et8registres correspondent aux tableaux.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.
- **Les données consommées sont-elles retirées exactement une fois ?** Pas de consommation.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pas de file.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise de file.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Ratio d’entrée fourni par le montage ; aucun budget CPU imposé.
- **Les reliquats et dépassements sont-ils conservés correctement ?** Reset remet clocks et phases relatives à zéro.
- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance externe calculée ici.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Pas d’événement interpuce.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum machine.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** État par instance ; buffer emprunté au propriétaire.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Pas de verrou ou atomic.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Le modèle ne détruit pas le buffer fourni.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Aucune utilisation simultanée d’une même instance prévue.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Les dérivés dépendent du profil ; sorties futures des phases reset.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de parallélisme ajouté.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Aucun SIMD ou nouvelle optimisation mesurée.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** Configure applique explicitement les niveaux hôtes après modification de ChannelVolumes.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Valeurs et reset conservés ; simplification du paramètre bruit et rangement seulement.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de helper natif.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun effet déclaré.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Contexte vérifie profil et ratio.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Synthèse à logique fixe, pas de dynarec.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Reset réinitialise tableaux, silence, bruit, latch et clocks.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun stream/thread/handle possédé ; le buffer est emprunté.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Table immuable conservée.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de réallocation au reset.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** La référence de buffer reste readonly et appartient au même propriétaire.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Exceptions pour paramètres invalides seulement.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucun catch/repli.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Validation de construction hors chemin fréquent.
- **Les validations nécessaires sont-elles placées au bon niveau ?** Profil et multiplicateur validés avant leur emploi ; pas de contrôle répété ajouté dans les générateurs.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Constructeur/state/bruit suivent le nouveau champ ; noms des champs déplacés inchangés.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Deux déclarations retirées du service ; aucun doublon.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** API publique inchangée hors namespace approprié de l’enum ; ChannelVolumes documenté.
- **La documentation décrit-elle le fonctionnement conservé ?** 96réponses reprises ; aucun build/test ; pas de gain de vitesse annoncé ni de référence matérielle fixée artificiellement.

## Fichier : Services/Sn764xx.Registers.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Décodage des écritures de registres du modèle familial.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Implémentation logicielle paramétrée de famille, sans puce physique précise fixée.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Pas de branche machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** Aucune référence vers une autre puce.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** SoundUnit.WritePsg appelle Write ; tests exercent les deux profils.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Un décodeur pour l’octet latch et les données de continuation.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Index, données, phase et niveaux différés utilisés.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Registers décrit les opérations.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Décodage et effets liés aux mêmes registres.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Un seul point Write ; pas de second décodeur.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** API publique Write, état privé ; namespace de famille.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Service dans Services ; pas de format de média.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Masques, indices et dimensions nommés.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible/log.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Une fois par écriture PSG, avec timestamp fourni par le montage.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Synchronize rejoint la cadence du modèle ; pas de wrapper ajouté.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Le troisième ton utilisé par le bruit est dans la même instance ; aucune autre puce.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** Même méthode pour latch et continuation.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Pas de callback de puce ; deltas préparés dans l’état, sortie générique au prochain passage.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Synchronisation avant changement de registre ; sélection mémorisée si bit7 nul.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de relais vide.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Période et amplitude ont des effets différents, branchement utile.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de cas machine.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Index de canal calculé directement.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Aucune boucle.
- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Sélection0..7 et canal0..3 ; période10bits ; bruit3bits ; atténuation4bits.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par accès de registre.
- **Cette granularité est-elle nécessaire ?** Chaque écriture peut changer sélection, phase bruit ou niveau ; pas de fusion aveugle.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** La synthèse précédente est traitée avant l’écriture.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Table et paramètres de profils conservés.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Timestamp rejoint Synchronize avant mutation ; aucune nouvelle granularité ajoutée.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Incrément reconstruit uniquement quand le diviseur concerné est écrit.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Registres et niveaux directs.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** Incréments et deltas sont des dérivés utiles à la synthèse par événements.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Ton2 met à jour bruit lié ; contrôle bruit recalcule sa source et réinitialise le décalage.
- **Les états dérivés sont-ils invalidés précisément ?** Pas d’invalidation globale.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas de RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** Réinitialisation du bruit et latch conservés ; volume ne remplace pas un registre de période.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Données utiles masquées ; bits hauts d’un uint ignorés par le protocole de registre.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de lecture répétée d’une puce distante.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Conversions entières depuis les bits utiles.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de tableau/objet/delegate.
- **Les capacités et buffers sont-ils réutilisés correctement ?** Stockage de registres et deltas réutilisé.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** Écriture directe des dérivés puis du registre.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache de code.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Table Volumes réutilisée.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de stockage dupliqué ajouté.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Compteur bruit aligné sur ton2 lors de sélection de ce mode ; changement de période suivant conserve le compteur existant.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** Indices et nibble d’atténuation bornés.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO ; les deltas sont des changements de niveau en attente de synthèse.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation de file dans ce fichier.
- **Les données consommées sont-elles retirées exactement une fois ?** Deltas ajoutés une fois à leurs accumulateurs.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Synchronize traite l’ancien état avant l’écriture.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise de file.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Le timestamp appartient au montage ; synchronisation traite le préfixe avant l’écriture.
- **Les reliquats et dépassements sont-ils conservés correctement ?** Compteurs conservés sauf l’alignement de bruit explicitement prévu par le modèle.
- **Recalcule-t-on inutilement les prochaines échéances ?** Pas de calcul d’échéance CPU.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune attente de bus matériel READY dans ce modèle familial.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Registres changés après la synthèse du préfixe ; deltas publiés selon sa grille de clocks.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum machine.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** État de registre par instance.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucune synchronisation interthread.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource acquise.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Appels exclusifs du propriétaire ; pas d’accès concurrent ajouté.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Continuation dépend de la dernière sélection ; bruit lié dépend de l’incrément du ton2.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de parallélisation ajoutée.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD applicable au décodage d’un octet.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** Deltas peuvent attendre le prochain passage de synthèse, conformément au modèle existant.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Masques et ordre des effets conservés ; aucune nouvelle équivalence avec le SN76489A à bus/READY affirmée.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de helper natif.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun effet déclaré.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation native.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de sortie native.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec de circuit fixe.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Reset initialise registre/latch/bruit ; contexte garde phases et deltas.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Pas de ressource.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Table conservée.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de réallocation.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune référence externe à une autre puce.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception comme contrôle normal.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucun catch/repli.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Masques suffisent aux indices ; pas de validation répétée ajoutée.
- **Les validations nécessaires sont-elles placées au bon niveau ?** Plages de contexte validées au chargement ; niveaux hôtes traités dans Configure/SetVolume à vérifier à leur passage.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Imports de profil et namespaces restent cohérents après déplacement enum.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Un seul décodeur ; pas d’alias ajouté.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** API d’écriture conservée ; registres non exposés par accès direct.
- **La documentation décrit-elle le fonctionnement conservé ?** 96réponses reprises ; aucune correction supplémentaire dans ce fichier ; pas de build/test exécuté.

## Fichier : Services/Audio/Sn764xx.Audio.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Préparation des niveaux stéréo et publication de deltas dans le buffer générique.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Fonction de sortie du modèle logiciel familial, sans référence de puce physique fixée.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Pas de machine codée en dur ; niveaux hôtes fournis par le consommateur.
- **Respecte-t-il les API publiques et le sens des dépendances ?** BandLimitedBuffer est un service générique emprunté, pas une autre puce.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** SoundUnit.ConfigurePsg et Write utilisent Configure/SetVolume ; générateurs publient via AddDelta.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Un SetVolume commun aux écritures d’atténuation et à la configuration.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Niveaux, pan, préampli et qualité ont des consommateurs.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Deux modes de rééchantillonnage sélectionnés par HighQuality, tous deux utilisés.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Audio décrit niveaux et publication.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Méthodes du même chemin de sortie.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** SetVolume partagé ; AddDelta centralise le choix de qualité.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Configure public, helpers privés ; namespace de famille.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Service dans Services/Audio ; données dans State.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Échelles100, dimensions et masques nommés ; bits de pan désignent les voies.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** XML précise des pourcentages non négatifs et l’application par Configure ; aucun texte utilisateur/log.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Configure aux changements de réglage, SetVolume aux écritures ou configure, AddDelta aux événements sonores.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Pas de nouvelle couche ; accès au buffer réutilisé.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Machine fournit le buffer ; aucune autre puce appelée.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** Volume/pan calculés une seule fois puis utilisés par tons et bruit.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Pas de callback matériel ; le buffer reçoit les deltas.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Correction : niveaux non négatifs, gains représentables ; validation avant Synchronize.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Les helpers font calcul et publication, pas de simple relais vide.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Gain préparé aux changements, pas recalculé dans chaque basculement.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Calcul large/validation sur Configure ; multiplication de volume aux écritures, pas par sample.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Amplitudes actives stockées pour réutilisation.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Deux boucles bornées aux4voies : préparer puis appliquer après validation/synchronisation.
- **Recommence-t-elle un parcours déjà effectué ?** Deux phases nécessaires pour ne pas appliquer un réglage partiel en cas d’erreur.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Aucune recherche imbriquée.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** 8gains temporaires, indices bornés ; pleine amplitude vérifiée avant conversion int.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Configuration occasionnelle ; AddDelta aux changements de niveau.
- **Cette granularité est-elle nécessaire ?** Les paramètres stables sont préparés hors synthèse.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Huit gains préparés ensemble sur pile puis copiés dans l’état.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Buffer, table et tableaux conservés.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** L’ancien état est synchronisé avant engagement du nouveau gain ; entrée invalide ne fait pas avancer le modèle.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de recalcul des gains par événement sonore.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Table Volumes obtenue une fois dans Configure.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** Deltas/niveaux/amplifications ont des rôles distincts ; pas de nouveau cache.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** SetVolume accumule uniquement l’écart quand la voie est haute.
- **Les états dérivés sont-ils invalidés précisément ?** Pas d’invalidation globale.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas de RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** Registres d’atténuation gardés séparés des niveaux hôtes.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Pan extrait8bits par voie et sortie ; données d’atténuation masquées par le décodeur.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de lecture externe répétée.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** CopyTo de8gains préparés, sans copie du buffer audio.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie du buffer de sortie.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Correction des produits avant division : intermédiaires64bits évitent une inversion de signe lorsque le résultat final est représentable.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Span stackalloc8entiers à Configure, aucune allocation de tableau par configuration ; pas d’allocation par delta.
- **Les capacités et buffers sont-ils réutilisés correctement ?** Stockage de sortie emprunté et réutilisé.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** Gains engagés dans leur tableau puis deltas écrits directement.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache de code.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Table d’amplitudes réutilisée.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de double table de niveaux.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Réglages remplacés lors de Configure ; pas de reconstruction globale.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** 4voies×2sorties, indices bornés par les constantes.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Deltas accumulés par voie ; pas de FIFO dans le fichier.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation silencieuse ajoutée : gain non représentable refusé au lieu d’enrouler un entier.
- **Les données consommées sont-elles retirées exactement une fois ?** L’actualisation ajoute la différence nouveau−ancien pour la voie haute.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Synchronize consomme les effets antérieurs avant le changement de gains.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de boucle d’attente.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Timestamp fourni par le montage ; Configure synchronise le préfixe valide.
- **Les reliquats et dépassements sont-ils conservés correctement ?** Deltas antérieurs et phases ne sont pas effacés.
- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance CPU.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Validation, synchronisation ancien état, engagement gains puis deltas : ordre explicite.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum machine.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Gains et deltas par instance ; buffer possédé par l’appelant.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucun verrou ou atomic.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de destruction du buffer emprunté.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Coordination assurée par le propriétaire ; pas d’usage concurrent introduit.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Nouveaux niveaux dépendent du préampli et des pourcentages ; delta dépend de l’ancienne amplitude.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de parallélisme ajouté pour4voies.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD sans mesure.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** Les deltas restent différés sur la grille sonore existante.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Exemple source :2800×1000000 débordait avant /100 ; intermédiaire64bits donne28000000. Divisions entières et résultats usuels conservés ; aucun test d’exécution effectué.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de helper natif.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun effet déclaré.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de sortie native.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec de circuit fixe.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Configure utilise les instances/tableaux existants ; reset/chargement conservent leurs responsabilités.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource externe acquise ; stockage temporaire sur pile.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Table conservée.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de réallocation au reset introduite.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Buffer readonly de la même instance.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Exceptions pour niveaux invalides/non représentables, hors synthèse valide.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucun repli ou clamp qui masquerait un gain débordé.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Validation de représentabilité faite avant synchronisation, pas répétée par événement sonore.
- **Les validations nécessaires sont-elles placées au bon niveau ?** Les produits sont larges avant division ; bornes dérivées du type de sortie et de l’amplitude maximale de table, sans seuil arbitraire.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Signature Configure et consommateurs inchangés ; commentaire ChannelVolumes mis en cohérence.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Un seul calcul de niveau partagé ; pas d’adaptateur ajouté.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** API de mixage conservée, aucun registre privé exposé.
- **La documentation décrit-elle le fonctionnement conservé ?** 96réponses reprises ; correction arithmétique et préparation atomique des gains ; aucune compilation/test/performance exécuté.

## Fichier : Services/Audio/Sn764xx.Noise.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Évolution du bruit et production de ses transitions sonores.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Modèle familial paramétré, sans référence physique précise.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucun choix machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** Ton lié et bruit appartiennent au même modèle ; aucun autre composant matériel appelé.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Update est le consommateur ; profil et registre déterminent la récurrence.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Un seul moteur pour les deux profils.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Masque intermédiaire retiré ; distance de taps directement conservée.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Noise décrit la responsabilité.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Récurrence, phase et deltas du même générateur.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Aucun fichier auxiliaire ajouté.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Helper privé dans le même type.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Service dans Services/Audio ; données dans State.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Indices/mode/bit nommés ; distance configurée une fois.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun log ou texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Par lot de synthèse lorsque le prochain événement bruit précède la date cible.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Accès aux paramètres dérivés sans reconversion du masque.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Aucune autre puce appelée.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les deux profils partagent le même parcours, avec largeur et taps spécifiques.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Deltas vers buffer générique, pas de callback matériel.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Incrément positif préparé à construction/écriture ; horodatage suivant conservé.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de relais vide.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Phase et récurrence regroupées ; publication dans AddDelta partagé.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de cas machine.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Changement de bit calculé directement comme différence nouveau−ancien.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Chaque tour avance le timestamp de l’incrément ; changement de décalage sur polarité positive.
- **Recommence-t-elle un parcours déjà effectué ?** Pas de scan.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche imbriquée.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Incrément positif validé par le codec ; les limites de timestamp seront vérifiées dans Timing, propriétaire des entrées.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par événement de bruit, pas par cycle d’entrée individuel.
- **Cette granularité est-elle nécessaire ?** Récurrence dépendante du pas précédent.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Les clocks jusqu’à la prochaine transition sont sautées par leur incrément.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Paramètres stables réutilisés.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Transitions gardent leur timestamp et leur phase de polarité.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Distance de taps non recalculée par lot ; retenue à construction.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Registre de mode lu pour la récurrence.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** Phase, décalage et compteur nécessaires au prochain lot.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Incrément modifié aux registres concernés.
- **Les états dérivés sont-ils invalidés précisément ?** Pas d’invalidation globale.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas de RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** Effets de reset du décalage appliqués par le décodeur de registres.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Profil Discrete15bits, Integrated16bits ; taps1ou3 ; bit de sortie0.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas d’accès ajouté.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Calcul entier conservé.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de tableau/objet/delegate.
- **Les capacités et buffers sont-ils réutilisés correctement ?** Stockage de phase réutilisé.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** Niveau différentiel directement envoyé au buffer.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache de code.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Paramètres dérivés réutilisés.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Masque intermédiaire supprimé.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** NoiseChannelIndex3 et deux sorties par voie.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation de file dans ce fichier.
- **Les données consommées sont-elles retirées exactement une fois ?** Chaque transition est envoyée une fois à son timestamp.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Phase et prochain timestamp conservés entre lots.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise de file.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Avance par incrément exprimé dans les unités du montage.
- **Les reliquats et dépassements sont-ils conservés correctement ?** Dépassement du lot conservé dans le prochain timestamp.
- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance CPU.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Polarité puis éventuel décalage puis delta ; ordre conservé.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum machine.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** État bruit par instance.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucune synchronisation.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Buffer emprunté ; propriétaire assure l’exclusivité.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Chaque décalage dépend du précédent.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de parallélisme ajouté.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de table de saut ou SIMD ajouté sans mesure.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** Les deltas doivent garder les dates de transition.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Récurrence conservée ; profil familial ne prétend pas reproduire les deux étages de sortie du modèle SN76489A concret.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de helper natif.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun effet déclaré.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Reprise via compteur/décalage/polarité, pas de continuation native.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec de circuit fixe.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Reset initialise graine et polarité ; codec restaure phases/deltas.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Pas de ressource.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de réallocation.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence à une autre puce.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Aucune exception comme flux normal.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucun catch/repli.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Pas de nouveau contrôle par événement.
- **Les validations nécessaires sont-elles placées au bon niveau ?** Incrément validé au chargement ; bornage temporel de l’entrée traité dans Timing.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Nouveau champ distance partagé par constructeur, état et générateur.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Ancienne comparaison masque→distance retirée.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Générateur reste privé ; aucun accès interne exposé.
- **La documentation décrit-elle le fonctionnement conservé ?** 96réponses reprises ; algorithme inchangé, aucune mesure de vitesse ou exécution de test.

## Fichier : Services/Audio/Sn764xx.Timing.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Synchronisation relative, synthèse jusqu’à une date et clôture de frame.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Modèle logiciel de famille, sans puce physique précise fixée.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucun budget CPU ou politique de thread machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** Aucune autre puce appelée ; sortie vers service générique de buffer.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Write/Configure/EndFrame utilisent Synchronize ; Update traite les quatre voies.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Un même Update partagé.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Clocks, compteurs, deltas et ratio tous consommés.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Timing décrit cadence et origine de frame.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Méthodes du même transport temporel.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Synchronize partage la progression ; générateurs spécialisés dans leurs fichiers.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** EndFrame public, helpers privés ; namespace de famille.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Service dans Services/Audio ; nouvelle borne dérivée dans State et construction.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Ratio/dimensions nommés ; borne dérivée d’int.MaxValue et de l’incrément maximal, pas d’un seuil matériel inventé.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** XML documente les unités/limites ; aucun texte utilisateur/log.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Préfixe traité avant chaque modification de registres/gains et à fin de frame.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Accès aux générateurs directs.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Le troisième ton et le bruit restent dans la même instance.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** Même progression depuis les entrées publiques.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Pas de callback matériel ; le buffer reçoit les deltas.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Correction : une date qui peut enrouler les compteurs est refusée avant Update.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de relais vide.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Fin de frame doit synchroniser avant changement d’origine ; séquence conservée.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Validation à l’entrée Update, pas par transition.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Prochain timestamp conservé par chaque générateur.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Chaque événement avance d’un incrément positif.
- **Recommence-t-elle un parcours déjà effectué ?** Les voies dont la prochaine date est déjà après la cible sont sautées.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche imbriquée.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Correction d’une non-terminaison : cible uint.MaxValue et pas multiples de16 ne peuvent se rejoindre après enroulement ; les dates sont désormais bornées avant parcours.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Seulement quatre voies, pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par événements de tons/bruit et frontières d’écriture/frame.
- **Cette granularité est-elle nécessaire ?** Pas de traitement individuel de tous les clocks d’entrée.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Synchronize arrondit à la grille du ratio ; sauts par incréments des générateurs.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Paramètres, tableaux et buffer réutilisés.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Registres changés après traitement du préfixe ; deltas en attente publiés avant progression de la voie.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Si la grille a déjà atteint la date, Synchronize retourne immédiatement.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** État local uniquement.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** _maximumFrameTimestamp précalculé à construction évite de reconstruire la limite à chaque événement.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Deltas vidés après publication.
- **Les états dérivés sont-ils invalidés précisément ?** Aucun cache global.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas de RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** Pas d’effet de registre rejoué.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Origine relative soustraite aux clocks/compteurs à EndFrame ; ratio préserve l’unité.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Deltas consommés une fois, pas relus depuis une autre puce.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs mémoire.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie de buffer.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Casts int/uint existants protégés par le domaine temporel ajouté.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de tableau/objet/delegate dans Update.
- **Les capacités et buffers sont-ils réutilisés correctement ?** Stockage de phase réutilisé.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** Deltas directement ajoutés au buffer emprunté.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache de code.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Phases existantes réutilisées.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Aucun second état de générateur.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** Quatre voies et huit valeurs stéréo, bornes constantes.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Accumulateurs de deltas, pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation de file dans ce fichier.
- **Les données consommées sont-elles retirées exactement une fois ?** Chaque delta en attente publié puis mis à zéro une fois.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Origine temporelle conservée entre frames.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas d’attente bloquante.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Les générateurs avancent dans les unités du ratio ; EndFrame change l’origine sans rejouer les événements.
- **Les reliquats et dépassements sont-ils conservés correctement ?** Dépassements de cible conservés ; restauration autorise la marge ratio−1 du curseur arrondi.
- **Recalcule-t-on inutilement les prochaines échéances ?** Pas de budget CPU calculé.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Publication des deltas antérieurs puis progression de chaque voie, ordre existant conservé.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** La frame est une origine de temps fournie par le montage, pas un quantum CPU imposé.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** État propre à l’instance.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucune synchronisation ajoutée.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource acquise.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Appels exclusifs du propriétaire ; pas d’usage multithread ajouté.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Prochain événement dépend du compteur précédent ; les voies contribuent au même buffer.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de parallélisme ajouté.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD sans mesure.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** Les deltas restent datés sur la même grille.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Nouvelles dates rejetées si elles peuvent déborder la représentation ; domaine valide et phases conservés. Borne et marge de curseur appliquées aussi au codec.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de helper natif.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun effet déclaré.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Reprise via compteurs relatifs, pas de continuation native.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec de circuit fixe.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Reset donne origine0 ; EndFrame conserve phases ; codec valide le domaine restauré.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Pas de ressource.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de réallocation.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence à une autre instance.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Exception pour date hors domaine avant mutation ; pas de contrôle de flux dans les boucles valides.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucun catch/repli ou clamp silencieux.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Un contrôle à l’entrée Update seulement ; le chemin déjà synchronisé ne le répète pas.
- **Les validations nécessaires sont-elles placées au bon niveau ?** Borne dérivée à construction ; contexte accepte le curseur arrondi jusqu’à borne+ratio−1.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Constructeur/state/cadence/codec mis à jour ensemble ; signatures publiques conservées.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Pas de second moteur temporel ajouté.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Limite de représentation documentée, pas de nouvelle fréquence machine imposée.
- **La documentation décrit-elle le fonctionnement conservé ?** 96réponses reprises ; non-terminaison identifiée par analyse des compteurs et du buffer silencieux ; aucun test/build ou benchmark exécuté.

## Fichier : Services/Audio/Sn764xx.Tone.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Production des transitions d’une voie de ton.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Modèle familial paramétré, pas une référence physique précise.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucun choix machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** Aucune autre puce appelée.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Update appelle le helper pour les trois voies de ton.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Un seul parcours de ton par voie.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Index, dates, incrément, polarité et sorties utilisés.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Tone décrit le traitement.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Dates et transitions du même oscillateur.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Une méthode partagée pour les trois voies.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Helper privé, namespace de famille.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Service dans Services/Audio.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Dimensions et échelle par constantes ; signe±1 représente la polarité.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Pas de texte visible.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Par lot lorsque la prochaine transition précède la cible.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Appel direct.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Pas de routage externe.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** Les trois voies utilisent la même méthode avec leur index.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Deltas vers buffer générique, pas de callback matériel.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Index0..2, incrément positif et date validés par les entrées/codec.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de relais vide.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Date, polarité et publication restent dans le même parcours.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Aucun cas machine.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Valeurs stables chargées en locaux avant la boucle.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Timestamp augmenté d’un incrément positif à chaque tour.
- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours des clocks sans transition.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche imbriquée.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** La borne ajoutée à Update laisse représentable la prochaine addition ; la boucle ne dépend plus d’un enroulement signé.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par transition, pas par cycle d’entrée individuel.
- **Cette granularité est-elle nécessaire ?** Chaque transition peut modifier le signal.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Saut direct au prochain basculement.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Incrément et amplitudes lus une fois pour le lot.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Les timestamps publiés ne sont pas regroupés au-delà de leur observation.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Période et amplitudes préparées aux écritures.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Lectures stables sorties de la boucle.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** Locaux évitent de reprendre les mêmes champs par événement.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Changement de volume/diviseur via le chemin synchronisé.
- **Les états dérivés sont-ils invalidés précisément ?** Pas de cache global.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas de RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** Pas d’effet de registre rejoué.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Index de canal et offset stéréo bornés.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de lecture externe.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Produits de signe±1 et amplitude non négative.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de tableau/objet/delegate.
- **Les capacités et buffers sont-ils réutilisés correctement ?** Stockage de phase réutilisé.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** Deltas directement ajoutés au buffer.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de cache de code.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Dérivés préparés réutilisés.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Aucune table dupliquée.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** Trois voies, deux amplitudes par voie.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation de file dans le helper.
- **Les données consommées sont-elles retirées exactement une fois ?** Une publication par transition.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Dépassement du lot retenu comme prochaine date.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise de file.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Prochain timestamp avancé une fois par basculement.
- **Les reliquats et dépassements sont-ils conservés correctement ?** Date au-delà de la cible et polarité gardées pour le lot suivant.
- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance CPU.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Inversion de polarité puis delta à la date courante.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum machine.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Phase et amplitudes par instance.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucune synchronisation.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Propriétaire exclusif.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Chaque polarité dépend de la précédente.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de parallélisme ajouté.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD sans mesure.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** Les deltas doivent garder les dates de transition.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Boucle et signe conservés ; la validation d’entrée évite les dépassements de représentation.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de helper natif.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun effet déclaré.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Reprise via compteur/polarité, pas de continuation native.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec de circuit fixe.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Reset initialise phase ; codec conserve les compteurs/polarités.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Pas de ressource.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de réallocation.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Pas de référence à une autre instance.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception comme contrôle fréquent dans la boucle.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucun catch/repli.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Date validée une fois au propriétaire Update, pas par transition.
- **Les validations nécessaires sont-elles placées au bon niveau ?** Incrément positif issu des registres/du codec.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Même signature et consommateurs internes.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Un seul helper de ton.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Pas d’accès aux oscillateurs internes exposé.
- **La documentation décrit-elle le fonctionnement conservé ?** 96réponses reprises ; aucune correction supplémentaire dans ce fichier ; aucun test/build exécuté.

## Fichier : State/Sn764xx.Context.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Codec binaire du modèle de synthèse.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Modèle familial paramétré, pas un contexte de machine complète.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Pas de CPU, VDP ou sortie hôte possédé par le codec.
- **Respecte-t-il les API publiques et le sens des dépendances ?** Aucun appel à une autre puce ; buffer restauré séparément par le propriétaire.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** SoundUnit et tests utilisent Save/CanLoad/LoadContext.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Un seul codec de ce modèle ; SoundUnit compose son état matériel et ses buffers.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Tous les champs écrits sont lus ou vérifiés ; paramètres de profil et ratio contrôlent la compatibilité.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Aucune variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Context décrit le codec.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Capture, validation et restauration du même modèle.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Helpers d’entiers/tableaux partagés dans le même fichier.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** API publique de contexte ; helpers privés.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Codec dans State, enum dans Enums.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Offsets nommés, dont DeltasOffset ajouté pour la zone existante ; taille168conservée.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Exceptions standard sans nouveau message propre.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Aux captures/restaurations machine et tests.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** CanLoad préalable du propriétaire puis validation propre à Load conservent sécurité des deux points d’entrée.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** SoundUnit restaure le buffer après la partie PSG ; le chargement du PSG n’injecte aucun delta.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** Même codec depuis tests et route réelle.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback dans la restauration.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Taille, signature, profil, ratio, registres, phases et niveaux vérifiés avant mutation.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Helpers lisent/écrivent effectivement les valeurs.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Validation séparée de l’engagement ; nécessaire pour un rejet sans mutation.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Chemin froid de contexte, pas par échantillon.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Offsets donnent un accès direct.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Parcours bornés aux8registres,4phases et8niveaux/deltas.
- **Recommence-t-elle un parcours déjà effectué ?** Contrôles structurels et cohérence ont des rôles distincts.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche imbriquée.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Compteurs positifs/relatifs validés ; curseur interne borné avec marge d’arrondi ratio−1 ; deltas désormais vérifiés contre le niveau courant.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Par opération de contexte.
- **Cette granularité est-elle nécessaire ?** L’état doit correspondre au même instant que le buffer propriétaire.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Écriture séquentielle des petits tableaux.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Buffer reçu et stockage d’instance réutilisés.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** SoundUnit compose PSG puis buffers ; la phase partielle et les deltas restent persistés.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Incréments recalculés pour valider leur cohérence avec les registres.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Profil/ratio comparés au propriétaire de l’instance.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** Deltas/niveaux nécessaires pour la reprise avec le buffer séparé ; gains hôtes configurés par le propriétaire.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Aucune notification lors du chargement.
- **Les états dérivés sont-ils invalidés précisément ?** Pas d’invalidation globale.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas de RAM/média.
- **Les accès aux registres matériels conservent-ils leurs effets ?** Restaurer les registres ne rejoue pas Write.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Format little-endian explicite ; offsets et dimensions constants.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Validation utilise lectures directes sur le span.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Helpers de tableaux bornés ; aucune copie du buffer audio dans le codec PSG.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Écriture directe dans le span fourni ; pas de snapshot supplémentaire.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** BinaryPrimitives fixe le boutisme.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Aucune allocation de tableau/objet/delegate dans ce codec.
- **Les capacités et buffers sont-ils réutilisés correctement ?** Les tableaux actifs sont remplis en place après validation.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** Destination finale fournie par le propriétaire.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Signature, profil et ratio représentent les conditions du format.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Aucune traduction ou table reconstruite.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de cache dupliqué.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** Offsets168octets et dimensions cohérents.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Deltas persistés, pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Correction : un delta qui implique un précédent niveau hors0..int.MaxValue est refusé.
- **Les données consommées sont-elles retirées exactement une fois ?** Load ne publie pas les deltas une deuxième fois.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Deltas gardés avec phases et niveaux ; buffer séparé garde sa propre intégration.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Reprise via le prochain Update, sans injection lors de Load.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucune clock exécutée par le codec.
- **Les reliquats et dépassements sont-ils conservés correctement ?** Clocks relatifs, dépassements et phases conservés.
- **Recalcule-t-on inutilement les prochaines échéances ?** Borne temporelle dérivée appliquée au curseur avec sa marge d’arrondi.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Restauration silencieuse avant buffer propriétaire.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** 168octets ne constituent pas un quantum temporel.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** État chargé dans une seule instance ; buffer possédé par la machine.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucune synchronisation ajoutée ; propriétaire assure l’exclusivité.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Spans empruntés, aucune ressource externe.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication concurrente.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Cohérence incréments/registres et niveaux/deltas vérifiée ensemble.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de parallélisme ajouté au petit codec.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD sans nécessité.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** Pas de publication différée supplémentaire.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Types, signature, ordre et taille conservés ; seules données hors domaine ou incohérentes sont rejetées.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de helper natif.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun effet déclaré.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Reprise via phases sauvegardées, pas de continuation native.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de sortie native.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec de circuit fixe.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Load valide avant d’écrire ; parent restaure ensuite le rééchantillonneur et ses deltas propres.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucune ressource à libérer.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Tableaux réutilisés.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Profil/ratio doivent correspondre à l’instance existante.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Exceptions pour contexte invalide, pas comme flux fréquent.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucun catch/repli ; CanLoad retourne false sans mutation.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Validation de Load conservée pour son usage autonome, même si le propriétaire prévalide tous ses composants.
- **Les validations nécessaires sont-elles placées au bon niveau ?** Correction des bornes temporelles et de cohérence des deltas avant modification de l’état ou du buffer.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Parent SoundUnit et tests conservent leurs appels ; enum namespace actualisé.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Un seul codec ; pas de lecteur historique ajouté.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** ContextSize168 et méthodes publiques conservés.
- **La documentation décrit-elle le fonctionnement conservé ?** 96réponses reprises ; source de tests de phase/deltas/buffer examinée, pas exécutée ; aucun build ou gain annoncé.

## Fichier : State/Sn764xx.State.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Déclarations de l’état privé du modèle.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Modèle logiciel de famille sans référence physique précise.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Aucun état de machine ou d’une autre puce.
- **Respecte-t-il les API publiques et le sens des dépendances ?** Dépendances : enum propre et buffer générique emprunté, pas de puce distante.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Registres, progression, sortie et codec utilisent les champs.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Pas de deuxième instance de ces tableaux.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** Ancien masque remplacé par distance utile ; borne de timestamp dérivée utilisée par cadence/codec.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** State décrit les champs.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** État privé regroupé ; deux readonly déplacés du service principal.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Pas de nouvelle classe intermédiaire.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** Champs privés, type partiel public ; namespace de famille.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans State ; enum dans Enums ; codec séparé.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Dimensions et échelles par constantes.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Aucun texte visible/log.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Mutations par constructeur, reset, registres, cadence, configuration et restauration.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Accès internes directs.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Aucune autre puce appelée.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** Tous les profils et entrées partagent les mêmes champs de l’instance.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Buffer ne représente pas un composant matériel distant.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** Invariants initialisés au constructeur et reset, validés au chargement.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de méthode de transmission.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Pas de méthodes à fusionner dans des déclarations.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Aucun traitement fréquent ajouté ici.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Paramètres dérivés readonly réutilisés.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle dans le fichier.
- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** 8registres ;4incréments/compteurs/polarités ;8sorties/deltas/gains ;4pourcentages.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Tableaux créés une fois, phases persistantes entre lots.
- **Cette granularité est-elle nécessaire ?** État nécessaire à la reprise.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Stockage réutilisé.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Pas d’acquisition par sample.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Aucune frontière temporelle imposée.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Ratio/profil transformés en paramètres stables une fois.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de configuration externe relue ici.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** Niveaux/deltas/amplifications ont des rôles distincts ; distance remplace le masque sans double représentation.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** La sortie conserve les écarts jusqu’à synthèse.
- **Les états dérivés sont-ils invalidés précisément ?** Pas de cache global.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas de RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** Registres de synthèse dans leur propre tableau.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** Dimensions partagées avec le codec.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de lecture/écriture externe ajoutée.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs ici.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie de tableau dans les déclarations.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Pas de conversion.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Tableaux à construction uniquement.
- **Les capacités et buffers sont-ils réutilisés correctement ?** Reset et restauration réutilisent les mêmes tableaux.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** Services écrivent directement les champs.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de clé ou cache de code.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Dérivés readonly réutilisés.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Deux champs readonly regroupés dans State, pas dupliqués.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Pas d’invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Pas d’éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** Dimensions constantes cohérentes.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO ; deltas accumulés par voie/sortie.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation de file dans le fichier.
- **Les données consommées sont-elles retirées exactement une fois ?** Pas de consommation ici.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Phases et deltas conservés.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise de file.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Clocks/compteurs relatifs distincts des amplitudes.
- **Les reliquats et dépassements sont-ils conservés correctement ?** Reste de grille et prochaine transition conservés.
- **Recalcule-t-on inutilement les prochaines échéances ?** Borne de date calculée au constructeur, pas une fréquence machine.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Pas d’attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Les services définissent l’ordre.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum CPU.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** État mutable par instance ; table privée de volumes partagée.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucune synchronisation.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Buffer emprunté, ne doit pas être détruit par le modèle.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Propriétaire responsable d’un seul exécutant par instance.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Phases et deltas dépendent des événements précédents.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de parallélisme dans des déclarations.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD applicable.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** Deltas restent persistants jusqu’au point de synthèse.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** Types de phase et format du contexte conservés ; borne readonly non sérialisée car dérivée du ratio.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de helper natif.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun effet déclaré.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Constructeur fixe les readonly ; Reset remet les variables ; Load recharge l’état validé.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Aucun handle/thread ; buffer emprunté.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de cache vidé ici.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Tableaux réutilisés.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Référence de buffer readonly et même propriétaire.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Aucune exception dans les déclarations.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucun repli.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Validations chez constructeurs/Configure/codec.
- **Les validations nécessaires sont-elles placées au bon niveau ?** Les champs restent privés, pas de contournement de validation exposé.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Noms conservés sauf masque remplacé par distance ; imports mis à jour vers Enums.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Ancien masque et doubles déclarations readonly retirés.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Seuls paramètres de l’API prévus restent accessibles ; état interne privé.
- **La documentation décrit-elle le fonctionnement conservé ?** 96réponses reprises ; pas de build/test ou gain annoncé.

## Fichier : Tables/Sn764xx.Tables.cs

### Bloc 1 — Responsabilité et emplacement

- **Le fichier représente-t-il une responsabilité clairement définie ?** Table nominale des16atténuations.
- **Appartient-il à la machine, à une puce, à un module intégré ou à un service commun ?** Données privées du modèle logiciel familial, pas une puce physique distincte.
- **Contient-il des comportements propres à d’autres machines qui devraient être séparés ?** Pas de fréquence ou type de machine.
- **Respecte-t-il les API publiques et le sens des dépendances ?** Aucune référence à une autre puce.

### Bloc 2 — Utilité réelle

- **Le fichier et ses méthodes sont-ils effectivement utilisés ?** Write/Configure lisent les amplitudes ; pas de calcul logarithmique par événement.
- **Existe-t-il une ancienne implémentation, un chemin abandonné ou une fonctionnalité dupliquée ?** Une seule table de ce modèle.
- **Certains paramètres, champs, résultats ou calculs ne servent-ils plus ?** 16valeurs utilisées par les16codes d’atténuation.
- **Les variantes et conditions de compilation ont-elles encore un consommateur ?** Pas de variante.

### Bloc 3 — Découpage et nommage

- **Le nom décrit-il précisément le contenu ?** Tables décrit le contenu.
- **Les méthodes regroupées travaillent-elles sur la même responsabilité ?** Une seule table d’amplitude.
- **Certains fichiers fragmentent-ils artificiellement une seule opération ?** Pas de fichier ou helper par entrée.
- **Les namespaces, noms de types et visibilité correspondent-ils à leur propriétaire ?** ReadOnlySpan privé statique dans le même propriétaire.
- **Les fichiers sont-ils rangés dans les dossiers correspondant à leur responsabilité ?** Dans Tables, pas dans un fichier de constantes de données tabulaires.
- **Les textes et valeurs en brut sont-ils isolés dans des ressources ou des constantes ?** Base2800nommée NominalVoiceAmplitude dans Constants ; coefficients de table conservés.
- **Les traductions sont-elles existantes pour tous les textes visibles par l’utilisateur ainsi que pour les messages d’erreur et de log ?** Données invariantes, aucun texte à traduire.

### Bloc 4 — Parcours complet des appels

- **Qui appelle cette méthode, combien de fois et pour quelle quantité de travail ?** Lecture à Configure et écritures d’atténuation.
- **Traverse-t-on des wrappers, interfaces, delegates ou conversions successifs sans nécessité ?** Accès direct au span, sans wrapper externe.
- **Une opération est-elle envoyée au mauvais composant, puis reroutée ?** Aucun mauvais routage.
- **Plusieurs chemins réalisent-ils la même opération différemment ?** Même table utilisée pour toutes les voies.
- **Les callbacks provoquent-ils des retours ou des appels réentrants inattendus ?** Aucun callback.

### Bloc 5 — Méthodes et traitements

- **Les préconditions et effets sont-ils clairement identifiables ?** 16valeurs nominales dont la dernière0 ; gains hôtes appliqués séparément.
- **Plusieurs méthodes ne font-elles que transmettre les mêmes arguments ?** Pas de méthode de transmission.
- **Peut-on fusionner un enchaînement toujours exécuté ensemble ?** Pas de traitement à fusionner.
- **À l’inverse, un traitement fréquent embarque-t-il des cas rares qui devraient être isolés ?** Pas de calcul de table dans les boucles de transitions.
- **Les valeurs retournées évitent-elles de refaire une recherche ou un calcul ?** Index direct depuis nibble d’atténuation.

### Bloc 6 — Boucles et progression

- **Chaque boucle produit-elle une progression utile ?** Pas de boucle dans la déclaration.
- **Recommence-t-elle un parcours déjà effectué ?** Pas de parcours par sample.
- **Contient-elle des recherches imbriquées, scans complets ou recalculs évitables ?** Pas de recherche.
- **Les bornes, sorties, reprises et compteurs sont-ils corrects ?** Index0..15 ; maximum nominal2800 ; dernier niveau silencieux.
- **Une liste est-elle reparcourue pour retrouver une information déjà disponible ?** Pas de liste.

### Bloc 7 — Fréquence et regroupement du travail

- **Le traitement est-il exécuté par instruction, accès mémoire, échantillon, ligne ou image ?** Valeurs constantes utilisées aux changements de réglage, pas par cycle.
- **Cette granularité est-elle nécessaire ?** Préparation stable appropriée.
- **Peut-on préparer une fois puis traiter plusieurs éléments ?** Toutes les valeurs disponibles ensemble.
- **Les initialisations, acquisitions et validations stables peuvent-elles vivre pendant tout le lot ?** Aucune acquisition.
- **Les frontières de lot préservent-elles les interactions matérielles attendues ?** Aucune frontière temporelle.

### Bloc 8 — Calculs et états redondants

- **Recalcule-t-on une valeur dont les entrées n’ont pas changé ?** Pas de logarithme recalculé.
- **Relit-on plusieurs fois les mêmes registres, propriétés ou configurations ?** Pas de registre relu dans la déclaration.
- **Maintient-on plusieurs copies d’une information sans nécessité ?** Table unique ; niveaux actifs stockés pour la synthèse.
- **Les recalculs et notifications sont-ils déclenchés uniquement par les changements pertinents ?** Gains changés lors des écritures/configuration.
- **Les états dérivés sont-ils invalidés précisément ?** Pas d’invalidation.

### Bloc 9 — Accès mémoire et bus

- **La RAM ordinaire emprunte-t-elle un chemin direct approprié ?** Pas de RAM.
- **Les accès aux registres matériels conservent-ils leurs effets ?** Pas d’effet de registre.
- **Les traductions d’adresse, masques, miroirs, alignements et tailles sont-ils corrects ?** 16valeurs pour les4bits d’atténuation.
- **Les lectures ou écritures sont-elles répétées, fractionnées ou converties inutilement ?** Pas de conversion répétée par transition.
- **Les transferts contigus peuvent-ils utiliser les opérations par blocs existantes ?** Pas de transfert par blocs.

### Bloc 10 — Copies, conversions et allocations

- **Existe-t-il des copies de buffers ou d’état évitables ?** Pas de copie de buffer dans cette déclaration.
- **Les conversions de types, formats ou boutismes sont-elles répétées ?** Casts et multiplications constants conservés ; troncature des valeurs identique.
- **Des tableaux, listes, delegates ou objets sont-ils créés dans les chemins fréquents ?** Pas de new tableau explicite par lecture ; déclaration ReadOnlySpan de constantes, aucun nouveau mécanisme de cache ajouté.
- **Les capacités et buffers sont-ils réutilisés correctement ?** Table privée partagée.
- **Un résultat peut-il être écrit directement dans sa destination finale ?** Valeur lue directement pour calculer l’amplitude active.

### Bloc 11 — Caches et réutilisation

- **Les clés représentent-elles toutes les conditions nécessaires, sans variations artificielles ?** Pas de clé variable.
- **Recherche-t-on les données ou traductions existantes avant de les reconstruire ?** Table existante réutilisée.
- **Des entrées identiques ou des régions recouvrantes dupliquent-elles le stockage ?** Pas de duplication.
- **Les invalidations sont-elles trop larges ou trop fréquentes ?** Aucune invalidation.
- **Les évictions provoquent-elles un cycle de reconstruction du travail encore utile ?** Aucune éviction.
- **Les index correspondent-ils aux éléments réellement disponibles ?** 16entrées correspondent à AttenuationMask15.

### Bloc 12 — Files, FIFO et saturation

- **Capacités, occupation, producteurs et consommateurs sont-ils cohérents ?** Pas de FIFO.
- **Une saturation entraîne-t-elle une perte silencieuse, un écrasement ou une boucle ?** Pas de saturation.
- **Les données consommées sont-elles retirées exactement une fois ?** Pas de consommation.
- **Les données en attente conservent-elles leur ordre et leur durée de vie ?** Pas de file.
- **Les traitements reprennent-ils correctement après saturation, annulation ou interruption ?** Pas de reprise.

### Bloc 13 — Temps émulé et ordonnancement

- **Les cycles sont-ils comptés une seule fois, sans oubli ni double débit ?** Aucun cycle débité.
- **Les reliquats et dépassements sont-ils conservés correctement ?** Pas de reliquat.
- **Recalcule-t-on inutilement les prochaines échéances ?** Pas d’échéance.
- **Des barrières logicielles imposent-elles des sorties ou attentes évitables ?** Aucune attente.
- **Les événements sont-ils délivrés au bon moment et dans le bon ordre ?** Aucun événement.
- **La taille d’un bloc est-elle artificiellement confondue avec un quantum indivisible ?** Pas de quantum.

### Bloc 14 — Synchronisation et propriété

- **Chaque état mutable appartient-il à la bonne instance ?** Données constantes partagées, niveaux actifs par instance.
- **Les puces restent-elles sur le thread machine dans le mode retenu ?** Aucun thread créé.
- **Y a-t-il des verrous, opérations atomiques ou attentes inutiles sur des données exclusivement locales ?** Aucune synchronisation ajoutée.
- **Des ressources sont-elles acquises et libérées à répétition sans changement de propriétaire ?** Pas de ressource.
- **Les échanges entre threads ont-ils une publication et une consommation clairement définies ?** Pas de publication mutable.

### Bloc 15 — Dépendances et possibilités de traitement groupé

- **Quelles opérations dépendent réellement du résultat précédent ?** Entrées indépendantes de leur indice.
- **Quelles opérations indépendantes sont inutilement sérialisées ?** Pas de parallélisme ajouté pour16constantes.
- **Peut-on regrouper ou vectoriser certains calculs sans changer leurs résultats ?** Pas de SIMD sans mesure.
- **Peut-on différer une publication jusqu’à sa consommation effective ?** Aucune publication.
- **Les changements préservent-ils les arrondis, saturations, débordements et effets matériels ?** NominalVoiceAmplitude remplace seulement le littéral2800 ; coefficients et casts inchangés.

### Bloc 16 — Contrats des helpers et du dynarec

- **Les lectures, écritures et effets déclarés correspondent-ils au traitement réel ?** Pas de helper natif.
- **Des effets trop larges détruisent-ils inutilement les valeurs conservées ?** Aucun effet déclaré.
- **Les continuations et sorties reprennent-elles au bon endroit, sans refaire un effet déjà appliqué ?** Pas de continuation.
- **Les changements de contexte provoquent-ils des sorties nécessaires ou artificielles ?** Pas de contexte natif.
- **Des replis interprétés subsistent-ils pour compenser une limite logicielle évitable ?** Pas de dynarec de table.

### Bloc 17 — Cycle de vie et ressources

- **Initialisation, reset, restauration et arrêt rétablissent-ils des états cohérents ?** Conservée à reset/restauration.
- **Les abonnements, handles, mappings et buffers sont-ils libérés exactement une fois ?** Pas de handle ou thread.
- **Des caches sont-ils vidés alors que leur contenu reste valide ?** Pas de vidage.
- **Un reset partiel détruit-il inutilement des ressources coûteuses ?** Pas de ressource recréée.
- **Une ancienne référence peut-elle survivre à une reconfiguration ?** Aucune référence de configuration ou autre puce.

### Bloc 18 — Erreurs et diagnostics

- **Les exceptions sont-elles utilisées comme contrôle de flux fréquent ?** Pas d’exception comme flux de lecture.
- **Les erreurs sont-elles avalées, transformées en succès ou masquées par un repli ?** Aucun repli.
- **Les journaux construisent-ils des chaînes ou parcourent-ils des données dans le chemin courant ?** Aucun journal.
- **Les contrôles identiques sont-ils répétés à plusieurs couches sans changement intermédiaire ?** Index masqué au décodeur ; Configure valide les gains calculés.
- **Les validations nécessaires sont-elles placées au bon niveau ?** Valeur maximale de table utilisée pour vérifier la représentabilité avant de modifier les gains.

### Bloc 19 — Cohérence après réorganisation

- **Tous les appelants, namespaces, références et projets suivent-ils les déplacements ?** Usages internes conservés ; constante privée partagée.
- **Les anciens chemins et doublons sont-ils effectivement retirés ?** Littéral répété remplacé, pas de table dupliquée.
- **Les contrats publics restent-ils cohérents et limités au nécessaire ?** Aucune table publique ou classe de constantes interne exposée.
- **La documentation décrit-elle le fonctionnement conservé ?** 96réponses reprises ; valeurs conservées ; aucun build/test/performance exécuté.


## Bilan de la reprise

- Modèle logiciel familial toujours sans référence physique précise fixée ; profils `Discrete` et `Integrated` conservés, sans les confondre avec des références de boîtiers. Le SN76489A concret reste distinct.
- Aucun appel à une autre puce ; sortie par le service générique de buffer emprunté. Le montage réel à PSG intégré utilise l’API du VDP.
- Enum déplacée dans `Enums`, valeurs0/1 conservées explicitement ; imports des consommateurs corrigés.
- Distance de taps préparée une seule fois ; masque intermédiaire et deux constantes sans autre usage retirés. Champs readonly regroupés dans State.
- Gains : produits64bits avant division, niveaux négatifs/non représentables rejetés avant synchronisation, huit gains préparés sur pile puis engagés ensemble. Pas de nouvelle allocation de tableau de configuration.
- Temps : borne dérivée du format signé et de l’incrément maximal ; dates hors domaine rejetées avant parcours. L’arrondi du curseur interne conserve sa marge à restauration. Cela retire la non-terminaison possible d’une voie silencieuse vers une cible extrême en uint.
- Contexte168octets conservé ; zone de deltas nommée ; incohérences niveau/delta rejetées avant mutation. Le propriétaire restaure séparément les buffers audio.
- Amplitude nominale2800nommée ; valeurs de table conservées.

Couverture vérifiée : 11 sources et 11 sections, 209 blocs, 1 056 questions exactes avec réponse ; toutes les constantes ont des consommateurs. Aucun build/test/benchmark exécuté et aucun gain de vitesse annoncé. L’examen statique ne constitue pas une nouvelle validation sonore, matérielle ou de performances du modèle familial.
