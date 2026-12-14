# Transport des hôtes de cœurs

## Correction du 14 décembre 2026

Référence examinée : `886d66afb`. L'audit utilisateur identifie les mappings vidéo nommés et la suppression des dialogues Windows comme dépendances du SDK à Windows. Les modifications ci-dessous ne constituent pas un portage complet des modules ni de leurs cœurs natifs vers Linux/macOS.

### Mémoire vidéo commune

`EmulationSdk.CreateSharedVideoMemory()` centralise la création. Sous Windows, le SDK conserve les mappings nommés et le protocole existant. Sur les autres plateformes, il crée un fichier temporaire avec une vue mémoire partagée. L'identifiant de génération transmis par le protocole reste inchangé ; son SHA-256 détermine un nom de fichier sûr sous le répertoire temporaire commun aux deux processus. Les processus doivent donc partager ce répertoire temporaire.

Le propriétaire ouvre le fichier avec `CreateNew`, des permissions utilisateur en lecture/écriture sur Unix et `DeleteOnClose`. Le mapping possède le flux et le ferme lors de sa destruction. Les lecteurs ouvrent le fichier existant, sans en devenir propriétaires pour sa suppression. Les partages lecture/écriture/suppression permettent la libération d'une ancienne génération encore mappée par un lecteur. Les échecs de création ou d'ouverture libèrent les flux ; les échecs de création de vue libèrent le mapping. La libération de l'ancienne vue puis du mapping est protégée par `finally` lors d'un changement de génération.

Le rédacteur redimensionnable et les lectures fixes/redimensionnables utilisent ce mécanisme commun. Les six créations fixes encore présentes dans Amstrad, Commodore, Nintendo, NEC, Sega et Sony sont raccordées à la même création SDK. Aucun mécanisme de transport supplémentaire n'est ajouté dans les modules.

### Processus et restrictions de plateforme

Les Named Pipes en mode octets et le lancement existant par `ProcessStartInfo` sont conservés. Le SDK exécute `WithSuppressedErrorDialogs()` directement hors Windows ; `kernel32` n'est appelé que sous Windows, avec restauration du mode précédent dans `finally`.

Les annotations Windows des opérations désormais portables sont retirées du contrat et de son service SDK. Les restrictions déclarées des backends natifs ne sont pas supprimées arbitrairement : les fabriques Apple, Bandai, Coleco, Epoch et Fairchild vérifient Windows dans la lambda différée de recréation, en plus de leur garde initiale. Cela corrige CA1416 sans désactiver l'analyseur ni prétendre rendre ces backends natifs multiplateformes. Leurs restrictions restantes doivent être auditées avant d'autoriser leur exécution hors Windows.

Les fichiers C# concernés sont renommés à points ; les noms des types restent inchangés. Aucun alias de compatibilité n'est créé.

### Validation

- SDK : compilation Debug et Release, zéro erreur et zéro avertissement.
- Onze modules concernés : Apple, Bandai, Coleco, Epoch, Fairchild, Amstrad, Commodore, Nintendo, NEC, Sega et Sony ; compilation Debug et Release, zéro erreur et zéro avertissement.
- Quatre tests existants du protocole vidéo réussissent dans chaque configuration : métadonnées et pixels progressifs/entrelacés à travers les transports existants, rejet d'un mode de balayage invalide.
- Un test temporaire supplémentaire réussit dans chaque configuration : création du fichier mappé, lecture puis écriture depuis un second processus PowerShell, visibilité des écritures dans le processus parent, lecteur en lecture seule, rejet d'une création portant le même identifiant et disparition du fichier après libération. Le processus enfant est attendu et détruit dans `finally`, ainsi que les vues et mappings. Ce test utilisant un processus et un fichier externes est retiré après validation ; aucun fichier temporaire n'est conservé.
- La première invocation PowerShell du test transmettait une chaîne vide au lieu d'un nom de mapping nul ; l'invocation a été corrigée avec `NullString`, sans changer le code de production pour contourner cette erreur du test.

Ces exécutions ont lieu sous Windows. Elles valident le mécanisme de fichier mappé entre processus sur cet hôte, pas une exécution réelle sous Linux/macOS. La branche de sélection Unix et ses permissions restent à valider sur ces systèmes. Les avertissements préexistants du projet LocalEmulationTests sont inchangés. Aucun jeu, aucune interface graphique ni campagne de performances n'est relancé ; aucun gain de performances n'est annoncé. Le chemin fréquent de transfert des pixels reste inchangé.
