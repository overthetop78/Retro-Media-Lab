# YGR019A — organisation et validation

## Portée et identification

Référence : branche `osd-support`, commit `bab653fee53e7d487691d975349bea2f7748bb1d`. Courant : worktree du 15 décembre 2026. Lot structurel uniquement, fourni dans « YGR019A — Réorganisation complète », complété par la conservation des visibilités publiques. Aucun commit automatique.

Identification retenue : Hitachi YGR019A, Sega 315-5873, OCU, ASIC QFP-168 sur la carte contrôleur CD. Sources matérielles indiquées dans le complément utilisateur : manuel de maintenance Sega Saturn PAL 013-1, juin 1995, page imprimée 66 ; rapport Dataquest du 29 janvier 1996. Elles ne constituent pas une nouvelle vérification indépendante des chronogrammes dans ce lot. Aucune variante YGR019B/YGR022 créée ni sélection matérielle supplémentaire.

## Réorganisation appliquée

Les neuf anciens fichiers YGR sont remplacés par les seize fichiers fournis sous `src/RetroMediaLab.Chips/Controllers/Hitachi/YGR/YGR019A/` : quatre fichiers de constantes, le constructeur, cinq fichiers de registres, quatre fichiers FIFO, DREQ/attente FIFO et interruptions. Le type est `Ygr019a`, sans alias ancien.

Chips conserve les registres Host/Local, la FIFO de 4 096 mots, les commandes/réponses, HIRQ, DREQ, le registre MPEG RGB et les deux callbacks de demande d’interruption. La FIFO saturée ignore l’écriture ; sa remise à zéro ne modifie pas les mots du tableau. Les fonctions privées inutilisées FifoFull/FifoEmpty et la branche inaccessible `case 0x18000` disparaissent. Aucun traitement MPEG intrinsèque existant n’est supprimé.

Les sept fichiers `Saturn.Ygr.*.cs` fournis sous `Emulation.Sega/.../Saturn/Hardware/YGR/` assurent le décodage des fenêtres Host/Local, la sélection d’adresses MPEG et l’appel des registres du circuit. La lecture IPRB et les vecteurs/priorités SH-1 restent raccordés dans `Saturn.Machine.cs`. Aucun décodeur MPEG ajouté. Les lectures/écritures Local sur 8 bits et 32 bits restent incomplètes exactement comme auparavant : aucune sémantique matérielle inventée.

SaturnYgrBus, SaturnMemory.Peripherals, CreateSh7034 et MappedMemoryInit restent publics. Chip et les constantes de raccordement demeurent à leur visibilité fournie. Aucun dossier Bus/SH1 dans Chips, aucune nouvelle cartographie concurrente.

Consommateurs actifs inventoriés et adaptés :

- `Saturn.Machine.cs` : création du circuit et de son adaptateur, callbacks d’interruption, raccordement SH7034 et lecteur.
- `Saturn.Memory.Peripherals.cs` : référence à l’adaptateur.
- `Saturn.Memory.Mapping.SH1.cs` : accès externes via l’adaptateur, DREQ directement depuis le circuit.
- `Saturn.Memory.Mapping.SH2.cs` : registres CS2 et attente A-Bus.
- `Saturn.Memory.Mapping.Dma.cs` : type déduit depuis Peripherals.Ygr, import ancien retiré.
- `Saturn.Memory.Mapping.Cache.cs` : remplissage du cache également via l’adaptateur, consommateur absent de la liste initiale.
- `Saturn.Cd.Drive.cs` : référence directe au circuit.
- `Ygr019a.Fifo.Tests.cs` et `Saturn.Cd.Transfer.Tests.cs` : constructions, types, API et réflexion adaptés.

Les accès SH-1 mémoire, les autres cartographies et les algorithmes SH-2/SH7034 ne sont pas modifiés. Les mentions d’anciens noms dans les documents liés à des commits historiques restent historiques. Recherche des anciens types/imports et chemins explicites dans sources, tests et projets : aucun consommateur actif restant.

## Validation fonctionnelle

| Validation | Debug | Release |
| --- | ---: | ---: |
| Compilation Chips et Emulation.Sega | Réussie | Réussie |
| Tests Ygr019aFifoTests existants | 2/2 | 2/2 |
| SaturnCdTransferTests, tests existants et sept cas supplémentaires | 28/28 | 28/28 |

Les deux tests de puce conservent leurs oracles de saturation, ordre, réutilisation et tables de vérité DREQ/attente. La vérification de fenêtre d’adresses est transférée à l’intégration ; la puce vérifie seulement les offsets FIFO.

Les sept nouveaux cas d’intégration couvrent les quatre mailboxes et leurs miroirs, le signal commande sur le quatrième registre, les réponses 16/32 bits, le statut de lecture, le passage inchangé des adresses MPEG aux callbacks, le non-traitement des accès Local 32 bits, les masques de registre 08, Register0C, les fenêtres d’attente, l’ordre des mots FIFO 32 bits, le reset sans effacement, les demandes CD et l’acquittement HIRQ sans suppression d’autres bits. Aucun fichier externe, BIOS ni processus d’émulation dans ces cas. Aucun nouveau projet de tests.

Les assemblages compilent sans erreur de code ; NU1900 provient des données de vulnérabilité NuGet inaccessibles dans cet environnement. LocalEmulationTests signale également des avertissements dans des fichiers inchangés Acorn/Sony/Dreamcast et des scénarios généraux. Aucun diagnostic désactivé ni attente modifiée pour faire réussir les tests.

## Protocole de performances

Windows x64, runtime .NET 10.0.16, DOTNET_TieredCompilation=0. Même exécutable de banc compilé en Release pour mesurer les DLL Chips Debug ou Release. Chargement de l’assembly et création des délégués hors chronométrage. La réflexion ne sert qu’à sélectionner les interfaces avant/après ; aucun alias ni compatibilité en production. Mesures sans compilation ni autre campagne simultanée.

Ordre A/B/B/A par configuration, chaque lettre dans un nouveau processus : A = ancienne implémentation compilée avant les modifications YGR, B = nouveau circuit et raccordement Saturn. Neuf échantillons par processus ; médiane finale calculée sur les dix-huit échantillons des deux passages de chaque version. 20 000 appels de chauffe, puis un million d’appels par échantillon. FIFO : vingt remplissages/vidages de chauffe ; neuf échantillons de cent lots de 4 096 mots, préparation hors mesure de chaque lot afin d’isoler lecture et écriture. Durée de boucle et coût du délégué inclus, aucun retrait artificiel.

Les métriques RegisterRead/Write et LocalRegisterRead/Write mesurent directement le circuit actuel ; l’ancienne implémentation y inclut encore son décodage. Pour la comparaison à périmètre équivalent, utiliser SaturnHostRegisterRead/Write, SaturnLocalRegisterRead/Write et SaturnWaitInactive, qui incluent le décodage dans les deux versions. Les prédicats sont également mesurés inactifs, actifs à vide et prêts. Un oracle hors mesure vérifie saturation, ordre FIFO complet et maintien du contenu après reset.

La référence historique `Saturn.Architecture.c4bf12c9.md` décrit déjà un surcoût des raccordements : 2,652 → 3,032 ns/paire en Release avec tiering/PGO, et un contrôle d’attente SH-2 distinct. Ces charges et ce réglage JIT ne sont pas les présents accès YGR : aucune comparaison numérique directe ni nouvelle campagne FPS Saturn.

Écart de durée = `(après / avant − 1) × 100` ; une valeur positive est un surcoût. Toutes les opérations ci-dessous allouent **0 octet/opération**.

| Opération | Debug avant → après, ns | Écart | Release avant → après, ns | Écart |
| --- | ---: | ---: | ---: | ---: |
| FifoWrite | 3.840 → 3.067 | -20.14 % | 1.812 → 1.881 | +3.85 % |
| FifoRead | 3.708 → 3.658 | -1.34 % | 1.687 → 1.662 | -1.48 % |
| RegisterRead | 4.589 → 3.772 | -17.82 % | 3.079 → 2.880 | -6.46 % |
| RegisterWrite | 3.875 → 3.006 | -22.42 % | 2.860 → 2.633 | -7.93 % |
| LocalRegisterRead | 4.557 → 3.603 | -20.92 % | 3.322 → 3.148 | -5.24 % |
| LocalRegisterWrite | 3.613 → 2.958 | -18.13 % | 2.648 → 2.455 | -7.29 % |
| SaturnHostRegisterRead | 4.329 → 6.130 | +41.60 % | 3.388 → 3.595 | +6.13 % |
| SaturnHostRegisterWrite | 3.881 → 5.207 | +34.16 % | 2.694 → 3.168 | +17.59 % |
| SaturnLocalRegisterRead | 4.255 → 6.274 | +47.46 % | 3.427 → 3.301 | -3.66 % |
| SaturnLocalRegisterWrite | 3.560 → 5.338 | +49.94 % | 3.019 → 2.739 | -9.25 % |
| SaturnWaitInactive | 4.447 → 5.819 | +30.85 % | 2.855 → 2.914 | +2.07 % |
| DreqInactive | 3.344 → 3.636 | +8.73 % | 2.633 → 2.729 | +3.67 % |
| WaitInactive | 4.431 → 3.756 | -15.23 % | 2.941 → 2.807 | -4.55 % |
| DreqActiveEmpty | 3.995 → 3.637 | -8.95 % | 2.947 → 2.414 | -18.08 % |
| WaitActiveEmpty | 5.641 → 5.202 | -7.79 % | 3.219 → 2.897 | -10.01 % |
| DreqActiveReady | 4.192 → 3.661 | -12.68 % | 2.638 → 2.655 | +0.64 % |
| WaitActiveReadyLong | 5.798 → 5.967 | +2.91 % | 3.098 → 3.082 | -0.54 % |

Statistiques détaillées :

| Build / opération / version | Minimum / moyenne / médiane / maximum, ns |
| --- | ---: |
| Debug / FifoWrite / Baseline | 2.977 / 3.828 / 3.840 / 5.044 |
| Debug / FifoWrite / Current | 3.025 / 3.217 / 3.067 / 4.470 |
| Debug / FifoRead / Baseline | 3.622 / 3.834 / 3.708 / 5.010 |
| Debug / FifoRead / Current | 3.569 / 3.796 / 3.658 / 4.775 |
| Debug / RegisterRead / Baseline | 4.320 / 4.701 / 4.589 / 5.659 |
| Debug / RegisterRead / Current | 3.669 / 3.870 / 3.772 / 4.237 |
| Debug / RegisterWrite / Baseline | 3.711 / 4.146 / 3.875 / 5.832 |
| Debug / RegisterWrite / Current | 2.939 / 3.147 / 3.006 / 4.380 |
| Debug / LocalRegisterRead / Baseline | 4.320 / 5.035 / 4.557 / 8.417 |
| Debug / LocalRegisterRead / Current | 3.450 / 3.578 / 3.603 / 3.867 |
| Debug / LocalRegisterWrite / Baseline | 3.287 / 4.363 / 3.613 / 7.322 |
| Debug / LocalRegisterWrite / Current | 2.841 / 3.115 / 2.958 / 4.214 |
| Debug / SaturnHostRegisterRead / Baseline | 4.104 / 4.544 / 4.329 / 5.476 |
| Debug / SaturnHostRegisterRead / Current | 5.772 / 6.224 / 6.130 / 7.059 |
| Debug / SaturnHostRegisterWrite / Baseline | 3.728 / 4.042 / 3.881 / 5.598 |
| Debug / SaturnHostRegisterWrite / Current | 5.001 / 5.370 / 5.207 / 7.132 |
| Debug / SaturnLocalRegisterRead / Baseline | 4.106 / 4.391 / 4.255 / 5.390 |
| Debug / SaturnLocalRegisterRead / Current | 5.492 / 6.495 / 6.274 / 8.178 |
| Debug / SaturnLocalRegisterWrite / Baseline | 3.288 / 3.688 / 3.560 / 4.587 |
| Debug / SaturnLocalRegisterWrite / Current | 4.996 / 5.387 / 5.338 / 5.979 |
| Debug / SaturnWaitInactive / Baseline | 4.324 / 4.563 / 4.447 / 5.375 |
| Debug / SaturnWaitInactive / Current | 5.682 / 6.016 / 5.819 / 6.575 |
| Debug / DreqInactive / Baseline | 3.239 / 3.434 / 3.344 / 3.942 |
| Debug / DreqInactive / Current | 3.457 / 3.668 / 3.636 / 4.384 |
| Debug / WaitInactive / Baseline | 4.104 / 4.650 / 4.431 / 5.792 |
| Debug / WaitInactive / Current | 3.670 / 3.809 / 3.756 / 4.321 |
| Debug / DreqActiveEmpty / Baseline | 3.675 / 4.141 / 3.995 / 5.059 |
| Debug / DreqActiveEmpty / Current | 3.566 / 3.779 / 3.637 / 4.603 |
| Debug / WaitActiveEmpty / Baseline | 5.206 / 6.006 / 5.641 / 7.913 |
| Debug / WaitActiveEmpty / Current | 4.750 / 5.211 / 5.202 / 5.881 |
| Debug / DreqActiveReady / Baseline | 3.888 / 4.786 / 4.192 / 7.913 |
| Debug / DreqActiveReady / Current | 3.559 / 3.797 / 3.661 / 4.702 |
| Debug / WaitActiveReadyLong / Baseline | 5.419 / 5.933 / 5.798 / 7.037 |
| Debug / WaitActiveReadyLong / Current | 4.793 / 5.804 / 5.967 / 7.155 |
| Release / FifoWrite / Baseline | 1.672 / 1.933 / 1.812 / 2.783 |
| Release / FifoWrite / Current | 1.674 / 1.916 / 1.881 / 2.500 |
| Release / FifoRead / Baseline | 1.592 / 1.769 / 1.687 / 2.240 |
| Release / FifoRead / Current | 1.610 / 1.715 / 1.662 / 2.169 |
| Release / RegisterRead / Baseline | 3.019 / 3.234 / 3.079 / 3.834 |
| Release / RegisterRead / Current | 2.803 / 3.146 / 2.880 / 5.245 |
| Release / RegisterWrite / Baseline | 2.804 / 2.988 / 2.860 / 3.771 |
| Release / RegisterWrite / Current | 2.587 / 2.754 / 2.633 / 3.328 |
| Release / LocalRegisterRead / Baseline | 3.235 / 3.533 / 3.322 / 4.736 |
| Release / LocalRegisterRead / Current | 3.020 / 3.196 / 3.148 / 3.766 |
| Release / LocalRegisterWrite / Baseline | 2.588 / 2.765 / 2.648 / 3.644 |
| Release / LocalRegisterWrite / Current | 2.373 / 2.583 / 2.455 / 3.819 |
| Release / SaturnHostRegisterRead / Baseline | 3.032 / 3.408 / 3.388 / 4.019 |
| Release / SaturnHostRegisterRead / Current | 3.451 / 3.657 / 3.595 / 4.253 |
| Release / SaturnHostRegisterWrite / Baseline | 2.588 / 2.848 / 2.694 / 3.715 |
| Release / SaturnHostRegisterWrite / Current | 3.024 / 3.208 / 3.168 / 3.555 |
| Release / SaturnLocalRegisterRead / Baseline | 3.235 / 3.510 / 3.427 / 4.742 |
| Release / SaturnLocalRegisterRead / Current | 3.235 / 3.709 / 3.301 / 5.396 |
| Release / SaturnLocalRegisterWrite / Baseline | 2.803 / 3.151 / 3.019 / 4.834 |
| Release / SaturnLocalRegisterWrite / Current | 2.588 / 3.099 / 2.739 / 4.744 |
| Release / SaturnWaitInactive / Baseline | 2.804 / 2.964 / 2.855 / 3.685 |
| Release / SaturnWaitInactive / Current | 2.804 / 3.296 / 2.914 / 4.905 |
| Release / DreqInactive / Baseline | 2.588 / 2.699 / 2.633 / 3.256 |
| Release / DreqInactive / Current | 2.588 / 2.929 / 2.729 / 4.074 |
| Release / WaitInactive / Baseline | 2.804 / 3.013 / 2.941 / 3.701 |
| Release / WaitInactive / Current | 2.588 / 2.773 / 2.807 / 3.019 |
| Release / DreqActiveEmpty / Baseline | 2.804 / 3.082 / 2.947 / 4.043 |
| Release / DreqActiveEmpty / Current | 2.373 / 2.462 / 2.414 / 2.798 |
| Release / WaitActiveEmpty / Baseline | 3.021 / 3.318 / 3.219 / 4.270 |
| Release / WaitActiveEmpty / Current | 2.804 / 2.942 / 2.897 / 3.306 |
| Release / DreqActiveReady / Baseline | 2.590 / 2.701 / 2.638 / 3.025 |
| Release / DreqActiveReady / Current | 2.588 / 2.730 / 2.655 / 3.243 |
| Release / WaitActiveReadyLong / Baseline | 3.019 / 3.210 / 3.098 / 3.679 |
| Release / WaitActiveReadyLong / Current | 3.022 / 3.137 / 3.082 / 3.554 |

## État de clôture

La validation fonctionnelle des cas exécutés réussit. La séparation fournie ajoute un appel sur plusieurs chemins de raccordement, particulièrement visible en Debug (environ 1 à 2 ns). En Release, l’écriture Host routée montre également un surcoût. Aucun inlining supplémentaire, changement d’algorithme ou autre optimisation n’est appliqué avant arbitrage demandé à l’utilisateur. Le lot n’est pas déclaré sans régression de performances.

Les fonctionnalités absentes (traitement CD-ROM, sous-canaux, CRC, transferts/signaux associés, interfaces MPEG supplémentaires, initialisation matérielle) appartiennent au lot suivant ; aucune de ces fonctions n’est implémentée ici. Pas de dynarec : aucun jeu d’instructions programmable dans cette implémentation.

## Banc et références conservés

Racine : `artifacts/Tests_Chips/Controllers/Hitachi/YGR/YGR019A/`. `Baseline/{Debug,Release}` contient les DLL Chips avant ; `Current/{Debug,Release}` contient les DLL Chips et SegaEmu après ; `Benchmarks` conserve le lanceur réutilisable et son projet ; `Results` conserve les passages A1/B1/B2/A2 et les statistiques JSON. Utilité identifiée : reproduction de la comparaison A/B/B/A et arbitrage du surcoût. Aucune DLL incluse dans Git.

Empreintes des binaires mesurés :

| Version / build / DLL | SHA-256 |
| --- | --- |
| Baseline / Debug / retromedialab.chips.dll | `432BC1DE3C91F50F0AADFC191C62C9E16160F60E200809A4420FA9568F3341EF` |
| Baseline / Release / retromedialab.chips.dll | `682403E145D26BE9DABFF207838AD5BCC3A8B61E517041410A263D4B1A9CBA1A` |
| Current / Debug / retromedialab.chips.dll | `2BF007CFBD24FBD6357457AE7D6E47F2CAEE7E6AFD58BF19AFF091C98A54CE21` |
| Current / Debug / retromedialab.emulation.sega.dll | `1A13B405FD16C7716920B7886BD51502591A5AB4BB9D8B3DEA470E116B90D931` |
| Current / Release / retromedialab.chips.dll | `72E2F20E5597FABF8F2300A137B1E41AA24F2B47C1D1172934CD25807DB42A9C` |
| Current / Release / retromedialab.emulation.sega.dll | `1EF7800953C5C38E561CC8C6A49871D7E7ED888A3D4A7F03FFC34F3E782FF421` |

Reproduction d’un passage (même exécutable Release pour les DLL Debug et Release) :

```powershell
$env:DOTNET_TieredCompilation = '0'
$root = 'F:\GW GUI\artifacts\Tests_Chips\Controllers\Hitachi\YGR\YGR019A'
dotnet "$root/Benchmarks/bin/Release/net10.0/Ygr019a.Benchmark.dll" `
    "$root/Current/Release/retromedialab.chips.dll" `
    "$root/Results/Ygr019a.Current.Release.json" Release Current `
    "$root/Current/Release/retromedialab.emulation.sega.dll"
```

Pour A, remplacer Current par Baseline pour la DLL Chips et l’étiquette ; le cinquième argument SegaEmu n’est utilisé que pour la version courante. Lancer les versions dans l’ordre Baseline, Current, Current, Baseline, avec des résultats A1/B1/B2/A2 distincts. Aucune mesure simultanée. Le projet se recompile avec `dotnet build <racine>/Benchmarks/Ygr019a.Benchmark.csproj -c Release`.

## Lot 2 annulé — référence du transfert CD conservée

Décision utilisateur du 15 décembre 2026 : annulation intégrale du code proposé. TryGetCdTransferData ne représente pas une fonctionnalité matérielle supplémentaire. Aucun fichier Ygr019a.Cd.Constants.cs, Ygr019a.Cd.Transfer.cs ou Saturn.Cd.Drive.Dma.Constants.cs créé ; Saturn.Cd.Drive.Dma.cs reste inchangé. Aucun nouveau test, aucune modification de production ni recompilation après cette décision. Le transfert accéléré existant est conservé.

Les mesures avant ont été obtenues avant l’annulation et restent une référence pour de futures modifications matérielles réelles. Même fixture SaturnCdTransferTests préexistante et figée dans les DLL de référence, secteur synthétique de 2 448 octets ; transfert de 1 218 mots (2 436 octets après les douze octets de synchronisation), vérifié intégralement, avec ou sans bouclage DRAM. Le chronométrage inclut DoDataRead complet et la remise à 150 du FAD entre deux lectures ; préparation des délégués hors mesure. Neuf échantillons de 20 000 transferts, 2 000 de chauffe. Un seul passage avant par configuration, sans mesure après puisque le lot est annulé ; aucune conclusion de gain ni de régression. Runtime .NET 10.0.16, tiering désactivé. La fixture est libérée dans finally.

| Configuration / transfert | Minimum / moyenne / médiane / maximum, ns | Allocation/secteur |
| --- | ---: | ---: |
| Debug / CompleteSector | 307.540 / 321.236 / 323.355 / 344.645 | 0 octet |
| Debug / CompleteSectorWrapped | 329.255 / 355.494 / 352.820 / 379.415 | 0 octet |
| Release / CompleteSector | 160.865 / 164.115 / 164.315 / 168.395 | 0 octet |
| Release / CompleteSectorWrapped | 158.975 / 162.478 / 160.420 / 170.935 | 0 octet |

Le banc réutilisable reste dans Benchmarks/Ygr019a.Cd.Transfer.Benchmark.cs et son projet, à côté du banc du lot 1. Les DLL de référence sont conservées sous Baseline/{Debug,Release}/Ygr019a.Cd.Transfer.{Chips,Sega,Tests}.dll ; les JSON sous Results/Ygr019a.Cd.Transfer.Baseline.{Debug,Release}.json. Ces fichiers restent locaux et ignorés par Git. Leur utilité est la comparaison avant/après des prochains changements réels du transfert. Le banc de registres existant conserve ses éléments de compilation explicites pour pouvoir coexister avec ce second lanceur.

Le lot suivant n’est pas anticipé : aucune implémentation de fonctionnalité matérielle manquante n’est engagée sans son périmètre et ses données.
