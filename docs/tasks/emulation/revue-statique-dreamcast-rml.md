# Revue statique des changements Dreamcast, réseau et RML

Périmètre examiné le 29 novembre 2026. Le présentateur, le chargement des dépendances graphiques, la configuration réseau Dreamcast et les associations de manettes modifiées dans le worktree. Les constats ci-dessous sont issus de la lecture du code.

## Défaillances relevées

| Priorité | Constat | Conséquence | Code concerné |
|---|---|---|---|
| Haute | La validation du profil réseau retourne immédiatement si le nom du switch est vide. Le démarrage rejette ce même profil dans les modes Ethernet explicites. Il rejette également un mode NAT sans passerelle et un tunnel TCP sans adresse, conditions absentes de la validation à l’enregistrement. | Une configuration incomplète peut être enregistrée puis empêcher le démarrage de la Dreamcast. | [Validation du profil](../../../src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Network.Identity.cs#L48), [démarrage](../../../src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Services/ManagedCore.Dreamcast.cs#L132) |
| Haute | L’isolement de Vortice dépend du lanceur du paquet et de son dossier de DLL privées. Une exécution directe de l’application ou un banc qui référence son projet ne passe pas par ce résolveur. | Le conflit de versions Direct3D 11 peut subsister hors du parcours du lanceur distribué. Cette limite concerne le périmètre du correctif graphique. | [Lanceur](../../../src/RetroMediaLab.Launcher/Program.cs#L24), [dépendances publiées](../../../src/RetroMediaLab.App/RetroMediaLab.App.csproj#L44) |
| Moyenne | Le rapprochement par nom ne s’exécute que lors de la construction du sélecteur de sticks. Le remplacement modifie les lignes de l’éditeur sans signaler de changement par cet embranchement. La résolution en jeu cherche toujours l’identifiant exact. | Au redémarrage, le jeu peut continuer à chercher l’ancien identifiant tant que les associations de l’éditeur ne sont pas appliquées et enregistrées. | [Éditeur](../../../src/RetroMediaLab.App/Theme/Base/Views/Controls/Emulation/Input/InputBindingEditorAnalogFunctions.cs#L64), [résolution en jeu](../../../src/RetroMediaLab.Emulation/Functions/EmulationInputMappingFunctions.cs#L283) |
| Moyenne | Le code considère qu’un axe brut et une direction de stick sont des alias dès que leurs identifiants de manette correspondent et que leurs noms respectent les motifs attendus. Aucun lien entre l’axe physique et la direction nommée n’est vérifié. | Deux commandes réellement distinctes du même périphérique peuvent être affichées comme une seule. Le sélecteur peut alors proposer un choix qui ne représente qu’une partie de l’association enregistrée. | [Règle d’alias](../../../src/RetroMediaLab.App/ViewModels/Input/InputBindingRow.cs#L65), [sélection](../../../src/RetroMediaLab.App/Functions/Input/Bindings/AnalogBindingFunctions.cs#L137) |
| Moyenne | Le nom de la manette est ajouté au cache mémoire avant l’écriture du fichier. Si l’écriture échoue, l’erreur est ignorée. L’appel suivant pour le même nom se termine immédiatement puisque le cache contient déjà la valeur. | Un échec transitoire d’écriture peut passer inaperçu et empêcher le rapprochement par nom après le redémarrage. | [Persistance des noms](../../../src/RetroMediaLab.App/Services/Input/GameInput/ControllerBindingNames.cs#L19) |
| Faible | La demande de rafraîchissement vidéo capture une trame avant de passer par le Dispatcher et l’abandonne si une autre trame a été publiée entre-temps. | Une remise en visibilité ou un changement de rendu peut perdre le rafraîchissement demandé. L’impact dépend des trames suivantes. | [Demande de trame](../../../src/RetroMediaLab.App/Presenters/Emulation/Machine/MachineVideoPresenter.cs#L382) |

- [x] Nettoyer les dossiers vides du workspace sans suivre les points de réanalyse ni entrer dans les dossiers de contrôle du dépôt. Deux dossiers ont été supprimés.
- [x] Consigner les défaillances et les références au code dans ce fichier.

## Corrections
- [x] Modifier Dreamcast.Network.Identity.cs pour aligner la validation sur le démarrage.
- [x] Modifier ControllerBindingNames.cs pour réessayer les écritures en échec.
- [x] Modifier MachineVideoPresenter.cs pour rafraîchir avec la dernière trame.
- [x] Modifier InputBindingRow.cs et AnalogBindingFunctions.cs pour écarter les rapprochements non prouvés.
- [x] Modifier ce document pour consigner la seconde revue après le commit.

Direct3D 11 hors lanceur reste ouvert.

## Deuxième revue statique après le commit 855479d66

- **Configuration des tunnels.** La validation vérifie la présence des champs TCP, mais leur format et les deux adresses UDP sont encore contrôlés au démarrage. Une adresse saisie avec un port invalide peut donc laisser un profil enregistré qui échoue ensuite au lancement. [Validation du profil](../../../src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Network.Identity.cs#L48), [lecture des points de terminaison](../../../src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Network.cs#L184).
- **Flux TCP interrompu en milieu de trame.** Si le jeton annule une lecture après consommation d’une partie de l’en-tête ou du contenu, le tunnel reste utilisable selon son interface. Un appel suivant repart à la position courante et interprète les octets restants comme un nouvel en-tête. Le risque concerne la réutilisation de la même connexion après annulation. [Lecture du tunnel](../../../src/RetroMediaLab.Network/Tunnels/EthernetTunnel.cs#L26).

## Suite des corrections
- [x] Modifier Dreamcast.Network.Identity.cs pour contrôler les points de terminaison avant enregistrement.
- [x] Modifier EthernetTunnel.cs pour interdire la reprise sur un flux potentiellement désynchronisé.
- [x] Modifier ControllerBindingNames.cs, MachineInputController.cs, EmulationControllerState.cs et EmulationInputMappingFunctions.cs pour résoudre en jeu les identifiants connus par nom unique.
- [x] Consigner la nouvelle revue après le commit.

## Troisième revue statique après le commit 726578128

- Le profil accepte deux adresses UDP de familles IP différentes. [Le moteur rejette cette combinaison au démarrage](../../../src/RetroMediaLab.Network/EmulationNetworks.cs#L90).
- Le protocole des modules hors processus sérialise DeviceId uniquement. [Les anciens identifiants de manette sont perdus lors du transfert](../../../src/RetroMediaLab.Emulation/Functions/EmulationHostProtocolFunctions.cs#L126).
- La résolution des alias balaie les identifiants mémorisés à chaque publication des entrées. Dès qu'un identifiant est absent, elle redemande la liste des périphériques connectés. [Le coût reste à mesurer](../../../src/RetroMediaLab.App/Services/Input/GameInput/ControllerBindingNames.cs#L19).

## Corrections de la troisième revue

- [x] Réseau
  - [x] Modifier src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Dreamcast.Network.Identity.cs pour refuser deux familles IP différentes.
- [x] Entrées
  - [x] Modifier src/RetroMediaLab.Emulation/Functions/EmulationHostProtocolFunctions.cs pour transporter les alias en conservant la structure des messages.
  - [x] Modifier src/RetroMediaLab.App/Services/Input/GameInput/ControllerBindingNames.cs pour mémoriser la résolution par inventaire de périphériques et noms enregistrés.
- [x] Revue générale
  - [x] Créer docs/tasks/revue-statique-application.md avec les nouveaux constats étayés et les zones examinées.
