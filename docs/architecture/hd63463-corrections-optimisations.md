# HD63463 — corrections et optimisations après b415745

Référence : demande utilisateur 0aa621ed-6d12-4fff-a811-ab5e5008d4d3. Conserver l'architecture et les timings matériels ; aucune intervention hors du HD63463 et de ses validations.

- [x] 1. Lectures différées
  - [x] Créer `Services/Transfers/Hd63463.Transfer.Sector.Read.cs` : helper ReadSector fourni, résultat immédiat ou attente via AsTask.
  - [x] Modifier `Services/Transfers/Hd63463.Transfer.Fragment.{Read,Write,Compare}.cs`, `Services/Search/Hd63463.Search.Identifier.cs`, `Services/Identifiers/Hd63463.Identifier.Read.cs` : employer ce helper sans changer les traitements des erreurs.
- [x] 2. Ordre physique
  - [x] Modifier `Services/Search/Hd63463.Search.Identifier.cs` : LocateRecord fourni, indices obtenus par GetTrackSectors et choix du prochain ID physique.
  - [x] Modifier `Services/Addressing/Hd63463.Address.Fragment.cs` et `Services/Identifiers/Hd63463.Identifier.Read.cs` : même ordre pour les données et les identifiants ; conserver le chemin de formatage.
  - [x] Modifier `Services/Identifiers/Hd63463.Identifier.cs`, `Services/Search/Hd63463.Search.Schedule.cs` et `Services/Search/Hd63463.Search.cs` : utiliser le nombre réel de secteurs physiques lorsqu'il correspond à RecordBytes, vérifier les listes vides avant modulo et préserver la géométrie des enregistrements découpés/combinés.
- [x] 3. CRC/FIRE/ECC
  - [x] Modifier `Functions/ErrorCode/Hd63463.ErrorCode.Fire.Functions.cs` : table FIRE et boucle par octet fournies, méthode publique inchangée.
  - [x] Modifier `Functions/ErrorCode/Hd63463.ErrorCode.Crc.Functions.cs` : deux tables CRC, garder le chemin générique et ses polynômes publics.
  - [x] Modifier `Functions/ErrorCode/Hd63463.ErrorCode.Correction.Functions.cs` : inversion FIRE par octet ; conserver détection, normalisation et unicité.
- [x] 4. Fragments
  - [x] Modifier `Services/Transfers/Hd63463.Transfer.Fragment.Read.cs` : LoadFragment fourni, taille locale et Math.DivRem.
  - [x] Modifier `Services/Transfers/Hd63463.Transfer.Fragment.Write.cs` : StoreFragment fourni, ArrayPool restitué en finally et using System.IO explicite.
  - [x] Modifier `Services/Transfers/Hd63463.Transfer.Fragment.Compare.cs` : chemin écrit distinct du chemin comparé, sans calcul d'adresse en double.
- [x] 5. Rotation
  - [x] Modifier `Constants/Hd63463.Rotation.Constants.cs` et `Services/Rotation/Hd63463.Rotation.Angle.cs` : diviseur exact et ByteAngle fourni, conserver Int128 en dépassement.
  - [x] Modifier `Services/Rotation/Hd63463.Rotation.Timing.cs` : TicksToAngle et ByteTransferTicks fournis, arrondis supérieurs conservés.
  - [x] Modifier `Services/Rotation/Hd63463.Rotation.cs` : période locale et AdvanceRotation fourni, mêmes phases et protections.
- [x] 6. Durée d'activité
  - [x] Modifier `Services/Timing/Hd63463.Timing.cs` : décrémenter _activity par tranche elapsed, avant chaque événement, et retirer le décrément initial global.
- [x] 7. Listes physiques limitées à la commande
  - [x] Modifier `Services/Search/Hd63463.Search.cs`, `.Identifier.cs`, `.Schedule.cs` et `Services/Addressing/Hd63463.Address.Fragment.cs` : conserver la liste physique pendant la recherche et le transfert du seul enregistrement, traiter la liste vide.
  - [x] Modifier `Services/Identifiers/Hd63463.Identifier.cs` et `.Read.cs` : liste indépendante pour la commande de lecture des IDs, taille strictement positive avant modulo.
  - [x] Modifier `Services/Records/Hd63463.Record.cs` et `Services/Drives/Hd63463.Drive.Media.cs` : invalider les deux listes via ResetRecord (début/fin, abort et reset) et lors d'un changement du support sélectionné ; ne pas créer de cache permanent.
- [x] Validation ciblée et mesures
  - [x] Créer temporairement `artifacts/hd63463-corrections/` : références de code et bancs intrinsèques des fonctions, fragments et rotation, avant/après Debug et Release ; conserver résultats et empreintes ici.
  - [x] Compléter les fichiers existants `Hd63463IdentifierTests.cs`, `Hd63463ErrorCodeTests.cs` et `Hd63463RotationTests.cs` : pistes réordonnées, ID dupliqués, indices non contigus, lectures IValueTaskSource différées, listes vides/invalidation, parité CRC/FIRE et durée d'activité indépendante du découpage ; aucun nouveau fichier permanent de tests.
  - [x] Actualiser ce document avec les 178 tests existants et les nouveaux contrôles ciblés Debug/Release, compilation Acorn ciblée, résultats chiffrés et limites. Supprimer `artifacts/hd63463-corrections/` après conservation des preuves, sans relancer les tests pour ce nettoyage.

Les chemins des fichiers de production ci-dessus sont relatifs à `src/RetroMediaLab.Chips/Controllers/Hitachi/HDC/HD63463/`. Le formatage de pistes non canoniques reste hors de ce lot, conformément au document.

## Décisions et fidélité

- Les recherches, les fragments et les lectures d'IDs utilisent les indices de la liste physique lorsque SectorSize == RecordBytes. Le chemin canonique pour les enregistrements découpés/combinés et le chemin de formatage sont conservés.
- La lecture d'IDs initialise sa liste avant CheckAddress ; ses bornes utilisent ce nombre réel, y compris si la piste contient plus d'IDs que la géométrie annoncée. Le contrôle utilise une piste de cinq IDs pour une géométrie de quatre secteurs.
- Une seule liste est conservée pendant une recherche/transfert d'enregistrement et une autre pendant la lecture des IDs. Elles sont libérées par ResetRecord, appelé au début des transferts, à Finish, au reset et à l'abandon ; MediaChanged les invalide pour le support sélectionné, même si le nouveau support est déjà présent.
- Le compteur d'activité est décrémenté par tranche elapsed. Un seek réactivant le lecteur au milieu de 500 000 cycles donne le même résultat en un appel ou 500 appels de 1 000 cycles, positions angulaires et IRQ incluses.
- Les quatre tables statiques contiennent 3 Kio de valeurs au total (hors en-têtes CLR). Les autres polynômes CRC continuent d'utiliser le calcul générique.

## Protocole de mesure

Banc intrinsèque .NET 10 x64, Debug et Release, compilation tiered désactivée. Cinq passages par scénario après chauffe, médiane et min/max conservés. Référence initiale : copie de b415745. Mesures par groupe après modification, sans FPS ni machine complète.

FIRE/CRC : charge utile déterministe de 4 096 octets, préfixe F8, 500 opérations par passage ; CCITT initial FFFF et alternatif initial 0000. ECC : Locate sur 4 096 octets, syndrome 12345678, 200 opérations. Fragments : 100 000 opérations sur un fragment de 256 octets dans un secteur physique de 512 octets ; contexte d'enregistrement préparé hors mesure. Rotation : 100 000 itérations réunissant ByteAngle, TicksToAngle, ByteTransferTicks et AdvanceRotation. Les mesures de fragments excluent le coût de préparation initiale de la liste physique par la commande.

### CRC/FIRE/ECC — µs par opération

| Fonction | Debug avant | Debug après | Écart | Release avant | Release après | Écart |
|---|---:|---:|---:|---:|---:|---:|
| FIRE | 189,250 | 18,918 | −90,00 % | 88,194 | 8,413 | −90,46 % |
| CRC 1021 | 351,124 | 32,627 | −90,71 % | 100,041 | 9,789 | −90,21 % |
| CRC 0001 | 284,513 | 32,553 | −88,56 % | 33,242 | 9,795 | −70,54 % |
| Recherche ECC | 132,275 | 13,468 | −89,82 % | 78,008 | 8,632 | −88,94 % |

Min/max avant → après, µs : FIRE Debug 178,413–203,285 → 17,846–19,422 ; Release 87,928–88,616 → 8,224–10,026. CRC1021 Debug 334,139–376,939 → 32,536–35,842 ; Release 99,769–106,733 → 9,720–11,812. CRC0001 Debug 280,459–288,885 → 32,529–36,152 ; Release 33,056–33,530 → 9,722–9,857. ECC Debug 128,848–140,955 → 13,437–15,340 ; Release 68,757–85,236 → 6,242–16,445. Zéro allocation par opération mesurée dans ces fonctions.

### Fragments — ns par opération

Les trois colonnes sont distinctes : A = commit initial, B = référence fonctionnelle avec ordre physique corrigé mais sans réutilisation de la liste, C = version optimisée. La comparaison B/C isole les optimisations sur une implémentation qui respecte déjà l'ordre physique.

| Chemin | A Debug | B Debug | C Debug | A Release | B Release | C Release |
|---|---:|---:|---:|---:|---:|---:|
| Lecture | 170,687 | 256,439 | 168,926 | 57,363 | 57,278 | 47,450 |
| Écriture partielle | 218,712 | 334,765 | 244,059 | 79,197 | 95,017 | 86,979 |
| Comparaison | 210,035 | 270,309 | 166,342 | 57,513 | 55,124 | 41,568 |

Écarts B/C : lecture −34,13 % Debug et −17,16 % Release ; écriture −27,10 % et −8,46 % ; comparaison −38,46 % et −24,59 %. Le coût médian de l'écriture C reste supérieur à A dans cette série (+11,59 % Debug, +9,83 % Release), qui inclut donc aussi le coût des corrections fonctionnelles. Les plages se recouvrent ; aucun gain par rapport à A n'est revendiqué pour l'écriture.

Allocations par fragment : A = lecture/comparaison 40 octets et écriture 576 ; B = lecture/comparaison 168 en Debug, 96 en Release, écriture 704/632 ; C = **40 octets dans les trois chemins et les deux builds**. Les 40 octets restants appartiennent au secteur synthétique retourné par le média du banc. Le contrôleur ne réalloue plus son tableau d'écriture ni la liste physique pour chaque fragment.

Min/max C, ns : lecture Debug 164,050–189,920, Release 44,748–53,104 ; écriture Debug 227,073–257,915, Release 75,137–87,904 ; comparaison Debug 165,136–167,704, Release 40,229–47,154. Après le seul groupe 4, avant la réutilisation de la liste (groupe 7), les coûts étaient 259,815 / 367,995 / 294,874 ns en Debug et 54,621 / 86,504 / 51,723 ns en Release : le bénéfice de la liste limitée à l'enregistrement est donc mesuré séparément.

### Rotation — ns par scénario

| Build | Avant | Après | Écart |
|---|---:|---:|---:|
| Debug | 355,430 | 119,556 | −66,36 % |
| Release | 46,698 | 17,934 | −61,60 % |

Min/max avant → après : Debug 300,001–363,713 → 113,323–122,788 ; Release 46,408–57,961 → 17,920–18,054 ns. Ces coûts CPU ne remplacent pas les durées matérielles. Les sommes de calcul et positions finales sont identiques : somme 3839818632739455, positions 6000000000 et 36000000000. Un contrôle aux limites a détecté que le premier remplacement de ByteAngle avait repris l'ancien bloc d'exemple ; le bloc corrigé a été appliqué avant ces mesures finales et la validation complète.

### Empreintes et validation fonctionnelle

Les sorties des fonctions et les octets des scénarios de fragments sont identiques avant/après optimisation. Sommes : FIRE 1417064924000, CRC1021 1888000, CRC0001 124000, ECC 0 (syndrome non localisable), comparaison 100000. Empreinte SHA-256 du média synthétique : `10FC3C51A152E90E5B90319B601D92CCF37290EF53C35FF92507687D8A911A08`.

**192/192 tests HD63463 réussis en Debug (489 ms) et Release (467 ms)** : les 178 tests existants et 14 nouveaux cas dans trois fichiers de tests existants. Aucun nouveau fichier permanent de tests.

Les nouveaux contrôles couvrent lecture/écriture des ID dupliqués selon la prochaine position physique, indices 13/4/91 non contigus, lecture des IDs selon un nombre physique différent de la géométrie, IValueTaskSource différé, listes vides, fin/reset/changement de média, CRC générique et tables contre les calculs bit à bit, durée d'activité et arithmétique exacte avec BigInteger aux bornes (y compris les replis Int128 et l'avancement débordant 64 bits). Les comparaisons algorithmiques mentionnées par le document utilisateur n'ont pas été ajoutées artificiellement au décompte des tests exécutés.

Compilations ciblées Acorn Debug et Release réussies. Les quatre contrats communs et les projets restent inchangés. Aucun formatage non canonique, autre contrôleur, CPU ou scheduler ajouté au périmètre. Aucun commit créé automatiquement.

Bancs, références de source et artefacts temporaires supprimés après conservation de ces résultats. Aucun test ni build relancé pour cette suppression.
