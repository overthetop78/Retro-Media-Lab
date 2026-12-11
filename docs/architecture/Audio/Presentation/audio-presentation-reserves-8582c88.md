# Corrections des réserves du commit 8582c88

## Périmètre

AudioPresentation mutualise les traitements, jamais les paramètres des machines.
Les préférences générales ne reçoivent aucun égaliseur global. Chaque
configuration possède son profil et chaque sortie son historique de filtre.
Volumes, canaux et bruitages individuels existants sont conservés.
Raccorder uniquement les sorties existantes : aucun lecteur multimédia ajouté.
Le plan Dreamcast n’est pas modifié.

## Réalisation

- [x] 1. Compatibilité fonctionnelle du SDK.
  - [x] Créer `src/RetroMediaLab.AudioPresentation/Processing/PcmGainProcessing.cs` avec les calculs historiques inchangés ; modifier `AudioSampleProcessor.cs` pour les déléguer à cette source commune.
  - [x] Modifier `src/RetroMediaLab.Emulation/RetroMediaLab.Emulation.csproj` pour compiler cette source en interne ; modifier `Functions/EmulationAudioFunctions.cs` et la documentation d’`EmulationSdk.cs` pour rendre le service hôte facultatif, sans dépendance d’assembly vers AudioPresentation.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/MachineAudioWriteTests.cs` pour vérifier gains, arrondis et contrôleur SDK sans service hôte.
- [x] 2. Vérifier le véritable GenesisPlusGXCS.
  - [x] Modifier `tests/RetroMediaLab.LocalEmulationTests/Emulation/Sega/SegaEmu/OptionIntegrationTests.cs` pour produire du PCM avec le vrai ManagedCore/SystemCore, PSG réel et deux RunFrame ; comparer la chaîne EQ → écrêtage → mono → volume.
  - [x] Modifier uniquement la visibilité des helpers nécessaires dans `Emulation/Audio/AudioEqualizerTests.cs` ; réutiliser la ROM synthétique en mémoire et la fixture existante qui libère le cœur.
- [x] 3. Retirer le raccordement global rejeté par l’utilisateur.
  - [x] Restaurer les fichiers de préférences générales, leurs quatre adaptations de thème et `src/RetroMediaLab.Infrastructure/Settings/AppSettings.cs` à leur état antérieur.
  - [x] Supprimer les nouveaux fichiers globaux `Infrastructure/Settings/Audio/AudioPresentationPreferences.cs`, `App/Services/Audio/AudioPresentationConfiguration.cs` et le test `AudioPresentationPreferencesTests.cs` ; retirer leur initialisation d’`App.xaml.cs`.
  - [x] Supprimer `AudioPresentation/AudioPresentationState.cs`, devenu inutilisé.
- [x] 4. Raccorder les paramètres à chaque configuration de machine.
  - [x] Créer `src/RetroMediaLab.AudioPresentation/AudioPresentationProfile.cs`, `Services/AudioPresentationProfileStore.cs` et `Services/IAudioProfileFiles.cs`, selon le mécanisme de profils vidéo existant : clé module + identifiant, écriture atomique, sauvegarde, suppression, copie indépendante. Aucun moteur connu du projet AudioPresentation.
  - [x] Créer `src/RetroMediaLab.App/Services/Emulation/EmulationAudioPresentationProfiles.cs` ; modifier `EmulationMachineRuntimeService.cs` pour fournir à chaque sortie les réglages de sa configuration.
  - [x] Modifier `App/ViewModels/Options/AudioPresentationOptionsModel.cs` et créer `Theme/Base/Views/Controls/Options/OptionsAudioSection.xaml` et `.xaml.cs` ; raccorder ce panneau dans `EmulationModuleSettingsSection.Layout.cs`, onglet Audio de la machine sélectionnée.
  - [x] Modifier `Controllers/Emulation/Options/EmulationModuleConfigurationSession.cs`, `Services/Emulation/EmulationConfigurationPersistenceFunctions.cs` et `App.xaml.cs` pour conserver les brouillons, enregistrer les configurations existantes, supprimer leurs profils et terminer les écritures à la fermeture.
  - [x] Modifier `src/RetroMediaLab.AudioPresentation/PresentedAudioOutput.cs` pour lire les réglages de son propriétaire tout en conservant son processeur de filtre privé et les demandes mono historiques.
- [x] 5. Traductions.
  - [x] Modifier les six libellés de restitution dans les 30 catalogues `App/Resources/*/Emulation/EmulationAudio.resx` avec Argos ; préciser leur portée individuelle.
  - [x] Corriger les termes audio français : Graves / Médiums / Aigus. « Tremblement » était incorrect.
  - [x] Supprimer les répertoires Argos temporaires `artifacts/audio-argos-config` et `artifacts/audio-argos-cache` après vérification des chemins dans le workspace.
- [x] 6. Validation finale.
  - [x] Créer `tests/RetroMediaLab.LocalEmulationTests/Emulation/Audio/AudioPresentationProfileTests.cs` : édition/persistance en mémoire, indépendance entre identifiants et modules, copie/suppression, isolation des historiques et réglages des sorties. Aucun fichier externe ou temporaire.
  - [x] Exécuter les tests audio concernés et inscrire les résultats ci-dessous.
  - [x] Construire Debug avec tous les modules ; vérifier `build/Debug/Retro Media Lab/retromedialab.exe` et chaque module, puis inscrire le résultat ici.

## Résultats

28 tests audio ciblés réussis sur le raccordement individuel : compatibilité SDK,
EQ, véritable GenesisPlusGXCS mono/stéréo, profils et isolation des sorties.
Journal : `artifacts/audio-reserves-per-machine-tests.log`.

Les 6 tests existants de restitution mécanique avaient également réussi ; ces
chemins et le choix de leurs périphériques n’ont pas été modifiés dans la
rectification. Journal : `artifacts/audio-reserves-mechanical-tests.log`.

Les profils audio sont séparés des réglages des modules, comme les profils
vidéo. Les brouillons restent en mémoire avant enregistrement ; une modification
d’une configuration enregistrée est persistée. Chaque sortie garde son état DSP
propre, même lorsque plusieurs sessions utilisent la même configuration.
MediaEngine conserve ses opérations et notifications mécaniques ; App conserve
leur raccordement existant. Aucun lecteur multimédia n’est créé.

Les tests de l’ancien raccordement global ne constituent pas une validation de
ce résultat et ont été supprimés. Le build initial interrompu après son rejet
n’est pas compté comme réussi. Nouveau build Debug complet réussi (code de sortie 0), exécutable et 24 modules vérifiés :
`artifacts/audio-reserves-per-machine-debug-build.log`.

## Réserves après 4c01f60

- [x] A. Étendre l’amplification sans changer l’algorithme.
  - [x] Modifier AudioPresentationProfile.cs, AudioPresentationOptionsModel.cs et OptionsAudioSection.xaml : bornes 0–200, neutre 100.
- [x] B. Vérifier la duplication existante.
  - [x] Inscrire ici le chemin réel de duplication ou son absence ; ne pas créer une fonctionnalité de duplication non demandée.
- [x] C. Rendre la désactivation explicite compatible avec les anciens hôtes.
  - [x] Modifier Audio.Contracts/Contracts/AudioPresentationSettings.cs et AudioPresentationProfile.cs pour distinguer la reprise historique du module et un profil explicitement désactivé.
  - [x] Modifier PresentedAudioOutput.cs pour ignorer les gains du module en mode explicite, en conservant le mono demandé par la machine sans réactiver le filtre.
- [x] E. Validation ciblée.
  - [x] Modifier AudioPresentationProfileTests.cs pour couvrir 200 %, la désactivation et la compatibilité historique ; créer AudioPresentationPanelTests.cs pour manipuler les liaisons WPF réelles et vérifier la persistance indépendante.
  - [x] Inscrire ici les résultats des tests audio ciblés et du contrôle du diff.

Le mécanisme de compatibilité PCM (D) reste inchangé.

B : aucun appel de Copy() vidéo ni commande de duplication de configuration n’existe dans App actuellement (recherche dans les contrôleurs, services puis tous les projets). Les magasins exposent Copy(), mais aucune duplication utilisateur n’est raccordée, ni pour la vidéo ni pour l’audio. Pas de nouvelle commande ajoutée.

Validation des réserves A/C/E : 32 tests ciblés réussis en Debug, aucun échec,
y compris le panneau WPF affiché dans une vraie fenêtre (liaisons checkbox et
trois sliders jusqu’à 180 %, persistance/rechargement, isolation et désactivation).
La fenêtre est détachée et fermée dans finally ; le dispatcher est libéré par
la fixture STA existante. Journal : `artifacts/audio-reserves-followup-tests.log`.
Le cas historique sans profil reste actif par défaut ; le profil explicite
interdit le retour à l’EQ du module. Le mono reste indépendant du filtrage.
Le constructeur public existant d’AudioPresentationSettings reste inchangé.
Le diff ne présente pas d’erreur d’espacement. Aucun benchmark ni nouvelle
campagne complète de builds n’a été relancé ; le projet App et les dépendances
ont été compilés par cette exécution de tests.
