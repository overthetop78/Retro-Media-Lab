# Revue statique de Retro Media Lab

Revue transversale après le commit `b7712e60a`. Fichiers examinés dans l’application WPF, la persistance des réglages, la publication des images média, les mises à jour et le chargement des modules. La précédente revue couvre aussi les entrées et les tunnels réseau. Cette passe est ciblée et ne couvre pas chaque fichier du dépôt.

## Nouveaux constats

| Priorité | Constat | Conséquence |
| --- | --- | --- |
| Haute | [JsonSettingsStore.SaveAsync](../../src/RetroMediaLab.Infrastructure/Settings/JsonSettingsStore.cs#L43) utilise un fichier temporaire fixe. [SettingsSaveQueue](../../src/RetroMediaLab.App/Services/Settings/SettingsSaveQueue.cs#L5) sérialise seulement les écritures d’une instance de la file. [Le contrôleur principal écrit directement](../../src/RetroMediaLab.App/Controllers/MainWindow/MainWindowLifecycleController.cs#L172). | Deux sauvegardes concurrentes du même profil peuvent ouvrir ou déplacer le même fichier temporaire. Le risque existe entre une sauvegarde de préférences déjà en cours et la fermeture. |
| Moyenne | [La fermeture attend SaveAsync avec WaitAsync](../../src/RetroMediaLab.App/Controllers/MainWindow/MainWindowLifecycleController.cs#L172) sans passer le jeton à la sauvegarde elle-même. | Après expiration du délai, l’application poursuit sa fermeture pendant que la sauvegarde peut encore écrire ou déplacer le fichier. |
| Moyenne | [La publication d’un ensemble d’images](../../src/RetroMediaLab.MediaEngine/Images/Writing/AtomicMediaFileSetWriter.cs#L46) arrête le rollback dès qu’une suppression ou une restauration échoue. Le finally peut aussi propager une erreur après publication réussie. | Une erreur secondaire peut masquer la cause initiale, laisser d’autres sorties à restaurer ou annoncer un échec alors que les nouvelles images sont déjà publiées. |
| Faible | [Chaque fenêtre de mises à jour crée un service](../../src/RetroMediaLab.App/Theme/Base/Views/Windows/Updates/UpdatesWindow.xaml.cs#L38) qui [crée son propre HttpClient](../../src/RetroMediaLab.App/Services/Updates/ApplicationUpdateService.cs#L28) et ne l’expose à aucun mécanisme de libération. | Des ouvertures et recherches répétées peuvent multiplier les pools de connexions. |

## Point encore ouvert

L’isolement de Veldrid reste assuré par le [lanceur distribué](../../src/RetroMediaLab.Launcher/Program.cs#L15). Le parcours de chargement direct avec Veldrid et d’autres versions de Vortice reste à traiter.
