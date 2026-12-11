# Secteurs optiques — suite du commit 9f5e0ec5

Source de la demande : revue utilisateur du commit `9f5e0ec5`, points 1 à 7. Périmètre : MediaEngine uniquement ; aucun benchmark machine, changement CPU ou commit sans demande.

- [x] 1. Conserver les références des deux algorithmes actuels
  - [x] Créer `artifacts/optical-sectors/Optical.Sectors.csproj`, `Optical.Sectors.Checks.cs`, `Baseline.Encoder.cs`, `Baseline.Chd.cs`, `Baseline.Chd.Tables.cs` et `Baseline.Session.cs` : banc temporaire avec les sources actuelles, oracle octet par octet et mesures appariées EDC/ECC/reconstruction/précache Q16/P–W ; aucun appel aux machines.
- [x] 2. Mutualiser l'EDC
  - [x] Créer `src/RetroMediaLab.MediaEngine/Images/Reading/Optical/Optical.Sector.Edc.cs` : polynôme 0xD8018001, slicing-by-8 et vérification little-endian communs.
  - [x] Modifier `Optical.Sector.Encoder.cs` et `Optical.Sector.Integrity.cs` dans le même dossier : supprimer les deux calculs/tables EDC et utiliser le service commun.
- [x] 3. Mutualiser l'ECC et vérifier le candidat scalaire/AVX2
  - [x] Créer `src/RetroMediaLab.MediaEngine/Images/Reading/Optical/Optical.Sector.Ecc.cs` : génération P/Q et vérification indépendantes des formats, chemin AVX2 conditionné par IsSupported et repli scalaire ; préserver l'en-tête XA.
  - [x] Modifier `Optical.Sector.Ecc.cs` après la comparaison du candidat fourni : conserver la table de coefficients commune pour Q et le repli scalaire ; mesurer P AVX2 avec Q à coefficients avant de choisir le chemin livré. Le candidat Reed–Solomon fourni régresse en Release face à la table existante.
  - [x] Modifier `Optical.Sector.Encoder.cs`, `Optical.Sector.Integrity.cs` et `Images/Formats/Common/Chd/Chd.Container.Codecs.cs` : utiliser le calcul commun après comparaison aux deux oracles temporaires ; supprimer les fonctions et tables devenues sans référence, notamment `ChdContainer.EccTables.cs`.
  - [x] Créer `artifacts/optical-sectors-results/algorithms-*.json` et journaux : comparer les secteurs Mode 1/Form 1/Form 2, l'EDC avec longueurs et queues diverses, les deux oracles ECC, le chemin scalaire forcé et AVX2, et la reconstruction CHD ; mesurer Debug/Release, allocations et dispersion.
- [x] 4. Corriger les secteurs absents
  - [x] Modifier `src/RetroMediaLab.MediaEngine/Images/Reading/Optical/Optical.Disc.Session.Raw.cs` : sélectionner Mode 1, Mode 2 sans forme, Form 1 ou Form 2 selon le mode déclaré ; conserver la synthèse Form 2 pour les modes mixtes/raw.
- [x] 5. Supprimer les tableaux temporaires du précache
  - [x] Modifier `src/RetroMediaLab.MediaEngine/Images/Reading/Optical/Optical.Disc.Session.cs` : lire les sous-canaux directement dans le cache définitif avec stride et offsets conservés ; préserver annulation et publication atomique du cache.
- [x] 6. Valider et terminer
  - [x] Créer `artifacts/optical-sectors-results/session-*.json` et journaux : contrôler chaque mode absent, les sous-canaux Q16/P–W directs/précachés, les annulations et les secteurs enregistrés inchangés ; mesurer le précache avant/après en Debug/Release.
  - [x] Modifier ce document : résultats avant/après chiffrés, allocations, différences justifiées avec le code proposé et limites des contrôles ; conserver les résultats historiques.
  - [x] Supprimer `artifacts/optical-sectors` et ses sources/données temporaires après conservation des preuves ; aucune compilation supplémentaire après nettoyage.

Les mesures historiques de reconstruction (24 760,63 ns Debug ; 5 657,43 ns Release) restent des repères, pas des références appariées du nouveau passage. Les copies mémoire restent inchangées.

- [x] 7. Complément reçu à la suite, après clôture du lot optique
  - [x] Modifier `docs/architecture/Bba.Lot4.9f5e0ec5.md` : décliner la demande conservée en actions sur les fichiers RTL8139/BBA/GAPS et bancs ciblés après examen des raccordements existants ; puis exécuter ces actions dans l’ordre du document, sans modifier l’EEPROM non spécifiée ni les CPU.

## Résultats retenus

Le candidat fourni est exact sur les vecteurs testés mais son ECC Release régresse face à la table à coefficients : 1 892,05 → 3 158,03 ns avec AVX2, 2 319,90 → 4 546,70 ns en scalaire. Il n'est donc pas livré tel quel. L'ECC commun conserve les coefficients existants pour Q et pour le repli scalaire ; P est vectorisé seulement si AVX2 est supporté. Le CHD et le contrôle d'intégrité utilisent désormais ce même service, sans dépendance d'intégrité vers le conteneur CHD. Les anciennes tables d'offsets CHD et les deux tables EDC séparées sont supprimées.

### Chemin AVX2 livré

Médianes de six passages appariés alternés, 1 000 appels de chauffe puis 2 000 appels mesurés par passage, tiering désactivé pour les deux versions. Référence : sources du commit conservées uniquement dans le banc temporaire. Temps en ns/secteur ; gain positif = réduction du coût.

| Mesure | Debug avant → après | Gain | Release avant → après | Gain |
| --- | ---: | ---: | ---: | ---: |
| EDC-2064 | 11 413,15 → 8 618,48 | 24,49 % | 3 583,68 → 922,52 | 74,26 % |
| ECC-coefficients-to-common | 15 569,35 → 11 987,08 | 23,01 % | 1 972,65 → 1 513,30 | 23,29 % |
| ECC-CHD-to-common | 43 425,45 → 12 334,72 | 71,60 % | 16 873,90 → 1 432,72 | 91,51 % |
| Mode1-complete | 27 234,88 → 21 376,35 | 21,51 % | 5 869,60 → 2 540,45 | 56,72 % |
| Mode2-Form1-complete | 27 197,90 → 20 906,67 | 23,13 % | 5 777,93 → 2 400,32 | 58,46 % |

Les calculs EDC/ECC et encodages mesurés allouent 0 octet par secteur après chauffe. Le record retourné par Analyze n'est pas inclus dans cette affirmation. Les copies mémoire n'ont pas changé.

### Repli scalaire

AVX2 désactivé pour tout le processus via DOTNET_EnableAVX2=0 : il s'agit d'un contrôle du repli sur x64, pas d'une exécution physique sur ARM64 ou x86. Le calcul commun ajoute des contrôles et la préservation XA par rapport aux anciennes fonctions privées. L'ECC isolé scalaire est plus coûteux ; les encodages complets bénéficient néanmoins du nouvel EDC.

| Mesure | Debug avant → après | Gain | Release avant → après | Gain |
| --- | ---: | ---: | ---: | ---: |
| EDC-2064 | 13 770,58 → 9 761,25 | 29,12 % | 3 604,93 → 929,90 | 74,20 % |
| ECC-coefficients-to-common | 16 939,60 → 20 857,88 | -23,13 % | 1 986,22 → 2 718,82 | -36,88 % |
| ECC-CHD-to-common | 47 120,48 → 20 593,28 | 56,30 % | 17 871,03 → 3 010,27 | 83,16 % |
| Mode1-complete | 29 672,47 → 27 732,12 | 6,54 % | 6 064,45 → 4 083,18 | 32,67 % |
| Mode2-Form1-complete | 31 444,83 → 29 721,18 | 5,48 % | 5 728,95 → 3 720,12 | 35,06 % |

Le premier passage Debug scalaire montrait une référence complète anormalement élevée (~109 µs), incompatible avec ses phases isolées ; le second passage apparié est retenu et le premier est conservé dans les journaux, sans en revendiquer le gain apparent de 74 %. Aucun résultat attendu n'a été changé. L'origine JIT/charge de cette anomalie n'est pas établie.

### Précache

Six passages appariés, 512 secteurs, mêmes sources mémoire, sous-canaux avec offset 11 et stride largeur+7. Le temps comprend la création des tableaux définitifs du cache ; création de session/source exclue. Les octets par secteur comprennent les 2352 octets principaux et les 16/96 octets de sous-canaux qui doivent être conservés.

| Sous-canaux | Debug ns/secteur avant → après | Gain | Release ns/secteur avant → après | Gain | Debug o/secteur avant → après | Release o/secteur avant → après |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 16 | 606,35 → 692,97 | -14,29 % | 266,89 → 375,88 | -40,83 % | 2 504,55 → 2 368,50 | 2 408,22 → 2 368,22 |
| 96 | 858,59 → 459,18 | 46,52 % | 387,50 → 233,89 | 39,64 % | 2 668,16 → 2 448,50 | 2 572,52 → 2 448,22 |

Le précache Q16 a une médiane temporelle défavorable dans ce banc ; elle est conservée explicitement. Les lectures directes suppriment les tableaux temporaires par secteur, mais les tableaux finaux du cache restent nécessaires. Les plages min/max disponibles dans les JSON sont larges pour ces opérations brèves incluant les allocations finales ; aucune accélération universelle du précache n'est affirmée. Aucun changement de synthèse ou de format n'est introduit pour masquer ces valeurs.

### Contrôles effectués

- 49 longueurs EDC, y compris toutes les queues 0–39 et des tailles optiques, sur un début de span non aligné ; résultat identique à l'ancien calcul.
- 64 vecteurs déterministes par mode : Mode 1, Mode 2 Form 1 et Form 2. Secteurs complets strictement identiques aux anciens encodeurs ; deux oracles ECC distincts (coefficients et CHD), avec AVX2 puis repli scalaire.
- Détection des corruptions EDC et ECC P/Q, invariance des en-têtes XA et entrée ECC trop courte. Analyse XA 2336 identique à sa représentation raw 2352.
- Appel réel de ReassembleCd CHD avec flags ECC : Mode 1, Form 1 et trame raw non marquée avec sous-canaux préservés. Aucun codec de décompression n'est changé ; ce contrôle n'est pas un test de tous les codecs de fichier CHD.
- Huit modes absents : audio, deux Mode 1, Form 1, Form 2, Mode 2 sans forme, mixte et raw. La Form 1 explicite produit maintenant une Form 1 ; les modes sans forme/mixte suivent la demande.
- Précache Q16/P–W : offsets et strides exacts sur 512 secteurs, raw direct/précaché inchangé, annulation avant remplissage sans publication de cache et reprise réussie.

Compilations ciblées MediaEngine Debug/Release et contrôles ci-dessus réussis. Aucun benchmark de machine relancé. Les rapports et leur dispersion sont conservés sous `artifacts/optical-sectors-results/` ; les références historiques du lot précédent restent intactes. Aucun commit.
