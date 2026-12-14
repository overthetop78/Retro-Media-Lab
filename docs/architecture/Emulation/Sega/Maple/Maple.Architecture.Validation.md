# Séparation architecturale Maple

## Référence et périmètre

Référence avant modification : `9e0a34901`. L'audit fourni est conservé dans `Maple.Architecture.Audit.md`.

Le protocole Maple, les messages, les types de périphériques et les bases matérielles restent dans Chips. Les sept fichiers du contrôleur DMA restent dans Holly. Les périphériques, la configuration, les raccordements hôtes, MIE, les 21 variantes de cartes JVS et RFID appartiennent désormais à SegaEmu, sous `Hardware/Maple`, `Hardware/JVS` et `Hardware/RFID`. Les dix fichiers de périphériques auparavant placés dans `Machines/Dreamcast` sont regroupés par responsabilité dans `Hardware/Maple/Devices`.

Les consommateurs utilisent les nouveaux namespaces sans alias de compatibilité. Chips ne référence pas SegaEmu.

## Raccordements

`IMapleBus.GetAttachedDevices()` fournit le masque des extensions. La configuration propre aux machines est préparée par `MaplePeripheralBase`, via le point d'extension de préparation de `MapleDevice.Setup()`. La création conserve l'ordre configuration, initialisation du périphérique, puis insertion dans la table.

Les méthodes nécessaires à l'extension des périphériques depuis SegaEmu sont publiques ou protégées. PowerVR2 reçoit les informations de pointage par callbacks, sans consulter les périphériques Maple concrets. Le contenu SH-4 est exposé par une façade de consultation conservant la source existante.

Aucun algorithme DMA, format de contexte, numéro d'énumération ou comportement de périphérique n'a été volontairement modifié. Une comparaison syntaxique avec Git confirme l'identité de 26 corps de sérialisation et de sept énumérations, après normalisation des espaces et du déplacement de la constante de nombre de ports.

## Validation

| Contrôle | Debug | Release |
| --- | --- | --- |
| Compilation Chips | Réussie, 0 avertissement | Réussie, 0 avertissement |
| Compilation Emulation.Sega | Réussie, 0 avertissement | Réussie, 0 avertissement |
| Tests Holly | 54/54 | 54/54 |
| Tests ciblés Maple, routage hôte et VMU | 145/150 | 145/150 |

Le projet de tests local émet des avertissements existants ; les résultats sans avertissement ci-dessus concernent les deux projets de production compilés séparément.

Les cinq échecs concernent les variantes de `DreamcastBootTests.MapleDmaReadsControllerAndReportsDisconnectedPort` : première réponse attendue `0x1C200005`, réponse observée nulle. L'exécution sur les binaires Release conservés avant la restructuration reproduit les cinq mêmes échecs et les mêmes valeurs. Ce défaut préexistant est conservé séparément du lot architectural ; les protections DMA n'ont pas été modifiées pour faire réussir ces tests.

Les réponses sont préparées avant publication, mais la publication rencontre le signal MapleOverrun. La cause fonctionnelle et les règles de protection d'adresses restent à examiner dans un lot dédié.

Le test de mémoire Dreamcast utilisant la configuration Maple est déplacé du projet Chips.Tests vers LocalEmulationTests, afin de conserver l'indépendance du projet de tests des puces. Il réutilise le contexte Holly partagé existant.

Aucune campagne de jeux ni mesure de performances n'a été effectuée dans ce lot. Aucun gain de performances n'est annoncé. La compilation globale de l'application et de tous ses modules n'a pas été relancée pour ce déplacement ciblé.
