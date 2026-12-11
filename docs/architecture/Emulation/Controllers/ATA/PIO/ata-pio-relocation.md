# Déplacement structurel ATA PIO

Référence : demande utilisateur 01db62d5-0439-4595-888b-a92c4e43251b. Aucun changement de commandes, calculs, états ni durées matérielles. Les quatre contrats matériels communs restent dans Chips.

- [x] Réorganisation ATA PIO
  - [x] Créer temporairement `artifacts/ata-pio-structure/` : copie des sources avant déplacement, banc intrinsèque lecture PIO et script de répartition ; conserver les mesures dans ce document puis supprimer tout ce répertoire temporaire après validation.
  - [x] Créer `src/RetroMediaLab.Emulation/Controllers/ATA/PIO/Constants/Ata.{Constants,Address.Constants,Command.Constants,Control.Constants,Identify.Constants,Status.Constants,Timing.Constants,Transfer.Constants}.cs` : répartir les constantes existantes, valeurs inchangées.
  - [x] Déplacer les enums dans `Enums/Ata.{Command,Phase,Register}.cs` et le contrat dans `Interfaces/IAtaPio.cs` ; actualiser leurs namespaces.
  - [x] Répartir les membres existants dans `Services/AtaPio.cs`, `Models/AtaPio.Drive.State.cs` et les fichiers Addressing, Commands, Drives, Interrupts, Registers, Reset, Timing et Transfers exactement énumérés dans la demande ; conserver les corps des méthodes hors extractions CHS/LBA et événement/commande nécessaires au découpage.
  - [x] Modifier `src/RetroMediaLab.Emulation.Acorn/ChipUsings.cs`, `Emulators/AcornEmu/Constants/StorageConstants.cs` et `src/RetroMediaLab.Chips/GlobalUsings.cs` : corriger les références puis supprimer l'ancien dossier ATA PIO de Chips.
  - [x] Déplacer `tests/RetroMediaLab.Chips.Tests/Controllers/Generic/ATA/PIO/AtaTests.cs` vers `tests/RetroMediaLab.LocalEmulationTests/Controllers/ATA/PIO/AtaPio.Tests.cs` ; extraire ses fixtures partagées existantes dans `Hd63463.Disk.cs` et les lier dans le projet LocalEmulationTests avec `TestDriveSignals.cs`, sans duplication ni dépendance SDK dans Chips.Tests.
  - [x] Modifier `docs/architecture/chips-acorn-inventory.md` : actualiser la destination ATA ; vérifier les références et compiler les projets ciblés Debug/Release, exécuter uniquement les tests ATA déplacés et les tests HD63463 dépendant de la fixture extraite ; consigner les résultats et mesures avant/après ici.
- [x] Examens demandés ensuite, sans modification des interfaces
  - [x] Compléter ce document avec l'examen de `ReadSectorAsync` dans l'émulation synchrone et des implémentations existantes ; ne pas changer le contrat.
  - [x] Compléter ce document avec le constat de nomenclature `IDriveSignals.cs` / `IDrive.Signals.cs` ; ne pas renommer le fichier dans ce lot.

- [x] Complément utilisateur 757bd0ae, après les examens précédents
  - [x] Créer `docs/architecture/ata-pio-follow-up.md` : conserver intégralement le nouveau document, y compris sa rectification finale interdisant les modifications 1.2/1.3.
  - [x] Compléter la liste concrète des fichiers de ce relevé d'après ce complément, après la clôture du déplacement et des deux examens précédents ; appliquer ensuite les seules corrections et optimisations retenues par le document avec validation ciblée.

## Mesure du déplacement seul

Banc intrinsèque compilant les mêmes sources avant/après, aucune machine ni FPS. Lecture et écriture de 60 000 secteurs de 512 octets par passage, après 3 000 secteurs de chauffe, cinq passages par version, ordre A/B/B/A ; compilation tiered désactivée pour éviter une transition JIT pendant la mesure. Valeurs résumées : moyenne des deux médianes de chaque version.

| Configuration | Chemin | Avant ns/mot | Après ns/mot | Écart de coût |
|---|---|---:|---:|---:|
| Debug | Lecture | 79,489 | 79,463 | −0,03 % |
| Debug | Écriture | 56,935 | 57,229 | +0,52 % |
| Release | Lecture | 15,955 | 15,609 | −2,17 % |
| Release | Écriture | 13,785 | 13,541 | −1,77 % |

Médianes des deux séries A / deux séries B : Debug lecture 77,416 et 81,561 / 78,982 et 79,945 ; Debug écriture 57,279 et 56,591 / 55,983 et 58,475 ; Release lecture 16,415 et 15,494 / 15,547 et 15,670 ; Release écriture 14,206 et 13,364 / 13,472 et 13,611 ns/mot. Pas de gain revendiqué pour ces petits écarts ; pas de régression significative observée dans ce banc.

Signatures strictement identiques : somme des mots lus 505267200000 ; 60 000 secteurs lus ou écrits ; 7 499 recherches ; statut final 80. SHA-256 du média lu : `8DEC5FB0DE8A0B457C0CF7BE559E4EF488E9CF39D5DDB0FF7464B23372AB21FA` ; média écrit : `15F2E8DA7D29E1E6EAF677CE38F68CF7949589F73CAD3CF1C5B6FE7F1B724803`.

Premiers essais très courts et avec compilation tiered n'ont pas servi à conclure : leur dispersion Release était trop élevée.

Validation du déplacement : SDK et Acorn compilés Debug/Release ; tests ATA déplacés **23/23 Debug (754 ms), 23/23 Release (572 ms)** ; fixture partagée HD63463 **178/178 Debug (318 ms), 178/178 Release (342 ms)**. Aucune référence au namespace ATA supprimé dans src/tests. Banc et script temporaires supprimés après conservation des résultats.

## Examens des contrats communs

`MediaRuntimeDisk.ReadSectorAsync` retourne immédiatement les secteurs déjà décodés ou modifiés, mais attend réellement `BlockMediaDataReader.ReadExactlyAsync` pour les sources par blocs. Le relais SDK conserve ces deux chemins via `IsCompletedSuccessfully` et `AwaitSector`. Le contrat asynchrone n'est donc pas artificiel dans tous les cas et reste inchangé. Pour ATA synchrone, le complément 2.6 demande un relais local qui attend correctement une opération non terminée ; cela ne justifie pas une modification globale des autres contrôleurs.

`IDriveSignals.cs` est le seul de ces quatre noms à ne pas séparer les mots par un point. `IDrive.Signals.cs` serait homogène pour le nom du fichier, sans nécessité de changer le type C# `IDriveSignals`. Examen uniquement : aucun renommage demandé ni effectué, conformément à la consigne « aucun déplacement ni découpage supplémentaire ».

## Actions concrètes du complément, dans son ordre définitif

Les sections 1.2 et 1.3 sont explicitement annulées par la section 3 : conserver le transfert du bloc multiple contenant l'erreur et `CompleteSector` inchangé.

- [x] Complément fonctionnel et optimisations ATA
  - [x] Modifier `Services/Drives/AtaPio.Drive.Attachment.cs`, `Services/Timing/AtaPio.Timing.Event.cs` et `Services/Reset/AtaPio.Reset.cs` : arrêter les anciens signaux avant remplacement dans ObserveImageChange, CheckAttachment, ExecuteEvent et BeginReset ; préserver le moteur et les IRQ.
  - [x] Modifier `Services/Registers/AtaPio.Register.Command.cs`, `Services/Registers/AtaPio.Register.Control.cs`, `Services/Commands/AtaPio.Command.cs`, `Services/Transfers/AtaPio.Transfer.Read.cs` et `.Write.cs` : supprimer les appels de récupération de disque redondants, conserver les vérifications à chaque accès public et événement temporisé.
  - [x] Modifier `Services/Transfers/AtaPio.Transfer.Read.cs` : appliquer le ReadData fourni (variables locales, masque de secteur).
  - [x] Modifier `Services/Transfers/AtaPio.Transfer.Write.cs` : appliquer le WriteData fourni, buffer et temporisation inchangés.
  - [x] Modifier `Services/Transfers/AtaPio.Transfer.Sector.Read.cs` : chemin direct 512 octets et Math.DivRem pour les autres tailles.
  - [x] Modifier `Services/Transfers/AtaPio.Transfer.Sector.Write.cs` : chemin direct 512 octets, Math.DivRem et ArrayPool dans WritePartialSector avec restitution en finally.
  - [x] Modifier `Services/Transfers/AtaPio.Transfer.Sector.Read.cs` et `.Write.cs` : helper ReadSector avec IsCompletedSuccessfully / AsTask pour les ValueTask non terminés.
  - [x] Modifier `Services/Transfers/AtaPio.Transfer.Read.cs` : mise en cache locale de Capacity, sans appliquer les anciennes propositions 1.2/1.3 annulées.
  - [x] Compléter `tests/RetroMediaLab.LocalEmulationTests/Controllers/ATA/PIO/AtaPio.Tests.cs` avec les seuls contrôles manquants de signaux remplacés, nombre d'appels disque et lecture réellement différée ; réutiliser les contrôles 8/16 bits, tailles de secteur, erreurs et limites existants.
  - [x] Créer temporairement `artifacts/ata-pio-follow-up/Benchmark.cs` et `.csproj` avec la référence structurelle validée ; mesurer les optimisations sur les mêmes transferts Debug/Release, retirer celles sans bénéfice ; conserver résultats et signatures dans ce document puis supprimer le banc et ses artefacts.
Mesures intermédiaires du complément (même banc 60 000 secteurs, cinq passages, compilation tiered désactivée), ns/mot, colonnes lecture Debug / écriture Debug / lecture Release / écriture Release :

| Étape | Lecture Debug | Écriture Debug | Lecture Release | Écriture Release |
|---|---:|---:|---:|---:|
| Référence après correction des signaux | 73,077 | 52,849 | 15,216 | 13,500 |
| 2.1, suppression des recherches redondantes | 63,366 | 46,407 | 10,272 | 9,112 |
| 2.2, ReadData local et masque | 59,627 | 47,593 | 10,874 | 9,794 |
| 2.3, WriteData local | 56,639 | 43,265 | 10,120 | 9,047 |

Toutes les signatures des transferts restent identiques. Les variations des chemins non modifiés à chaque étape montrent la dispersion ; les petites différences Release ne sont pas interprétées isolément comme des gains ou régressions.

Mesures sectorielles séparées (100 000 blocs ATA par passage, cinq passages après chauffe ; ns/bloc). A = après 2.3 ; B = après le seul 2.4 ; C = ajout du seul 2.5 ; D = ajout du relais technique 2.6. Aucune modification du média final entre versions.

| Chemin | A Debug | B Debug | C Debug | D Debug | A Release | B Release | C Release | D Release |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Lecture physique 512 | 161,812 | 124,275 | 127,235 | 124,075 | 52,147 | 40,643 | 41,518 | 42,784 |
| Écriture physique 512 | 82,761 | 77,114 | 40,368 | 42,274 | 21,010 | 24,252 | 16,649 | 17,753 |
| Lecture physique 1024 | 149,066 | 133,519 | 135,687 | 148,109 | 35,739 | 31,983 | 34,662 | 36,653 |
| Écriture partielle physique 1024 | 264,230 | 238,117 | 214,947 | 221,014 | 117,264 | 104,177 | 107,469 | 101,752 |

Le chemin 512 et la suppression des allocations partielles sont conservés. Allocations par bloc partiellement écrit : **1 088 → 40 octets** ; les 40 octets restants appartiennent au secteur synthétique retourné par le média du banc, pas au tampon d'écriture. Écriture 512 : zéro allocation avant/après. Le relais ValueTask est une correction technique pour les opérations non terminées, conservée indépendamment d'un éventuel gain temporel. Les différences de quelques ns sur les chemins non modifiés montrent la dispersion de ce petit banc.

- [x] Finitions directement liées au complément
  - [x] Supprimer `CheckAttachment` de `Services/Drives/AtaPio.Drive.Attachment.cs`, devenu sans aucun appel après 2.1 ; les contrôles publics et temporisés restent présents.
  - [x] Compléter `AtaPio.Tests.cs` : vérifier explicitement que READ MULTIPLE transfère tout le bloc contenant un secteur corrompu, conformément à la rectification finale du document.

## Bilan final du complément

Coût des transferts PIO de référence après correction des signaux → version finale, mêmes 60 000 secteurs et cinq passages, médianes en ns/mot :

| Configuration | Chemin | Avant | Après | Écart de coût |
|---|---|---:|---:|---:|
| Debug | Lecture | 73,077 | 57,421 | −21,42 % |
| Debug | Écriture | 52,849 | 42,905 | −18,82 % |
| Release | Lecture | 15,216 | 10,643 | −30,05 % |
| Release | Écriture | 13,500 | 9,768 | −27,65 % |

Min/max finaux : Debug lecture 56,354–61,270 ; écriture 42,328–43,593 ; Release lecture 10,448–10,815 ; écriture 9,245–9,813 ns/mot. Toutes les signatures de données, nombres de lectures/écritures/recherches et statuts restent identiques à la référence. Les durées et compteurs de l'horloge émulée ne sont pas remplacés par ces mesures de coût CPU.

Validation finale : **28/28 tests ATA Debug (705 ms), 28/28 Release (700 ms)** ; SDK compilé dans les deux configurations. Les cinq cas supplémentaires vérifient le reset des anciens/nouveaux signaux, les deux directions PIO avec un appel disque par mot, une vraie ValueTask non terminée basée sur IValueTaskSource et le transfert complet du bloc multiple contenant un secteur corrompu. Le contrôle de déconnexion préexistant vérifie aussi l'arrêt effectif des anciens signaux.

`CompleteSector` et la poursuite du bloc multiple en erreur sont conservés ; aucune des modifications 1.2/1.3 annulées n'a été appliquée. Les quatre contrats communs sont inchangés. Aucun CPU, scheduler, autre contrôleur ou algorithme média n'a été optimisé. Les sources du banc, copies de référence et artefacts temporaires ont été supprimés ; résultats conservés ici. Aucun commit créé automatiquement.
## Nettoyage après revue du commit 9745dcc

- [x] Réserves A à D
  - [x] Modifier `Models/AtaPio.Drive.State.cs`, `Services/Drives/AtaPio.Drive.cs` et `Services/Timing/AtaPio.Timing.cs` : supprimer S et employer C pour les mêmes constantes.
  - [x] Modifier `Services/Drives/AtaPio.Drive.Attachment.cs` et `Services/Timing/AtaPio.Timing.Event.cs` : mutualiser uniquement l'arrêt et le remplacement des références image/signaux, récupérer l'image une seule fois dans ExecuteEvent ; préserver les différences de reset des registres entre observation publique et événement temporisé.
  - [x] Déplacer la fixture `Hd63463.Disk.cs` vers `tests/RetroMediaLab.Chips.Tests/Shared/Controllers/Disk.Sectors.cs`, avec types indépendants des tests Hitachi ; modifier les alias des tests HD63463 et ATA ainsi que le lien LocalEmulationTests.csproj.
  - [x] Réécrire `docs/architecture/ata-pio-follow-up.md` : décisions définitives uniquement, conserver les références et résultats dans le relevé existant.
  - [x] Compléter `AtaPio.Tests.cs` avec un contrôle ciblé du remplacement pendant ExecuteEvent, sans double récupération ni reset supplémentaire des registres ; consigner les compilations ciblées et résultats ATA/HD63463 Debug/Release dans ce relevé.

Validation de ces seules réserves : SDK compilé en Debug et Release ; **29/29 tests ATA Debug (975 ms) et Release (907 ms)** ; **178/178 tests HD63463 Debug (425 ms) et Release (374 ms)** après déplacement de la fixture. Le contrôle supplémentaire provoque le remplacement entre l'observation d'Advance et ExecuteEvent : une seule récupération pour l'événement, arrêt des anciens signaux, erreur d'abandon et conservation des registres Count/Sector. Les durées de suites ne sont pas des mesures de performance.

Aucun benchmark ni campagne générale d'optimisation relancé. Les gains historiques ci-dessus ne sont pas de nouvelles mesures de ce nettoyage. Aucun commit créé automatiquement pour ces réserves.