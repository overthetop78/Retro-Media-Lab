# SegaEmu - chargement direct des firmwares

Correction demandee : ouvrir les BIOS configures a leur emplacement d'origine, sans les copier dans la session de test ou d'emulation. Aucun commit demande.

- [x] Modifier et renommer FirmwareFunctions.cs en Firmware.Functions.cs : partager la resolution des chemins et conserver Prepare pour les autres moteurs.
- [x] Modifier Managed.Core.cs et Managed.Core.Options.cs : chargement original Saturn, SH-1, MPEG, Mega-CD, SMS, Game Gear, 32X et extensions ; conserver la selection regionale existante.
- [x] Modifier Dreamcast.Host.Storage.cs et renommer ManagedCore.Dreamcast.Configuration.cs en Managed.Core.Dreamcast.Configuration.cs : transmettre les chemins configures et distinguer le firmware initial des sauvegardes flash modifiables.
- [x] Retirer les tests temporaires et les ajouts de tests, a la demande utilisateur.

Chargement direct implemente. Compilation Sega Debug reussie sans avertissement. Aucun autre test ni benchmark relance apres la demande d'arret. Aucun commit cree.

Aucune traduction nouvelle : aucun texte utilisateur ajoute. Les noms de firmwares restent invariants. Les moteurs portes conservent leur preparation existante. Les fichiers d'origine sont ouverts en lecture ; les sauvegardes flash Dreamcast restent dans le dossier de sauvegardes.
