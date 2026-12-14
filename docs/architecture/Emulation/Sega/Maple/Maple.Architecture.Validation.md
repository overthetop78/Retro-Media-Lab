# Séparation architecturale Maple

Les résultats ci-dessous retracent les lots architecturaux. Les cinq échecs DMA mentionnés dans cet historique sont désormais corrigés dans le lot de sécurisation des trames : l'initialisation SB_MDAPRO du test synthétique est rétablie et les validations ciblées passent. Le bilan actuel figure dans `Maple.Frames.Validation.md`.

## État actuel — correction de la frontière Holly / Maple

La revue de `852815ef3`, conservée dans `Maple.Architecture.Review.md`, remplace la frontière du premier lot décrite plus bas. Le dossier `Chips/Controllers/Sega/Maple` est supprimé : protocole, messages, types, bases de périphériques et topologie du bus appartiennent désormais à SegaEmu.

Holly utilise seulement `IHollyMapleBus` et `IHollyMapleDevice`, déclarés dans son dossier Interfaces. Les méthodes exposées couvrent la résolution d'un destinataire, le périphérique principal, le transfert brut, le pointage et le cycle de vie du bus. Le contrôleur DMA conserve ses algorithmes et son emplacement.

Le contrat SegaEmu `IMapleBus` étend `IHollyMapleBus` avec `GetAttachedDevices()`. `MapleDevice` implémente `IHollyMapleDevice` ; ses deux déclarations ont été regroupées. Le helper de redirection est supprimé. Les deux surcharges `OnSetup()` ont la visibilité `protected internal`, désormais nécessaire dans la même assembly que leur base ; leurs corps sont inchangés.

La capacité DMA reste de 256 mots. Elle est définie une seule fois dans `HollyMapleDma.DmaOutputWordCount`, à partir de la capacité existante de 1 024 octets, et réutilisée par les deux adaptateurs de périphériques externes. `MapleBusConstants` conserve uniquement le nombre de ports.

`Sh4Machine.Verify` transmet directement les paramètres à `Sh4HostRuntime.Verify`. Les trois fichiers déplacés concernés utilisent cette façade publique. Aucun fichier de `CPU/Hitachi/SH4` n'est modifié dans ce deuxième lot.

Les imports et références de production et de tests sont adaptés. Aucune référence à l'ancien namespace Maple ni à son helper ne subsiste dans ces sources. Chips et ses tests ne référencent pas les implémentations Maple de SegaEmu.

| Validation du deuxième lot | Debug | Release |
| --- | --- | --- |
| Compilation Chips | 0 erreur, 0 avertissement | 0 erreur, 0 avertissement |
| Compilation Emulation.Sega | 0 erreur, 0 avertissement | 0 erreur, 0 avertissement |
| Tests Holly | 54/54 | 54/54 |
| Tests Maple, VMU et routage hôte | 145/150 | 145/150 |

Les cinq échecs restent les variantes de `MapleDmaReadsControllerAndReportsDisconnectedPort` déjà reproduites sur la référence du premier lot. Les attentes ne sont pas modifiées. Les avertissements existants du projet LocalEmulationTests sont distincts des compilations de production ci-dessus.

Une comparaison avec `852815ef3` vérifie les huit fichiers déplacés autres que le bus, le helper supprimé, la classe regroupée et les constantes réparties : leur contenu est identique après normalisation des imports, du namespace, de l'appel à la façade Verify et de la redirection supprimée. Le diff des adaptations Holly est limité aux imports, aux contrats et à la propriété de la constante DMA.

Les risques de limites mémoire, les protections DMA et l'état statique Maple restent explicitement reportés à l'audit fonctionnel. Aucune campagne de jeux, aucun benchmark ni nouveau mécanisme de sécurité n'est ajouté dans ce lot. Les performances ne sont pas mesurées ; cette validation ne démontre donc pas leur neutralité.

## Historique — premier lot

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
