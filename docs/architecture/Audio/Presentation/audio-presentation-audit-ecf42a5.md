# Suite de l'audit audio du commit ecf42a5

Référence : audit fourni par l'utilisateur le 4 décembre 2026 et schéma de
responsabilités Audio.Contracts / AudioPresentation. Aucun changement au plan
d'optimisation Dreamcast.

- [x] 1. Mutualiser l'égaliseur GenesisPlusGXCS.
  - [x] Modifier `GenesisPlusGXCS/Sound/Sound.Unit.Output.cs` et `SystemCore.Runtime.cs`, supprimer `Sound/Equalizer.cs` et transférer ses options de sortie dans `Factories/MachineFactory.Audio.cs` : retirer seulement l'EQ de restitution, conserver le mixage des puces et le filtre passe-bas existant ; préserver EQ → écrêtage → mono.
  - [x] Modifier `GenesisPlusGXCS/Services/ManagedCore.Options.cs` pour ne plus appliquer l'EQ ni le mono associé dans le cœur lorsqu'ils sont traités à la sortie.
- [x] 2. Définir les réglages indépendants des modules.
  - [x] Ajouter aux contrats les réglages de présentation communs et à `PresentedAudioOutput.cs` la configuration de session indépendante des options Sega ; consigner ici leur raccordement et leur priorité sur les options historiques.
- [x] 3. Séparer le traitement PCM et la synchronisation.
  - [x] Déplacer les deux transformations PCM de volume de `EmulationAudioFunctions.cs` vers un service d'AudioPresentation, ajouter son contrat dans Audio.Contracts et son raccordement explicite par l'hôte ; laisser les copies natives, budgets, états de pause et compteurs dans Emulation.
  - [x] Modifier `EmulationAudioOutputController.cs`, `App.xaml.cs` et le démarrage du banc de tests partagé pour transmettre les paramètres de restitution sans contenir de boucle de traitement PCM ; préserver la récupération et la propriété des sorties.
- [x] 4. Restreindre l'accès du mixeur aux lecteurs.
  - [x] Créer une interface audio en lecture/rendu seulement dans Audio.Contracts, modifier les notifications et `MediaDriveAudioController.cs` pour n'exposer aucune commande de lecteur ; adapter les relais existants sans perdre les événements historiques.
- [x] 5. Vérifier les autres responsabilités de l'audit.
  - [x] Inscrire ici le résultat de l'analyse du mixage PCM/mécanique, d'`AcornEmu/Functions/Audio.Mixer.Functions.cs` et des 24 relais de contrôleurs : distinguer ce qui produit réellement du PCM de ce qui décrit la configuration ou relaie la synchronisation, sans supprimer une compatibilité nécessaire.
  - [x] Ajouter ici le schéma et la documentation des anciens espaces de noms conservés pour compatibilité binaire.
- [x] 6. Valider le lot.
  - [x] Conserver l'héritage binaire original de `IMediaDriveMechanics.cs` et `IMediaRuntimePreparation.cs`, implémenter les nouvelles interfaces sur les classes concrètes, ajouter `MediaEngineComposition.RuntimeAudio` et adapter la composition App et les tests à cette entrée en lecture seule.
  - [x] Adapter les tests audio existants et ajouter seulement les cas autonomes nécessaires : EQ Genesis, paramètres génériques, volume et interface sans commandes ; inscrire ici leurs résultats.
  - [x] Inscrire ici les résultats des builds portable et Debug complet avec tous les modules, puis vérifier les ressources et l'exécutable livrés.

## Constat vérifié avant modification

`GenesisPlusGXCS/Sound/Equalizer.cs` et
`AudioPresentation/Filters/ThreeBandEqualizer.cs` ont exactement les mêmes
calculs, coefficients et conversions. L'EQ de GenesisPlusGXCS est une option
post-mixage du PCM, et non une puce. Le passe-bas, les gains des puces et la
synchronisation de leurs tampons constituent des chemins distincts.

Le contrôleur SDK contient encore une boucle de gain via `ApplyVolume`.
Le mixeur mécanique ne commande plus les lecteurs, mais son type de notification
lui permet encore d'appeler leurs commandes : le contrat doit être restreint.

Les interfaces existantes portent des noms qualifiés historiques. Les redirections
de types du commit ecf42a5 sont intentionnelles : elles ne constituent pas une
dépendance d'AudioPresentation aux assemblies Emulation ou MediaEngine.

## Résultats

Corrections du lot réalisées ; résultats et limites détaillés ci-dessous.

## Réglages génériques

`AudioPresentationSettings` et `IAudioPresentationOutput.Configure` permettent à
l'hôte de configurer le même égaliseur pour n'importe quel flux PCM, provenant
ou non d'un module. Aucun nom d'option Sega ne figure dans ces contrats.
Les gains explicitement fournis par l'hôte priment sur les gains historiques du
module ; le mono demandé par celui-ci est conservé après écrêtage. Sans réglage
hôte, les configurations existantes sont conservées.

La proposition de formulaire commun est : activation, graves/médiums/aigus,
fréquences de séparation et mono, au niveau de la restitution et non des
options matérielles des modules. L'audit demande de proposer ces réglages ;
il ne demande pas de créer une nouvelle fenêtre, un nouveau format de profils
ou des réglages de puces. Ceux-ci ne sont donc pas ajoutés ici.

## Traitements et synchronisation

Les deux calculs de gain sont désormais implémentés une seule fois dans
`AudioSampleProcessor` : arrondi avec tampon réutilisable (`ApplyVolume`) et
troncature historique (`WriteVolume`). Leur différence numérique est conservée.
Le SDK garde leurs signatures comme façades vers `IAudioSampleProcessing`,
fourni par l'hôte avant utilisation d'un gain PCM. App le raccorde au démarrage,
y compris avant les commandes d'hébergement des modules. Les hôtes SDK externes
qui utilisent ces gains raccordent eux aussi `EmulationSdk.AudioSampleProcessing`.
Une absence de raccordement est signalée, jamais compensée par une seconde
implémentation du calcul dans le SDK.

Le bornage d'une valeur de configuration (`NormalizeVolume`), les copies depuis
les cœurs natifs, les budgets de frames, pause/reprise et la synchronisation avec
le tampon restent dans Emulation : ils ne modifient pas les échantillons pour
simuler une restitution. Le contrôleur ne contient plus de boucle de gain.
Le mute continue d'avancer l'historique d'un EQ générique déjà actif, comme celui
d'un EQ annoncé par le module.

## Lecteurs : commandes et restitution

Le mixeur reçoit uniquement `IMechanicalAudioNotifications` et
`IMechanicalAudioSource` (état, disponibilité, rendu). Aucun `SetMotor`, `Seek`,
`Reset`, accès lecture/écriture ou configuration de lecteur n'appartient à ces
interfaces. Les notifications historiques `Action<IMediaDriveMechanics>` sont
conservées séparément pour les propriétaires et hôtes binaires existants ; le
mixeur ne s'y abonne plus. Les producteurs relaient une seule notification de
chaque contrat après un événement réel, sans dupliquer les calculs sonores.

## Vérifications des chemins communs

- Les 24 `Common/Services/AudioOutputController.cs` appellent tous la même
  fabrique SDK ; aucun ne contient de boucle PCM. Ils gardent les signatures
  internes utilisées par leurs familles et les tests existants. Sega possède
  en plus le relais des paramètres EQ historiques. Aucun algorithme de
  restitution ne doit être dupliqué dans ces relais ; les supprimer en masse
  ne corrigerait pas un traitement sonore et modifierait leurs points d'accès.
- `AcornEmu/Functions/Audio.Mixer.Functions.cs` construit des blocs de réglages,
  identifie les options de stockage correspondantes et empêche leur application
  en double. Il ne mélange ni ne filtre aucun échantillon. Ses clés existantes
  sont conservées et ne sont pas déplacées vers une bibliothèque de rendu.
- Les sorties PCM et mécaniques utilisent le même backend WASAPI en mode
  partagé (`WasapiAudioOutput.CreateDevice`). Le PCM des machines conserve sa
  fréquence, ses canaux et sa synchronisation ; le bus mécanique reste mono
  44 100 Hz, avec sa propre durée de vie et ses volumes par lecteur. Windows
  mélange les flux partagés à l'endpoint. Fusionner leurs tampons ici exigerait
  une nouvelle politique de conversion, de placement temporel et de latence :
  l'audit demande de vérifier ce point, pas d'inventer cette politique. Aucun
  deuxième algorithme de mixage ni rééchantillonneur général n'est ajouté.
- Les rééchantillonneurs qui traduisent l'horloge d'une puce restent des
  composants matériels. Le rééchantillonnage des enregistrements mécaniques
  et la conversion de restitution du backend restent dans AudioPresentation.
- Les étiquettes de profils, noms de machines et formats sont invariants.
  Aucune chaîne d'interface ni traduction nouvelle n'est introduite par ce lot.

## Schéma de responsabilités

![Architecture audio](images/audio-presentation.svg)

Les espaces de noms historiques de certains contrats sont conservés avec
`TypeForwardedTo`. La dépendance d'assembly réelle est `Audio.Contracts` ; ni
AudioPresentation ni ce projet de contrats ne référence Emulation ou MediaEngine.
La cible portable ne reçoit pas de nouveau décodeur FLAC : le prérequis Windows
Media Foundation de la banque existante reste explicitement documenté.

La nouvelle consultation est implémentée sur les classes concrètes, sans ajouter
d'interface de base aux contrats publics historiques. `RuntimeAudio` expose les
notifications de rendu seules ; `RuntimePreparation` conserve ses signatures et
son héritage d'origine. Le mixeur n'obtient donc aucune interface de commandes,
et les implémentations externes des anciens contrats ne reçoivent pas de
nouveaux membres obligatoires.

## Validation ciblée

- 52 tests réussis, zéro échec : sorties, latence, volumes (arrondi et troncature),
  EQ SegaEmu et GenesisPlusGXCS via leurs options historiques, EQ configuré par
  l'hôte en mono/stéréo/5.1, priorité des gains et historique pendant le mute.
  Journal : `artifacts/audio-audit-ecf42a5-core-tests.log`.
- 6 tests réussis, zéro échec : restitution mécanique des deux sources,
  consultation sans commandes, notification unique et contrats indépendants.
  Ce groupe a été rejoué après l'ajustement de compatibilité des interfaces.
  Journal : `artifacts/audio-audit-ecf42a5-presentation-tests.log`.
- Compilation portable : réussie, zéro avertissement, zéro erreur.
  Journal : `artifacts/audio-audit-ecf42a5-portable.log`.
- Les tests ajoutés n'ouvrent ni fichier externe nouveau, ni périphérique sonore,
  ni fenêtre. Les tests préexistants de la banque sonore sont conservés.
- Aucun codec de sauvegarde GenesisPlusGXCS n'est modifié ; le contexte sonore
  existant ne sérialisait pas les champs de l'ancien égaliseur de restitution.

La compilation Debug complète et le contrôle de livraison sont validés ci-dessous.

Les deux transformations de gain ont aussi été comparées textuellement à celles
du commit de départ : corps de méthodes identiques. Les fichiers des deux
interfaces historiques (`IMediaDriveMechanics` et `IMediaRuntimePreparation`)
sont identiques octet pour octet à ceux du commit de départ.

Précision sur les sorties : le mélange Windows s'effectue lorsque les flux
ciblent le même endpoint. La sélection existante du périphérique PCM peut être
différente de la sortie mécanique par défaut ; ces choix ne sont pas modifiés.
Ce lot centralise leur code de restitution sans prétendre créer un bus unique
ni modifier les choix de périphériques des utilisateurs.

## Livraison validée — 4 décembre 2026

- `scripts\local-building.cmd --building=debug --modules=A` : réussi.
- 24 modules livrés, aucune assembly d'entrée manquante.
- Exécutable : `build/Debug/Retro Media Lab/retromedialab.exe`.
- 1 759 fichiers sonores livrés : tous les chemins relatifs et SHA-256 sont
  identiques à la banque source.
- La DLL publiée d'AudioPresentation ne référence, parmi les projets RML, que
  `retromedialab.audio.contracts` : aucune dépendance vers Emulation ou MediaEngine.
- Compilation portable réussie ; 52 + 6 tests ciblés réussis, zéro échec.
- Aucun benchmark ni nouveau formulaire utilisateur n'a été ajouté. Le formulaire
  générique demandé comme proposition est décrit plus haut ; l'API est disponible.
- Aucun fichier de ressources traduit, codec de sauvegarde ou plan Dreamcast
  n'a été modifié. Les périphériques des tests sont simulés.
