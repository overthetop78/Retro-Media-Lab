# Référence locale GameInput pour les tests

Ce fichier conserve les informations techniques déjà vérifiées afin de ne pas refaire les mêmes recherches Internet. Les sections datées constituent un journal historique de validation : les fichiers de tests qu’elles citent ont depuis été retirés et ne représentent plus une commande à exécuter. Avant toute nouvelle recherche GameInput, vérifier ce document et l'en-tête installé :

`C:\Users\overt\.nuget\packages\microsoft.gameinput\3.5.268\native\include\GameInput.h`

## Sources Microsoft déjà consultées

- `GameInputDeviceInfo` : https://learn.microsoft.com/en-us/gaming/gdk/docs/reference/input/gameinput/structs/gameinputdeviceinfo
- `IGameInput` : https://learn.microsoft.com/en-us/gaming/gdk/docs/reference/input/gameinput/interfaces/igameinput/igameinput
- `IGameInput::FindDeviceFromId` : https://learn.microsoft.com/en-us/gaming/gdk/docs/reference/input/gameinput/interfaces/igameinput/methods/igameinput_finddevicefromid
- `GameInputRawDeviceReportInfo` : https://learn.microsoft.com/en-us/gaming/gdk/docs/reference/input/gameinput/structs/gameinputrawdevicereportinfo
- `GameInputGamepadInfo` : https://learn.microsoft.com/en-us/gaming/gdk/docs/reference/input/gameinput/structs/gameinputgamepadinfo
- `GameInputLabel` : https://learn.microsoft.com/en-us/gaming/gdk/docs/reference/input/gameinput/enums/gameinputlabel

## Fonctions de IGameInput déjà identifiées

- `GetCurrentTimestamp`, `GetCurrentReading`, `GetNextReading`, `GetPreviousReading`
- `RegisterReadingCallback`, `RegisterDeviceCallback`, `RegisterSystemButtonCallback`, `RegisterKeyboardLayoutCallback`
- `StopCallback`, `UnregisterCallback`
- `FindDeviceFromId`, `FindDeviceFromPlatformString`
- `CreateDispatcher`, `SetFocusPolicy`
- `CreateAggregateDevice`, `DisableAggregateDevice` en version 3

Méthodes anciennes à ne plus rechercher comme solution actuelle :

- `FindDeviceFromObject` : supprimée en version 1 et non implémentée en version 0.
- `FindDeviceFromPlatformHandle` : supprimée en version 1 et non implémentée en version 0.

### FindDeviceFromId

Accepte un `APP_LOCAL_DEVICE_ID` provenant de `deviceId` et retrouve l'objet `IGameInputDevice` correspondant. La documentation ne lui attribue aucune énumération d'enfants.

### FindDeviceFromPlatformString

Testée avec le chemin HID, l'identifiant d'instance HID, l'identifiant USB enfant, le récepteur USB et le nom affiché. Dans les états connecté et déconnecté, chaque appel a retourné `0x80070490` sans périphérique. Ces chaînes ne permettent donc pas de retrouver la manette sur cette machine.

## GameInputDeviceInfo

Champs fixes : `vendorId`, `productId`, `revisionNumber`, `usage`, `hardwareVersion`, `firmwareVersion`, `deviceId`, `deviceRootId`, `deviceFamily`, `supportedInput`, `supportedRumbleMotors`, `supportedSystemButtons`, `containerId`, `displayName`, `pnpPath`.

Pointeurs optionnels : `keyboardInfo`, `mouseInfo`, `sensorsInfo`, `controllerInfo`, `arcadeStickInfo`, `flightStickInfo`, `gamepadInfo`, `racingWheelInfo`.

Fin de structure :

- `forceFeedbackMotorCount` + `forceFeedbackMotorInfo`
- `inputReportCount` + `inputReportInfo`
- `outputReportCount` + `outputReportInfo`

La structure x64 complète fait **256 octets**. Le pointeur `outputReportInfo` commence à l'offset 248 ; une copie limitée à 248 octets le perdait entièrement. L'interop et les diagnostics copient maintenant les 256 octets.

### Identifiants

- `deviceId` : identifiant de 256 bits propre à l'application et au système ; utilisable avec `FindDeviceFromId`.
- `deviceRootId` : racine d'un périphérique composite. Microsoft indique que `deviceId == deviceRootId` lorsque l'entrée n'est pas l'une de plusieurs interfaces composites.
- `containerId` : GUID du conteneur Windows. Ne jamais fusionner des manettes uniquement sur ce champ.
- `pnpPath` : chemin officiel vers le périphérique sous-jacent utilisable avec les API de plateforme.
- `displayName` : nom convivial pouvant décrire le transport ; ce n'est pas une preuve de la nature de l'objet.

## Familles

- `-1` : virtuel
- `0` : inconnu
- `1` : Xbox One, pilotes Xbox GIP ou XInputHID
- `2` : Xbox 360, pilote XUSB22
- `3` : HID générique
- `4` : i8042
- `5` : agrégé

## Rapports bruts

`GameInputRawDeviceReportInfo` contient `kind` (entrée/sortie), `id` (rapport ou message GIP) et `size` (octets).

## Résultats matériels conservés

### Xbox Series sans fil allumée

- GameInput : `Xbox Wireless Adapter for Windows #2`
- VID:PID : `045E:0B12`
- famille `1`, usage `0001:0005`
- 6 axes, 18 boutons, 0 commutateur
- `controllerInfo` et `gamepadInfo` présents
- 1 rapport d'entrée

Manette éteinte et récepteur toujours branché : l'entrée `045E:0B12` disparaît entièrement de GameInput.

### Turtle Beach filaire

- GameInput : `Périphérique de jeu Xbox`
- VID:PID : `10F5:7122`
- Windows : `Xbox Rematch Core Wired Controller- Black`
- famille `1`
- capacités : `RawDeviceReport, ControllerAxis, ControllerButton, Gamepad, UiNavigation`
- 6 axes, 18 boutons, 0 commutateur
- `controllerInfo` et `gamepadInfo` présents
- 1 rapport d'entrée

### Mega Drive USB

- GameInput : `Contrôleur de jeu IHM`
- VID:PID : `0810:E501`
- famille `3`, usage `0001:0004`
- `controllerInfo` et `gamepadInfo` absents
- 2 rapports d'entrée

## Règle avant toute recherche Internet

1. Lire ce fichier.
2. Lire le `GameInput.h` installé.
3. Examiner l’interopérabilité et les services actuels dans `src/RetroMediaLab.App/Services/Input/GameInput`.
4. Chercher sur Internet seulement si l’information manque dans ces trois sources.
5. Ajouter immédiatement ici toute nouvelle information vérifiée.


## Collecte exhaustive en cours — 23 août 2026

L’inventaire brut complet des interfaces du redistribuable 3.5.268 est archivé dans `docs/gameinput-captures/2026-08-23-gameinput-3.5.268-interface-inventory.md`. Toutes les fonctions susceptibles de retourner une information doivent être testées et leurs sorties conservées avant interprétation. Une seconde capture identique devra être réalisée avec la Xbox Series éteinte, récepteur toujours branché, afin de comparer connecté/déconnecté.

Attention : le `GameInput.h` du Windows SDK 10.0.26100.0 est ancien. La référence correcte pour le runtime utilisé est `C:\Users\overt\.nuget\packages\microsoft.gameinput\3.5.268\native\include\GameInput.h`.


## Session matérielle Xbox Series connectée

La capture complète et la procédure de comparaison déconnectée sont enregistrées dans `docs/gameinput-captures/2026-08-23-xbox-series-connected-summary.md`. Consulter ce fichier et les relevés bruts associés avant tout nouveau test.


## Comparaison Xbox Series déconnectée

Le relevé déconnecté et la comparaison complète sont enregistrés dans `docs/gameinput-captures/2026-08-23-xbox-series-disconnected-summary.md`. Résultat central : le récepteur `045E:02E6` reste présent, mais sa propriété `Children` disparaît ; les nœuds enfant `045E:0B12` passent à `Present=false`/problème 45 et l’entrée GameInput disparaît.


## Couche d'inspection et interface Manettes — 23 août 2026

- L'énumération applicative conserve un descripteur complet par objet GameInput ; aucun regroupement par `containerId`.
- Le nom présenté suit la chaîne d'identité Windows reliée au `pnpPath` GameInput, sans supposer un modèle d'après le nom du récepteur.
- Les capacités standard, contrôles étiquetés, rapports bruts, moteurs, haptique et états vivants sont exposés séparément.
- Le drapeau runtime `0x01000000` est nommé `UiNavigation` afin d'éviter l'affichage numérique `17039367`.
- L'onglet principal Options `Manettes` permet de choisir le périphérique et le modèle visuel, puis affiche et anime ses entrées.
- Les modèles visuels connus sont suggérés par identité exacte ; les périphériques inconnus restent sélectionnables et modifiables manuellement.
- La capture enrichie déconnectée est `docs/gameinput-captures/2026-08-23-xbox-series-disconnected-enriched.trx`.


## Stabilisation COM et validation Debug — 23 août 2026

- Les exceptions `InvalidCastException` consignées entre 06:31 et 06:46 provenaient toutes de `testhost.exe`, pas de `retromedialab.exe`.
- Cause corrigée : l'objet COM GameInput était créé sur un thread puis interrogé directement depuis le thread STA de WPF. Toutes les opérations publiques passent désormais par un worker MTA dédié.
- Les lectures ne récupèrent plus `IGameInputDevice` par conversion d'un RCW partagé et ne libèrent plus ce RCW depuis un callback brut.
- Régression matérielle ajoutée : lecture détaillée de chaque contrôleur depuis un thread WPF.
- 49 tests GameInput/localisation non interactifs passent ensemble, puis le build officiel `scripts/local-building/build.ps1 -Configuration Debug` passe.
- Validation dans `build/Debug/Retro Media Lab/retromedialab.exe` : ouverture de l'onglet Manettes, lecture continue et nouvelle détection sans nouvelle entrée dans `errors-20260823.log` ; le processus reste réactif.

Captures supplémentaires de la session :

- `docs/gameinput-captures/2026-08-23-xbox-series-live-enriched.trx`
- `docs/gameinput-captures/2026-08-23-xbox-series-live-enriched-2.trx`
- `docs/gameinput-captures/2026-08-23-xbox-series-live-enriched-3.trx`
- `docs/gameinput-captures/2026-08-23-xbox-series-live-activity.trx`

Ces trois relevés enrichis instantanés ne contiennent que `usb gamepad` et `Xbox Rematch Core Wired Controller- Black`. Pendant l'écoute interactive de 15 secondes, aucune variation d'entrée n'a été reçue. Cela décrit seulement l'état matériel observé à ces instants ; la capture reconnectée antérieure prouve séparément que l'entrée Xbox Series `045E:0B12` est bien énumérée lorsqu'elle est connectée.

## Validation réelle du 23 août 2026 — crash WPF et états matériels

- Capture brute avec les contrôleurs allumés : `docs/captures/gameinput-20260823-controller-on-raw.txt`.
- Lecture matérielle détaillée et dix cycles de réinitialisation/lecture : `docs/captures/gameinput-20260823-live-stress.txt`.
- Les périphériques encore connectés pendant la lecture détaillée étaient `usb gamepad` (0810:E501) et `Xbox Rematch Core Wired Controller- Black` (10F5:7122). La Xbox Series sans fil 045E:0B12 s'était déjà éteinte et n'était plus énumérée par GameInput.
- Le scénario réel Options > Manettes > Détecter > sélectionner la Turtle Beach a révélé quatre exceptions WPF, conservées dans `docs/captures/retromedialab-errors-after-live-ui-20260823.txt` : la colonne `Active` utilisait la liaison implicite TwoWay sur une propriété en lecture seule.
- Correction : la liaison `Active` est explicitement `Mode=OneWay`. Après reconstruction par `scripts/local-building/build.ps1 -Configuration Debug`, redétection, changement de périphérique et quinze secondes de lecture continue, `errors-20260823.log` est resté à 92 964 octets : zéro nouvelle erreur.
- Le lot GameInput/visualisation/localisation passe à 58/58 dans l'environnement Windows normal. Le test matériel détaillé confirme au repos 6 axes à 0,000 et 18 boutons à 0 pour la Turtle Beach.
- Captures visuelles : `build/Debug/options-manettes-after-binding-fix.png`, `build/Debug/options-manettes-live-values.png` et `build/Debug/options-manettes-current-idle.png`.
- Le faux état bleu au repos est corrigé : les boutons Gamepad absents ne sont plus interprétés comme pressés et les axes bruts absents sont centrés à 0,5. Le test `MissingRawControlsAreReleasedAndCentered` et la capture `build/Debug/options-manettes-empty-raw-fixed.png` couvrent cette régression.


## Capture reconnectée et décodage HID brut — 23 août 2026

- Capture GameInput brute conservée dans docs/captures/gameinput-controller-on-20260823.txt et sa source TRX. L’objet reçu porte le nom GameInput brut Périphérique de jeu Xbox, VID:PID d’interface 045E:02FF, usage 0001:0005, avec controllerInfo et gamepadInfo présents, 6 axes et 18 boutons.
- Une lecture ultérieure de toute la chaîne PnP a établi que 045E:02FF est l’interface XInput enfant de la Turtle Beach : HID\VID_045E&PID_02FF&IG_00 remonte à USB\VID_10F5&PID_7122, dont le nom de bus est Xbox Rematch Core Wired Controller- Black. Cette capture ne constitue donc pas une reconnexion de la Xbox Series sans fil.
- La manette USB `0810:E501` est bien détectée par GameInput comme `RawDeviceReport`, mais GameInput 3.5.268 laisse `controllerInfo` et `gamepadInfo` à null. Son chemin `pnpPath` GameInput est donc ouvert uniquement pour récupérer les données préparées HID ; la détection et les octets d’entrée restent ceux de GameInput.
- Le parseur repose sur les structures Windows `HIDP_CAPS`, `HIDP_BUTTON_CAPS` et `HIDP_VALUE_CAPS`, puis sur `HidP_GetUsages` et `HidP_GetUsageValue`. Références officielles : https://learn.microsoft.com/windows-hardware/drivers/ddi/hidpi/ns-hidpi-_hidp_caps, https://learn.microsoft.com/windows-hardware/drivers/ddi/hidpi/ns-hidpi-_hidp_button_caps, https://learn.microsoft.com/windows-hardware/drivers/ddi/hidpi/ns-hidpi-_hidp_value_caps.
- Résultat matériel réel après branchement du parseur : `usb gamepad | 0810:E501 | RawDeviceReport | controls=13`, soit 11 boutons et 2 axes centrés à 0,5 au repos, au lieu de 0 contrôle.
- Les tailles natives sont vérifiées par test : 64 octets pour `HIDP_CAPS`, 72 pour `HIDP_BUTTON_CAPS`, 72 pour `HIDP_VALUE_CAPS`. Les conversions signées, normalisations et chapeaux 0/1-based sont également testées.
- Une écoute interactive de 15 secondes est conservée dans `docs/captures/gameinput-usb-live-20260823.*`. Aucun changement physique n’a été capturé pendant cette fenêtre ; elle ne prouve donc ni une panne ni une réussite du signal actif.
- Le journal `errors-20260823.log` n’a reçu aucune nouvelle entrée de `retromedialab.exe` après les erreurs WPF de 08:01 déjà corrigées. Les entrées suivantes à 08:09 proviennent du faux périphérique volontairement défaillant d’un test.

- Capture visuelle du build Debug final : `docs/captures/manettes-hid-final-build.png`. L’écran réel affiche `2 axes · 11 boutons · 0 commutateurs` pour `usb gamepad` (0810:E501).
- Après ouverture de Manettes et redétection, `retromedialab.exe` reste réactif. Le journal reste stable à 99 757 octets sans lancer de tests ; les nouvelles entrées de 09:04 à 09:13 sont toutes produites par `testhost.exe`, pas par l’application.
- Validation ciblée finale : 74/74 tests GameInput, HID, interface Manettes, visualisation et localisation passent ; le build officiel `scripts/local-building/build.ps1 -Configuration Debug` passe.


## Reconnexion courte et lecture des plantages — 23 août 2026

- La capture brute avait d’abord été attribuée à tort à la Xbox sans fil. La lecture PnP complète réalisée ensuite prouve que l’objet 045E:02FF appartient à la Turtle Beach 10F5:7122. La Xbox Series sans fil observée dans les captures connectée/déconnectée précédentes est l’objet GameInput 045E:0B12.
- La lecture détaillée conservée dans `docs/captures/gameinput-controller-reconnected-detailed-20260823.txt` contient encore `usb gamepad` (0810:E501, 11 boutons et 2 axes décodés) et `Xbox Rematch Core Wired Controller- Black` (10F5:7122, 6 axes et 18 boutons).
- Dix réinitialisations et lectures successives sont conservées dans `docs/captures/gameinput-refresh-stability-20260823.txt`; elles terminent sans crash et conservent les deux périphériques présents.
- Au moment du contrôle, `retromedialab.exe` PID 28480 est encore `Running`. Le journal d'événements Windows ne contient aucun événement récent 1000 (`Application Error`) ni 1026 (`.NET Runtime`).
- Dans `errors-20260823.log`, les seules erreurs dont `Application` vaut `retromedialab` restent les quatre liaisons WPF `Active` de 08:01 déjà corrigées par `Mode=OneWay`. Les entrées plus récentes, jusqu'à 09:29, ont toutes `Application: testhost` et proviennent des scénarios de test volontairement défaillants.


## Correction ABI COM GameInput et validation réelle — 23 août 2026

- Comparaison faite contre le header installé `Microsoft.GameInput 3.5.268\native\include\GameInput.h` : les méthodes qui retournent directement `void` ou `bool` doivent conserver leur signature native.
- Toutes les méthodes des interfaces `ComImport` GameInput portent désormais `PreserveSig`. `IGameInputReading.GetRawReport` retourne désormais le booléen officiel au lieu d'être déclaré `void`.
- Un test de réflexion `GameInputInteropSignatureTests` verrouille toutes les interfaces COM et le type de retour de `GetRawReport`.
- Preuve matérielle avant/après sur la Turtle Beach 10F5:7122 : avant la correction, le périphérique annonçait `Gamepad` mais l'état standard restait `null`; après la correction, `GetGamepadState` renvoie bien `GAMEPAD buttons=None` et les six valeurs analogiques au repos.
- Capture : `docs/captures/gameinput-detailed-after-preservesig-20260823.txt`.
- Le build officiel `scripts/local-building/build.ps1 -Configuration Debug` passe. Dans le vrai `build/Debug/Retro Media Lab/retromedialab.exe`, Options > Manettes affiche `usb gamepad`, le visuel Mega Drive, 2 axes, 11 boutons et les deux rapports d'entrée. Capture : `docs/captures/gameinput-preservesig-ui-20260823.png`.
- Après un clic réel sur Détecter, le processus PID 38168 reste répondant et `errors-20260823.log` reste exactement à 101349 octets.
- La suite GameInput/HID/visualisation hors écoute interactive passe 38/38. Une écoute annoncée de 15 secondes n'a observé aucun mouvement ; sa sortie est conservée dans `docs/captures/gameinput-live-signal-after-preservesig-20260823.txt` et ne constitue pas une validation physique réussie.


## Audit final de l'interface et nouvelle lecture matérielle — 23 août 2026

- Tous les enums déclarés localement ont été comparés numériquement au header installé Microsoft.GameInput 3.5.268 ; l'audit permanent est GameInputEnumLayoutTests et sa sortie est conservée dans docs/captures/gameinput-enum-audit-3.5.268-20260823.json. Le seul drapeau supplémentaire est UiNavigation=0x01000000, réellement observé au runtime.
- Les 125 valeurs GameInputLabel possèdent désormais un libellé explicite. Les valeurs inconnues restent numériques (#N) au lieu d'être transformées en texte anglais.
- Les dessins modernes, rétro, volant, manche de vol et borne d'arcade réagissent maintenant à leurs épaules, directions, boutons, axes, pédales, rapport engagé, lacet et chapeau directionnel correspondants. Les sélecteurs couvrent tous les modèles demandés et leurs libellés restent localisés lors d'un changement de langue.
- Les fonctionnalités affichent aussi le statut GameInput, le nombre et le type de moteurs de vibration, le nombre de moteurs à retour de force, leur alimentation, les axes et effets pris en charge.
- Le build officiel Debug suivant ces changements passe. Le vrai retromedialab.exe PID 38368 ouvre Options > Manettes, accepte une nouvelle détection et reste répondant.
- errors-20260823.log contient 72 blocs : 68 appartiennent à testhost.exe ; les quatre seuls blocs de retromedialab.exe datent tous de 08:01 et correspondent à l'ancienne liaison WPF Active déjà corrigée par Mode=OneWay. Aucun événement Windows récent 1000 ou 1026 ne concerne Retro Media Lab.
- Nouvelle lecture matérielle : dix actualisations consécutives passent avec usb gamepad et la Turtle Beach. L'écoute de 15 secondes n'a reçu aucun mouvement et ne vaut donc pas validation du signal. La Xbox sans fil 045E:0B12 n'était pas exposée par GameInput pendant cette lecture.
- La chaîne PnP complète de la Turtle Beach confirme : interface GameInput HID\VID_045E&PID_02FF&IG_00, parent matériel USB\VID_10F5&PID_7122, nom Xbox Rematch Core Wired Controller- Black.


## Validation réelle des modèles et correction des axes — 23 août 2026

- Le sélecteur du vrai build Debug a été manipulé dans Options > Manettes avec le périphérique USB sélectionné. Les modèles Stick arcade, Joystick de vol et Volant ont chacun été rendus sans fermeture ni blocage du processus.
- Captures : docs/captures/manettes-arcade-real-debug-20260823.png, docs/captures/manettes-flight-real-debug-20260823.png et docs/captures/manettes-wheel-real-debug-20260823.png.
- La sélection réelle de la Turtle Beach au repos a révélé un défaut : ses axes ControllerAxis centrés à 0,000 étaient traités comme des axes HID centrés à 0,500, ce qui colorait à tort Haut et Gauche.
- Correction : les axes GameInput ControllerAxis restent signés et centrés sur zéro ; seuls les axes du chemin HID RawDeviceReport sont convertis de [0,1] vers [-1,1]. Lorsque Gamepad est disponible, ses bits D-pad sont autoritaires et aucun axe générique ne les remplace.
- Régression ajoutée : NeutralStandardGamepadDoesNotActivateDpadFromCenteredControllerAxes. Les 10 tests ControllerVisualizationTests passent.
- Le test d’intégration de OptionsControllersSection injecte maintenant un bouton A, quatre axes et deux gâchettes, vérifie le dessin pressé, puis relâché, en plus du tableau et des valeurs analogiques. Les 5 tests GameInputControllersSectionBehaviorTests passent.
- Les erreurs volontaires de ce test utilisent désormais un logger injecté. Elles restent vérifiées mais n’écrivent plus dans le journal utilisateur de Retro Media Lab.
- Preuve : une nouvelle exécution des 5 tests a laissé errors-20260823.log strictement inchangé à 106125 octets.
- Le build officiel scripts/local-building/build.ps1 -Configuration Debug passe après ces changements.
- Validation finale du binaire build/Debug/Retro Media Lab/retromedialab.exe, PID 36244 : Options > Manettes, Turtle Beach sélectionnée, 6 axes, 18 boutons, 4 moteurs de vibration, D-pad neutre, processus répondant.
- Capture finale : docs/captures/manettes-final-debug-turtlebeach-20260823.png.
- Après cette validation réelle, le journal reste strictement inchangé à 106125 octets et conserve seulement les quatre anciennes erreurs retromedialab de 08:01 déjà corrigées.
- Le bouton Tester les vibrations a été actionné dans le vrai build Debug sur la Turtle Beach. GameInput a accepté la commande, l’interface a affiché Test terminé après 500 ms, le processus est resté répondant et le journal est resté inchangé à 106125 octets. Capture : docs/captures/manettes-rumble-completed-real-debug-20260823.png.



## Validation multilingue réelle — 23 août 2026

- Le vrai build Debug a été basculé de français vers japonais, puis de japonais vers italien, sans redémarrer Options.
- En japonais, l’onglet Manettes remplace immédiatement le bouton de détection, les étiquettes des sélecteurs, le compteur, les capacités, les valeurs analogiques, l’identité et le bouton de vibration. Capture : docs/captures/manettes-japanese-real-debug-20260823.png.
- Après japonais vers italien, aucun libellé japonais ne reste dans Manettes. Capture : docs/captures/manettes-italian-after-japanese-real-debug-20260823.png.
- La page autrefois fautive Émulation > Atari > CPU a également été vérifiée après cette bascule : onglets, cartes, listes et valeurs sont tous italiens. Capture : docs/captures/atari-cpu-italian-after-japanese-real-debug-20260823.png.
- Le nom brut GameInput Périphérique de jeu Xbox reste affiché dans l’identité matérielle parce qu’il provient directement de Windows ; ce n’est pas un libellé d’interface ni un résidu du dictionnaire précédent.
- La langue utilisateur a ensuite été restaurée en français. Le processus PID 36244 reste répondant et errors-20260823.log reste inchangé à 106125 octets.


## Correction du crash natif de détection — 23 août 2026

- Rectification de la validation précédente : le processus PID 36244 a ensuite quitté brutalement à 12:55:19 lors d'une nouvelle détection. Le journal géré de Retro Media Lab n'a rien reçu parce que l'arrêt était natif.
- Preuve Windows WER : événement BEX64, module fautif `C:\Windows\system32\GameInputRedist.dll` 3.5.268.0, exception `0xC0000409`, donnée `7`, offset `0x240AD`, identifiant `ba07d824-e623-4f16-831e-5d1bc5df7bdb`.
- Cause dans Retro Media Lab : le bouton Détecter détruisait puis recréait toute l'instance GameInput. Le callback de périphérique enregistrait et désinscrivait également des callbacks de lecture avant d'être revenu dans GameInput. Or GameInput impose de ne libérer les ressources d'un callback qu'après une désinscription réussie et déclenche un arrêt fatal si une désinscription intervient dans un callback.
- Correction : le callback natif se limite désormais à mettre la notification en file ; toutes les inspections, inscriptions, désinscriptions et libérations COM sont effectuées ensuite sur le worker MTA. L'énumération initiale vide complètement cette file avant de rendre son premier résultat.
- Le bouton Détecter ne reconstruit plus une instance GameInput saine : le callback de périphérique maintient déjà la liste en temps réel. Une reconstruction n'est tentée qu'après un véritable échec d'initialisation.
- Le retour booléen de `UnregisterCallback` est maintenant contrôlé. Aucun contexte GCHandle, pointeur COM, mapper ou décodeur HID n'est libéré si GameInput n'a pas confirmé la désinscription.
- Test matériel après correction : dix actualisations et lectures détaillées successives ont conservé simultanément `usb gamepad`, `Xbox Rematch Core Wired Controller- Black` et `Xbox Series X Controller`, sans fermeture.
- La toute première lecture renvoie maintenant les trois périphériques. La Xbox Series est résolue comme `045E:0B12`, famille `XboxOne`, 6 axes, 18 boutons, avec toutes les correspondances GameInput. Capture permanente : `docs/captures/gameinput-callback-lifecycle-fixed-20260823.trx`.
- Une surveillance réelle de 30 secondes démarrée à 13:04:53 a conservé les trois périphériques sans crash ; aucune connexion ou déconnexion ne s'est produite durant ce créneau, donc elle ne valide pas encore le callback de disparition.
- Exigence visuelle rectifiée : les silhouettes abstraites actuelles ne constituent pas la validation finale. Chaque modèle doit avoir une représentation réellement reconnaissable et fidèle à sa forme et à la disposition de ses commandes.


### Refonte visuelle et hiérarchie de l'onglet Manettes — 23 août 2026

- La vue principale affiche uniquement le périphérique, la détection, son nom résolu, la représentation interactive et les valeurs analogiques utiles.
- La table exhaustive des contrôles, les capacités et l'identité technique sont conservées dans un panneau replié.
- Un périphérique reconnu précisément impose automatiquement son modèle visuel ; aucun sélecteur manuel n'est affiché.
- Un périphérique non typé affiche un choix **Auto** puis les modèles manuels.
- SEGA Mega Drive est séparée en deux modèles : 3 boutons et 6 boutons.
- Les silhouettes Xbox, PlayStation, Master System, SEGA Mega Drive, Saturn et Dreamcast ont été redessinées avec des formes, couleurs, commandes et matériaux propres à chaque matériel.
- Dernière lecture matérielle : la Xbox Series 045E:0B12 était déconnectée ; seules la manette USB 0810:E501 et la Turtle Beach 10F5:7122 étaient présentes. La validation physique du nom n'a donc pas été simulée.


## Audit final de l’onglet Manettes — 23 août 2026

- La vue principale ne conserve que le sélecteur de périphérique, la détection, le nom résolu, le visuel interactif, les valeurs analogiques et le test de vibration. Les contrôles bruts, capacités et identifiants restent disponibles dans le panneau **Fonctionnalités**, replié par défaut.
- Les périphériques reconnus exactement ne montrent aucun sélecteur de forme. Les périphériques inconnus montrent **Auto** et les formes manuelles disponibles.
- Le catalogue distingue **SEGA Mega Drive 3 boutons** et **SEGA Mega Drive 6 boutons**. Le périphérique réel `0810:E501` est reconnu exactement comme `usb gamepad` et utilise automatiquement `MegaDrive6`.
- Le périphérique réel `10F5:7122` est résolu comme `Xbox Rematch Core Wired Controller- Black`, utilise automatiquement le modèle distinct `XboxRematchCore` et n’affiche aucun sélecteur manuel.
- Les visuels Xbox Series/Xbox One/Turtle Beach, PlayStation 4/5, Master System, Mega Drive 3/6, PlayStation 1/2, Saturn et Dreamcast ont des silhouettes et commandes propres. Volant, joystick de vol et stick arcade restent les représentations génériques de leur catégorie quand aucun modèle exact n’est connu.
- Tous les bits de boutons standard GameInput des gamepads, volants, joysticks de vol et sticks arcade sont injectés un par un dans les tests ; chaque signal modifie le visuel concerné. Les axes, gâchettes, pédales, volant, rapport engagé et chapeau directionnel sont également injectés individuellement.
- Le test de vibration vérifie la séquence complète : activation des seuls moteurs annoncés par le périphérique, attente de 500 ms, puis arrêt explicite des quatre canaux.
- Les 66 tests non interactifs GameInput/onglet/visuels passent. Les 40 tests de localisation passent pour les 29 langues, y compris le remplacement immédiat des textes et les nouvelles valeurs de modèles.
- Le build officiel `scripts/local-building/build.ps1 -Configuration Debug` passe. Le binaire `build/Debug/Retro Media Lab/retromedialab.exe` a été lancé, était répondant, puis a été fermé avec `Remaining=0`. Aucun nouvel événement Windows `retromedialab`, `Retro Media Lab` ou `GameInputRedist.dll` n’a été trouvé.
- Relevé matériel après rallumage annoncé de la Xbox Series : trois exécutions séparées, dix actualisations sur douze secondes et une capture brute `RegisterDeviceCallback` n’ont exposé que `usb gamepad` et `Xbox Rematch Core Wired Controller- Black`. Aucune entrée `045E:0B12` n’était fournie par GameInput.
- Une écoute d’activité de quinze secondes n’a reçu aucun changement. Elle a échoué avec la liste GameInput exacte `usb gamepad (0810:E501)`, `Xbox Rematch Core Wired Controller- Black (10F5:7122)`. Cette absence est conservée comme constat matériel ; elle n’est pas attribuée au filtre de Retro Media Lab puisque la capture brute GameInput ne contenait pas non plus la Xbox Series.
- Au même instant, Windows PnP marquait pourtant `HID\VID_045E&PID_0B12&IG_00`, son interface USB et le récepteur `USB\VID_045E&PID_02E6` comme présents et sans problème. Les résolutions directes GameInput du chemin HID, des deux identifiants PnP, du récepteur et du nom `Xbox Wireless Adapter for Windows #2` ont toutes renvoyé `0x80070490` (introuvable). Le désaccord actuel est donc Windows PnP présent / GameInput absent, pas une suppression par Retro Media Lab.

## Correction de l’énumération multi-manettes GameInput — 23 août 2026

- Steam reçoit tous les boutons de la Xbox Series ; aucune API employée par Steam n’est déduite de ce seul fait.
- Windows PnP confirme `045E:0B12` présent et sans erreur, tandis que l’ancien callback combiné de Retro Media Lab ne le conservait pas.
- Le diagnostic charge séparément `C:\Windows\System32\GameInputRedist.dll` et le runtime déclaré par `HKLM\SOFTWARE\WOW6432Node\Microsoft\GameInput\RedistDir`. Les fichiers ont la même version, la même taille et le même SHA-256, mais leur chemin de chargement change les périphériques Xbox exposés dans ce processus.
- Avec le runtime System32, les filtres `Gamepad`, `Controller` et `RawDeviceReport` n’ont renvoyé que la Turtle Beach, puis la Turtle Beach et la SEGA pour le filtre brut.
- Avec le runtime enregistré dans `C:\Program Files\Microsoft GameInput\x64`, `Gamepad` et `Controller` ont renvoyé la Xbox Series et la Turtle Beach ; `RawDeviceReport` a renvoyé Xbox Series, Turtle Beach et SEGA USB.
- Un gros masque unique mélangeant brut, contrôleurs, clavier et souris peut omettre l’une des manettes Xbox. Retro Media Lab utilise désormais quatre callbacks indépendants : rapport brut, contrôleurs, clavier et souris. Les résultats sont fusionnés par le `GameInputDeviceId` propre à chaque périphérique, jamais par récepteur ni `ContainerId`.
- Le bouton Détecter réénumère uniquement les deux familles utiles aux contrôleurs — rapport brut et contrôleurs standard — afin de ne pas attendre inutilement les callbacks clavier et souris.
- Le chargeur choisit d’abord un runtime enregistré ou app-local. Entre ceux-ci, la version la plus récente gagne et le runtime enregistré gagne une égalité. Le runtime System32 n’est utilisé qu’en secours, même si sa version affichée est supérieure.
- Preuve après correction : le callback brut de Retro Media Lab a chargé `C:\Program Files\Microsoft GameInput\x64\GameInputRedist.dll` puis reçu `045E:0B12` sous les filtres `RawDeviceReport` et contrôleurs, avec état `Connected`, six axes, dix-huit boutons et le chemin HID attendu.
- Le test matériel visible a ensuite détecté simultanément `0810:E501`, `10F5:7122` et `045E:0B12`, puis reçu de la Xbox Series les axes 0, 2 et 3 ainsi que les boutons `XboxA` et `XboxB`.
- Le diagnostic interactif ouvre une fenêtre avec compte à rebours, active l’entrée en arrière-plan uniquement pendant ses quinze secondes, puis restaure la politique GameInput par défaut et ferme la fenêtre.
- Les essais effectués après l’extinction automatique de la manette ne sont pas utilisés pour invalider les relevés faits lorsqu’elle était connectée.

## Extraction des diagnostics — 13 décembre 2026

Référence Git : HEAD `1b3dba6b9`. La mesure avant utilise le worktree après les étapes 1–4 ; la mesure après utilise ce même worktree avec l’étape 5 et les renommages des consommateurs. Ces deux états locaux ne constituent pas deux commits.

La collecte et les 29 codes de diagnostic sont dans Infrastructure. Les valeurs des codes, les ressources traduites et les neuf méthodes natives/techniques conservées restent inchangées. App traduit les entrées seulement lorsque le lecteur de diagnostic est consulté, via `GameInputDiagnosticPresenter`. Les suffixes techniques et le diagnostic imbriqué « aucune correspondance » sont préservés.

Les noms à points ont également été appliqués à 46 fichiers restants du worktree, dont les tests, les sources graphiques et la paire XAML/code-behind des options. Les noms des types restent inchangés. Le projet de tests partageant `Device.List.Scenarios.cs` référence son nouveau chemin.

### Mesure intrinsèque

Windows x64, .NET 10.0.16, mêmes processus de test et scénario WPF existant. Par opération : 4 000 appels de chauffe, puis cinq séries de 20 000 appels. Temps par `Stopwatch.GetTimestamp`, allocations par `GC.GetAllocatedBytesForCurrentThread`. L’opération Lecture appelle `RecordControllerReading` avec le même identifiant et les mêmes capacités. Détaillé ajoute une taille brute 64 et une copie de 64 octets. Lecture + présentation ajoute immédiatement la récupération du texte final. Aucun accès à un périphérique physique dans ce banc.

Temps en ns/op ; triplets minimum / médiane / maximum. Le gain correspond à la diminution de la médiane, donc un gain négatif signale une régression.

| Configuration | Opération | Avant min / médiane / max | Après min / médiane / max | Gain médian | Avant → après B/op |
|---|---|---:|---:|---:|---:|
| Debug | Lecture | 600.62 / 779.15 / 984.21 | 62.85 / 111.00 / 147.42 | 85.75 % | 448 → 232 |
| Debug | Détaillé + suffixes | 652.67 / 793.09 / 1659.04 | 219.39 / 240.91 / 436.29 | 69.62 % | 680 → 472 |
| Debug | Lecture + présentation | 686.50 / 715.86 / 1077.29 | 499.62 / 521.21 / 1001.01 | 27.19 % | 448 → 560 |
| Release | Lecture | 572.61 / 754.83 / 833.46 | 25.99 / 75.27 / 141.71 | 90.03 % | 448 → 232 |
| Release | Détaillé + suffixes | 507.20 / 787.70 / 1064.38 | 362.22 / 385.73 / 485.93 | 51.03 % | 680 → 472 |
| Release | Lecture + présentation | 429.52 / 523.27 / 716.42 | 1012.22 / 1038.69 / 1840.84 | -98.50 % | 448 → 560 |

Les allocations baissent de 48,21 % pour la collecte de lecture et de 30,59 % pour le diagnostic détaillé. Collecte et traduction immédiate augmentent de 25 % : le record et son tableau d’arguments s’ajoutent au tableau utilisé par le présentateur. La traduction est différée, pas supprimée. Le chemin lecture + présentation régresse de 98,50 % en médiane Release sur ce relevé ; ne pas présenter cette extraction comme une accélération de ce chemin. Les écarts importants entre minimum et maximum, ainsi que l’évolution du JIT/tiering pendant les séries courtes, limitent l’interprétation des temps. Aucune conclusion FPS ni extrapolation à l’ensemble de l’acquisition.

### Validation

App et Infrastructure : compilations Debug et Release sans erreur ni avertissement. 93 tests ciblés réussis par configuration : 61 entrées physiques/affectations/vibrations, 28 présentation/catalogue graphique, quatre diagnostics structurés et traduction. Les projets de tests conservent leurs avertissements préexistants, hors périmètre. Les tests de diagnostic couvrent codes/paramètres, immutabilité des suffixes, diagnostics imbriqués, valeurs nulles, ordre d’énumération et suppression d’une entrée. La lecture native de mémoire n’a pas été modifiée.

Le contrôle temporaire de mesure a été supprimé ; seuls les quatre tests permanents de non-régression restent. Aucune nouvelle traduction, aucun commit et aucun changement des HRESULT ou des chemins de fermeture du moniteur.

## Corrections de e4b6a949 et extraction partielle des états — 13 décembre 2026

Référence avant : commit `e4b6a949e`. Après : worktree local avec les corrections et la partie fournie de l’étape 6, sans nouveau commit.

Le sélecteur présente des `ControllerDeviceChoice` contenant le descripteur physique et le nom affiché. Les profils ne changent ni le nom matériel, ni l’identifiant. Les collections des diagnostics sont protégées par leur propre verrou ; construction des messages, appels COM et lectures de mémoire native restent hors verrou.

Les tableaux physiques, le mappage natif des axes/boutons/directions, les lectures détaillées et les rapports bruts sont dans Infrastructure. Le profil de zones mortes et ses deux fonctions mathématiques sont dans `Hardware/Input/Calibration`. Les corps des fonctions mathématiques et les positions/valeurs des bits de boutons sont identiques à la référence. Les conversions et quantifications vers les contrats d’émulation restent dans App. Le fichier du filtre OSD modifié est renommé `Osd.Controller.Release.Filter.cs`.

La persistance reste unique dans App, au même chemin `Controllers/analog-dead-zones.json`, avec le même format JSON et les mêmes identifiants. Son déplacement nécessite encore le raccordement décrit comme incomplet dans le document fourni. Le raccordement intégral du lecteur de contrôleurs et le découplage clavier/souris ne sont pas déclarés terminés.

### Lecteurs : mesures avant/après

Même hôte Windows x64 et runtime .NET 10.0.16 ; cinq séries de 20 000 appels après 4 000 appels de chauffe, chronométrées par `Stopwatch`, allocations mesurées sur le même thread. Interfaces GameInput simulées avec l’infrastructure de tests existante, valeurs fixes de boutons, deux axes et une direction ; rapports bruts absents, libération interceptée, aucun périphérique réel interrogé. Les temps incluent donc la simulation des interfaces et les diagnostics ; ils ne constituent pas une mesure du coût d’un pilote COM réel.

| Configuration | Chemin | Avant min / médiane / max (ns) | Après min / médiane / max (ns) | Gain médian | Avant → après B/appel |
|---|---|---:|---:|---:|---:|
| Debug | Lecture | 2610.01 / 3943.20 / 4615.45 | 2681.78 / 3019.33 / 3517.30 | 23.43 % | 2279 → 2280 |
| Debug | Lecture détaillée | 2341.45 / 2491.98 / 2582.69 | 1851.44 / 1855.13 / 2564.86 | 25.56 % | 1776 → 1776 |
| Release | Lecture | 2372.28 / 2490.49 / 3851.80 | 2357.58 / 3419.98 / 3608.41 | -37.32 % | 2264 → 2264 |
| Release | Lecture détaillée | 621.60 / 2534.96 / 2866.28 | 1178.14 / 1459.05 / 1915.75 | 42.44 % | 1776 → 1776 |

Les allocations restent comparables : la variation moyenne arrondie d’un octet en Debug n’indique pas une allocation fixe supplémentaire par appel. Les temps présentent une forte dispersion et un effet de chauffe/tiering ; les minima du lecteur principal Release restent proches malgré une médiane en hausse. Ces relevés ne démontrent ni accélération globale ni régression reproductible. Aucune campagne FPS/CPU d’émulateur ni optimisation supplémentaire des diagnostics n’a été effectuée.

### Validation

App et Infrastructure compilent en Debug/Release avec zéro erreur et zéro avertissement. 79 tests ciblés réussissent dans chaque configuration : 61 tests d’entrées/calibration/vibrations, dix de présentation des périphériques, cinq de diagnostics dont un accès concurrent, et trois de lecture/mappage physiques. Les valeurs des tableaux, les inversions, les directions, les gâchettes, les identifiants, les noms personnalisés et la libération de la lecture sont contrôlés. Les avertissements préexistants des projets de tests restent hors périmètre.

Le contrôle temporaire de mesure a été supprimé ; les tests autonomes de non-régression restent dans le projet existant.

## Suite de l’étape 6 : raccordement complet — 13 décembre 2026

Les sous-étapes 6.8 à 6.14 sont intégrées dans le worktree basé sur `e4b6a949e`, après la partie d’extraction documentée ci-dessus. L’ancien lecteur de contrôleurs App est supprimé. Infrastructure retourne `GameInputControllerState` ; `GameInputEmulationStateMapper` conserve les bits de boutons, les inversions Y et la quantification lors de la conversion vers l’émulation.

Les lectures natives clavier/souris sont dans Infrastructure ; leur conversion WPF et l’agrégation des souris restent dans `GameInput.Emulation.Input.Reader.cs` d’App. Ce raccordement ne contient plus les appels COM de lecture. Le moniteur et le repli WinRT restent dans App, conformément au périmètre annoncé pour l’étape 7.

Le stockage de calibration est maintenant dans `Hardware/Input/Calibration/Services`. App fournit au démarrage le même chemin `Controllers/analog-dead-zones.json` et délègue l’écriture à `EmulationSdk.ConfigurationFiles.WriteDocument`, avec le même suffixe temporaire et le même format JSON. Infrastructure ne référence ni App, ni Emulation, ni WPF. Le message technique de stockage non configuré et les éléments fixes du chemin sont des constantes.

### Équivalence et persistance

App et Infrastructure : compilations Debug/Release sans erreur ni avertissement. 85 tests ciblés permanents réussis dans chaque configuration (61 entrées/calibration/vibrations, dix de présentation, cinq diagnostics, neuf états physiques). Les contrôles ajoutés couvrent les deux chemins avec/sans état gamepad natif, les commandes brutes, les bits Guide/Share et gâchette, les inversions Y, les valeurs quantifiées des axes, les touches clavier brutes, les valeurs de souris et la libération des lectures après erreur.

Un contrôle temporaire supplémentaire, réussi en Debug et Release, a vérifié la lecture du JSON existant, les identifiants insensibles à la casse, la prévisualisation sans écriture, la conservation de la prévisualisation après configuration du même chemin, la sauvegarde via le SDK et le rechargement normalisé. Il restaure l’état statique emprunté et supprime ses fichiers/répertoire dans un bloc finally. Son fichier source et celui de mesure ont été supprimés après utilisation ; les tests autonomes sans fichiers restent.

### Coût du raccordement lecteur → émulation

Référence avant : lecteur principal du worktree après l’extraction partielle de l’étape 6, valeurs de la section précédente. Après : lecture physique complète suivie du mapper d’émulation. Même scénario synthétique (quatre boutons, deux axes, une direction, aucun mapper natif), 4 000 appels de chauffe puis cinq séries de 20 000 appels, mêmes interfaces simulées et diagnostics, `Stopwatch` et allocations du thread courant. Aucun périphérique physique ni jeu interrogé.

| Configuration | Avant min / médiane / max (ns/appel) | Après min / médiane / max (ns/appel) | Gain médian | Avant → après B/appel |
|---|---:|---:|---:|---:|
| Debug | 2681.78 / 3019.33 / 3517.30 | 2718.95 / 3084.86 / 3132.08 | -2.17 % | 2280 → 2328 |
| Release | 2357.58 / 3419.98 / 3608.41 | 2043.89 / 2140.92 / 2830.47 | 37.40 % | 2264 → 2328 |

Le scénario ajoute 48 octets par lecture Debug (+2,11 %) et 64 octets Release (+2,83 %). Ce surcoût mesuré est conservé explicitement dans le bilan. Les temps sont sensibles à la chauffe/tiering et aux interfaces simulées ; ils ne démontrent pas un gain général du pilote ni des FPS. Aucun changement de fonctionnalité ni optimisation hors des modifications fournies n’a été ajouté.

## Étape 7 : moniteur matériel et acquisition WinRT — 13 décembre 2026

Étape intégralement raccordée dans le worktree basé sur `e4b6a949e`, sans modification des modules d’émulation. Infrastructure cible désormais `net10.0` et `net10.0-windows10.0.19041.0`. Le dossier `Hardware/Input/Windows/RawGameController` est exclu de la cible portable ; l’inspection des métadonnées des DLL Debug confirme l’absence de `RawGameControllerFallback` en net10.0 et sa présence dans la cible Windows. Aucun projet supplémentaire ni référence WPF n’est ajouté.

### Responsabilités

Les deux partials `GameInput.Device.Monitor.cs` et `GameInput.Device.Access.cs` résident dans Infrastructure. Ils conservent le worker MTA, le runtime, les callbacks COM, les inscriptions/libérations, les caches, les lectures et les vibrations. Leurs sorties sont des états physiques et des instantanés cohérents de descripteurs/états. L’historique des souris reste au niveau matériel et est invalidé lors des callbacks de déconnexion ; les mouvements longs et leurs identifiants sont ensuite projetés dans App.

`Raw.Game.Controller.Fallback.cs` réside dans `Hardware/Input/Windows/RawGameController/Services`, avec ses contrats dans `Contracts`. Il n’utilise ni WPF, ni types d’émulation. Il fournit les tableaux WinRT et conserve les règles existantes d’identification, de nommage et de dédoublonnage. La conversion SDL/états d’émulation se trouve dans `Raw.Game.Controller.Emulation.Mapper.cs` d’App. Les valeurs des axes, gâchettes, commandes nommées et directions conservent leur quantification précédente, y compris les spécificités du chemin WinRT.

Le lecteur App existant effectue la fusion GameInput/WinRT et applique la calibration aux mêmes points du traitement. Les rafraîchissements nécessitant le Dispatcher restent dans App. Le lecteur de projection clavier/souris ne réalise plus de lecture COM. Les noms personnalisés et les affectations ne sont pas injectés dans les descripteurs matériels. Le message de délai de fermeture est un code invariant dans Infrastructure, traduit avec le présentateur existant dans App. Les anciens fichiers du moniteur, de son accès et du repli WinRT dans App sont supprimés, sans façade de compatibilité.

### Validation

Compilations Debug et Release : les deux cibles d’Infrastructure et App réussissent avec zéro erreur et zéro avertissement. 88 tests ciblés permanents réussissent par configuration : 61 entrées/calibration/vibrations, dix de présentation, cinq diagnostics, neuf états physiques et trois acquisition/mappage/architecture. Les avertissements préexistants des projets de tests restent hors périmètre.

Les trois contrôles ajoutés vérifient la quantification SDL WinRT et ses commandes nommées, l’agrégation des souris avec saturation après somme et identifiants par source, la conversion/déduplication des touches clavier, ainsi que l’absence de références App/Emulation/WPF depuis l’acquisition Infrastructure.

Un contrôle temporaire Windows a exécuté dans chaque configuration : démarrage, initialisation, rafraîchissement, lectures normales/détaillées/clavier-souris, lecture brute WinRT et arrêt dans un bloc finally. Sur l’hôte, GameInput est disponible, un contrôleur est fusionné sans doublon, six sources de pointeur sont lues et un périphérique WinRT est lisible. Le contrôle vérifie après fermeture que l’objet GameInput est libéré et que le thread du worker est arrêté. Son fichier source est supprimé après utilisation.

Le cache WinRT était vide lors des premières captures de démarrage, avant stabilisation de l’énumération Windows. Le contrôle distingue donc l’énumération directe de Windows du cache du lecteur et utilise le rafraîchissement explicite existant après disponibilité de l’énumération. Aucun délai arbitraire, boucle de réessai ou nouveau comportement de repli n’a été ajouté à la production. Les callbacks de branchement/débranchement GameInput conservent leur chemin existant ; aucune déconnexion physique forcée ni action sur une manette n’a été demandée.

Aucun gain de performances n’est revendiqué pour cette extraction. Pas de nouvelle campagne FPS ou d’émulateur ; les mesures intrinsèques précédentes restent consignées dans ce document.

## Étapes 8 à 10 : coordination Windows et projection App — 13 décembre 2026

Référence avant : `cf2f75da06a01253992254194039d3ff36281756`. Après : worktree des étapes 8, 9 et 10, avec le remplacement explicite du point 8.2 demandé par l’utilisateur.

### Répartition des responsabilités

`Hardware/Input/Windows/Services/Windows.Input.Acquisition*.cs` coordonne les moteurs existants GameInput et RawGameController : instantanés, énumération, fusion/dédoublonnage des descripteurs, détails, rafraîchissement et vibrations. Aucun nouveau moteur ni dépendance WPF/SDK/App n’est ajouté dans Infrastructure. Le délégué de passage sur le Dispatcher est fourni au démarrage par App ; l’arrêt du moniteur et le détachement du délégué sont garantis dans le `finally` de fermeture.

Les deux nouveaux contrats Windows et `Raw.Game.Controller.State.cs` sont compilés pour `net10.0` et `net10.0-windows10.0.19041.0`. Seuls les services RawGameController, son contrat Device contenant un objet WinRT et les services `Windows.Input.Acquisition*.cs` sont exclus de la cible portable. Le contrôle des éléments `Compile` évalués par MSBuild confirme cette répartition dans les deux cibles.

`RawGameControllerState.Switches` expose désormais `GameInputSwitchPosition[]`. La conversion réutilise la méthode existante dans l’acquisition WinRT. Le mapper App n’importe plus `Windows.Gaming.Input` et conserve ses conditions directionnelles, sa quantification SDL, ses axes et ses gâchettes. Une lecture indisponible renvoie les tableaux vides du code fourni.

App ne pilote plus la sélection des deux acquisitions physiques : `WindowsEmulationInputReader` projette leurs résultats et applique la calibration aux mêmes points ; `WindowsEmulationInputMapper` conserve la déduplication des touches, la saturation des déplacements et l’identification des souris. Le contrat devient `EmulationHostInputState`, la source `WindowsControllerSource`. Les anciens fichiers/types sont supprimés sans alias. L’interface `IControllerProfileStore` et son implémentation sont séparées, sans changement du stockage. Les fichiers consommateurs touchés utilisent le nommage à points. Aucun module d’émulation n’est modifié.

### Validation

Infrastructure (deux cibles) et App : Debug et Release, zéro erreur et zéro avertissement. Les 88 tests ciblés permanents passent dans chaque configuration : 61 entrées/calibration/vibrations, dix de présentation, cinq diagnostics, neuf états physiques, trois acquisition/mappage/architecture. Les avertissements préexistants propres aux projets de tests restent hors périmètre.

Un contrôle temporaire du coordinateur a exécuté dans chaque configuration le démarrage, le rafraîchissement via le délégué, la lecture normale/détaillée et clavier-souris, puis l’arrêt dans un `finally`. Résultats : un descripteur, un contrôleur GameInput, aucun repli WinRT supplémentaire, un état détaillé et six sources de pointeur ; absence de doublons et arrêt effectif du worker/libération de GameInput vérifiés. Les neuf valeurs directionnelles WinRT sont également comparées à la conversion de production. Les sources temporaires de contrôle et de mesure ont été supprimées.

### Coût isolé de la conversion WinRT

La tentative de mesure du chemin complet de lecture avant modification n’a trouvé aucun périphérique dans l’énumération WinRT immédiate, en Debug comme en Release. Elle n’est donc pas une mesure de performances exploitable et n’indique pas une panne du périphérique. Le contrôle final du coordinateur ci-dessus trouve bien le contrôleur via GameInput.

Mesure de substitution limitée au traitement supplémentaire : ancien chemin retournant le tableau directionnel existant, contre allocation d’un tableau `GameInputSwitchPosition` et conversion de ses éléments. Même boucle/banc dans les deux cas, 40 000 appels de chauffe, cinq séries de 200 000 appels, `Stopwatch` et allocations du thread courant. La méthode de conversion de production est appelée par un délégué préparé hors mesure ; son coût d’appel est inclus et peut différer de l’inlining du chemin réel. Ces chiffres ne représentent ni la lecture WinRT complète, ni le coût global des acquisitions, ni les FPS.

| Configuration / directions | Avant min / médiane / max (ns) | Après min / médiane / max (ns) | Surcoût médian | Avant → après octets |
|---|---:|---:|---:|---:|
| Debug / 1 | 7,76 / 7,96 / 8,13 | 18,30 / 22,41 / 43,92 | +14,45 ns (+181,53 %) | 0 → 32 |
| Release / 1 | 9,83 / 9,98 / 10,28 | 22,18 / 31,35 / 67,37 | +21,37 ns (+214,13 %) | 0 → 32 |
| Debug / 4 | 7,95 / 8,04 / 8,22 | 47,44 / 49,75 / 63,92 | +41,71 ns (+518,78 %) | 0 → 40 |
| Release / 4 | 9,52 / 9,67 / 9,70 | 75,09 / 94,85 / 103,14 | +85,18 ns (+880,87 %) | 0 → 40 |

Le tableau de conversion ajoute donc une allocation mesurée ; aucune neutralité des allocations n’est revendiquée. La dispersion et le protocole synthétique limitent l’interprétation des temps. Le coût total sur un périphérique WinRT reste à mesurer lorsqu’une référence avant/après de lecture complète est disponible. Aucune optimisation supplémentaire ni nouvelle campagne de jeux n’est effectuée.

## Étape 11 : classement App et identité des affectations — 13 décembre 2026

Référence : `ca1ff72a6543bab6975e5a7db29079d6ec06c743`. Le contrôle fourni confirme les étapes 8 à 10 ; aucun changement supplémentaire du multiciblage n’est effectué.

`Controller.Binding.Names.cs` est déplacé dans `Services/Input/Bindings`, avec le même type `ControllerBindingNames`. Le service conserve uniquement les noms mémorisés pour l’affichage des binds déconnectés et leur persistance existante (`Controllers/binding-names.json`, écriture atomique SDK, suffixe `.tmp`, dictionnaire insensible à la casse). Ces éléments fixes sont regroupés dans `Controller.Binding.Storage.Constants.cs` ; aucun nouveau texte traduit n’est nécessaire.

La méthode `ResolveConnectedAliases`, son cache et l’association automatique par nom commercial sont supprimés. Son unique consommateur, `MachineInputController`, transmet directement les états physiques après le filtre existant de relâchement OSD. Les deux manettes portant le même nom ne sont plus substituées par ce service. Les appels `Find` et `Remember` servant à l’affichage restent raccordés.

`AlternateDeviceIds` reste intact : ses usages existants dans la résolution SDK et la sérialisation/désérialisation des instantanés ont été vérifiés. La suppression de la substitution par nom n’interdit pas les alias explicitement fournis par les autres mécanismes.

Les trois fichiers de constantes sont déplacés vers `Constants/Input/Calibration` et `Constants/Input/Emulation/Windows`, avec conservation vérifiée de leurs types et valeurs. Les imports de tous les consommateurs et tests sont actualisés ; les imports devenus inutiles sont retirés. Les anciens dossiers `Services/Input/GameInput` et `Constants/Input/GameInput` sont supprimés après vérification de leur contenu vide.

Validation : App compile en Debug et Release avec zéro erreur et zéro avertissement. 89 tests existants réussissent dans chaque configuration : les 88 tests ciblés précédents et le contrôle de priorité de l’identifiant physique sur les alias SDK. Aucun test ou outil temporaire n’est ajouté ; aucun benchmark ni gain de performances n’est revendiqué. Les avertissements préexistants propres aux projets de tests restent hors périmètre. Infrastructure, le SDK et les modules d’émulation ne sont pas modifiés.

L’étape 12 annonce la reprise du dictionnaire matériel commun, mais ne fournit pas encore ses définitions ni le remplacement des consommateurs. Les contrats déjà présents et les anciens profils graphiques sont conservés sans recréation, suppression ou déduction de nouvelles caractéristiques matérielles.

## Étape 12 : structure du catalogue matériel — travail en cours

Référence de départ : `6eeaece12`. Le lot reprend les instructions reçues jusqu’au point 12.43, avec les remplacements graphiques encore différés décrits plus bas et la rectification architecturale finale : les contrats publics, énumérations communes et identifiants permanents appartiennent au SDK Emulation. Le déplacement initial vers Infrastructure et le changement de packaging associés sont annulés. Les nouveaux noms à points et les types sans préfixe Emulation sont conservés ; aucun alias de compatibilité n’est ajouté.

```mermaid
flowchart TD
    App --> Infrastructure["Infrastructure : catalogue et implémentation"]
    App --> SDK["Emulation SDK : interface, contrats et identifiants"]
    Infrastructure --> SDK
    Sega["Emulation.Sega"] --> SDK
    Acorn["Emulation.Acorn"] --> SDK
    Others["Autres modules"] --> SDK
```

Les modules continuent d’utiliser les contrats SDK ; aucune dépendance vers Infrastructure n’est introduite. Infrastructure référence désormais Emulation. L’interface publique `IPeripheralHardwareCatalog` et la propriété nullable `EmulationSdk.PeripheralHardwareCatalog` permettent la consultation du catalogue sans son implémentation. App instancie `PeripheralHardwareCatalogService` avant le parcours de `EmulationModuleRegistry.Modules`. Le service partage le dictionnaire existant, sans copie. L’identification USB reste dans Infrastructure, hors de l’interface des modules.

Les neuf contrats matériels, cinq énumérations et quatre fichiers de constantes restent dans les dossiers Contracts, Enums et Constants du SDK, avec des noms `Peripheral.*`. Les valeurs des identifiants et l’ordre des catégories sont conservés ; la catégorie commune est `PeripheralHardwareCategory`, distincte des catégories internes des modules. Les coordonnées et GeometryPath de l’ancien contrat SVG sont retirés comme demandé. La propriété `IsExactModelMatch` complète l’identité matérielle.

Le catalogue unique est dans `Infrastructure/Hardware/Input/Dictionaries/Peripherals`. Les filtres par catégorie, fabricant et machine partagent ses définitions. L’identification compare VID/PID, révision et interface lorsque renseignées, conserve la priorité des correspondances plus spécifiques et refuse les égalités ambiguës entre définitions distinctes.

### Reconnaissances fournies

Sept définitions reprennent huit couples VID/PID existants, sans inventer de commandes, moteurs ou connecteurs :

| VID:PID | Identifiant | Exact |
|---|---|---|
| 045E:028E | xbox-360 | Non |
| 045E:0B12 | xbox-series | Non |
| 10F5:7122 | xbox-rematch-core | Oui |
| 054C:05C4 et 054C:09CC | sony-dualshock-4 | Oui |
| 054C:0CE6 | sony-dualsense | Oui |
| 0810:E501 | mega-drive-6-usb-replica | Oui |
| 0079:0006 | nintendo-64-usb-replica | Oui |

Les deux répliques ont un fabricant `Unknown`, des identifiants propres et des LayoutId `mega-drive-6` et `nintendo-64-pad`. Elles ne sont pas déclarées comme manettes originales Sega/Nintendo et n’héritent d’aucune caractéristique matérielle non fournie. Les noms invariants et valeurs numériques d’identification sont dans les constantes appropriées.

### Préférences et options

Le stockage et son interface sont déplacés dans Infrastructure : `PeripheralPresentationProfile`, `IPeripheralProfileStore`, `PeripheralProfileStore` et `PeripheralPresentationProfileStore`. App injecte le chemin `Controllers/peripheral-presentations.json` et l’écriture via le SDK. L’ancien `visual-models.json` reste intact ; aucune migration automatique de ses valeurs numériques n’est créée. Le cache reste insensible à la casse des identifiants physiques et n’est publié qu’après réussite de l’écriture.

Les options utilisent les identifiants textuels du catalogue, distinguent une sélection explicite d’une identification exacte et préservent les noms personnalisés. Les sélecteurs d’axes consultent ce stockage. Les quatre anciens fichiers de contrat, interface, stockage et service de profils remplacés sont supprimés. L’ancien `Controller.Visual.Model.Catalog.cs`, sans consommateur de production après raccordement des options, est également supprimé avec remplacement de ses tests par ceux du catalogue unique. La sélection d’une zone de souris dans les réglages sélectionne la commande sans démarrer automatiquement sa capture.

### Préparation SVG et limite actuelle

Le résolveur suit les LayoutId avec un ensemble de détection des cycles, restreint les chemins à `Assets/Peripherals` et aux fichiers SVG existants. `PeripheralSvgLoader` charge un SKSvg, transfère sa propriété à l’appelant en cas de réussite et le libère en cas d’échec. La libération lors du remplacement de la représentation appartiendra au visualiseur qui le consommera.

Svg.Skia 5.1.1 est choisi pour rester compatible avec SkiaSharp 3.119.4 ; les dépendances résolues conservent bien ces deux versions. La page NuGet de référence est https://www.nuget.org/packages/Svg.Skia/5.1.1. Les ressources SVG sont déclarées dans le projet App.

Le rendu principal, les interactions, animations et surbrillances SVG restent à remplacer selon le point 12.43. Les définitions fournies n’ont pas encore de SvgResourcePath ; les anciennes dispositions graphiques encore utilisées ne sont donc pas supprimées à ce stade. Aucun pont vers l’ancien enum n’est ajouté pour simuler un raccordement SVG complet.

### Validation du lot fourni

Le paquet SDK local portable a été généré et inspecté : assembly SDK dans lib/net10.0, aucune DLL ni dépendance Infrastructure. L’invocation utilise `PackEmulationSdk=true`, `BuildProjectReferences=false`, `--no-build --no-restore` après restauration ; le réglage de références évite que la cible de packaging redemande une compilation malgré NoBuild. Aucune publication NuGet/GitHub n’est effectuée.

Le contrôle d’architecture préexistant est adapté à la direction explicitement corrigée : Infrastructure référence Emulation, Emulation ne référence pas Infrastructure ; App/WPF restent absents d’Infrastructure. Les nouveaux tests du catalogue vérifient son accès par le contrat SDK et l’identité distincte des répliques. Un contrôle de persistance temporaire, supprimé après validation, vérifie les identifiants textuels, la lecture JSON, le changement de chemin, la casse et le maintien du cache après échec d’écriture.

Résultats Debug et Release : les 32 contrôles ciblés passent dans chaque configuration (27 contrôles existants, trois contrôles permanents du catalogue et deux contrôles temporaires de persistance/rendu SVG synthétique). Le SVG synthétique de 10 × 10 est chargé puis rasterisé ; le pixel central est rouge. Ce test de compatibilité des bibliothèques ne valide pas le remplacement du visualiseur. Le fichier de contrôles temporaires et les paquets NuGet de vérification ont été supprimés ; les trois nouveaux tests autonomes du catalogue restent.

Le groupe élargi `RetroMediaLab.Tests.Emulation.ControllerInput` donne 296 réussites et trois échecs sur 299 en Debug comme en Release. Les échecs de `LegacyAnalogAxisTests.SpecialControllerAxesArePairedUnassignedAndPersisted` portent sur les nombres de directions opposées : Sports Pad 4 attendues / 0 obtenue, XE-1AP 8 / 6, canne Dreamcast 8 / 10. Les assertions sont conservées. Les deux fichiers Sega modifiés (`Input.Settings.cs`, `Input.Visuals.cs`) sont identiques à HEAD après normalisation des imports et noms de types ; les cinq énumérations conservent leurs membres, ordre et valeurs. Aucune ancienne build n’a été exécutée pour qualifier indépendamment l’antériorité de ces trois échecs.

Infrastructure compile pour ses deux cibles en Debug et Release avec zéro erreur et zéro avertissement. L’application et les 24 modules sont compilés dans les deux configurations. Des avertissements CA1416 préexistants subsistent dans certains modules, ainsi que les avertissements précédemment connus des projets de tests.

Le script Debug complet a réussi. Le conditionnement Release a nécessité une reprise après disparition de fichiers de publication pendant des restaurations concurrentes ; cette concurrence a été arrêtée. Les sorties d’App et des deux modules manquants ont été republiées et remises en place, sans modification du script. Les exécutables, les 24 manifestes et les 24 DLL de modules ont été vérifiés dans les deux distributions. Les versions des dépendances des sorties réutilisées ne sont cependant pas toutes uniformes : la distribution Debug doit encore être reconditionnée avant d’être considérée comme validée en exécution. Le seul constat de présence des fichiers n’est pas présenté comme une validation des machines.

Les résultats fonctionnels ci-dessus concernent les tests exécutés, sans mesure FPS ni affirmation de gain de performances. Le lot graphique reste ouvert au point 12.43 : moteur, sélection d’éléments, animation et surbrillance SVG ne sont pas encore fournis/raccordés. Aucun ancien fichier graphique encore utilisé n’est supprimé pour masquer cette limite. Aucun commit de clôture complète du chantier graphique n’est revendiqué.

## Étape 13 — Sélection et préparation des interactions SVG (état avant 13.11)

Les dix fichiers désignés sont renommés avec des points, sans changement des noms de types. Les choix de périphériques et leurs commandes restent disponibles sans image. Les définitions de commandes et de sorties propres à chaque identifiant sont sélectionnées indépendamment du rendu. Apply vérifie aussi l'identifiant de configuration, en plus du module et de la machine. Un clic graphique sélectionne la commande sans lancer sa capture.

La prévisualisation évalue les expressions composites par le résolveur SDK à cinq arguments. Le contrôleur neutre est EmulationControllerState.Empty. Selon la décision utilisateur, PhysicalMouse reçoit l'instantané complet, avec Pointers, pour préserver les identifiants des souris individuelles ; les boutons de la souris agrégée ne remplacent pas ceux des souris affectées.

PeripheralSvgInteraction et son constructeur regroupent les identifiants SVG par commande et position, avec déduplication sensible à la casse. Les listes de sélection et de surbrillance utilisent ElementIds lorsqu'elles sont absentes. Aucune zone sans définition n'est inventée. Le moteur de rendu SVG complet reste à fournir ; les anciens fichiers graphiques encore utilisés ne sont pas supprimés. Les clés de traduction existantes sont réutilisées, sans nouveau texte d'affichage.

Validation ciblée : 17/17 contrôles réussis en Debug et Release (expressions composites, souris individuelles, configuration, commandes sans image et interactions SVG). Les cinq parcours locaux donnent 4/5 dans chaque configuration : SG-1000, USB Sony et les deux parcours d'axes groupés passent. ColecoCategoriesSelectNativeDevicesAndPreserveStoredIdentifiers échoue car Keypad1 reste dans les valeurs après sélection du volant. CapturePortBindings conserve les anciennes valeurs et est inchangé ; l'antériorité de cet échec n'est pas affirmée sans exécution de la référence. L'assertion reste intacte ; la décision de correction ou de report est demandée. Les trois échecs d'axes legacy exclus du lot ne sont pas relancés.

Le SDK compile en Debug et Release sans avertissement. La compilation ciblée App Release donne zéro erreur et zéro avertissement. Les projets de tests émettent leurs avertissements existants. Aucune mesure de performances ni validation de machine complète n'est revendiquée pour ce lot.

## Étape 13.11–13.85 — Visualiseur SVG générique et affectations isolées

Base du worktree : `ea3c2b5d7`. Les blocs fournis sont intégrés dans leur ordre, y compris les corrections successives de la composition et du résolveur. Le plan de refonte utilisateur reste inchangé. Le point Coleco laissé en attente dans l'état précédent est corrigé selon la décision utilisateur.

### Affectations par configuration, port et périphérique

`EmulationControllerBindingProfile` conserve un identifiant de contrôleur, un identifiant de modèle éventuel et ses valeurs de commandes. `EmulationControllerPort.BindingProfiles` transporte ces profils. Les configurations Sega et Coleco les conservent dans leurs propres contrats, sans référence à Infrastructure.

Le contrôleur App mémorise le périphérique auquel appartiennent les lignes affichées. `CapturePortBindings()` enregistre uniquement ces lignes dans son profil ; un changement de sélection charge le profil du nouveau périphérique. Les anciennes commandes restent sauvegardées mais ne figurent plus parmi les valeurs actives du nouveau périphérique. Le retour sur le précédent restaure ses affectations. Les profils appartiennent au port dans la configuration, sans cache partagé entre instances.

Le test Coleco original conserve son assertion d'absence de Keypad1 sur le volant et passe désormais. L'ancien test SG-1000 demandait au contraire la copie automatique du pad vers le joystick : cette assertion est remplacée conformément à la nouvelle règle utilisateur, avec vérification du profil archivé et de sa restauration après sérialisation JSON. Un test SDK/App autonome vérifie également deux ports indépendants et le refus d'appliquer les éditeurs d'une autre configuration.

### Rendu et interactions

Le visualiseur principal utilise uniquement les définitions matérielles, les associations de commandes, les identifiants SVG et leurs valeurs. Les anciens partials de dessin spécialisés sont remplacés par `Controller.Visualizer.Svg.cs` et `Controller.Visualizer.Animation.cs`.

Un résultat unique `PeripheralSvgLayout` contient la définition graphique et le chemin du SVG. Le résolveur suit les LayoutId sans modifier l'identité matérielle, détecte les cycles et limite les ressources aux fichiers SVG du répertoire autorisé. Le chargeur reçoit ce résultat ; l'ancien résolveur de ressources séparé est supprimé. L'image et les interactions proviennent ainsi de la même définition.

Les formes simples, les groupes et leurs transformations sont lus depuis le SVG. Le hit-testing utilise leurs géométries, conserve ControlId et PositionId et distingue les positions d'une même croix. En mode émulé, le clic sélectionne la commande sans lancer sa capture. Les quatre thèmes synchronisent PeripheralId, ControlBindings, Mode et SvgState et détachent leurs événements à la fermeture. Leurs vues détenues sont libérées sans détruire le visualiseur source emprunté.

Les animations supportent translation, rotation, échelle et opacité. Chaque composition repart du document original ; ses géométries servent également au hit-testing. Les remplissages et l'ordre du SVG restent à la charge de Svg.Skia. Une image statique est réutilisée jusqu'au redimensionnement ou au changement d'animation ; un état animé identique ne recompose pas le document. Les ressources natives sont libérées lors du remplacement, du déchargement et d'un échec d'initialisation.

Les identifiants XML, diagnostics et paramètres graphiques identifiables ajoutés sont dans les constantes. Aucun nouveau texte utilisateur ni nouveau système de traduction n'est introduit.

### Acquisition et associations

Les projections physiques restent dans Infrastructure. GameInputLiveState est conservé : ses contrôles, commutateurs et états de gamepad sont convertis en sources physiques, puis en PeripheralControlValue. La projection vers un Span fourni n'alloue pas ; la projection GameInput alloue encore son tableau d'instantané et certaines chaînes, conformément au code fourni.

Le catalogue d'associations physiques est volontairement vide : aucun VID/PID, bouton ou axe n'est inventé. Les identifiants de backend SDL/RawGameController sont déclarés mais leur raccordement à ces nouvelles associations n'est pas fourni. Les listes de contrôles détectés restent utilisables sans SVG ni association physique.

Le SDK transporte PeripheralControlBinding et expose GetControlBindings(). Les associations Sega fournies conservent les commandes actuelles pour les manettes Mega Drive, Dreamcast et Saturn désignées. Les sticks analogiques et périphériques spécialisés non fournis ne sont pas complétés arbitrairement. Les contrats et identifiants restent dans le SDK ; le dictionnaire et l'acquisition restent dans Infrastructure.

### Validation ciblée

Application : compilation ciblée Debug et Release, zéro erreur et zéro avertissement. Sega : zéro erreur et zéro avertissement dans les deux configurations. Coleco : compilation réussie dans les deux configurations avec son avertissement CA1416 dans `Emulators/Common/Interop/Factories/MachineFactory.cs`, hors des modifications. Les projets de tests conservent leurs avertissements existants.

Dans chaque configuration, 53 contrôles du groupe SVG/options/thèmes passent, dont un contrôle temporaire de composition et de mesure. Les cinq parcours locaux sont validés : Coleco, USB Sony, les deux sélections d'axes groupés et SG-1000. En Debug, les quatre premiers ont passé ensemble ; le contrôle SG-1000 a ensuite été adapté à la nouvelle exigence d'isolation et a passé séparément. En Release, les cinq passent ensemble.

Le contrôle temporaire utilise un SVG synthétique 100 × 60 : l'élément déplacé est dessiné à sa nouvelle position, son ancienne position est transparente, ses géométries suivent et le retour au repos n'accumule aucune transformation. Le SVG est supprimé dans finally ; le fichier de test temporaire est supprimé après utilisation. Les 52 contrôles permanents du groupe et les cinq parcours locaux restent. Les trois échecs d'axes legacy exclus du lot ne sont pas relancés. Aucun jeu ni matériel physique n'est déclaré validé par ces tests.

Mesure synthétique sur .NET 10/Windows : 20 compositions de chauffe, 200 mises à jour alternées avec composition XML, lecture des géométries et rasterisation 100 × 60 ; 100 000 contrôles d'état inchangé après initialisation de l'égalité des records.

| Opération | Debug | Release | Allocation managée |
| --- | ---: | ---: | ---: |
| État changé : composition + géométries + rendu | 592,408 µs/mise à jour | 399,468 µs/mise à jour | 51 938 octets/mise à jour |
| État inchangé : contrôle du cache d'animation | 84,75 ns/contrôle | 9,84 ns/contrôle | 0 octet après initialisation |

Ce sont des coûts descriptifs d'un SVG synthétique, sans référence avant/après équivalente et sans gain revendiqué. La recomposition complète reste coûteuse ; aucune optimisation par couches n'est ajoutée dans ce lot.

### Limites conservées

Les fichiers SVG des modèles, le remplissage vérifié des associations physiques et le raccordement des autres modules ne sont pas fournis. Le hit-testing des références use, viewBox imbriquées, masques, clipping et styles complexes reste limité. Les animations pilotées par les sorties matérielles ne sont pas raccordées. Les anciens profils/catalogues graphiques et convertisseurs dont la migration est annoncée comme restant à fournir ne sont pas supprimés globalement ; ils ne constituent pas le moteur du nouveau visualiseur.

Le remplacement des thèmes est réalisé à partir de leurs consommateurs existants selon le contrat 13.84. Aucune clôture de l'ensemble du système de périphériques ni validation complète des modèles réels n'est revendiquée.

## Étape 14 — États identiques et persistance des autres modules

Référence examinée : `447fabfe7`. La revue fournie confirme l'architecture et demande de comparer les valeurs graphiques avant publication, de vérifier les anciens consommateurs et d'étendre la persistance des profils aux autres modules.

`PeripheralSvgStateComparison.AreEqual()` compare les commandes par identifiant, indépendamment de l'ordre du dictionnaire, puis les valeurs physiques dans leur ordre, avec ControlId et PositionId. Le setter du visualiseur ne publie plus PresentationChanged et ne déclenche plus les animations pour un état équivalent. La création des instantanés en amont reste inchangée. Les cinq tests de comparaison fournis sont complétés par un contrôle du nombre réel de publications du visualiseur.

La recherche des consommateurs ne trouve aucun usage de l'ancien convertisseur, de ses mappings ou de ControllerVisualInput depuis les présentateurs, services et contrôleurs App. Les profils PNG ne dépendent pas de ces classes. Le convertisseur, ses mappings, ControllerVisualInput, ControllerVisualState, ControllerVisualControl et leurs constantes sont supprimés sous leurs noms à points. Le test de l'ancienne conversion graphique est remplacé par deux contrôles du mapper GameInput courant : conservation des index et positions diagonales, effacement des anciennes valeurs, axes et bits individuels du gamepad. Les profils et le catalogue PNG restent conservés : leurs données n'ont pas toutes été transférées et aucune conversion automatique de leurs zones en caractéristiques matérielles n'est réalisée.

La persistance BindingProfiles est raccordée aux contrats, aux descriptions SDK et à l'application des réglages dans Acorn, Amstrad, Apple, Atari, Bandai, Commodore, Epoch, Example, Fairchild, Mattel, Microsoft, NEC, Nintendo, Panasonic, Philips, Sharp, Sinclair, SNK, Sony, Thomson et Watara. Le raccordement Sony couvre aussi les ports USB synthétiques. Les contrats modifiés sont renommés Controller.Contracts.cs, sans changement des noms de types ni des noms JSON existants. Sega et Coleco étaient déjà raccordés. Wenquxing ne décrit aucun port de contrôleur et ne nécessite pas de nouveau stockage de profil de port.

Le contrôle de persistance parcourt les 24 modules et toutes leurs machines déclarées, injecte un profil sauvegardé distinct des valeurs actives, applique les réglages, sérialise la configuration dans son type concret, la relit puis vérifie la restitution de chaque profil et son absence des commandes actives. Il ne lance aucun cœur, jeu, BIOS ni périphérique physique. Les 24 cas passent en Debug et Release ; Wenquxing vérifie explicitement l'absence de port. Aucun dossier de données n'est créé par ces contrôles.

Les contrôles SVG et GameInput donnent 12 réussites par configuration : cinq comparaisons, une publication, deux projections GameInput, la synchronisation Windows 3.1 et trois mesures temporaires. En Debug, le groupe comparaison/publication/synchronisation/mesure passe avec dix cas, puis les deux contrôles GameInput passent séparément. En Release, les douze passent ensemble. Le test temporaire de mesure est ensuite supprimé ; neuf contrôles permanents restent pour ce groupe. Les assertions fonctionnelles existantes ne sont pas affaiblies.

Mesures de comparaison d'états équivalents, avec dictionnaires distincts et aucune valeur physique : 10 000 comparaisons de chauffe, puis 100 000 comparaisons. Les clés et instantanés sont construits avant la mesure.

| Nombre de commandes | Debug | Release | Allocation par comparaison |
| ---: | ---: | ---: | ---: |
| 0 | 58,46 ns | 9,91 ns | 0 octet |
| 16 | 2 786,45 ns | 2 222,51 ns | 56 octets |
| 64 | 9 356,22 ns | 5 564,57 ns | 56 octets |

L'énumération du dictionnaire par son interface alloue 56 octets pour les états non vides. Le code fourni est conservé sans optimisation supplémentaire. Le test du visualiseur démontre que deux états équivalents ne déclenchent qu'une publication et qu'une valeur différente en déclenche une nouvelle ; ces mesures ne constituent pas une comparaison FPS avant/après ni une mesure du gain global de l'interface.

La compilation des 24 modules et de l'application réussit dans les deux configurations. Les avertissements interop CA1416 et ceux des projets de tests restent hors périmètre. Une invocation concurrente de deux builds WPF a provoqué des erreurs de verrouillage des ressources générées ; elle est arrêtée, puis la compilation est reprise séquentiellement, sans modification du code ni désactivation de contrôle pour contourner ces erreurs.

## Points 13.86–13.91 — Nommage des vues et prévisualisation facultative

Le raccordement des thèmes déjà présent dans 447fabfe7 est conservé : Mode, PeripheralId, ControlBindings et SvgState sont transmis au visualiseur du thème, et le monitoring est arrêté lorsque la vue est masquée. Aucun second raccordement ni alias de compatibilité n'est ajouté.

Dans Orbit, Windows31, Windows95 et WindowsXP, le fichier Input.Drawing.View.cs devient Peripheral.Svg.View.cs et le type devient PeripheralSvgView. Le constructeur et son champ utilisent selectCommand ; ZoneClicked transmet un commandId à ce callback. Les consommateurs des quatre thèmes et le test Windows 3.1 utilisent le nouveau type. Le test existant Windows 3.1 et trois contrôles complémentaires des autres thèmes vérifient la synchronisation, le détachement des événements et la conservation de la source empruntée après fermeture. Les quatre cas passent en Debug et Release.

Emulation.Binding.Visualization.Controller.cs devient Emulation.Peripheral.Preview.Controller.cs, avec le type et le constructeur EmulationPeripheralPreviewController. Toutes ses références sont actualisées, y compris l'éditeur de port, les paramètres d'émulation et les quatre vues des thèmes ; aucun ancien type n'est conservé.

Update() retourne avant l'acquisition physique si le visualiseur n'est pas chargé, visible et doté d'un SVG. Dans les options des périphériques physiques, ApplyLiveState() conserve la lecture et l'affichage du tableau, mais ne projette les valeurs graphiques que si une association existe et qu'un SVG est affiché. Sinon, l'état graphique est vide.

Le contrôle autonome PeripheralPreviewWithoutArtworkTests force une association physique synthétique sans SVG, injecte un bouton pressé via la source de test et vérifie que le tableau et PresentationLiveState reçoivent toujours cet état tandis que PhysicalValues reste vide. Les contrôles finaux des options, de cette absence de SVG, des quatre thèmes et des paramètres Windows 3.1 donnent 18 réussites dans chaque configuration. Aucun jeu ni périphérique hôte réel n'est utilisé par ces contrôles.

La compilation ciblée finale de l'application réussit en Debug et Release avec zéro erreur et zéro avertissement. Les modules déjà validés au point 14 ne sont pas reconstruits pour ces renommages App. La recherche des anciens noms InputDrawingView et EmulationBindingVisualizationController dans les sources, XAML et projets ne trouve aucune référence restante. Les chemins sans points cités au point 13.87 ne sont ni recréés ni utilisés pour le nettoyage.

Aucun gain de performances n'est annoncé pour ces gardes et renommages : les validations contrôlent le comportement et les appels évités dans le code, sans mesure avant/après de l'interface complète. Le plan de refonte et les règles Git restent inchangés.

## Points 13.92–13.102 — Finalisation du socle commun

EmulationPeripheralPreviewController devient IDisposable et possède seul le cycle de vie du polling graphique : Loaded, Unloaded, IsVisibleChanged et PresentationChanged. Son timer n'est actif que pour un visualiseur chargé, visible et doté d'une image. L'arrêt efface l'état graphique ; Dispose détache les événements et le tick. La fréquence configurée reste 33 ms.

L'éditeur de port devient IDisposable. Le contrôleur de paramètres libère la prévisualisation précédente de la souris et les prévisualisations des anciens ports lors du remplacement d'une configuration ou de la reconstruction des éditeurs. Les thèmes n'ont plus de méthodes Start/Stop, d'abonnements Loaded/Unloaded/IsVisibleChanged ou de méthode UpdateMonitoring pour gérer le polling eux-mêmes.

Les quatre PeripheralSvgView reçoivent uniquement la source et l'InputBindingEditor. Leur gestionnaire CommandClicked appelle directement SelectBinding(), sans callback supplémentaire et sans capture automatique. Les champs sont _source, _visualizer, _previewController, _editor, _bindings et _disposed. Les huit consommateurs des thèmes et les tests utilisent ce constructeur à deux arguments ; aucun alias ni ancien type n'est ajouté.

HasArtwork utilise CurrentPicture : une composition dynamique effectivement chargée constitue aussi une image disponible. InitializeAnimations() libère la composition précédente, puis ne crée aucun compositeur tant que l'image statique n'est pas chargée, que la disposition manque ou qu'aucune commande ne porte d'animation.

### Validation du périmètre 13.101

App compile en Debug et Release avec zéro erreur et zéro avertissement. Les 52 contrôles permanents demandés et les 12 contrôles pertinents ajoutés depuis ce groupe sont validés dans les deux configurations, soit 64 contrôles permanents. Les cinq parcours locaux SG-1000, Coleco, USB Sony et les deux sélections d'axes groupés passent dans les deux configurations. Les projets de tests conservent leurs avertissements préexistants.

Le premier passage permanent a révélé quatre attentes de tests devenues incompatibles avec Stop() : elles demandaient de conserver un état actif dans un visualiseur non chargé et sans SVG. Les tests de ce cas vérifient désormais l'état graphique vide et la conservation de la source empruntée, conformément au code fourni. La transmission intacte de l'état quand l'image est chargée est vérifiée séparément dans les quatre thèmes, sans modifier la logique de production pour satisfaire l'ancienne attente. Les 60 autres contrôles permanents déjà passés ne sont pas relancés ; les quatre cas concernés passent après cette adaptation de contexte.

Un fichier de validation temporaire dans le projet de tests existant couvre sept cas supplémentaires dans chaque configuration. Il utilise un SVG synthétique et des fenêtres WPF hors écran, sans lancer l'application principale ni un cœur d'émulation. Chaque fenêtre est fermée dans finally, le dispatcher est laissé vider sa file et les ressources graphiques sont libérées. Le fichier SVG est supprimé dans finally ; le fichier source de ces sept contrôles est supprimé après utilisation.

| Critère | Vérification réalisée |
| --- | --- |
| Sans SVG | Choix et commandes d'affectation accessibles, tableau physique conservé |
| SVG statique | Pixels de rendu, géométrie et cible de sélection |
| SVG animé | Déplacement réel des pixels et des zones de hit-testing, absence de l'ancienne représentation |
| Vue masquée | Timer arrêté dans Base et les quatre thèmes |
| Vue réaffichée | Timer réactivé et nouvel état transmis |
| Sélection SVG | Événement de commande après résolution de cible ; ligne sélectionnée, aucune capture clavier démarrée |
| Périphérique précédent | Affectations restaurées après changement et sérialisation JSON |
| Autre configuration | Refus de réutiliser les éditeurs d'une autre identité de configuration |
| Fermeture | Timer arrêté, image libérée, source empruntée conservée et fenêtres fermées |
| Disponibilité réelle | Une composition valide est reconnue même sans picture statique ; aucune animation créée sans picture statique chargée |

Pour rendre les contrôles de cycle de vie déterministes sans acquérir les entrées physiques de l'hôte, le test vérifie d'abord l'intervalle de production de 33 ms puis éloigne le tick du timer qu'il possède. Il contrôle ses transitions d'activation et d'arrêt, sans prétendre mesurer un taux réel d'acquisition ou un gain CPU. Les associations et définitions synthétiques restent locales au test et ne remplissent pas le catalogue de production.

Le socle est validé au périmètre fourni. Aucune nouvelle abstraction ni optimisation graphique n'est ajoutée. Le prochain lot concerne le catalogue unique Infrastructure, ses fabricants/références/révisions, commandes, axes, positions et sorties, leurs associations et les véritables modèles SVG avec leurs animations. La suppression exhaustive des anciens catalogues PNG n'est pas déclarée achevée ; leurs données non transférées restent conservées pour ce prochain chantier. Le plan utilisateur reste inchangé.

Le script normalisé `scripts/local-building.cmd --building=debug --modules=0` termine avec succès. L'exécutable `build/Debug/Retro Media Lab/retromedialab.exe` est présent. Cette distribution inclut Example, sans modules d'émulation supplémentaires ; elle ne constitue pas un nouveau benchmark ni une validation des jeux. Aucun commit n'est créé pour cette finalisation.
