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

## Audit bbeb9b3cb — correctif d’inlining et de classement

Cette section et le lot 3 ci-dessous décrivent le code courant ; les sections précédentes restent les résultats historiques des étapes initiales. Référence avant : `bbeb9b3cbea9e84c8f09230a740f74e385b7ee43`, sans inlining supplémentaire. Aucun commit créé automatiquement.

### Mesure indépendante des attributs

Les sept attributs proposés ont d’abord été appliqués seuls : HostReadWord/Long, HostWriteWord/Long, LocalReadWord, LocalWriteWord et CheckFifoWait. Aucun déplacement de méthode ni changement matériel pendant cette mesure. Même banc réutilisé ; ajout des lectures/écritures Host 32 bits, intrinsèques et routées, pour mesurer les deux méthodes longues. Les versions avant et après utilisent le même exécutable de banc dans chaque comparaison. A/B/B/A, neuf échantillons par processus, tiering désactivé ; les médianes réunissent dix-huit échantillons par version.

| Attribut / chemin routé | Debug sans → sept attributs, ns | Release sans → sept attributs, ns |
| --- | ---: | ---: |
| SaturnHostRegisterRead | 5.998 → 6.316 | 4.193 → 3.522 |
| SaturnHostRegisterWrite | 5.226 → 5.536 | 3.329 → 3.189 |
| SaturnHostReadLong | 6.682 → 6.030 | 3.721 → 3.813 |
| SaturnHostWriteLong | 4.880 → 4.956 | 2.394 → 2.555 |
| SaturnLocalRegisterRead | 6.329 → 6.058 | 3.546 → 3.350 |
| SaturnLocalRegisterWrite | 5.906 → 5.573 | 3.079 → 3.390 |
| SaturnWaitInactive | 5.906 → 6.035 | 3.108 → 3.493 |

Le contrôle JIT hors mesure confirme que les trois raccordements examinés en Debug (ABusReadWord, Sh1ReadWord, CheckABusWait) restent en MinOpts et contiennent les mêmes appels aux méthodes de la puce, avec ou sans attribut. Les écarts Debug ne prouvent donc pas un gain d’inlining. En Release, ABusReadWord passe d’un tail jump de 32 octets à un corps intégrant la lecture Host de 160 octets. Les désassemblages sont conservés dans Profiling/JIT ; aucune valeur chronométrée sous désassemblage n’est utilisée.

Un second contrôle limité à HostReadWord et LocalReadWord donne en Release 3,993 → 3,593 ns pour la lecture Host (−10,02 %), mais 3,521 → 3,537 ns pour la lecture Local (+0,46 %). Le bénéfice Local n’est donc pas reproductible ; son attribut est finalement retiré. **Seul HostReadWord conserve AggressiveInlining dans le code livré.** Les cinq autres attributs proposés n’ont pas apporté de bénéfice suffisamment établi et restent retirés. Les blocs fonctionnels du lot suivant ne les réintroduisent pas automatiquement.

CheckFifoWait est déplacé sans modification de corps dans Services/Fifo/Ygr019a.Fifo.Wait.cs. DreqAsserted reste seul dans Services/Dma/Ygr019a.Dma.Request.cs. WordTransferCount et LongTransferCount sont déplacés vers les constantes FIFO. Les cinq fichiers Saturn Host.Read/Write/Wait et Local.Read/Write sont renommés Saturn.Ygr.Bus.Host.Read/Write/Wait.cs et Saturn.Ygr.Bus.Local.Read/Write.cs, sans changement de type, namespace ou corps.

Avant le lot matériel suivant, Chips/SegaEmu compilent en Debug/Release et les 2 tests YGR ainsi que les 28 tests Saturn passent dans chaque configuration. Le surcoût Debug de la séparation n’est pas résolu par les seuls attributs demandés : aucune optimisation Debug forcée, modification de compilation ou fusion des responsabilités n’est introduite.

## Lot 3 corrigé — registres, interruptions et reset global

Le premier texte du lot 3, qui proposait ReceiveCdSubcode, _cdSubcodeSymbol, _cdDecoderStatus et un symbole à l’offset 0x18, est écarté intégralement. Aucun de ces éléments ni cadencement de 7 350 événements/s n’est ajouté. Le port 0x18 reste un registre selon le complément fourni.

Référence indépendante consultée : [Ymir, ygr.cpp](https://raw.githubusercontent.com/ymir-emu/Ymir/main/libs/ymir-core/src/ymir/hw/cdblock/ygr.cpp), accès normaux CDBReadWord/CDBWriteWord et Reset/SectorTransferDone. Les opérations debugger peek/poke ne sont pas transposées aux accès ordinaires de RML. Il s’agit d’un oracle d’implémentation LLE, pas d’une validation sur matériel réel. La documentation dev-notes liée par le complément n’a pas pu être ouverte ; le code source a été consulté directement.

### Changements matériels appliqués

Les huit remplacements et le nouveau reset fournis sont intégrés sous YGR019A. CDIRQL/CDIRQU et CDMSKL/CDMSKU remplacent les champs confondus antérieurs ; HIRQMASK reste indépendant du masque CD. Les écritures de CDIRQU acquittent par ET. Les écritures locales appliquent les masques fournis (TRCTL 000F, CDIRQL/CDMSKL 0003, CDMSKU 0070, REG0C 0003, REG18 003F, REG1A 00D7, REG1C 00FF). REG0E est stocké sur seize bits, REG0C et HIRQ deviennent lisibles. HIRQ assert est borné à 3FFF. Les écritures CR4 et lectures RR4 positionnent respectivement les deux bits du statut bas. Les accès Host 32 bits conservent leur sémantique RML, y compris les miroirs et l’ordre FIFO.

CdIrq borne les événements à 0070 et teste seulement le masque CD haut. CompleteCdSector publie l’événement 0010. Le transfert accéléré conserve son corps : une seule ligne remplace CdIrq(0x10) par CompleteCdSector, sans nouvelle copie, FIFO, découpe de span ni moteur DMA. Le global Reset efface tous les registres et les mots FIFO, puis remet ses pointeurs à zéro ; le reset TRCTL continue de ne pas effacer le contenu FIFO. SaturnCdDrive.Reset appelle ce reset global avant de réinitialiser son état et sa communication. Le raccordement global Saturn existant reste inchangé.

Les tests antérieurs sont corrigés uniquement pour les comportements remplacés, avec Ymir comme oracle : statut mailbox 0003, masque CD indépendant du masque Host et REG0C limité à 0003. Les nouveaux tests couvrent les masques, la stabilité des lectures, les événements commande/réponse, l’acquittement sélectif et le nouvel événement après acquittement, les événements CD masqués/autorisés, les deux resets et la remise à zéro complète sans interruption supplémentaire.

### Validation finale

| Validation | Debug | Release |
| --- | ---: | ---: |
| Compilation Chips et SegaEmu | Réussie | Réussie |
| Tests intrinsèques YGR (2 précédents + 18 nouveaux cas) | 20/20 | 20/20 |
| Transferts/raccordements Saturn (28 précédents + 2 nouveaux) | 30/30 | 30/30 |

Les deux nouveaux cas Saturn vérifient le reset du circuit depuis le lecteur et l’ordre DMA0 terminé → FAD avancé → read-ahead → interruption CD, avec comparaison complète des 2 436 octets transférés, sous-canaux compris. Un test intrinsèque confirme l’absence d’allocation pendant 10 000 notifications CD. Aucun nouveau projet de tests ; aucune dépendance externe ni fichier créé par ces cas permanents. Les compilations ne signalent que les quatre NU1900 déjà décrits, sans avertissement de code nouveau.

### Transfert complet avant/après

Réutilisation du banc CD conservé : même fixture compilée et figée dans Baseline/*/Ygr019a.Cd.Transfer.Tests.dll pour les deux versions, mêmes secteurs synthétiques de 2 448 octets et mêmes 1 218 mots transférés (2 436 octets hors synchronisation). La fixture actuelle des nouveaux tests n’est pas utilisée pour la comparaison temporelle, afin de ne pas introduire ses nouveaux callbacks dans une seule version. Réinitialisation FAD incluse des deux côtés, oracle complet des octets hors mesure, ressources libérées dans finally. A/B/B/A, dix-huit échantillons par version issus de deux processus. Aucun build, test ou autre benchmark simultané.

| Transfert | Debug avant → après, ns | Écart | Release avant → après, ns | Écart |
| --- | ---: | ---: | ---: | ---: |
| CompleteSector | 321.038 → 333.795 | +3.97 % | 173.442 → 167.015 | -3.71 % |
| CompleteSectorWrapped | 358.910 → 347.885 | -3.07 % | 162.468 → 163.077 | +0.38 % |

Les références initiales en passage simple (323,355/164,315 ns, ou 352,820/160,420 ns avec bouclage) restent conservées. Les références avant du tableau alterné sont rejouées depuis ces mêmes DLL, sans reconstruction. Les écarts mesurés sont présentés sans attribuer un gain aux corrections matérielles. Allocation : zéro octet par secteur pour les quatre charges avant/après. Le surcoût Debug mesuré reste visible.

### Registres et raccordements, version finale

Avant = bbeb9b3cb sans nouveaux attributs ; après = corrections matérielles et seul attribut HostReadWord conservé. Cette comparaison ne sert pas à attribuer un effet à l’inlining seul, déjà mesuré séparément ci-dessus. Même banc, charge, protocole et oracle FIFO. Toutes les lignes sont à zéro octet/opération.

| Opération | Debug avant → après, ns | Écart | Release avant → après, ns | Écart |
| --- | ---: | ---: | ---: | ---: |
| FifoWrite | 3.048 → 3.958 | +29.83 % | 1.735 → 1.798 | +3.64 % |
| FifoRead | 3.669 → 4.584 | +24.94 % | 1.691 → 1.672 | -1.10 % |
| RegisterRead | 4.455 → 4.638 | +4.09 % | 3.514 → 3.564 | +1.41 % |
| RegisterWrite | 3.327 → 3.096 | -6.93 % | 3.257 → 3.200 | -1.76 % |
| HostReadLong | 3.758 → 3.850 | +2.45 % | 3.306 → 3.331 | +0.75 % |
| HostWriteLong | 3.148 → 3.230 | +2.61 % | 2.380 → 2.495 | +4.84 % |
| SaturnHostReadLong | 7.933 → 5.979 | -24.62 % | 3.748 → 3.738 | -0.25 % |
| SaturnHostWriteLong | 5.354 → 4.876 | -8.94 % | 2.205 → 2.256 | +2.32 % |
| LocalRegisterRead | 3.884 → 3.881 | -0.07 % | 3.272 → 2.872 | -12.25 % |
| LocalRegisterWrite | 3.181 → 3.065 | -3.65 % | 2.835 → 2.602 | -8.20 % |
| SaturnHostRegisterRead | 5.926 → 6.397 | +7.94 % | 4.219 → 3.505 | -16.93 % |
| SaturnHostRegisterWrite | 5.856 → 5.219 | -10.88 % | 3.483 → 3.856 | +10.71 % |
| SaturnLocalRegisterRead | 6.307 → 5.916 | -6.19 % | 3.677 → 3.488 | -5.13 % |
| SaturnLocalRegisterWrite | 5.493 → 5.549 | +1.01 % | 3.106 → 3.209 | +3.31 % |
| SaturnWaitInactive | 5.865 → 5.896 | +0.53 % | 3.216 → 3.432 | +6.71 % |
| DreqInactive | 3.723 → 3.784 | +1.66 % | 3.043 → 2.845 | -6.49 % |
| WaitInactive | 4.176 → 3.723 | -10.83 % | 3.073 → 3.109 | +1.18 % |
| DreqActiveEmpty | 4.260 → 3.858 | -9.44 % | 2.815 → 2.809 | -0.24 % |
| WaitActiveEmpty | 5.462 → 4.938 | -9.60 % | 2.899 → 3.083 | +6.37 % |
| DreqActiveReady | 4.390 → 3.770 | -14.12 % | 2.615 → 2.629 | +0.52 % |
| WaitActiveReadyLong | 5.300 → 4.843 | -8.62 % | 3.197 → 3.496 | +9.35 % |

Statistiques détaillées des transferts et des cinq raccordements principaux (minimum / moyenne / médiane / maximum, ns) :

| Charge / build / version | Statistiques |
| --- | ---: |
| CompleteSector / Debug / Before | 309.100 / 345.660 / 321.038 / 501.550 |
| CompleteSector / Debug / After | 309.520 / 370.048 / 333.795 / 586.505 |
| CompleteSectorWrapped / Debug / Before | 329.515 / 379.084 / 358.910 / 568.160 |
| CompleteSectorWrapped / Debug / After | 324.110 / 347.497 / 347.885 / 379.955 |
| CompleteSector / Release / Before | 159.290 / 180.451 / 173.442 / 225.105 |
| CompleteSector / Release / After | 161.145 / 175.898 / 167.015 / 228.430 |
| CompleteSectorWrapped / Release / Before | 158.880 / 164.615 / 162.468 / 175.610 |
| CompleteSectorWrapped / Release / After | 158.330 / 164.865 / 163.077 / 181.960 |
| SaturnHostRegisterRead / Debug / Before | 5.704 / 6.072 / 5.926 / 7.453 |
| SaturnHostRegisterRead / Debug / After | 6.112 / 6.553 / 6.397 / 8.841 |
| SaturnHostRegisterWrite / Debug / Before | 5.033 / 5.713 / 5.856 / 6.167 |
| SaturnHostRegisterWrite / Debug / After | 4.982 / 5.300 / 5.219 / 6.014 |
| SaturnLocalRegisterRead / Debug / Before | 5.531 / 6.281 / 6.307 / 7.394 |
| SaturnLocalRegisterRead / Debug / After | 5.302 / 5.933 / 5.916 / 6.748 |
| SaturnLocalRegisterWrite / Debug / Before | 5.115 / 5.674 / 5.493 / 6.731 |
| SaturnLocalRegisterWrite / Debug / After | 4.819 / 5.546 / 5.549 / 6.736 |
| SaturnWaitInactive / Debug / Before | 5.715 / 5.983 / 5.865 / 6.476 |
| SaturnWaitInactive / Debug / After | 5.648 / 6.036 / 5.896 / 6.975 |
| SaturnHostRegisterRead / Release / Before | 3.885 / 4.847 / 4.219 / 7.268 |
| SaturnHostRegisterRead / Release / After | 3.456 / 3.581 / 3.505 / 4.054 |
| SaturnHostRegisterWrite / Release / Before | 3.234 / 3.827 / 3.483 / 6.461 |
| SaturnHostRegisterWrite / Release / After | 3.668 / 3.935 / 3.856 / 4.669 |
| SaturnLocalRegisterRead / Release / Before | 3.476 / 3.748 / 3.677 / 4.424 |
| SaturnLocalRegisterRead / Release / After | 3.237 / 3.648 / 3.488 / 5.987 |
| SaturnLocalRegisterWrite / Release / Before | 3.021 / 3.218 / 3.106 / 3.647 |
| SaturnLocalRegisterWrite / Release / After | 2.588 / 3.426 / 3.209 / 4.946 |
| SaturnWaitInactive / Release / Before | 3.029 / 3.284 / 3.216 / 3.678 |
| SaturnWaitInactive / Release / After | 3.235 / 3.760 / 3.432 / 5.096 |

### Conservation et limites

Racine inchangée : artifacts/Tests_Chips/Controllers/Hitachi/YGR/YGR019A. Les références originales, les DLL avant l’inlining et les DLL CD figées restent dans Baseline/Debug et Baseline/Release. Current/Debug et Current/Release contiennent désormais les DLL Chips/SegaEmu finales ; les versions intermédiaires Selected/Inlining restent identifiées pour la revue des mesures. Les deux projets de banc et leurs sources restent dans Benchmarks. Les passages et statistiques sont conservés dans Results ; ils ont une utilité identifiée pour reproduire les comparaisons A/B/B/A. Aucun artifact ajouté à Git.

Les fichiers JSON Ygr019a.Inlining.*, Ygr019a.Selected.*, Ygr019a.Registers.* et Ygr019a.Registers.Cd.Transfer.* identifient les étapes ; le suffixe Selected désigne l’essai intermédiaire à deux attributs, pas le code final à un attribut. Les empreintes SHA-256 de chaque DLL mesurée sont incluses dans les JSON. Les synthèses numériques sont conservées dans Ygr019a.Audit.Comparison.json et ce document, qui ne dépend pas des journaux bruts.

Le lot ne corrige ni DREQ, ni l’interruption externe hôte, ni les transactions locales 8/32 bits. Aucun sous-code individuel, CRC/EDC supplémentaire, contexte de sauvegarde ou modèle YGR022 n’est ajouté. Le SH7034 et MediaEngine restent inchangés. Aucun benchmark de jeu ou FPS Saturn n’est lancé. La validation fonctionnelle des cas exécutés réussit ; elle ne constitue ni une preuve sur matériel réel ni une disparition des surcoûts des raccordements Debug. Aucun autre inlining, aucune option de compilation forcée et aucune complexification supplémentaire pour les écarts subnanoseconde.

## Lots 4 et 5 — DREQ, ligne hôte, TE et resets

Les sections précédentes décrivent des étapes historiques. Le code courant ajoute les corrections ci-dessous, sans changer SCU, SH7034, MediaEngine ni la capacité FIFO de 4 096 mots. Base Git inchangée : `bbeb9b3cbea9e84c8f09230a740f74e385b7ee43`, puis worktree des lots 3, 4 et 5 exécutés successivement. Aucune sauvegarde Saturn partielle ni couche de compatibilité de constructeur créée.

### Lot 4 et complément SCU

DreqAsserted vérifie maintenant TE puis la condition propre à DIR : Local→Host autorisé si la FIFO n’est pas pleine ; Host→Local autorisé si elle n’est pas vide. La pleine FIFO Host→Local retourne donc true au lieu de false. L’oracle du test existant est corrigé selon la table matérielle fournie et Ymir UpdateFIFODREQ, sans toucher les autres attentes FIFO.

Le premier callback hôte de type Action a été écarté avant application ; le contrat final est Action<bool>. UpdateHostInterrupt publie directement le niveau HIRQ & HIRQMASK, actif ou inactif, après écriture HIRQ Local, acquittement HIRQ Host, écriture HIRQMASK Host Word/Long, et reset global. Aucun niveau doublonné n’est stocké dans YGR. Tous les constructeurs de production et de tests sont adaptés au troisième callback obligatoire. Les snapshots antérieurs sont pris en charge seulement par le banc de comparaison ; aucun ancien constructeur n’est réintroduit en production.

Saturn.Machine raccorde le YGR directement à Scu.SetCdInterruptLine, déjà disponible avant la construction du circuit. La connexion d’interruption de SaturnCdBlock conserve ce callback en HLE et devient une fonction vide en LLE, pour empêcher les registres HLE de piloter la ligne LLE. Les mécanismes de mémorisation, interdiction et acquittement existants du SCU sont réutilisés ; aucun second gestionnaire ni modification SCU.

La validation intrinsèque couvre les niveaux false/true après masquage, démasquage, acquittement partiel/complet et reset, les écritures de masque 16/32 bits, l’indépendance des événements CD et l’absence d’allocation de publication. Le nouveau cas d’intégration raccorde YGR à un vrai Scu et vérifie IST/AIACK : émission, désactivation, acquittement, nouvel événement, puis absence de réactivation après reset YGR. Les appels mémoire et la livraison CPU du bus SCU sont neutres dans ce test : il vérifie le contrôleur, pas un programme invité.

Au terme du lot 4 : compilations Chips/SegaEmu réussies, 24/24 tests YGR et 31/31 Saturn en Debug et Release. Mesure A/B/B/A sans campagne simultanée, neuf échantillons par processus de un million d’appels, même banc et même récepteur hôte vide ; le temps du traitement SCU/CPU n’est pas inclus dans le microbanc. Seule la nouvelle publication du niveau est incluse. Toutes les opérations restent à zéro octet/appel.

| Opération | Debug avant → après, ns | Écart | Release avant → après, ns | Écart |
| --- | ---: | ---: | ---: | ---: |
| HirqAcknowledgePartial | 3.351 → 6.298 | +87.96 % | 3.440 → 3.669 | +6.67 % |
| HirqMaskPending | 3.167 → 6.383 | +101.52 % | 2.463 → 3.233 | +31.25 % |
| HirqMaskInactive | 3.256 → 6.412 | +96.97 % | 2.896 → 3.386 | +16.92 % |
| HirqSetPending | 3.031 → 6.139 | +102.51 % | 2.842 → 2.817 | -0.90 % |
| DreqInactive | 3.129 → 3.087 | -1.33 % | 3.474 → 2.653 | -23.63 % |
| DreqActiveEmpty | 3.775 → 3.571 | -5.40 % | 4.274 → 2.739 | -35.91 % |
| DreqActiveReady | 3.642 → 3.640 | -0.05 % | 3.796 → 2.729 | -28.10 % |
| DreqHostToLocalFull | 3.369 → 3.824 | +13.50 % | 3.456 → 2.595 | -24.91 % |
| DreqLocalToHostFull | 3.324 → 3.621 | +8.95 % | 2.887 → 2.653 | -8.08 % |

Le surcoût des écritures HIRQ/HIRQMASK n’est pas masqué : ces écritures transmettent maintenant aussi les niveaux actifs/inactifs au récepteur, contrairement à la référence avant. Aucun filtrage par un second état mémorisé n’est introduit pour supprimer ces publications requises. Le microbanc confirme explicitement que le résultat pleine FIFO Host→Local passe de false à true. Les variations DREQ sont celles du prédicat logiciel corrigé, pas une accélération démontrée de la machine complète.

### Lot 5 — opérations Local et reset de l’assemblage

ReadFifo/WriteFifo restent génériques et les opérations Host restent inchangées. ReadLocalFifo active TE seulement pour DIR=1/TE=0 à la lecture du dernier mot. WriteLocalFifo écrit le mot puis désactive TE pour DIR=1/TE=1. Les registres Local seuls appellent ces opérations. Les deux helpers et leurs attributs AggressiveInlining sont ceux fournis pour la correction matérielle ; aucun changement d’options JIT/Debug.

SaturnMachine conserve le circuit dans _ygr. ResetScu réinitialise le SCU puis republie la ligne depuis YGR en LLE ou depuis SaturnCdBlock en HLE. ResetNoLoad réinitialise le YGR avant le bloc CD et le SCU : l’ordre évite de republier d’anciens HIRQ pendant le reset global. SaturnCdDrive.Reset revient à son propre état de lecteur et de communication ; il ne réinitialise plus le circuit voisin. Le test antérieur de reset du lecteur est adapté à cette responsabilité explicitement corrigée, avec vérification que commandes, REG18 et FIFO restent conservés.

Les nouveaux tests intrinsèques vérifient le dernier mot, l’absence d’effet TE sur un accès Host, l’écriture Local avec DIR=1/TE=1, la conservation de TE en DIR=0, et la republication du niveau courant. Les tests de reset SCU exécutent la vraie méthode privée ResetScu sur une vue de câblage non démarrée qui emprunte un Scu et un bloc CD réellement construits : ni CPU, ni BIOS, ni vidéo, ni thread d’émulation créé par cette vue. Ils opposent volontairement les demandes HLE et YGR pour vérifier la source sélectionnée, testent la republication après reset indépendant et la séquence reset YGR puis reset SCU. Les composants propriétaires sont libérés dans finally. L’ordre complet ResetNoLoad est contrôlé dans le diff ; aucun démarrage ni reset global d’une Saturn exécutant un jeu n’est revendiqué.

Un premier nouveau test de séquence omettait le Reset initial du SCU avant de produire une demande et lisait donc un IST déjà délivré. Sa préparation est corrigée pour reproduire l’initialisation réelle du SCU, sans modifier la valeur attendue ni le code de production. Il passe après cette correction.

| Validation finale | Debug | Release |
| --- | ---: | ---: |
| Compilation Chips/SegaEmu | Réussie | Réussie |
| Tests intrinsèques YGR | 30/30 | 30/30 |
| Transferts/raccordements Saturn | 34/34 | 34/34 |

Les compilations ne signalent que les NU1900 déjà connus. Aucun avertissement de code nouveau, aucune assertion désactivée. Les accès SH7034 Read32/Write32 ont été relus et transmettent directement la transaction au bus externe : leur éventuel découpage selon le BSC reste au futur audit SH7034. Les quatre accès YGR Local 8/32 bits restent inchangés. Aucun contexte de sauvegarde YGR n’est inventé ; registres, FIFO et compteurs devront être traités par le futur chantier de sauvegarde commun, sans sérialiser callbacks ou niveau recalculable.

### Coût des opérations FIFO Local

Même banc conservé, mêmes DLL avant/après identifiées, .NET 10.0.16, tiering désactivé et A/B/B/A. Neuf échantillons de cent lots de 4 096 mots, un échantillon de chauffe, préparation FIFO/TRCTL hors chronométrage. Mesures via les vrais LocalReadWord/LocalWriteWord à l’offset zéro. En DIR=1, la transition TE survient au dernier mot de lecture ou au premier mot écrit du lot ; en DIR=0, TE reste inchangé. Le coût affiché est par mot et inclut le délégué, le dispatch de registre, le helper Local et la boucle ; ce n’est pas le seul coût de la transition TE. Aucun build ni test simultané.

| Opération | Debug avant → après, ns | Écart | Release avant → après, ns | Écart |
| --- | ---: | ---: | ---: | ---: |
| LocalFifoReadLocalToHost | 7.650 → 11.961 | +56.35 % | 2.387 → 2.417 | +1.26 % |
| LocalFifoReadHostToLocal | 6.224 → 11.441 | +83.82 % | 2.437 → 2.543 | +4.36 % |
| LocalFifoWriteLocalToHost | 5.521 → 7.754 | +40.45 % | 1.978 → 2.426 | +22.65 % |
| LocalFifoWriteHostToLocal | 5.460 → 7.515 | +37.64 % | 2.108 → 3.025 | +43.49 % |

Allocation : zéro octet/opération pour toutes les charges. Le surcoût des helpers Local reste significatif en proportion ; aucune neutralité de performances ni bénéfice des deux nouveaux attributs n’est annoncé. Une décision utilisateur a été demandée avant d’ajuster le découpage fourni pour chercher à réduire ces appels. Les corrections TE fonctionnelles sont conservées en attendant.

Statistiques détaillées (minimum / moyenne / médiane / maximum, ns) :

| Lot / opération / build / version | Statistiques |
| --- | ---: |
| 4 / HirqAcknowledgePartial / Debug / Before | 3.080 / 3.464 / 3.351 / 4.196 |
| 4 / HirqAcknowledgePartial / Debug / After | 5.864 / 6.324 / 6.298 / 7.032 |
| 4 / HirqMaskPending / Debug / Before | 3.026 / 3.352 / 3.167 / 4.508 |
| 4 / HirqMaskPending / Debug / After | 6.117 / 6.678 / 6.383 / 9.198 |
| 4 / HirqMaskInactive / Debug / Before | 3.022 / 3.336 / 3.256 / 3.926 |
| 4 / HirqMaskInactive / Debug / After | 5.801 / 6.607 / 6.412 / 10.268 |
| 4 / HirqSetPending / Debug / Before | 2.804 / 3.112 / 3.031 / 3.885 |
| 4 / HirqSetPending / Debug / After | 5.784 / 6.231 / 6.139 / 7.538 |
| 4 / DreqInactive / Debug / Before | 3.022 / 3.511 / 3.129 / 5.701 |
| 4 / DreqInactive / Debug / After | 3.022 / 3.254 / 3.087 / 3.770 |
| 4 / DreqActiveEmpty / Debug / Before | 3.501 / 4.098 / 3.775 / 5.956 |
| 4 / DreqActiveEmpty / Debug / After | 3.471 / 3.646 / 3.571 / 4.382 |
| 4 / DreqActiveReady / Debug / Before | 3.501 / 3.869 / 3.642 / 5.184 |
| 4 / DreqActiveReady / Debug / After | 3.479 / 3.849 / 3.640 / 5.215 |
| 4 / DreqHostToLocalFull / Debug / Before | 3.239 / 3.393 / 3.369 / 3.690 |
| 4 / DreqHostToLocalFull / Debug / After | 3.672 / 3.930 / 3.824 / 5.203 |
| 4 / DreqLocalToHostFull / Debug / Before | 3.241 / 3.383 / 3.324 / 3.679 |
| 4 / DreqLocalToHostFull / Debug / After | 3.474 / 3.697 / 3.621 / 4.048 |
| 4 / HirqAcknowledgePartial / Release / Before | 2.804 / 3.975 / 3.440 / 6.087 |
| 4 / HirqAcknowledgePartial / Release / After | 2.810 / 3.911 / 3.669 / 5.533 |
| 4 / HirqMaskPending / Release / Before | 2.373 / 2.593 / 2.463 / 3.246 |
| 4 / HirqMaskPending / Release / After | 3.022 / 3.528 / 3.233 / 5.523 |
| 4 / HirqMaskInactive / Release / Before | 2.374 / 3.007 / 2.896 / 4.325 |
| 4 / HirqMaskInactive / Release / After | 3.019 / 3.930 / 3.386 / 6.232 |
| 4 / HirqSetPending / Release / Before | 2.592 / 3.066 / 2.842 / 4.450 |
| 4 / HirqSetPending / Release / After | 2.593 / 2.858 / 2.817 / 3.288 |
| 4 / DreqInactive / Release / Before | 2.804 / 3.490 / 3.474 / 4.282 |
| 4 / DreqInactive / Release / After | 2.588 / 2.731 / 2.653 / 3.265 |
| 4 / DreqActiveEmpty / Release / Before | 2.832 / 4.145 / 4.274 / 4.722 |
| 4 / DreqActiveEmpty / Release / After | 2.589 / 2.944 / 2.739 / 4.344 |
| 4 / DreqActiveReady / Release / Before | 2.589 / 3.817 / 3.796 / 5.364 |
| 4 / DreqActiveReady / Release / After | 2.588 / 2.893 / 2.729 / 3.641 |
| 4 / DreqHostToLocalFull / Release / Before | 2.804 / 3.578 / 3.456 / 4.718 |
| 4 / DreqHostToLocalFull / Release / After | 2.373 / 2.579 / 2.595 / 2.954 |
| 4 / DreqLocalToHostFull / Release / Before | 2.804 / 2.988 / 2.887 / 3.463 |
| 4 / DreqLocalToHostFull / Release / After | 2.588 / 2.858 / 2.653 / 4.451 |
| 5 / LocalFifoReadLocalToHost / Debug / Before | 7.299 / 7.777 / 7.650 / 8.802 |
| 5 / LocalFifoReadLocalToHost / Debug / After | 11.348 / 13.292 / 11.961 / 20.263 |
| 5 / LocalFifoReadHostToLocal / Debug / Before | 5.995 / 6.451 / 6.224 / 8.876 |
| 5 / LocalFifoReadHostToLocal / Debug / After | 11.117 / 12.135 / 11.441 / 19.011 |
| 5 / LocalFifoWriteLocalToHost / Debug / Before | 5.192 / 5.693 / 5.521 / 6.689 |
| 5 / LocalFifoWriteLocalToHost / Debug / After | 7.289 / 8.439 / 7.754 / 12.563 |
| 5 / LocalFifoWriteHostToLocal / Debug / Before | 5.199 / 5.799 / 5.460 / 7.037 |
| 5 / LocalFifoWriteHostToLocal / Debug / After | 7.236 / 7.706 / 7.515 / 9.354 |
| 5 / LocalFifoReadLocalToHost / Release / Before | 2.373 / 2.491 / 2.387 / 3.172 |
| 5 / LocalFifoReadLocalToHost / Release / After | 2.371 / 2.551 / 2.417 / 3.623 |
| 5 / LocalFifoReadHostToLocal / Release / Before | 2.372 / 2.558 / 2.437 / 3.053 |
| 5 / LocalFifoReadHostToLocal / Release / After | 2.379 / 2.677 / 2.543 / 3.105 |
| 5 / LocalFifoWriteLocalToHost / Release / Before | 1.942 / 2.001 / 1.978 / 2.258 |
| 5 / LocalFifoWriteLocalToHost / Release / After | 2.381 / 2.645 / 2.426 / 3.742 |
| 5 / LocalFifoWriteHostToLocal / Release / Before | 1.943 / 2.273 / 2.108 / 3.032 |
| 5 / LocalFifoWriteHostToLocal / Release / After | 2.384 / 2.889 / 3.025 / 3.795 |

### Références réutilisables

Les snapshots avant lot 4 sont Baseline/{Debug,Release}/Ygr019a.Dreq.Chips.dll ; les snapshots après lot 4 restent Current/*/Ygr019a.Dreq.Chips.dll. Avant/après TE : Baseline/*/Ygr019a.TransferControl.Chips.dll et Current/*/Ygr019a.TransferControl.Chips.dll. Les DLL ordinaires de Current contiennent la dernière version finale et la DLL des tests correspondante. Ces différences sont nécessaires à la reproduction des comportements avant/après et identifiées par SHA-256 dans les JSON.

Les résultats sont Ygr019a.Dreq.* et Ygr019a.LocalFifo.* dans Results, avec synthèse Ygr019a.Dma.Interrupt.Comparison.json. Le banc réutilisable accepte désormais un filtre facultatif après le chemin SegaEmu : Dreq,Hirq ou LocalFifo, pour ne pas rejouer toutes les charges sans changement. Il résout hors chronométrage les constructeurs des snapshots anciens à deux callbacks ou nouveaux à trois callbacks ; aucune compatibilité en production.

Le banc CD existant reste disponible. Depuis le troisième callback obligatoire, utiliser une DLL de fixture compatible avec le binaire mesuré : Baseline/*/Ygr019a.Cd.Transfer.Tests.dll avec la référence CD ancienne, Current/*/RetroMediaLab.LocalEmulationTests.dll avec les DLL courantes. Les deux versions gardent leurs propres constructeurs ; aucun overload artificiel n’est ajouté pour le banc. Aucun benchmark CD supplémentaire ni campagne de jeux n’est lancé dans ces lots 4/5.


## Optimisation ciblée du FIFO Local — intégration directe

Les transitions TE sont intégrées directement dans les cases LocalFifo de LocalReadWord et LocalWriteWord. Les fichiers Ygr019a.Fifo.Local.Read.cs et Ygr019a.Fifo.Local.Write.cs sont supprimés. Les autres optimisations restent inchangées. Ce bilan remplace la décision en attente sur le surcoût des helpers du lot 5, sans effacer les mesures historiques.

Protocole : A/B/B/A, snapshot avec helpers contre binaire final sans helpers ; même hôte, .NET 10.0.16, TieredCompilation=0, banc existant compilé en Release et DLL Chips Debug puis Release. Quatre chemins FIFO Local uniquement. Par passage : chauffe puis neuf échantillons de 409 600 opérations, préparation hors chronométrage. Médianes des 18 échantillons par version en ns/op.

| Configuration | Opération | Helpers (ns) | Direct (ns) | Écart |
|---|---|---:|---:|---:|
| Debug | LocalFifoReadLocalToHost | 11.314 | 8.774 | -22.44 % |
| Debug | LocalFifoReadHostToLocal | 11.175 | 8.767 | -21.55 % |
| Debug | LocalFifoWriteLocalToHost | 10.357 | 5.656 | -45.39 % |
| Debug | LocalFifoWriteHostToLocal | 8.016 | 7.186 | -10.35 % |
| Release | LocalFifoReadLocalToHost | 4.440 | 2.637 | -40.61 % |
| Release | LocalFifoReadHostToLocal | 2.625 | 2.606 | -0.69 % |
| Release | LocalFifoWriteLocalToHost | 2.198 | 2.191 | -0.34 % |
| Release | LocalFifoWriteHostToLocal | 2.190 | 2.825 | +29.03 % |

Toutes les mesures sont à 0 octet/opération. Les faibles écarts ne constituent pas un gain démontré. Cette comparaison mesure le retrait des helpers, sans retirer les transitions TE : elle ne prétend pas retrouver partout les coûts historiques antérieurs à la correction matérielle.

Compilations Chips Debug et Release réussies ; 8/8 tests FIFO dans chaque configuration. Transitions TE au dernier mot lu et au premier mot écrit, sens opposé et indépendance du port Host préservés. Aucune campagne machine ni autre optimisation. Avertissement NU1900 de consultation NuGet toujours présent.

Références : Baseline/{Debug,Release}/Ygr019a.LocalFifo.Helpers.Chips.dll et Current/{Debug,Release}/Ygr019a.LocalFifo.Direct.Chips.dll. Les DLL ordinaires Current sont actualisées. Results/Ygr019a.LocalFifo.Direct.Comparison.json conserve SHA-256, minimum, moyenne, médiane, maximum et allocations ; les huit JSON de passages sont disponibles pour reproduction.


### Contre-mesure et limite de validation

Un second A/B/B/A du même binaire final donne les résultats suivants, avec le même protocole et toujours 0 octet/opération :

| Configuration | Opération | Helpers (ns) | Direct (ns) | Écart |
|---|---|---:|---:|---:|
| Debug | LocalFifoReadLocalToHost | 11.356 | 10.383 | -8.57 % |
| Debug | LocalFifoReadHostToLocal | 11.428 | 9.129 | -20.11 % |
| Debug | LocalFifoWriteLocalToHost | 7.477 | 6.136 | -17.94 % |
| Debug | LocalFifoWriteHostToLocal | 7.380 | 6.113 | -17.17 % |
| Release | LocalFifoReadLocalToHost | 2.637 | 2.633 | -0.16 % |
| Release | LocalFifoReadHostToLocal | 2.633 | 3.146 | +19.50 % |
| Release | LocalFifoWriteLocalToHost | 2.171 | 2.770 | +27.59 % |
| Release | LocalFifoWriteHostToLocal | 2.163 | 3.081 | +42.40 % |

Le bénéfice Debug est retrouvé, mais les écarts Release ne sont pas stables. Le premier essai avant suppression des méthodes inutilisées donnait environ -18 % pour WriteHostToLocal ; les deux mesures du binaire final donnent au contraire +29 % puis +42 %. Les autres chemins Release varient également. Il serait incorrect de conclure à une optimisation validée en Release ou à une neutralité démontrée. La modification directe demandée est appliquée et les tests fonctionnels passent, mais la validation de performance Release reste ouverte. Aucune autre optimisation ni changement matériel introduit pour compenser. Les résultats Check et leur synthèse restent disponibles pour diagnostic ciblé.


## Diagnostic JIT Release de LocalWriteWord

Examen effectué sans modification de production ni recompilation, à partir des snapshots helpers et direct conservés. Banc existant, filtre LocalFifo, .NET 10.0.16 Windows x64, DOTNET_TieredCompilation=0, DOTNET_JitDisasm sur LocalWriteWord/WriteLocalFifo/WriteFifo. Les relevés indiquent FullOpts, sans PGO. Les temps de ces passages instrumentés ne sont pas utilisés comme nouvelles mesures de performance.

Les corps natifs de LocalWriteWord sont identiques après retrait des commentaires JIT : mêmes instructions, labels, offsets et table de saut, 375 octets chacun. Le compteur des inlinees passe de deux à un hors single-block, mais aucun appel au helper Local ni à WriteFifo ne subsiste sur le chemin FIFO. La suppression du helper ne change donc pas les instructions de cette méthode dans cette configuration Release.

Le switch utilise une table de saut. Le chemin FIFO conserve la garde de saturation, le contrôle des bornes du tableau, le stockage du mot, le bouclage par AND 0xFFF et les mises à jour des compteurs. Le bloc TRCTL est :

```asm
movzx rax, word ptr [rcx+0x34]
mov edx, eax
not edx
and edx, 5
jne SHORT G_M000_IG23
and eax, 0xFFFB
mov word ptr [rcx+0x34], ax
```

La branche évite le stockage lorsque DIR et TE ne sont pas simultanément actifs, notamment lorsque TE vaut déjà zéro. Dans le banc Host→Local, TE est remis à 1 avant chaque lot de 4096 écritures ; le stockage de remise à zéro ne se produit donc qu'au premier mot du lot. Le test de TRCTL reste exécuté à chaque écriture. Ce constat décrit le code généré, sans attribuer un coût en ns à chaque instruction.

Conclusion : la différence des temps helpers/direct ne peut pas être imputée à un appel résiduel dans LocalWriteWord pour ces relevés. La disposition des adresses natives, le code appelant et les conditions de mesure ne sont pas contrôlés par cette comparaison textuelle ; leur influence reste une hypothèse. La cause des variations Release reste non démontrée. Aucune simplification supplémentaire appliquée, aucune validation globale de performance annoncée.

Relevés réutilisables : Profiling/JIT/Ygr019a.LocalWriteWord.{Baseline,Current}.Release.asm dans le dossier du composant. Identités SHA-256 des DLL examinées :

- Baseline : `604514600a5224e0f0aedf5a3f27747f41b9ba1a92b234df45bb1bf6cb907eca`
- Current : `cd3a12aacd13d731c09d91f28d31277c3b9e5acdae7264dfbb6ab7beab3c8d89`


## Lot 6 — Contexte autonome

Base : commit 9fffd7e4a42ac289c0dfb5c0288beeb866ec034f, changements de contexte non committés lors de cette validation. Ajout des trois fichiers Constants/Ygr019a.Context.Constants.cs et Services/State/Ygr019a.Context.{Capture,Restore}.cs suivant les conventions BinaryWriter/BinaryReader et ChipException du composant. Aucun champ déplacé, aucun chemin FIFO modifié, aucun fichier SegaEmu modifié.

Format little-endian version 1 : 4 octets de version, 42 octets pour les 21 registres, 12 octets pour les deux pointeurs et le compteur, 8192 octets pour la totalité de la FIFO, soit exactement 8250 octets. Les données résiduelles sont conservées même après reset FIFO. HIRQMASK garde ses 16 bits. Les pointeurs et le compteur sont validés indépendamment, sans relation arithmétique ajoutée. Les callbacks et les signaux calculables ne sont pas sérialisés.

La restauration valide les valeurs puis lit le tampon complet sur la pile avant toute publication dans les champs. Une version ou des bits invalides produisent ChipException(InvalidContext) ; un flux tronqué produit EndOfStreamException. Ces échecs de lecture ne modifient pas le composant. Aucun callback pendant la restauration. Le niveau hôte ne sera resynchronisé que dans le cadre du futur assemblage global approprié, sans interruption artificielle ; aucun système de sauvegarde Saturn créé ici.

### Validation fonctionnelle

Compilation Chips et nouveaux tests en Debug et Release : 36/36 cas dans chaque configuration. Taille/version, disposition indépendante des 21 registres et identité binaire après restauration ; TRCTL DIR/TE/RES ; FIFO partielle, pleine, saturation, bouclage, résidus à vide et pointeur indépendant ; DREQ recalculé ; HIRQ actif sans callback ; version, registres et compteurs invalides ; troncatures dans les en-têtes et les données, avec cible préalablement remplie et inchangée après rejet.

Deux préparations de tests ont été corrigées pour activer DIR avant les écritures Host, conformément au comportement existant ; les attentes et le code de production ne sont pas ajustés pour contourner ces échecs. Le test des miroirs de boîte aux lettres utilise les adresses des quatre registres distincts. Avertissement de compilation NU1900 inchangé : service de vulnérabilités NuGet inaccessible. Pas de nouvelle campagne FIFO ou FPS.

### Mesures intrinsèques

Banc existant Ygr019a.Benchmark, filtre Context ajouté, exécutable de mesure Release et DLL Chips Debug puis Release ; Windows x64, .NET 10.0.16, TieredCompilation=0. FIFO remplie de 4096 mots. MemoryStream préalloué à 8250 octets, BinaryReader et BinaryWriter et delegates créés hors mesure ; repositionnement du flux inclus. Une chauffe de 10000 opérations puis neuf échantillons de 10000 opérations par fonction. Les objets de flux sont libérés par using. Allocation courante mesurée avec GC.GetAllocatedBytesForCurrentThread. Pas de référence avant pour ces deux nouvelles méthodes, aucun gain revendiqué. La branche big-endian n'a pas été exécutée sur cet hôte little-endian.

Valeurs en ns/op ; allocations en octets/op :

| Configuration | Opération | Min | Moyenne | Médiane | Max | Allocation |
|---|---|---:|---:|---:|---:|---:|
| Debug | Capture | 241.20 | 257.69 | 243.27 | 317.54 | 0 |
| Debug | Restore | 420.76 | 486.88 | 447.68 | 681.81 | 0 |
| Release | Capture | 217.23 | 290.93 | 253.41 | 406.83 | 0 |
| Release | Restore | 309.36 | 322.95 | 315.98 | 364.26 | 0 |

La dispersion de la capture Release interdit de conclure à un ordre de performance Debug/Release à partir de ces seules mesures. Le résultat utile est le coût observé des opérations nouvelles et l'absence d'allocation managée propre ; la restauration utilise 8 Kio de pile.

Banc réutilisé dans artifacts/Tests_Chips/Controllers/Hitachi/YGR/YGR019A/Benchmarks ; résultats Context.{Debug,Release}.json dans Results ; snapshots Ygr019a.Context.Chips.dll dans Current/{Debug,Release}. Les identités SHA-256 sont :

- Debug : `12234E132680107BAA7CA7870148B420DA425A1A5C774C1DB924F10A798EBE45`
- Release : `32F35810C7168559DF584F6B9590B9C3B458E89F6CB748B31B0AB492C324423A`


## Compléments fonctionnels — lecture Saturn et sous-canal Q commun

Base : fddf56c847bff0d5bb6cf85a15ce18214a067358. Application des corrections fournies, sans nouvelle fonction matérielle YGR ni modification de ses registres.

SaturnDiscDrive.ReadSector accepte uniquement les destinations 2352/2448 octets et transmet exactement cette longueur au contrat optique existant. Une demande 2352 ne demande donc plus un frame 2448 incluant les sous-canaux. ReadSector et ReadSubchannel convertissent IOException en retour 0 et effacent la destination après échec ; aucun rattrapage générique des erreurs de programmation n'est ajouté. Les destinations de taille invalide sont refusées avant la lecture.

MediaEngine contient désormais OpticalSubchannelQ.ComputeChecksum et TryDecode, suivant le code fourni : extraction des 96 bits Q, CRC complémenté polynomial 0x1021, sans filtrage ADR. WritePositionSubchannel réutilise ce calcul ; sa boucle CRC dupliquée est supprimée. Le décodage Q existant de SegaEmu reste inchangé dans l'attente de son raccordement via le contrat Emulation. Aucune référence de module vers MediaEngine ajoutée.

Validation ciblée : MediaEngine et Emulation.Sega compilés en Debug et Release ; 18/18 tests dans chaque configuration. Neuf tests de lecture optique existants/complétés : lecteurs et cache existants, vecteur CRC fixe CE3C pour 123456789, trois paquets Q fixes ADR 1/2/3 (CRC attendus calculés indépendamment du code testé), rejet CRC corrompu et tailles invalides, préservation des octets hors paquet, reconstruction de position confrontée à un paquet fixe. Neuf cas Saturn supplémentaires : RAW 2352/2448, longueurs invalides, succès/IOException asynchrone et destination effacée, sous-canaux 96 octets et refus des tailles incorrectes. Ces derniers utilisent le contrat SDK en mémoire, sans fichiers externes. Le lecteur de test est toujours désinitialisé dans finally. Le test de reconstruction attend la lecture avec async/await ; aucun avertissement xUnit ajouté conservé.

NU1900 persiste sur les dépendances : consultation des vulnérabilités NuGet indisponible. Aucun benchmark ni gain annoncé ; aucune allocation explicite ajoutée sur les chemins normaux, sans nouvelle mesure d'allocation dans ce complément.

Restent explicitement à fournir : raccordement du décodeur Q via Emulation, provenance des sous-canaux originaux/reconstruits, harmonisation de ReadSubchannel, transmission des résultats EDC/ECC sans allocation, lecture physique directe et acquisition physique P-W, correspondance matérielle des registres GACTRL/GASTAT et effets YGR confirmés. Le présent complément ne clôture pas ces fonctionnalités. Aucun comportement inconnu ajouté, aucun système de sauvegarde Saturn créé.


## Lot 8 — Mutualisation transversale Q, intégrité et READ CD P-W

Extension de IEmulationMediaProcessing et délégation à OpticalSubchannelQ via le service SDK existant. Saturn garde uniquement le filtre ADR=1 pour la position, sans son ancien calcul CRC ; les autres paquets Q sont acceptés par MediaEngine. Aucun traitement spécifique Saturn/YGR introduit dans MediaEngine, aucune modification Chips.

OpticalSectorIntegrity conserve Analyze(mode, bytes) et son objet résultat. Cette méthode délègue désormais à la nouvelle surcharge out, sans modifier les règles Mode 1, XA Form 1/Form 2, EDC absent ou données non interprétables. L'appel out ne construit aucun objet résultat. Aucun transfert Saturn ou autre machine ne déclenche désormais une vérification d'intégrité systématique.

### Consommateurs vérifiés

Recherche de toutes les références et implémentations dans src, tests et scripts, puis contrôle des appels concernés :

- IEmulationMediaProcessing : une implémentation, EmulationMediaProcessingService ; service exposé par EmulationSdk.MediaProcessing, dont les 24 modules obtiennent le contrat via leurs Common/Functions/CoreFunctions.Host.cs. Seule Saturn appelle la nouvelle méthode Q. Aucun consommateur ne reçoit une nouvelle dépendance vers MediaEngine.
- IOpticalCdTrackReader : une implémentation, WindowsOpticalScsiTransport ; seul consommateur de production du contrat, OpticalCdTrackAcquisition (ReadBinCueAsync/ExportAsync/ReadDataMode/CopyTrackAsync). Ses lectures continuent d'appeler ReadRawCdSectors, sans demander P-W. Les lectures des autres API restent inchangées.
- OpticalSectorIntegrity.Analyze : l'affichage App/Services/DiskImages/Visualization/Media.Visualization.Controller.Optical.cs utilise toujours l'API avec objet résultat. Les nouvelles surcharges out ne sont pas raccordées automatiquement aux machines.
- Les appels existants aux sessions optiques, notamment Mega-CD et Dreamcast, ne sont pas remplacés ; aucune signature existante de lecture de secteur ou de sous-canaux n'est modifiée. Les chemins des modules Sony, NEC, Panasonic et les autres Common continuent à consulter le service SDK commun. Cette vérification est statique et architecturale, sans nouvelle campagne de jeux PlayStation/PC Engine/3DO/Mega-CD.

Les extensions d'interfaces sont additives pour les consommateurs du dépôt. Un implémenteur externe de ces interfaces devra fournir les nouveaux membres ; aucune implémentation externe non inventoriable n'est présentée comme vérifiée.

### Transport et tests physiques simulés

ReadRawCdSectorsWithSubchannels utilise le transport SCSI existant, READ CD 0xBE, octet 10=1, 2448 octets par secteur ; la limite 16 Kio autorise six secteurs. Les nouvelles constantes et le diagnostic sont classés dans Hardware/Media/Constants/Windows.Optical.Scsi.Constants.cs et la taille commune MediaEngine est réutilisée.

Point d'injection interne autorisé par l'utilisateur, limité à DeviceIoControl : constructeur interne et delegate nullable. L'ouverture de production laisse ce champ null et appelle directement le P/Invoke après un test null ; aucun delegate supplémentaire alloué en production, aucune interface publique ni transport supplémentaire. Cette garde n'a pas fait l'objet d'une mesure sur lecteur réel. Les tests exécutent le véritable Read et le véritable déballage de sa réponse, en remplaçant seulement l'appel noyau. Aucun lecteur physique n'est ouvert.

Tests permanents : commande exacte audio/données et LBA big-endian ; six frames complets et leurs 96 octets P-W intacts ; transfert court (EndOfStreamException), longueur incohérente (IOException), statut SCSI avec Sense, échec natif (Win32Exception), refus de zéro/sept secteurs avant appel ; régression de l'ancienne lecture RAW audio/données avec octet 10=0 et 2352 octets. Les handles synthétiques et transports sont toujours libérés par using.

Q/intégrité : paquets fixes valides/invalides, SDK et filtre ADR Saturn, paquet Q intégral, octets R-W/P préservés ; égalité des deux surcharges sur secteurs intacts/corrompus Mode 1, XA Form 1/Form 2, dispositions 2352/2336 et FormMix ; EDC Form 2 absent, entrées courtes, audio et formless restent indéterminés ; source jamais modifiée.

Infrastructure (deux cibles), SDK, MediaEngine et SegaEmu compilés en Debug/Release. Les 28 tests Q/intégrité/SCSI ont réussi dans chaque configuration ; deux cas supplémentaires vérifient l'ancienne lecture RAW. Le test existant ModulesReachMediaOperationsOnlyThroughTheirCommonAndSdkContracts a également réussi dans les deux configurations et contrôle les 24 modules. NU1900 de consultation NuGet reste présent. Les essais ne prouvent pas la compatibilité avec tous les lecteurs physiques.

### Mesures intrinsèques avant/après

Référence avant lot 8 : sources fddf56c84 avec le complément lecture/Q commun déjà appliqué, mais avant la délégation Q SDK, la surcharge d'intégrité et le transport P-W. Référence après : worktree du lot 8, identifié par SHA-256 dans chaque résultat. Windows x64, .NET 10.0.16, TieredCompilation=0, banc de mesure Release et DLL des composants Debug/Release. Un processus par version, séquence A/B/B/A. Neuf échantillons par passage après chauffe, 100000 décodages Q ou 2000 analyses par échantillon ; données et delegates préparés hors mesure. Les deux moteurs lisent les mêmes secteurs générés et la même corruption d'un octet ; aucun fichier disque ni vérification par secteur imposée à une machine.

Les médianes réunissent 18 échantillons par version. Temps en ns/op ; dernière colonne : allocation de l'ancienne API objet avant → surcharge out après (pour Q, même chemin avant/après). L'API objet après continue à allouer 32 octets.

| Configuration | Charge | Avant objet/Q | Après objet/Q | Écart objet/Q | Après out/Q | Allocation octets |
|---|---|---:|---:|---:|---:|---:|
| Debug | SaturnPositionQ | 769.58 | 672.41 | -12.63 % | 672.41 | 0 → 0 |
| Debug | Mode1IntactRecord | 19174.60 | 18849.00 | -1.70 % | 18405.55 | 32 → 0 |
| Debug | Mode1CorruptRecord | 19067.85 | 19092.47 | +0.13 % | 18553.07 | 32 → 0 |
| Debug | Mode2Form1IntactRecord | 18797.85 | 19120.05 | +1.71 % | 18961.53 | 32 → 0 |
| Debug | Mode2Form1CorruptRecord | 18717.97 | 19120.28 | +2.15 % | 18789.10 | 32 → 0 |
| Debug | Mode2Form2IntactRecord | 8737.05 | 8688.70 | -0.55 % | 8687.60 | 32 → 0 |
| Debug | Mode2Form2CorruptRecord | 8550.83 | 8749.73 | +2.33 % | 8614.60 | 32 → 0 |
| Release | SaturnPositionQ | 162.47 | 113.01 | -30.44 % | 113.01 | 0 → 0 |
| Release | Mode1IntactRecord | 2672.68 | 2422.18 | -9.37 % | 2375.45 | 32 → 0 |
| Release | Mode1CorruptRecord | 2411.85 | 2424.93 | +0.54 % | 2358.15 | 32 → 0 |
| Release | Mode2Form1IntactRecord | 2385.57 | 2511.22 | +5.27 % | 2441.12 | 32 → 0 |
| Release | Mode2Form1CorruptRecord | 2851.25 | 2427.50 | -14.86 % | 2518.65 | 32 → 0 |
| Release | Mode2Form2IntactRecord | 1289.08 | 1222.15 | -5.19 % | 1119.47 | 32 → 0 |
| Release | Mode2Form2CorruptRecord | 1118.40 | 1111.25 | -0.64 % | 1104.47 | 32 → 0 |

La suppression de l'allocation est constatée pour les six charges d'intégrité ; aucune allocation Q. Le décodage position Q est plus court dans cette campagne. Les écarts de l'API objet sont mixtes, notamment +5,27 % en Release pour XA Form 1 intact : aucune accélération générale de l'analyse d'intégrité ni neutralité de performance de chaque cas n'est affirmée. Aucun algorithme supplémentaire n'est modifié pour compenser cette mesure. Les minima, moyennes, médianes, maxima, allocations et références binaires sont conservés dans Optical.Processing.Comparison.json et les JSON A/B/B/A sous artifacts/Tests_MediaEngine/Optical/Results ; banc réutilisable sous Benchmarks, snapshots sous Baseline et Current, chacun séparé en Debug/Release.

La session physique directe, la provenance des sous-canaux, l'harmonisation du ReadSubchannel synchrone et la correspondance des erreurs aux registres YGR restent hors de ce lot. Aucune validation matérielle d'un lecteur CD physique ni campagne FPS.


## Lot 9 — Lecture commune des sous-canaux et provenance

Base : commit 8a8e37e51b48b553562077a2c17f8c7ed64fdd8c. Ajout des flags de canaux et de la provenance (record struct) dans MediaEngine, avec contrats SDK distincts. Le SDK convertit les flags sans exposer de type MediaEngine aux modules ; sa nouvelle méthode possède une implémentation par défaut NotSupportedException pour les autres implémentations du contrat.

Séparation des méthodes existantes en Optical.Disc.Session.Subchannel.Read.cs et .Position.cs, plus ajout de .Provenance.cs. FinishRawSubchannels reste dans RAW. La provenance décrit la disposition déclarée : P-W enregistré = All, Q16 = Q enregistré seul, absence/hors plage = P/Q reconstruit ; R-W manquant reste indisponible. Ce résultat n'est pas une certification du contenu ou de son CRC. Les limites exactes des pregaps enregistrés par format restent à examiner au prochain lot.

La lecture synchrone conserve la sémantique enregistrée uniquement : zéro si aucune donnée enregistrée ou hors piste, conversion Q16 et copie partielle ; aucune reconstruction automatique ajoutée. La lecture de trame peut toujours reconstruire P/Q. Un tampon 96 octets est réutilisé pour le chemin non précaché et libéré dans Dispose. Aucun fichier Chips ou SegaEmu modifié.

### Régression du code fourni et optimisation autorisée

Le remplacement initial proposé (tampon puis ReadFrameSubchannelAsync) supprime les allocations, mais la première campagne donne en Release P-W 33,27 → 134,18 ns (+303,32 %) et Q16 86,61 → 93,42 ns (+7,87 %). La contre-mesure Release A/B/B/A confirme P-W 32,15 → 136,08 ns (+323,31 %) ; Q16 92,36 → 96,10 ns (+4,06 %). Cette variante n'est pas retenue pour les données précachées.

L'utilisateur a autorisé un chemin direct : ReadSubchannel accède au cache, copie P-W directement dans la destination et convertit Q16 directement dans la fenêtre demandée. Aucun appel asynchrone, aucune copie intermédiaire et aucune allocation de tampon sur ce chemin. Le helper privé InterleaveQ existant parcourt maintenant la longueur de destination, afin de partager la même conversion avec les lectures partielles ; les appels de trame fournissent toujours 96 octets. La provenance et le chemin non précaché sont inchangés. Cette optimisation appartient à MediaEngine et bénéficie à tous ses consommateurs, sans condition propre à une machine.

Le relevé JIT de la variante initiale confirme un appel de ReadSubchannel vers ReadFrameSubchannelAsync (988 et 2048 octets de code natif respectivement dans ce relevé FullOpts Windows x64). Il ne permet pas à lui seul d'attribuer un temps exact à cet appel. Les relevés instrumentés ne sont pas utilisés comme mesures de performances.

### Validation

SDK et MediaEngine compilés en Debug/Release. OpticalDiscPlaybackTests : 26/26 cas dans chaque configuration, dont six nouveaux cas croisant P-W/Q16/absence avec cache actif/inactif. Vérifications : 96 octets enregistrés intacts, conversion Q16, zéro synchrone sans sous-canaux, P/Q reconstruit en lecture de trame, destinations 0/1/32/96/112 octets, zones dépassant 96 mises à zéro, zéro hors piste, SDK et flags Recorded/Reconstructed/Available/Unavailable identiques, provenance synthétique hors plage, accès après Dispose rejeté et tampon libéré. Les tests optiques précédents vérifient également RAW, CRC Q et intégrité. Aucun nouvel avertissement de code ; NU1900 de consultation NuGet reste présent.

### Mesures finales

Banc Optical.Processing.Benchmark existant complété par un mode Subchannel. DLL avant du commit de base, DLL après du worktree optimisé ; même exécutable de mesure Release pour les composants Debug/Release. Windows x64, .NET 10.0.16, TieredCompilation=0. Sessions en mémoire précachées avec quatre secteurs ; pointeur de lecture alternant entre les quatre secteurs ; données P-W et Q16 fixes, sortie 96 octets. Précache, création des objets, contrôle des données et initialisation du tampon hors chronométrage. Une chauffe de 100000 lectures puis neuf échantillons de 100000 lectures par passage, A/B/B/A, un processus par passage. Médianes réunissant 18 échantillons par version. Allocations via GC.GetAllocatedBytesForCurrentThread.

| Configuration | Charge | Avant ns | Après ns | Écart | Allocation octets/lecture |
|---|---|---:|---:|---:|---:|
| Debug | RecordedPw | 169.32 | 64.48 | -61.92 % | 240 → 0 |
| Debug | RecordedQ16 | 459.49 | 427.23 | -7.02 % | 280 → 0 |
| Release | RecordedPw | 32.06 | 18.15 | -43.39 % | 120 → 0 |
| Release | RecordedQ16 | 88.13 | 78.44 | -11.00 % | 160 → 0 |

La disparition des allocations est mesurée sur ces lectures précachées après initialisation. Elle ne constitue pas une garantie d'absence d'allocation dans les transports asynchrones externes ou lors de la création d'une session. Aucun FPS ni lecture physique mesuré.

Statistiques min / moyenne / médiane / max, en ns :

| Configuration / charge | Avant | Après |
|---|---|---|
| Debug / RecordedPw | 164.24 / 169.94 / 169.32 / 186.11 | 63.11 / 65.77 / 64.48 / 73.41 |
| Debug / RecordedQ16 | 456.82 / 464.31 / 459.49 / 498.55 | 424.98 / 429.97 / 427.23 / 444.12 |
| Release / RecordedPw | 30.53 / 35.15 / 32.06 / 46.76 | 18.11 / 18.25 / 18.15 / 18.88 |
| Release / RecordedQ16 | 84.03 / 88.01 / 88.13 / 93.39 | 76.00 / 79.30 / 78.44 / 88.74 |

Identités SHA-256 des DLL MediaEngine mesurées :

- Debug avant : `22D952FFD1F99765C731E0389A77C00EAFDCAED353D024B5370A82234997999D` ; après : `0B1B364EF87515DAE4EE3574AE0E2E7C1DEEA5C04B728F20A30C9F311891F1F1`.
- Release avant : `09E7F370EEAC80AA58701E89F096FEA2E289E1880B9539DD6C3E8435A039E001` ; après : `0C8B507D5542AD5CA5893CBE1B51EF6175DCDF15B60E28CF36FF4F6E10B7585D`.

Références réutilisables dans artifacts/Tests_MediaEngine/Optical : Baseline et Current, chacun Debug/Release, fichier Optical.Subchannel.MediaEngine.dll ; variante initiale conservée sous Current/*/Optical.Subchannel.Buffered.MediaEngine.dll pour identifier le diagnostic. Benchmarks contient le mode de lecture ; Results contient Optical.Subchannel.Direct.* et sa synthèse Comparison.json, ainsi que la mesure initiale et sa contre-mesure. Profiling/JIT contient les deux relevés du diagnostic. Les écarts, protocole et résultats définitifs figurent ci-dessus pour rester exploitables sans ces fichiers de travail.


## Lot 10 — Pregaps : intégration en cours, non clôturée

Base : 4ff1094ccf952c81f4197d775d731d9d07445215. Les cinq blocs successifs fournis ont été consolidés : la proposition initiale à deux propriétés est remplacée par OpticalSubchannelStorage, un stockage indépendant P-W/Q16 du pregap, un mode principal indépendant et deux caches distincts. Aucune modification Chips, Emulation ou SegaEmu.

Fichiers renommés selon la convention à points : Chd.Optical.Reader.cs, Chd.Optical.Track.Metadata.cs, Alcohol.Mds.Track.Block.cs, Optical.Cd.Track.Acquisition.cs et Optical.Metadata.Tests.cs. Types existants conservés, chemins de compilation globaux inchangés. Les nouveaux diagnostics communs et constantes CHD de pregap sont classés dans Constants.

### Code intégré

- Descripteur : validation des plages indépendantes de sous-canaux, largeur Q16/P-W, calcul des offsets négatifs depuis PregapSubchannels et mode/user-data offset propres aux données principales du pregap.
- Session : précache distinct pregap/programme ; publication seulement après lecture complète ; lecture de trame et provenance selon le stockage effectif ; indexation des secteurs ordinaires conservée ; sources du pregap prises en compte dans les leases et dans la libération dédupliquée, avec poursuite des libérations après exception d'une source.
- CCD et CDI : offsets explicites fournis pour SUB séparé et Q16/P-W entrelacé. CHD : PGTYPE/PGSUB, RW/RW_RAW, compteurs disque/fichier indépendants et maintien du padding GD-ROM. MDS : lecture des deux champs supplémentaires, longueurs déclarées et règle de continuité MDF fournie ; cette dernière reste une hypothèse non validée sur un MDS réel.
- Conversion : Interleave commun à OpticalSubchannelData et ChdSubchannelData, Deinterleave inverse ajouté. Acquisition : noyau fourni séparant les frames 2448 en flux principal et P-W, testé directement, sans raccordement à un export complet ni changement BIN/CUE.
- PCM : sur accord explicite de l'utilisateur, la garde autorise un pregap audio enregistré avant une piste de données. Le mode effectif décide du PCM/silence par secteur ; les pregaps synthétiques restent silencieux. Ordre des octets et frontière INDEX 00 → INDEX 01 vérifiés en streaming et précache.

### Vérifications effectuées à ce stade

MediaEngine compile en Debug et Release avec le seul NU1900 préexistant. Tests optiques permanents : 49 cas fonctionnels en Debug (47 de lecture/cache/ressources/CHD/PCM/conversion, puis deux du noyau d'acquisition). La compilation Release et l'exécution correspondante sont suivies séparément. Le test de contrat imposant le constructeur public 22 paramètres reste à traiter suivant la décision utilisateur ; les résultats fonctionnels ne valent pas validation de ce contrat.

Les nouveaux tests mémoire couvrent : combinaisons indépendantes programme/pregap None/Q16/P-W ; offset non contigu avec préfixe sentinelle ; lecture avant/après précache sans nouvel accès à la source ; RAW et provenance ; CHD PGSUB indépendant de SUBTYPE, RW/RW_RAW, pregap synthétique et mode audio différent, positions/padding GD-ROM ; silence/PCM aux frontières et deux ordres d'octets ; libération une seule fois de sources partagées et libération du pregap même si la source principale échoue ; conversion P-W aller-retour ; séparation d'acquisition sur deux transferts de six puis un secteur et rejet d'un transfert court. Deux nouveaux oracles PCM ont été corrigés pour ne pas attendre du silence dans les échantillons de la piste audio après INDEX 01 ; aucune attente historique n'a été modifiée.

### Images présentes

- SS - Boot Disc.ccd : 10 pistes, 28 secteurs échantillonnés (pregap/INDEX 01/fin selon disponibilité), mêmes empreintes RAW en streaming et précache intégral. Le fichier ne fournit pas de sous-canaux enregistrés ; il ne valide donc pas un pregap SUB réel.
- dcload-ip-2.0.1.cdi : trois pistes, huit secteurs échantillonnés, lecture streaming réussie. Pas de sous-canaux enregistrés dans cette image ; pas de précache intégral (taille logique dépassant le seuil de 64 Mio du probe).
- Darius Gaiden PlayStation CHD : 16 pistes, 47 secteurs échantillonnés, lecture streaming réussie, pregaps principaux enregistrés. Sous-canaux de pregap absents selon les métadonnées ; pas de précache intégral, même limite.
- Sonic CD CCD : refus avant toute lecture de secteurs, car ce descripteur ne contient pas les sections TRACK requises par le parseur existant. Le même refus est reproduit avec le binaire 4ff1094 ; aucune correction non demandée de ce parseur n'est introduite.
- Aucun MDS trouvé dans G:/Retro/Consoles pendant cet inventaire ciblé. Pas de validation réelle des hypothèses MDF ni des frontières de désentrelacement MDS annoncée.

Les références consultées pour contrôler les règles de métadonnées sont le code primaire MAME (https://github.com/mamedev/mame/blob/master/src/lib/util/cdrom.cpp : parse_metadata, compteurs logiques/CHD, read_partial_sector) et Aaru (https://github.com/aaru-dps/Aaru/blob/master/Aaru.Images/Alcohol120/Read.cs : extra.pregap/extra.sectors et lecture MDF). Elles ne prouvent pas la règle de continuité MDF proposée pour tous les fichiers.

### Mesures provisoires avant derniers raccordements

Banc optique existant complété, même exécutable Release et DLL MediaEngine Debug/Release, .NET 10.0.16 Windows x64, TieredCompilation=0. Sessions mémoire précachées, Q16 et P-W ; 100000 lectures par échantillon, chauffe puis neuf échantillons par passage, A/B/B/A. Médianes réunissant 18 échantillons par version. Subchannel mesure les lectures ordinaires du chemin rapide ; Pregap mesure ReadFrameSubchannelAsync à -1. La référence 4ff1094 ne précache pas ce pregap et consulte une source mémoire synchrone, alors que le nouveau chemin n'accède plus à sa source après précache. Cette référence sans coût disque ne représente pas un lecteur réel.

| Configuration | Charge | Avant ns | Après ns | Écart | Allocation octets |
|---|---|---:|---:|---:|---:|
| Debug | Subchannel / RecordedPw | 67.21 | 65.18 | -3.01 % | 0 → 0 |
| Debug | Subchannel / RecordedQ16 | 432.41 | 434.23 | +0.42 % | 0 → 0 |
| Debug | Pregap / RecordedPw | 42.68 | 84.35 | +97.66 % | 0 → 0 |
| Debug | Pregap / RecordedQ16 | 349.33 | 434.06 | +24.25 % | 0 → 0 |
| Release | Subchannel / RecordedPw | 10.79 | 10.60 | -1.78 % | 0 → 0 |
| Release | Subchannel / RecordedQ16 | 78.83 | 77.42 | -1.79 % | 0 → 0 |
| Release | Pregap / RecordedPw | 11.46 | 8.89 | -22.48 % | 0 → 0 |
| Release | Pregap / RecordedQ16 | 78.07 | 75.94 | -2.72 % | 0 → 0 |

Les gains ordinaires du lot 9 sont préservés dans cette campagne, avec zéro allocation. Les nouveaux contrôles coûtent davantage en Debug pour les pregaps (P-W +97,66 %, Q16 +24,25 % sur source mémoire), tandis que Release est plus rapide. Ce surcoût Debug est signalé, sans prétendre à un gain universel ni extrapoler à des FPS. Min/moyenne/médiane/max et SHA-256 sont conservés dans Optical.Pregap.Comparison.json et les JSON A/B/B/A sous artifacts/Tests_MediaEngine/Optical/Results ; snapshots Optical.Pregap.MediaEngine.dll sous Baseline et Current, Debug/Release. Les dernières corrections de raccordement pourront nécessiter la mise à jour des références finales.

### Points restant à décider et valider

- Constructeur public : ajout de trois paramètres versus maintien par délégation du constructeur 22 paramètres déjà vérifié par un test permanent ; aucune suppression silencieuse de ce test.
- CDI Q16 : CanReadAsync normalise actuellement 2448 mais pas 2368 octets avant ResolveMode ; correction de cette reconnaissance en attente de l'autorisation demandée.
- MediaDriveBindingFunctions.BindOptical : recrée les descripteurs sans les trois nouveaux champs ; propagation nécessaire, autorisation demandée avant modification de ce consommateur absent des blocs fournis.
- Validation MDS réelle et variants CDI Q16/P-W/CHD sous-canaux de pregap sur images indépendantes, export physique compatible et validation exhaustive du lot non acquis.

Ce chantier reste ouvert ; aucun commit n'est annoncé comme lot 10 terminé.


### Compléments 22–35 — Writer CCD, TOC complète et index Q

Code intégré dans le même worktree du lot 10, sans clôturer les décisions en attente ci-dessus.

- RAW : continuation asynchrone explicite du mode de pregap et constantes communes pour terminer le frame 2448 ; conversions P-W regroupées dans OpticalSubchannelData, sans conversion locale CHD concurrente.
- CloneCdDescriptorWriter écrit les contrats existants en UTF-8 sans BOM, laisse le flux de l'appelant ouvert, conserve TOC, catalogue, sessions, modes, ISRC, FLAGS et INDEX. Il ne constitue pas un writer général de toutes les métadonnées CD.
- IOpticalCdTrackReader possède une méthode par défaut ReadFullTableOfContents ; Windows réutilise le même Read/DeviceIoControl avec READ TOC format 2, allocation 4096 et session initiale 1. La TOC formatée reste inchangée.
- ReadCloneCdAsync acquiert IMG et P-W depuis les mêmes transferts READ CD. Les lectures initiales de sondage du mode sont distinctes ; aucune seconde acquisition complète du disque n'est faite pour produire SUB. Un spool temporaire DeleteOnClose conserve le SUB séparé, puis AtomicMediaFileSetWriter prépare IMG, SUB et CCD successivement avant publication ; une erreur ou une annulation laisse l'ensemble non publié. TOC formatée et complète sont relues avant d'écrire le CCD pour détecter un changement.
- Les index additionnels sont collectés pendant l'acquisition depuis les paquets Q au CRC valide et ADR=1 ; INDEX 01 reste celui de la TOC. Les déclarations sont construites après la collecte, avant le CCD. Les huit canaux du fichier SUB sont conservés sans filtrage des paquets non position.

Classe d'acquisition divisée en cinq partials sous PhysicalMedia/Reading/Optical : base, BinCue, CloneCd, Toc et Indexes. ExportAsync devient ExportBinCueAsync. L'ancien noyau provisoire CopyTrackWithSubchannelsAsync est remplacé par le véritable CopyCloneCdTrackAsync ; son test mémoire est adapté à la représentation SUB séparée. GdRomAcquisitionService et WindowsOpticalDiscReader sont déplacés dans le même dossier/namespace Optical ; imports de MediaEngineComposition et tests actualisés. TapeMediaAcquisitionService reste dans son dossier et namespace antérieurs.

Tous les renommages des constantes, contrats et lecteurs demandés au point 31 sont appliqués, dont Windows.Optical.Scsi.Transport.cs dans Infrastructure. Aucun type de disquette, bande ou cartouche renommé. Aucun alias de compatibilité de namespace introduit. Aucune référence explicite aux anciens chemins trouvée dans les fichiers de projet/propriétés/targets inspectés.

#### Validation ajoutée

MediaEngine, SDK et Infrastructure compilent en Debug/Release, Infrastructure sur ses deux cibles. 64 tests permanents ciblés réussis dans chaque configuration (53 optiques, 11 SCSI). Cela inclut les contrôles antérieurs du lot 10, les deux continuations RAW différées (succès/IOException), le writer CCD relu par le lecteur existant, les index 00/02/99 et la priorité TOC de 01, CRC et ADR rejetés sans modifier P-W, commande READ TOC exacte et longueur réelle retournée. Le test du constructeur 22 paramètres reste explicitement hors de cette sélection, dans l'attente de l'arbitrage déjà demandé.

Neuf tests d'intégration temporaires supplémentaires ont réussi dans chaque configuration : huit pour CCD et mesures, un pour BIN/CUE. Ils vérifient Mode 1, Mode 2 et audio avec relecture des IMG et P-W, un seul passage d'acquisition complète, rejet du transfert court, changement de disque, annulation et refus d'écraser une destination existante ; aucun ensemble partiel restant. BIN/CUE utilise uniquement sa TOC formatée et les lectures principales, crée deux fichiers relisibles et ne demande jamais P-W ou la TOC complète.

Ces tests utilisent un lecteur scripté et des fichiers de travail, jamais un lecteur physique. Après exécution Debug/Release, les fichiers de tests temporaires et leurs images sont supprimés ; les assemblies de tests sont reconstruites sans ces scénarios. Les tests mémoire et la vérification SCSI restent permanents. Les flux/sessions sont fermés par using/await using et les dossiers propres aux essais par finally ; aucun dossier de travail Acquisition.* ou BinCue.* n'est laissé. NU1900 reste le seul type d'avertissement signalé lors des compilations ciblées.

#### Mesures du nouveau chemin d'acquisition

Mesures finales séparées avec DOTNET_TieredCompilation=0, .NET 10.0.16 Windows x64, tests et MediaEngine dans leur configuration Debug ou Release. Source scriptée produisant 8192 frames de 2448 octets (19,125 Mio), écritures réelles IMG/SUB/CCD et spool sur le système de fichiers de travail. Un export de chauffe puis trois échantillons, préparation du lecteur et du dossier hors chronométrage. Le débit inclut lecture scriptée, conversion, fichiers temporaires, publication et écriture CCD ; il ne représente PAS un lecteur optique ni un débit matériel SCSI.

Conversion Deinterleave mesurée séparément sur 96 octets fixes, données/destination/delegate créés hors mesure ; chauffe puis neuf échantillons de 100000 conversions. Zéro octet alloué par conversion, en Debug et Release. Les interfaces/exports sont nouveaux : aucune ancienne implémentation équivalente n'est utilisée pour annoncer un gain avant/après.

| Configuration | Opération | Min | Moyenne | Médiane | Max | Unité |
|---|---|---:|---:|---:|---:|---|
| Debug | Acquisition simulée | 166.37 | 173.21 | 170.18 | 183.09 | Mio/s |
| Debug | P-W → séparé | 2153.52 | 2311.27 | 2279.88 | 2545.07 | ns/secteur |
| Release | Acquisition simulée | 471.43 | 543.63 | 542.01 | 617.44 | Mio/s |
| Release | P-W → séparé | 529.39 | 535.73 | 534.84 | 545.82 | ns/secteur |

Les résultats bruts utiles restent Optical.Acquisition.{Debug,Release}.json dans Results jusqu'à la clôture du chantier ; le présent tableau conserve les valeurs et le protocole indépendamment des fichiers temporaires supprimés.

#### Limites maintenues

Acquisition monossession depuis LBA 0 ; pas de LBA négatif, CD-TEXT ou multisession. La collecte Q ne résout pas les changements audio/données à l'intérieur des plages acquises : cette limite n'est pas masquée. Aucun essai de lecteur optique physique effectué. Les trois décisions précédentes (constructeur 22 paramètres, reconnaissance CDI Q16, propagation des nouveaux champs par BindOptical) restent ouvertes, de même que les validations MDS réelles. Ces compléments ne suffisent donc pas à déclarer le lot 10 terminé.


### Compléments 36–44 — Limites CloneCD, conversion P-W et writer validé

Les chemins conservent le nommage à points déjà appliqué. Le lecteur CloneCD arrête désormais la zone programme à l'INDEX 00 enregistré de la piste suivante, et non à son INDEX 01. Le scénario fourni (INDEX 00 à 850, INDEX 01 à 1000) donne 850 secteurs programme pour la première piste et 150 secteurs de pregap pour la seconde, sans attribution double ; sans INDEX 00, la limite de 1000 est préservée. `FindTrack` reste limité au programme ; `FindStoredTrack` inclut les pregaps enregistrés et sert à `ReadSubchannel`. Ce dernier respecte le stockage indépendant des sous-canaux du pregap, même sans sous-canaux du programme.

La conversion est regroupée dans `Optical.Subchannel.Pw.cs`. Entrelacement et désentrelacement conservent les bits P-W sans contrôle ni réparation du CRC Q. Le tampon de pile fourni au point 38 protège aussi le désentrelacement avec source/destination superposées. Les consommateurs CHD et acquisition utilisent ce même service.

`CloneCdDescriptor` et son lecteur conservent DataTracksScrambled et CDTextLength. Le writer du point 42 refuse explicitement leur export non pris en charge, les versions hors profil, les modes et métadonnées non exportables ; il conserve les champs TOC, sessions, index, flags, ISRC et catalogue pris en charge, respecte l'annulation et laisse ouvert le flux emprunté. `CloneCdFormat.CanWrite` reste faux. Les interfaces de lecture complète et l'acquisition atomique déjà intégrées sont conservées.

La lecture SCSI Full TOC utilise le format 2/MSF demandé : première requête de quatre octets, puis requête de longueur exacte, avec refus des en-têtes incomplets, longueurs invalides, transferts incomplets et changements de l'en-tête. La méthode SCSI `Read` commune n'est pas modifiée.

#### Validation ciblée

Compilation MediaEngine et Infrastructure Debug/Release réussie, NU1900 préexistant uniquement. Les 75 cas permanents concernés ont réussi par validation ciblée, avec reprise des seuls cas modifiés après le premier passage de 73 cas. Ils couvrent notamment A0/A1/A2, les index 00 à 99, refus CD-TEXT/brouillage, annulation avant écriture, flux laissé ouvert, longueur réelle TOC et erreurs, distinction programme/pregap avec ou sans sous-canaux programme, streaming/précache et conversion P-W bit par bit et en place.

Deux scénarios supplémentaires utilisant de vrais fichiers CCD/IMG/SUB synthétiques ont réussi dans chaque configuration : sans INDEX 00 et avec pregap enregistré 850–999. Ils contrôlent les longueurs du lecteur effectif, l'absence de doublon, les données brutes et les sous-canaux avant/après précache. Leur fichier `Optical.CloneCd.Local.Tests.cs` et leurs fichiers temporaires ont été supprimés ; les assemblies de tests sont reconstruites sans ces scénarios. Aucun lecteur optique physique ni campagne de jeux utilisé.

#### Mesures locales

Banc existant, mode PwTrack ; .NET Windows x64, DOTNET_TieredCompilation=0, banc Release chargeant successivement les DLL MediaEngine Debug ou Release. Comparaison A/B/B/A avec les instantanés Current/Optical.Pregap.MediaEngine.dll antérieurs à ces compléments, sans reconstruction d'une référence. Neuf échantillons de 100000 opérations après chauffe par passage ; colonnes avant/après = moyenne des deux médianes de chaque version. Données, tableaux, délégués et session préparés hors mesure. Les recherches portent sur une piste, au premier secteur programme ou au dernier secteur du pregap ; ce micro-scénario ne représente pas un disque multi-pistes entier.

| Configuration | Opération | Avant ns | Après ns | Écart | Allocation octets/appel |
|---|---|---:|---:|---:|---:|
| Debug | Interleave | 2459.68 | 2398.93 | -2.47 % | 0 |
| Debug | Deinterleave | 2241.13 | 2350.85 | +4.90 % | 0 |
| Debug | FindTrack | 15.53 | 13.64 | -12.13 % | 0 |
| Debug | FindStoredTrack | — | 14.10 | — | 0 |
| Release | Interleave | 646.61 | 643.33 | -0.51 % | 0 |
| Release | Deinterleave | 700.19 | 607.04 | -13.30 % | 0 |
| Release | FindTrack | 3.16 | 3.62 | +14.49 % | 0 |
| Release | FindStoredTrack | — | 3.37 | — | 0 |

Le désentrelacement Debug augmente de 4,90 % avec le tampon de pile du code fourni ; Release diminue de 13,30 %. La recherche programme présente une variation Release de +14,49 % (environ 0,46 ns), alors que son corps est inchangé : aucune optimisation ni cause fonctionnelle n'est revendiquée pour cette différence. Les résultats incluent les effets possibles du JIT et de la disposition du code. Les conversions restent à zéro allocation ; ces mesures ne prouvent aucun gain machine.

Les statistiques min/moyenne/médiane/max, allocations et empreintes des DLL sont regroupées dans `Optical.Pw.Track.Comparison.json` sous Results pour le chantier en cours. Les tableaux ci-dessus restent autonomes après nettoyage.

Les trois décisions déjà signalées (constructeur OpticalTrackDescriptor à 22 paramètres, reconnaissance CDI Q16, propagation des nouveaux champs par BindOptical) ne sont pas tranchées par ces documents ; les validations MDS réelles, multisession et LBA négatifs restent hors de ces compléments. Aucune clôture générale du lot 10 ni commit effectué.


### Compléments 45–50 — Acquisition CloneCD simultanée

Les fichiers d'acquisition conservent leur nommage à points. `IOpticalCdTrackReader.ReadRawCdFrames` ajoute une capacité facultative, avec refus par défaut ; Windows réutilise la commande READ CD existante en type attendu 0, composants F8 et P-W, sans dupliquer le transport. Le parseur Full TOC exige la longueur exacte, au moins une entrée, les sessions prises en charge pour chaque entrée et l'accord A0/A1/A2, positions et types de pistes avec la TOC formatée. Les champs binaires de la Full TOC ne sont pas convertis en BCD.

`Atomic.Media.File.Set.Writer.cs` remplace le nom sans points. `WriteAsync` garde sa signature pour les consommateurs existants ; `WriteTogetherAsync` ouvre les sorties simultanément. Les deux utilisent la même publication/restauration, ferment leurs flux par await using et nettoient les fichiers temporaires dans finally. Le tampon et les diagnostics sont classés dans `Constants/Atomic.Media.File.Set.Constants.cs`. Les consommateurs BIN/CUE, GDI, GD-ROM, VMDK, MFM et Acorn ont été inventoriés : aucun changement de leur API d'appel.

Le flux CloneCD lit séquentiellement LBA 0 jusqu'au lead-out par groupes de six frames maximum, sans sondes de mode séparées. Il alimente IMG et SUB depuis les mêmes lectures, sans spool ni deuxième passage des sous-canaux. Les deux tampons d'écriture représentent 14688 octets hors transport et objets de gestion. Le mode de la piste est déterminé sur son INDEX 01. Les index Q ne sont collectés que si CRC, ADR, BCD et adresse absolue correspondent au secteur lu ; les P-W originaux, même à CRC invalide ou décalés, restent exportés sans correction. Les TOC sont relues avant l'écriture du CCD et sa publication en dernier. Aucun raccordement App ni activation de CanWrite n'a été ajouté.

#### Vérifications logicielles

Compilations ciblées MediaEngine et Infrastructure réussies en Debug et Release ; NU1900 préexistant. Onze cas permanents concernés passent dans chaque configuration : séparation IMG/SUB complète/tronquée, collecte Q avec rejet de position décalée, sept variantes de décodage/validation croisée Full TOC et commande MMC générique.

Dix-huit scénarios temporaires passent dans chaque configuration : audio/Mode1/Mode2/mixed-mode, réouverture du triplet, sous-canaux et CRC invalides conservés, INDEX 00 observé, transferts incomplets, TOC modifiée/incohérente, fichier existant et annulation ; ancienne API BIN/CUE ; ancienne/nouvelle API du writer groupé avec succès, erreur de callback, annulation et erreur de publication au deuxième fichier. Les vérifications incluent la fermeture des flux et la restauration du premier fichier déjà publié. Le test scripté initial de TOC incohérente attendait à tort IOException : son oracle a été corrigé pour l'InvalidDataException explicitement fournie, sans modifier la production.

#### Comparaison de l'acquisition scriptée

Références : DLL du worktree avant ces compléments, conservées sous Baseline/{Debug,Release}/Optical.Acquisition.MediaEngine.dll ; référence Git de départ 4ff1094 et modifications des compléments précédents non commitées. Les empreintes SHA256 exactes sont enregistrées dans Optical.Acquisition.Grouped.Comparison.json. Même lecteur scripté Mode1 de 8192 secteurs, 19,125 Mio IMG+SUB, mêmes écritures réelles sur le système de fichiers de travail et nettoyage hors mesure. A/B/B/A, un export de chauffe puis trois échantillons par passage, donc six échantillons retenus par version/configuration ; DOTNET_TieredCompilation=0, .NET 10.0.16 Windows x64, banc et DLL dans leur configuration Debug ou Release. Ces débits incluent le coût du lecteur scripté et du système de fichiers ; ils ne sont pas ceux du lecteur physique.

| Configuration | Version | Min Mio/s | Moyenne Mio/s | Médiane Mio/s | Max Mio/s | Lectures secteurs |
|---|---|---:|---:|---:|---:|---:|
| Debug | Before | 301.59 | 326.64 | 330.64 | 341.37 | 1367 |
| Debug | After | 313.81 | 336.46 | 338.14 | 355.36 | 1366 |
| Release | Before | 528.43 | 565.81 | 565.39 | 613.60 | 1367 |
| Release | After | 539.06 | 604.88 | 608.98 | 639.89 | 1366 |

Écart des médianes : Debug +2.27 %, Release +7.71 %. Les plages se recouvrent, aucun gain certain n'est affirmé. La suppression d'une sonde de mode explique le passage de 1367 à 1366 commandes de lecture pour 8192 secteurs ; les commandes TOC sont comptées séparément. La conversion P-W n'est pas modifiée par ce lot : les mesures intrinsèques Debug/Release et zéro allocation des compléments 36–44 restent applicables, sans les relancer.

#### Essai physique et écart constaté — en attente de décision

L'utilisateur a autorisé K: (ASUS BW-16D1HT), avec CD inséré. L'acquisition Release a échoué avant tout secteur sur la deuxième requête READ TOC format 2, Win32 1117. Première requête 43020200000000000400 : succès, données 00390101, donc longueur totale 59 octets. Deuxième requête 43020200000000003B00 : transfert demandé 59 octets, échec E/S, aucune donnée ni sense exploitable. Aucun triplet publié, fichiers de travail nettoyés, handle du lecteur fermé.

Diagnostic temporaire via le seul point d'injection DeviceIoControl déjà présent, sans changement de production : la même commande demandant 59 octets réussit avec un tampon de transfert de 60 octets ; elle retourne 60 octets, dernier octet de remplissage hors longueur déclarée. Une commande et un tampon de 60 octets réussissent également. Le contenu Full TOC déclaré est identique. Cela établit l'écart de longueur impaire sur cette configuration, sans prouver une contrainte universelle de tous les lecteurs/pilotes.

La correction proposée est limitée à ReadFullTableOfContents : tampon de transfert arrondi au nombre pair suivant et résultat limité à la longueur déclarée, sans modifier Read commun. L'utilisateur doit décider de cette correction au code du point 43 avant sa mise en œuvre. Aucun débit physique validé à ce stade. Les traces utiles sont Optical.Acquisition.Physical.json, Optical.FullToc.Physical.Trace.json et Optical.FullToc.Physical.Length.json dans Results pour le chantier actif ; le diagnostic est consolidé ici pour ne pas dépendre de ces fichiers temporaires.

Les limites monossession/LBA 0, MCN/ISRC et CD-TEXT non extraits, transitions masquées par Q invalides restent explicites. Le lot reste ouvert, aucun commit.


#### Deuxième CD Saturn sur le graveur Blu-ray K:

L'utilisateur a remplacé le CD et précisé que le lecteur est un graveur Blu-ray ; modèle identifié ASUS BW-16D1HT. Le test Release lit seulement la Full TOC, sans acquisition des secteurs ni modification de production. L'en-tête 012B0101 annonce 301 octets (27 descripteurs de 11 octets plus 4 octets d'en-tête). La même commande MMC, allocation CDB maintenue à 301 octets, échoue avec un transfert de 301 octets (Win32 1117) et réussit avec un tampon de 302 octets ; 302 octets sont retournés, dont le dernier hors longueur déclarée. L'en-tête reçu correspond à celui de la première requête.

| CD testé sur K: | Longueur déclarée | Tampon exact | Tampon pair suivant |
|---|---:|---|---|
| Premier CD Saturn | 59 octets | Erreur 1117 | 60 octets : succès |
| Second CD Saturn | 301 octets | Erreur 1117 | 302 octets : succès |

Le phénomène est reproduit sur deux CD et deux tailles de TOC distinctes avec le même graveur/pilote. Cela ne démontre ni une contrainte universelle des lecteurs ni le comportement des supports DVD/Blu-ray. Aucun identifiant Saturn ou taille fixe n'est nécessaire dans la correction proposée : seul le tampon serait arrondi, en conservant la longueur déclarée pour l'analyse de la TOC.

Le scénario temporaire a réussi ; son code a été retiré de Optical.Physical.Local.Tests.cs après usage. Le handle du graveur a été libéré par using. Les réponses détaillées sont conservées dans Results/Optical.FullToc.Physical.SecondDisc.json pendant le chantier actif ; le tableau et les résultats ci-dessus restent autonomes. La correction de production et l'acquisition complète restent en attente de décision, aucun commit.


#### CD audio sur le graveur Blu-ray K:

CD audio fourni par l'utilisateur, même ASUS BW-16D1HT, diagnostic Release limité à READ TOC format 2. En-tête 00A70101 : longueur totale déclarée de 169 octets. Douze entrées de pistes, toutes avec bit DATA à zéro. Commande maintenue avec une allocation CDB de 169 octets : tampon de transfert de 169 octets refusé (Win32 1117), tampon de 170 octets accepté, 170 octets retournés avec un octet final hors longueur déclarée. En-tête reçu vérifié identique à la première lecture.

Le phénomène est donc reproduit sur les deux CD Saturn (59/60 et 301/302) et sur ce CD audio (169/170). Il n'est pas propre au contenu Saturn ; la validation reste limitée au même graveur et à son pilote. Aucun secteur audio n'a été extrait et aucun comportement DVD/Blu-ray n'a été testé.

Le diagnostic temporaire a réussi puis a été retiré du fichier de tests. Handle fermé par using, aucune modification de production ni commit. Réponses détaillées dans Results/Optical.FullToc.Physical.AudioCd.json pour le chantier actif ; les résultats utiles sont consolidés ici.


#### CD suivant : deux pistes données/audio sur K:

Nouvel essai autorisé par l'utilisateur, même graveur Blu-ray ASUS BW-16D1HT. Le diagnostic déjà compilé est réutilisé sans nouvelle compilation ; le résultat du CD audio précédent est sauvegardé en mémoire puis restauré dans finally, le résultat de ce disque étant enregistré séparément dans Results/Optical.FullToc.Physical.NextCd.json. Le handle du graveur est fermé par using.

La TOC annonce 59 octets (00390101) et deux pistes : piste 1 avec CONTROL=4 (données), piste 2 avec CONTROL=0 (audio). Ce relevé établit une disposition mixed-mode, sans identifier le contenu logiciel ni affirmer qu'il s'agit d'un disque PC. Les positions et le lead-out diffèrent du premier CD Saturn de même longueur TOC. Transfert de 59 octets : erreur Win32 1117 ; même allocation CDB avec tampon de 60 octets : succès et 60 octets retournés, dont le remplissage final. Aucun secteur du disque lu, aucun changement de production ni commit. Aucun cas de longueur paire n'est encore fourni par cette série de disques.


#### Cas pair : CD audio de 21 pistes sur K:

CD suivant fourni par l'utilisateur, même graveur Blu-ray ASUS BW-16D1HT. Le diagnostic déjà compilé relève 21 pistes, toutes audio (CONTROL=0), et l'en-tête 010A0101 : longueur totale déclarée de 268 octets, soit 4 + 24 × 11. Le transfert exact de 268 octets réussit et retourne exactement 268 octets ; l'en-tête retourné est identique à la requête initiale. La longueur étant paire, le tampon arrondi reste 268 octets : aucune deuxième requête identique n'est nécessaire.

La série sur ce graveur couvre désormais des longueurs impaires (59, 169, 301), refusées en transfert exact mais acceptées avec un octet de tampon supplémentaire, et une longueur paire (268), acceptée sans supplément. La correction proposée conserverait donc le transfert de ce cas pair inchangé. Cela confirme le comportement attendu sur ce matériel/pilote, sans généralisation à tous les lecteurs. Aucun secteur audio extrait, aucune modification de production ni commit. Résultat séparé dans Results/Optical.FullToc.Physical.OddTrackCd.json ; résultat du CD audio précédent restauré dans finally et handle du graveur fermé.


#### Premier essai sur le second lecteur J: — média non détecté

Après déplacement du CD annoncé par l'utilisateur, le test réutilisable ReadFullTocOnSelectedDrive est lancé en Release avec RML_OPTICAL_PHYSICAL_DRIVE=J:. Il échoue dès la lecture de l'en-tête Full TOC, statut SCSI 02, sense 710002000000000A000000003A01000000000000000000000000000000000000. ASC/ASCQ 3A/01 correspond à « MEDIUM NOT PRESENT - TRAY CLOSED » (référence T10 : https://t10.org/lists/asc-num.htm). Le contrôle Win32_CDROMDrive relève MediaLoaded=False sur J: (HL-DT-ST DVDRAM GH24NSD5) et K: (ASUS BW-16D1HT). La TOC corrigée n'est donc pas encore validée sur J: ; aucune comparaison de contenu avec K: n'est possible et aucun résultat de succès J n'est écrit. Le handle est fermé par using. Aucune modification de production pour compenser cette absence de média.


#### Diagnostic du lecteur LG J: demandé par l'utilisateur

L'utilisateur indique que le CD est physiquement inséré et que le lecteur est neuf mais semble défaillant depuis son acquisition. Le diagnostic réutilisable DiagnoseSelectedReader est ajouté au test physique existant, sans modifier la production, le firmware ou les réglages Windows. INQUIRY réussit et retourne HL-DT-ST / DVDRAM GH24NSD5 / révision LV00, en environ 1,78 ms. La communication avec le lecteur et son identification sont donc effectives.

TEST UNIT READY (00), READ CAPACITY (25), READ TOC formatée et complète (43) renvoient tous le même statut 02 et sense 710002000000000A000000003A01000000000000000000000000000000000000 : NOT READY, ASC/ASCQ 3A/01, média absent/tiroir fermé. Ces commandes répondent en environ 1 à 1,48 ms. La panne constatée précède l'accès au contenu du disque et ne correspond pas au défaut de taille impaire de la Full TOC.

Win32_CDROMDrive indique Status=OK, ConfigManagerErrorCode=0, MediaLoaded=False : aucune erreur d'installation Plug-and-Play signalée, sans que cela constitue un test de santé matériel. Recherche limitée au journal System des sept derniers jours, 100 événements maximum pour les identifiants 7/9/11/15/51/129/153, puis fournisseurs cdrom/storahci/atapi/disk : aucun événement correspondant trouvé dans cette sélection. Cela ne démontre pas l'absence de toute erreur matérielle.

Le diagnostic distingue la communication réussie de la détection du média en échec ; il ne permet pas de choisir une cause matérielle précise (ni d'attribuer la panne au firmware). Un essai avec un DVD pressé dans J: est demandé pour comparer la détection des familles CD/DVD. Résultats détaillés dans Results/Optical.Reader.Diagnostic.J.json. Test conservé à la demande de l'utilisateur, lecteur configurable par RML_OPTICAL_PHYSICAL_DRIVE ; handle fermé par using, aucune correction de production ni commit dans ce diagnostic.


#### Comparaison avec un DVD dans J:

Après insertion d'un DVD confirmée par l'utilisateur, le diagnostic déjà compilé est exécuté sur le LG GH24NSD5. INQUIRY réussit à nouveau (révision LV00, environ 1,61 ms). TEST UNIT READY et READ CAPACITY répondent tous deux NOT READY, statut 02, ASC/ASCQ 3A/01, média absent/tiroir fermé. Les lectures TOC reçoivent la même réponse ; leur échec n'est pas utilisé comme preuve de prise en charge DVD, les TOC CD ne constituant pas une validation des structures DVD. Win32_CDROMDrive reste MediaLoaded=False, Status=OK, ConfigManagerErrorCode=0.

La non-détection se reproduit donc sur un CD et sur un DVD avec ce lecteur, avant tout accès au contenu. Elle ne s'explique pas par une particularité Saturn ou la longueur impaire d'une TOC. L'identification et la communication fonctionnent ; aucune cause matérielle précise n'est prouvée. Une observation de la rotation et des tentatives de lecture est demandée à l'utilisateur pour poursuivre le diagnostic sans réglage ou firmware arbitraire.

Les réponses DVD sont enregistrées séparément dans Results/Optical.Reader.Diagnostic.J.Dvd.json ; le résultat CD est préservé et restauré dans finally. Le handle est fermé par using. Aucun firmware, réglage, état Windows ou code de production modifié.


#### Observation mécanique fournie par l'utilisateur

Avec le DVD inséré dans J:, l'utilisateur entend le déplacement de la tête après le mouvement du tiroir, mais ne perçoit pas le bruit du moteur ni de rotation du disque. C'est une observation acoustique, pas une mesure de vitesse : elle ne prouve pas à elle seule une panne du moteur. Associée à la non-détection CD/DVD et à la réponse INQUIRY correcte, elle oriente vers la phase matérielle de reconnaissance/mise en rotation. Les réponses SCSI disponibles ne permettent pas de distinguer alimentation, entraînement, chargement/serrage ou bloc optique. Aucun diagnostic définitif de composant ni changement logiciel n'est effectué.

Un essai matériel discriminant consiste, PC arrêté et alimentation débranchée, à utiliser pour le LG les connexions SATA données/alimentation du graveur ASUS qui fonctionne, puis refaire le même test. Il reste à réaliser par l'utilisateur s'il le souhaite. L'objectif est de comparer des branchements connus fonctionnels sans ouvrir le lecteur ni flasher son firmware. Les travaux d'acquisition restent séparés de cette investigation du lecteur.


### Compléments 51–61 — Raccordement des pregaps et conservation CD-TEXT

Base : commit 63da3257a, worktree non commité. Les contrats OpticalCdTextPack et OpticalCdTextConstants sont ajoutés avant le raccordement du point 53, qui dépend explicitement des propriétés du point 57. Fichiers renommés : `Functions/Media.Drive.Binding.Functions.cs` et `Images/Models/Optical/Optical.Media.Image.Representation.cs` ; types et namespaces conservés. Aucun chemin explicite de projet à adapter trouvé.

BindOptical transmet les modes et offsets des pregaps, raccorde leur source indépendante de sous-canaux à la mécanique et conserve les packs CD-TEXT. Les positions et frontières des secteurs d'un pregap stocké à un offset non contigu sont calculées depuis son propre offset. OpticalReadSession ajoute cette source aux leases existantes et déduplique les sources de fichiers après déroulement des wrappers. Le writer groupé rejette de nouveau les callbacks nuls avant toute création de fichiers. Le lecteur CCD refuse explicitement DataTracksScrambled non nul avant accès IMG : aucun débrouillage improvisé n'est ajouté.

OpticalCdTextPack conserve les seize octets en-tête/payload, les champs de bloc, séquence, double octet et extension de numéro de piste, ainsi que le CRC enregistré nullable. Les représentations optiques, OpticalDiscSession et la reconstruction des pistes audio associées transmettent les packs. Le CCD lit et écrit les entrées de seize octets, dans l'ordre et sans modification ; CDTextLength compte les packs de dix-huit octets. Un CRC présent dans la source MMC est conservé dans le contrat mais ne peut pas être stocké dans le CCD ; après relecture CCD, RecordedChecksum est null, jamais fabriqué. Types réservés et octets multilingues/non textuels restent bruts.

OpticalCdTextReader.ParseMmcResponse est générique et indépendant de Windows : vérification des longueurs annoncées et du nombre de packs, lecture des dix-huit octets et conservation du CRC d'origine, y compris invalide. Aucune commande physique format 5, validation CRC ou interprétation linguistique n'est ajoutée. ReadFullTableOfContents Windows du point 43 n'est pas modifié dans ce lot.

#### Tests et compilation

MediaEngine compile en Debug et Release ; NU1900 préexistant uniquement. Quatorze nouveaux cas permanents dans Optical.CdText.Tests.cs passent dans chaque configuration. Ils vérifient les champs bruts et copie défensive, roundtrip CCD avec/sans packs et blocs distincts, absence de CRC inventé, stockage CCD malformé, réponse MMC avec CRC conservés et remplissage externe, réponses MMC tronquées/mal dimensionnées/trop nombreuses, pregap non contigu après binding avec position mécanique correcte, propriété de session après Dispose, et callback nul refusé avant écriture. Quatre cas CloneCD existants concernés passent également.

Quatre scénarios temporaires sur fichiers passent en Debug et Release : lease du SUB indépendant avec/sans wrapper mécanique puis fermeture effective (réouverture exclusive), exposition des packs via CloneCdReader/OpticalDiscSession, refus des secteurs brouillés avant l'ouverture d'un IMG absent. Leur fichier Optical.CdText.Local.Tests.cs et leurs fichiers de travail sont supprimés après utilisation ; les tests mémoire restent permanents. Les propriétaires ferment flux, sessions et leases par using/await using/finally.

#### Mesure du raccordement mécanique — arbitrage en attente

Banc optique existant complété par Optical.Binding.Benchmark.cs, mode Binding ; aucune campagne FPS. DLL avant issue du commit 63da3257a et identifiée par SHA256, gardée sous Baseline/{Debug,Release}/Optical.Binding.MediaEngine.dll ; DLL après du worktree courant. Banc Release chargeant séparément MediaEngine Debug ou Release, .NET 10.0.16 Windows x64, DOTNET_TieredCompilation=0. Source mémoire synchrone et mécanique sans audio ; secteur stocké de 2352 octets, lectures programme de un ou deux secteurs, même contexte et mêmes opérations mécaniques avant/après. La préparation du document, des délégués et des buffers est hors mesure. A/B/B/A, chauffe puis neuf échantillons de 100000 accès par passage ; colonnes avant/après = moyenne des deux médianes de chaque version. Aucun temps pregap ancien/corrigé n'est comparé, car l'ancien raccordement non contigu est fonctionnellement incorrect.

| Configuration | Secteurs par accès | Avant ns | Après ns | Écart | Allocation octets/appel |
|---|---:|---:|---:|---:|---|
| Debug | 1 | 151.86 | 234.83 | +54.64 % | 104 → 104 |
| Debug | 2 | 242.12 | 373.55 | +54.29 % | 104 → 104 |
| Release | 1 | 27.83 | 24.76 | -11.02 % | 0 → 0 |
| Release | 2 | 38.90 | 40.03 | +2.90 % | 0 → 0 |

Le premier passage Release était dispersé (deux secteurs 35,57 → 53,95 ns) ; il a été repris selon le même protocole. Cet écart initial important n'est pas reproduit et ne peut pas être affirmé comme régression stable. Le coût Debug d'environ +54 % se retrouve dans les deux passages ; les allocations Debug de 104 octets existaient déjà avant cette correction, aucune allocation supplémentaire observée. Release reste à zéro allocation.

Le nouveau découpage appelle les helpers GetOpticalPosition/GetOpticalContiguousLength dans le chemin de lecture. Une décision utilisateur est demandée avant de modifier ce code fourni pour réduire le coût Debug, conformément à sa consigne de signaler les incohérences avant arbitrage. Les statistiques min/moyenne/médiane/max, allocations et empreintes des DLL sont regroupées dans Results/Optical.Binding.Comparison.json pendant ce chantier. Aucun bénéfice de performance n'est revendiqué.

Le défaut BindOptical signalé comme en attente dans le lot précédent est désormais corrigé et testé. Les autres travaux du point 62 (index acquis, acquisition CD-TEXT, MCN/ISRC, multilingue, CDT/CUE, débrouillage, multisessions, LBA négatifs, conversion et App) ne sont pas anticipés. Les anciennes questions sur le constructeur OpticalTrackDescriptor à 22 paramètres et la reconnaissance CDI Q16 ne sont pas résolues par ce lot. Aucun commit.


### CD-TEXT 63-87 - lecture, acquisition et interface (16 decembre 2026)

Base : commit `63da3257a`, modifications non commitees. Les blocs 78-87 finalement fournis remplacent les versions precedentes. Aucun changement dans les machines, Chips, les themes ou les moteurs de rendu. Aucun benchmark ni campagne de jeux : les traitements ajoutes sont hors du chemin critique des secteurs.

Le decodeur commun expose les blocs linguistiques, textes disque/pistes, TOC et intervalles. Les encodages Latin-1, ASCII strict et Shift-JIS sont testes ; les caracteres ou encodages non pris en charge produisent des diagnostics et les packs bruts restent disponibles. Les CRC sont conserves, leur validation ne fabrique aucune donnee. Les metadonnees decodees sont calculees paresseusement. Les fichiers CDT et CUE avec CDTEXTFILE sont lus/ecrits, avec preservation des CRC existants et calcul des seuls CRC absents.

Le transport MMC Windows lit la capacite CD-TEXT, les packs, le MCN et les ISRC. `ReadFullTableOfContents()` reste identique a la version commitee, notamment son allocation paire et la conservation de la longueur reelle. L'acquisition distingue Acquired, Absent, NotSupported et ReadError, independamment pour les metadonnees. Une limitation ou erreur de metadonnees ne bloque pas les secteurs et retire le caractere integralement fidele au resultat. Un CRC CD-TEXT invalide reste dans les packs du resultat et dans CDT ; il est omis du CCD qui ne peut pas le conserver, avec diagnostic explicite. Une erreur de secteur continue d'interrompre la publication atomique. Aucune acquisition multisession ou HTOA n'est ajoutee.

`Optical.CdText.Writer.cs` mutualise la serialisation des packs de dix-huit octets avec CdText.File.cs et CDI. Le lecteur CDI place les packs reconnus uniquement dans le contrat commun ; les donnees de disque non reconnues et les blocs variables de piste sont conserves sous leurs cles natives. Le writer CDI les restitue, verifie les limites des blocs et refuse les representations contradictoires. Les protections BIN/CUE, GDI et ISO, y compris les convertisseurs intermediaires, evitent la perte silencieuse de donnees natives. Les autres champs des descripteurs sont conserves.

L'inspecteur optique affiche MCN/ISRC, metadonnees declarees, tous les blocs linguistiques et les informations de la piste selectionnee. Sans packs, aucune section CD-TEXT inutile n'est ajoutee. Les diagnostics techniques utilisent les templates communs exposes par OpticalCdTextDiagnostics et sont localises dans App ; les erreurs de decodage de caracteres ont un diagnostic commun independant du texte systeme. Le fichier des cles est renomme `Disk.Image.Resource.Keys.cs`, sans changement du type. Les autres fichiers touches precedemment conservent leur nommage a points.

Argos genere les nouvelles traductions. Audit XML : 68 nouvelles cles presentes dans chacune des 29 cultures, parametres de formatage identiques, cinq invariants exclusivement dans 00-Base (UPC/EAN, Lead-out, ISO-8859-1, ASCII, Shift-JIS). Les traductions francaises ont ete revues et corrigees. Cette verification de completude ne constitue pas une relecture linguistique manuelle des autres langues.

#### Validation ciblee

111 cas distincts valides en Debug et Release : 15 contrats/CCD, 16 decodage/CDT/CUE, 10 protections et validation des blocs CDI, trois presentation/localisation, 43 commandes SCSI, quatre scenarios CloneCD existants et 20 scenarios temporaires sur fichiers. Verifications : absence de CD-TEXT, langues independantes, selection de piste, diagnostics parametres localises, CUE/CDT vers CDI, CDI vers CDI, conservation exacte des packs/CRC (dont invalides) et champs natifs de piste, refus d'un descripteur tronque, continuation de l'acquisition en cas de metadonnees absentes/non prises en charge/en erreur, refus des secteurs incomplets.

Les tests App chargeaient initialement l'ancienne DLL sans RID. Ils ont ete repris avec la DLL App win-x64 du build courant, sans recompilation des projets inchanges. Le test de troncature attend desormais le type InvalidDataException effectivement prevu par le lecteur. Les sept cas concernes passent apres correction ; les autres resultats Debug restent applicables. Release : 111/111 dans un passage. Les 91 cas permanents restent en place. Le fichier temporaire `Optical.Metadata.Local.Tests.cs` et ses dossiers propres sont retires apres utilisation ; le test physique reutilisable est conserve. Flux et sessions sont fermes dans using/finally.

Build App Debug termine avec succes via `scripts/local-building.cmd --building=debug --modules=0` ; build Release via la commande equivalente. MediaEngine compile dans les deux configurations. L'exemple, le lanceur et l'updater font partie de la preparation standard ; aucun module supplementaire demande. Un avertissement NU1900 provenant du cache NuGet du projet Sega est encore emis lors de la construction du projet de tests avec BuildProjectReferences=false ; il ne correspond pas a une vulnerabilite identifiee. Aucun commit.

#### Essais physiques CD-TEXT sur K:

Le graveur ASUS BW-16D1HT annonce la prise en charge CD-TEXT. Les trois CD successivement inseres pendant ce lot repondent tous correctement a READ TOC format 5 avec `00020000` : zero pack, zero erreur. Premier disque : MCN absent, ISRC piste 1 FRX260000130. Deuxieme : MCN 5099766572017, ISRC CAC229700105. Troisieme : MCN 5099766429311, ISRC absent. Ces absences sont distinctes d'une erreur ou d'une fonction non prise en charge.

La reception physique de packs CD-TEXT reste a valider avec un disque en contenant reellement. Les tests MMC injectes couvrent notamment une grande reponse, les reponses tronquees et les limitations du lecteur. Aucune acquisition physique complete n'est revendiquee a partir de ces seules lectures de metadonnees. L'interface est verifiee au niveau du presenter et de ses sections, pas par une inspection visuelle manuelle de chaque langue.

L'arbitrage de performances Debug du point 53 reste distinct et en attente ; ce lot CD-TEXT ne modifie pas ce chemin. Concernant le lecteur LG J:, l'utilisateur a precise que le changement des cables SATA/alimentation avait deja ete tente auparavant sans effet : il n'est plus propose comme etape a effectuer.


#### Premiere lecture physique CD-TEXT positive - 16 decembre 2026

Surveillance automatique des changements de disque sur K:, reutilisant le test physique Release existant, sans recompilation. Un disque identifie par son texte comme Michael Jackson, HIStory - PAST, PRESENT AND FUTURE - BOOK I, a fourni une reponse MMC de 940 octets : en-tete de quatre octets et 52 packs de dix-huit octets. Les 52 CRC enregistres sont valides. Le decodeur commun produit un bloc linguistique et aucun diagnostic. ISRC piste 1 : USSM18200001 ; la commande MCN renvoie une absence, ce qui ne remet pas en cause les packs CD-TEXT acquis. SHA256 de la reponse MMC : `2802e9124e63ceffe260b5e2d572ca7319c37013bb1275e4e39c32e17596e3d2`.

Ce resultat leve la reserve concernant la reception et le decodage de packs CD-TEXT sur un disque physique. Il ne constitue pas un essai d'acquisition integrale des secteurs ni une inspection visuelle de l'interface. Les disques precedents renvoyaient une absence de CD-TEXT, distincte d'une erreur. Le script de surveillance reste temporaire et reutilise le transport existant ; aucun changement de production ni commit.


### Corrections de l'audit a9161322 - 16 decembre 2026

Base : a9161322b, worktree non commite. Cette section remplace les comportements du lot precedent concernant les CRC invalides, l'indicateur de fidelite et les diagnostics textuels.

#### Conservation et verification des metadonnees

L'acquisition CloneCD conserve tous les paquets CD-TEXT de seize octets dans le CCD, meme si un CRC source est invalide. Dans ce cas, elle produit egalement un CDT complementaire contenant tous les paquets originaux de dix-huit octets, CRC inclus et inchanges. IMG, SUB, CDT et CCD appartiennent a la meme publication atomique ; le CCD reste publie en dernier. Aucun paquet n'est exclu et aucun CRC present n'est recalcule. Le refus ajoute au point 75 est retire conformement a la decision utilisateur. Un diagnostic de lecture signale les CRC invalides ; PreservationDiagnostic decrit la limite du CCD et la conservation des originaux dans le CDT.

State et Diagnostic de OpticalMetadataAcquisition decrivent toujours la lecture initiale. VerificationState et VerificationDiagnostic conservent separement le resultat de la verification finale, y compris son erreur, sans ecraser le diagnostic initial ni celui du format de sortie. La lecture des secteurs et leur publication continuent lorsque la verification des metadonnees est indisponible. Un changement effectif des paquets reste un changement de disque et interrompt la publication, sans modification de cette regle.

IsFullyFaithful est remplace par HasCompleteMetadata, dont la portee est exclusivement la disponibilite des metadonnees et de leur verification. Il ne garantit pas la fidelite complete des secteurs ou de l'ensemble du disque. Le consommateur du test physique est adapte ; aucun alias ni mecanisme de migration n'est ajoute.

#### DBCC et diagnostics structures

Le decodeur controle la coherence du DBCC dans tous les paquets du bloc, y compris les informations de taille, ainsi que sa compatibilite avec le jeu de caracteres declare pour les textes 0x80-0x85. Les autres types de paquets conservent leur interpretation documentee. Les donnees brutes ne sont jamais modifiees en cas d'incoherence. Les donnees japonaises des tests portent desormais le DBCC dans tous leurs paquets, sans changement des textes attendus.

Reference : IEC 60908:1999, section 26.2.2.1.4.1 et section des informations de taille (pages imprimees 101 et 111), copie consultable sur [Audio Union](https://audio-union.com/wp-content/uploads/2023/02/Red-Book-Audio-Recording-Compact-Disc-Digital-Audio-System-IEC-60908-Second-Edition-1999-02-ISBN-2-8318-4638-2.pdf).

OpticalCdTextMetadata.Diagnostics contient maintenant des OpticalCdTextDiagnostic : code enumere, arguments types, numero de bloc et type de paquet eventuels. Les erreurs internes de decodage transportent ces donnees ; l'interface ne reconstitue plus leur sens depuis une phrase anglaise. Les cles et leur association aux codes sont centralisees dans Disk.Image.Resource.Keys.cs. Le presentateur n'utilise plus d'expression reguliere ni de cle de diagnostic ecrite directement dans ses methodes. Les anciens templates anglais de decodage devenus inutiles sont retires ; les diagnostics techniques d'entree-sortie encore utilises restent internes a MediaEngine.

#### Reprise des traductions

Le controle precedent comptait les cles mais ne suffisait pas a etablir leur qualite linguistique. Les 68 nouveaux textes francais ont ete repris dans leur contexte ; le diagnostic DBCC ajoute une 69e cle. Argos a ete utilise sur des phrases completes, puis les libelles musicaux et termes techniques ont ete corriges manuellement dans toutes les langues : piste audio, interprete, auteur, compositeur, arrangeur, genre, indicateurs, paquets, metadonnees et identifiants. Les erreurs de MCN, noms d'encodage, parentheses, parametres perdus et repetitions absurdes ont ete corrigees. Les diagnostics ont ete relus et corriges, notamment integralement en francais, arabe, hebreu, japonais, coreen, turc, ukrainien, chinois simplifie et chinois traditionnel. Le chinois traditionnel utilise ses propres graphies, sans mention parasite du chinois simplifie.

Audit XML : 69 nouvelles cles dans chacune des 29 cultures ; cles uniques, parametres et accolades valides, aucune repetition parasite detectee. Les cinq valeurs invariantes restent uniquement dans 00-Base. Les autres textes de l'application ne sont pas modifies. Les metadonnees anglaises et les textes originaux du disque ne sont pas traduits ou reecrits.

#### Validation logicielle

App et MediaEngine compilent en Debug et Release avec les scripts locaux habituels, sans modules supplementaires. Les executables sont presents sous build/Debug/Retro Media Lab/retromedialab.exe et build/Release/Retro Media Lab/retromedialab.exe. Le build Debug a connu une nouvelle tentative de copie MSB3026 pendant l'utilisation transitoire d'une DLL par les tests ; le script s'est termine avec succes. Aucun changement de production n'est effectue pour masquer cet avertissement. Le projet de tests emet encore son avertissement NuGet NU1900 en cache pour Sega ; aucune vulnerabilite determinee n'est annoncee.

115 cas cibles valides en Debug et Release : les 91 cas permanents anterieurs concernes, six nouveaux cas DBCC, six nouveaux cas de conservation des etats/diagnostics et douze scenarios d'acquisition sur fichiers. Les nouveaux cas memoire restent permanents. Les douze scenarios sur fichiers couvrent CCD et CUE avec CRC valides ou partiellement invalides, verification reussie, erreur de lecture finale et fonction indisponible a la verification. Ils controlent les octets du CCD, la copie exacte des paquets et CRC dans CDT, la liste des fichiers publies et les trois diagnostics independants.

Optical.Metadata.Acquisition.Local.Tests.cs et ses dossiers propres ont ete supprimes apres utilisation. Les flux sont fermes dans using/finally. Le test physique reutilisable est conserve et controle maintenant egalement le nombre et les seize octets de chaque paquet effectivement stocke dans le CCD. Aucun benchmark ni campagne de jeux ne sont lances pour ce traitement de metadonnees hors lecture critique des secteurs.

#### Limites convenues et controle physique

L'interpretation des champs natifs de piste CDI reste explicitement reportee par l'utilisateur, jusqu'a une description documentee et verifiee. Leur conservation brute sans perte reste en place ; aucun decodage hypothetique n'est ajoute.

L'acquisition physique complete de HIStory sur K: avec le code corrige a reussi en 161,446 s : 15 pistes, 758 226 000 octets IMG et 30 948 000 octets SUB. Les 52 paquets CD-TEXT sont conserves exactement sur leurs 16 octets dans le CCD ; la verification finale est reussie. Le MCN est absent et les ISRC des 15 pistes sont acquis. HasCompleteMetadata vaut true. La relecture physique CD-TEXT confirme 52 paquets, aucun CRC invalide, un bloc et aucun diagnostic avec le controle DBCC. Les fichiers d'acquisition temporaires ont ete supprimes par le test apres fermeture des ressources.
