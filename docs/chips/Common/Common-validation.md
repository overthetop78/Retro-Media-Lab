# Exécution de l’audit Common

Référence impérative : Common-audit.md, conservé sans reformulation. Ordre numérique. Aucun algorithme CPU à modifier. Nomenclature composant.fonction.sous-fonction pour fichiers et types concernés.

- [x] 1. Réorganisation initiale sans changement de comportement.
  - [x] Déplacer Common/Compilation/X64 vers Common/Dynarec/X64/Services ; modifier namespaces et références dans src et tests.
  - [x] Répartir X64Emitter en X64.Emitter.cs, X64.Emitter.Arithmetic.cs, X64.Emitter.Memory.cs, X64.Emitter.Control.cs, X64.Emitter.Simd.cs et X64.Emitter.Exception.cs ; types imbriqués dans X64.
  - [x] Créer X64/Enums/X64.Register.cs, X64.Width.cs, X64.Arithmetic.cs, X64.Shift.cs, X64.Unary.cs, X64.Bit.cs et X64.Condition.cs ; actualiser les appelants.
  - [x] Déplacer Common/Memory/Register16.cs vers Common/Registers/Register16.cs et actualiser les imports des utilisateurs du registre commun.
  - [x] Consigner les contrôles de réorganisation dans ce fichier.
- [x] 2. Contrats et infrastructure génériques.
  - [x] Créer Enums/Native.Architecture.cs et Native.CallingConvention.cs : architectures x86/x64/Arm64 et ABI Windows/Linux distinctes.
  - [x] Créer Interfaces/Native.CodeBuffer.Interface.cs et Native.ExecutableMemory.Interface.cs : émission/patch, adresse/longueur/protection/publication/libération.
  - [x] Créer Services/Native.CodeBuffer.cs : buffer extensible contrôlé, écritures little-endian, copie Span et patch borné, sans substitution initiale de l’encodeur x64.
  - [x] Créer Services/Native.Platform.cs : détection architecture/ABI hôte sans activer de backend CPU.
  - [x] Ajouter Shared/NativeInfrastructureTests.cs : croissance, écritures, patchs, copie sur soi-même et sélection plateforme ; consigner les résultats.
- [x] 3. Mémoire exécutable et encodeur existant.
  - [x] Créer Services/Native.ExecutableMemory.cs : propriétaire SafeHandle, écriture bornée, publication irréversible RW vers RX et prêt protégé par DangerousAddRef.
  - [x] Créer Platforms/Windows/Windows.ExecutableMemory.cs : VirtualAlloc RW, VirtualProtect RX, FlushInstructionCache, VirtualFree.
  - [x] Créer Platforms/Linux/Linux.ExecutableMemory.cs : mmap RW, mprotect RX, munmap, __clear_cache ARM64.
  - [x] Créer Platforms/Windows/Windows.Unwind.cs : extraire inscription/désinscription existantes, sans changer le format des tables.
  - [x] Modifier X64/Services/X64.CodeBuffer.cs pour réutiliser le propriétaire mémoire et Windows.Unwind, en conservant les baux et l’ABI Windows x64.
  - [x] Étendre Shared/NativeInfrastructureTests.cs aux protections/bornes/durée de vie ; réutiliser X64UnwindTests.
  - [x] Inscrire dans ce relevé l’étude du regroupement des allocations.
  - [x] Créer CPU/Motorola/M68000/Execution/Compilation/M68000.X64.CompilationContext.cs : déplacer les cinq paramètres 68000, modifier les signatures des émetteurs 68000 sans changer leurs opérations.
  - [x] Modifier X64.Emitter*.cs pour retirer ces cinq propriétés et autoriser la spécialisation ; conserver StackBytes car il décrit la pile hôte, utilisée aussi par le Z80.
  - [x] Créer Shared/CommonGenerationTemporary/ avec copie figée sous X64Baseline et CommonGenerationTemporaryTests.cs : comparer octets et temps de génération du même lot, cinq répétitions alternées.
  - [x] Modifier Native.CodeBuffer.cs pour un patch octet borné ; essayer uniquement le stockage extensible dans X64.Emitter.cs, puis mesurer séparément Debug/Release et retirer si défavorable.
  - [x] Essayer séparément les écritures entières directes puis Append par Span dans X64.Emitter.cs ; conserver seulement les variantes bénéfiques et identiques en octets.
  - [x] Inscrire les résultats et les cas déjà optimisés (sauts/déplacements) dans ce relevé.
  - [x] Supprimer Shared/CommonGenerationTemporary/ et CommonGenerationTemporaryTests.cs après consolidation ; conserver les tests de non-régression utiles dans NativeInfrastructureTests.cs.
- [x] 4. Générateurs x86 et ARM64.
  - [x] Créer X86/Enums/X86.Register.cs, X86.Condition.cs, X86.Arithmetic.cs et X86/Services/X86.Emitter*.cs : registres 32 bits, calculs entiers/binaires, mémoire ModRM/SIB bornée, pile/appels/sauts/labels et SSE scalaire/vectoriel, sans activation CPU.
  - [x] Créer Arm64/Enums/Arm64.Register.cs, Arm64.Condition.cs et Arm64/Services/Arm64.Emitter*.cs : registres W/X, immédiats, calculs entiers/binaires, accès mémoire, pile 16 octets, appels/sauts/fixups, FP scalaire et NEON.
  - [x] Ajouter les opérations SSE scalaires manquantes à X64.Emitter.Simd.cs avec tests d’octets, sans modifier les appels existants.
  - [x] Créer Models/Native.Abi.cs et Platforms/{Windows,Linux}/{Windows,Linux}.{X86,X64,Arm64}.Abi.cs : registres arguments/volatils/préservés, alignement, espace réservé et emplacement des arguments entiers.
  - [x] Ajouter les contrôles d’encodage et d’ABI dans Shared/NativeInfrastructureTests.cs et consigner les plateformes réellement exécutées.
  - [x] Créer Platforms/Linux/Linux.Unwind.cs avec enregistrement/désenregistrement de CFI DWARF fourni par l’appelant et durée de vie explicite ; valider sur Linux disponible, sinon laisser non validé sans activer de backend CPU.
- [x] 5. Autres composants.
  - [x] Créer Shared/CommonMemoryTemporaryTests.cs et Shared/ArrayPointerBaselineTemporary.cs : figer le pointeur initial et mesurer le coût des indexations/copies avant correction, Debug/Release, valeurs identiques.
  - [x] Modifier Common/Memory/ArrayPointer.cs : refuser les types contenant des références dans la vue brute, contrôler les débordements de taille/position/index et des déplacements sans interdire les positions négatives temporaires utilisées comme pointeurs.
  - [x] Étendre Shared/NativeInfrastructureTests.cs aux bornes, casts, copies indépendantes, références managées et registres High/Low ; conserver les tests de non-régression utiles.
  - [x] Ajouter dans ce relevé l’analyse BytePageMap : tableaux partagés, modifications directes existantes et invalidations ; ne modifier que les contournements avérés.
  - [x] Ajouter dans ce relevé la validation Register16 (taille/représentation/High/Low), sans réécriture inutile.
  - [x] Ajouter au banc temporaire la comparaison des accès littéraux Debug natif/IL dynamique/table statique ; consigner la nécessité ou non du mécanisme, sans modifier les CPU ou le VDP pour compenser Common.
  - [x] Consigner les mesures et supprimer Shared/CommonMemoryTemporaryTests.cs et Shared/ArrayPointerBaselineTemporary.cs après validation.
- [x] 6. Mutualisation.
  - [x] Compléter ce relevé avec les appelants M68000/Z80/SH2/SH4/ARM7, les services déjà mutualisés et les mécanismes transférables, en distinguant les caches dynamiques des blocs immuables.
  - [x] Consigner explicitement les extractions non appliquées lorsque leur substitution changerait les contrats, les ABI ou la gestion mémoire des CPU ; ne pas créer de backend CPU hors périmètre.
- [x] 7. Validation finale.
  - [x] Créer Shared/CommonExecutionTemporaryTests.cs et Shared/BeforeCodeBufferTemporary.cs : comparer le buffer exécutable HEAD au buffer commun actuel sur le même code natif et la même durée, Debug/Release ; consigner les chiffres et supprimer ces sources.
  - [x] Compléter ce relevé avec les contrôles ciblés Common définitifs (Windows x64/x86 et Linux x64), sans relancer les suites hors périmètre.
  - [x] Créer artifacts/common-validation/ avant/ et après/ pour les assemblies isolées, et baseline.targets généré depuis les fichiers suivis de HEAD ; compiler uniquement Chips et Sega en Debug/Release, sans toucher les sources de production pour reconstruire la référence.
  - [x] Créer un banc temporaire dans le projet de tests machine existant : six références SG1000/MS/GG/MD/MegaCD/32X, paramètres identiques, chauffe et fenêtres fixes, sorties FPS/PCM/images/cycles/états ; utiliser les sauvegardes disponibles et des séquences déterministes pour les autres familles.
  - [x] Exécuter les comparaisons avant/après Debug/Release interpréteur/dynarec, consigner tous les résultats et les limites de scènes dans ce relevé.
  - [x] Supprimer les sources, cibles MSBuild et binaires temporaires après consolidation ; conserver les références de reprise utiles et les résultats dans docs.

Les groupes non détaillés ne sont pas exécutables en l’état : leurs actions concrètes seront précisées avant réalisation, après la dernière action achevée. Les plateformes non exécutées seront distinguées des encodages vérifiés.

## Réorganisation

- Chips Debug et Release : compilation réussie ; avertissements existants, notamment NU1900.
- 22 contrôles ciblés Debug réussis : X64UnwindTests et PeripheralChipTests.
- Chaque ligne des membres de l’encodeur initial a été retrouvée après déplacement et qualification des types. Aucun changement de corps, calcul ou instruction émise.
- Mesures et six familles machine encore à réaliser au point 7 : aucune neutralité mesurée revendiquée.

## Contrats génériques

Trois tests autonomes réussis : croissance/écritures little-endian/patchs bornés, copie du buffer vers lui-même avec réallocation, sélection de l’ABI du processus. Aucun backend CPU activé.

## Mémoire exécutable

20 contrôles Debug réussis (NativeInfrastructureTests et X64UnwindTests). Exécution Windows x64 uniquement ; Linux et ARM64 non exécutés. Le test du bloc hôte contrôle publication, écriture interdite après RX, exécution retournant 42, durée de vie pendant un bail et rejet après fermeture. Les cas unwind existants restent réussis.

Regroupement des allocations : non appliqué. Des blocs partageant des pages RX imposeraient des générations et des baux par page pour ne jamais rendre inscriptible du code actif. L’audit demande une étude ; les allocations séparées restent la référence de sécurité, sans activation non mesurée d’un pool.

## Mesures indépendantes de génération

Lot fixe de 64 groupes : immédiat 64 bits, lecture mémoire, addition, saut avec patch et quatre octets Append. 1 889 octets identiques ; 1 000 chauffes, cinq paires alternées de 4 000 générations, tiering désactivé. Temps médian par bloc.

| Candidat indépendant | Debug avant/après ns | Release avant/après ns | Décision |
| --- | --- | --- | --- |
| Buffer extensible seul | 28 073,850 / 74 607,875 (+165,76 %) | 5 696,500 / 8 307,000 (+45,83 %) | Substitution retirée, List conservée |
| Écritures entières directes sur List | 28 186,375 / 30 147,525 (+6,96 %) | 6 008,525 / 5 420,325 (-9,79 %) | Retirées : défavorables en Debug |
| Append par copie Span, seul | 28 865,350 / 26 682,675 (-7,56 %) | 5 838,875 / 5 552,375 (-4,91 %) | Conservé ; gain Debug, Release dans une dispersion plus large |

Le buffer générique reste disponible pour les nouveaux encodeurs ; il n’est pas présenté comme une optimisation de l’encodeur x64.

## Références techniques

- [VirtualAlloc](https://learn.microsoft.com/en-us/windows/win32/api/memoryapi/nf-memoryapi-virtualalloc) et [FlushInstructionCache](https://learn.microsoft.com/windows/win32/api/processthreadsapi/nf-processthreadsapi-flushinstructioncache).
- [mmap/munmap](https://man7.org/linux/man-pages/man2/mmap.2.html), [mprotect](https://man7.org/linux/man-pages/man2/mprotect.2.html).
- [GCC __clear_cache](https://gcc.gnu.org/onlinedocs/gcc/Other-Builtins.html) : dépendance libgcc_s à valider sur Linux ARM64.

Séries triées ns/bloc conservées :
- Stockage Debug A : 26470.275;26932.825;28073.850;28536.150;30792.225 ; B : 73194.125;73857.400;74607.875;74699.300;75527.150.
- Stockage Release A : 5286.525;5445.025;5696.500;5903.875;9951.125 ; B : 8020.275;8105.650;8307.000;8348.000;8806.375.
- Entiers Debug A : 27134.625;27574.075;28186.375;28202.625;30276.100 ; B : 29207.775;29789.175;30147.525;30606.900;30781.325.
- Entiers Release A : 5489.150;5571.575;6008.525;6451.375;12061.950 ; B : 5287.775;5299.425;5420.325;5801.825;5982.425.
- Append Debug A : 27302.525;28719.225;28865.350;29387.875;30352.975 ; B : 26060.100;26340.300;26682.675;26810.425;27200.850.
- Append Release A : 5362.850;5536.400;5838.875;5948.975;10332.775 ; B : 4865.850;5397.225;5552.375;5883.550;6463.975.

ToArray : les CPU conservent les octets pour leur propre code et leurs diagnostics ; suppression aveugle exclue. Les nouveaux encodeurs pourront publier WrittenSpan directement sans tableau intermédiaire. Les sauts connus choisissent déjà rel8 lorsque possible et sinon rel32 ; les fixups réservés restent rel32 afin de ne pas déplacer les offsets déjà enregistrés. Les accès mémoire utilisent déjà disp8/disp32 ; supprimer disp8=0 modifierait les offsets et exige une mesure distincte non combinée aux essais de stockage.

Les cinq tests NativeInfrastructureTests passent après retrait des sources de mesure temporaires ; Append et fixups disposent d’un contrôle permanent. Le contexte d’émission 68000 compile. Les contrôles machine et performances d’intégration restent au point 7.

## Encodeurs et ABI — validations en cours

- 12 contrôles ciblés réussis en Debug x64 puis dans un processus x86 imposé par VSTest /Platform:x86. Le test vérifie explicitement l’architecture attendue via RML_NATIVE_TEST_ARCH=X86.
- x86 : encodage entier, ModRM/SIB, pile, SSE, x87, labels/fixups ; exécution effective avec deux arguments sur la pile, préservation EBX et callback managé cdecl.
- x64 : encodage SSE avec registres étendus ; exécution effective d’un callback managé avec shadow space aligné et table unwind.
- ARM64 : octets vérifiés pour immédiat, arithmétique, mémoire positive/négative, FP scalaire, NEON, pile, branches avant/arrière. Aucune exécution ARM64 revendiquée sur l’hôte x64.
- Les descripteurs ABI couvrent les appels scalaires à prototype fixe, le placement des arguments entiers, les registres FP d’arguments, les registres préservés/réservés et la taille de pile alignée. Ils ne prétendent pas abaisser les agrégats ou varargs. En x86, le résultat FP ABI passe par x87 ; l’émetteur propose FLD/FST(P).
- Linux x86 reste une préparation sans activation d’un runtime ou backend CPU.
- WSL Ubuntu-26.04 existe (x86_64), mais ne fournit pas dotnet dans le PATH. Installation du runtime .NET 10 demandée à l’utilisateur ; aucun contournement ni installation improvisée.
- Linux.Unwind possède son image .eh_frame et emprunte le code jusqu’à désinscription. Le compilateur appelant doit fournir les CIE/FDE corrects, déjà relocalisés en adresses absolues ; ce service ne génère pas une CFI arbitraire.

Références : [Intel SDM volume 2](https://cdrdv2-public.intel.com/843847/253666-sdm-vol-2a-dec-24.pdf), [Arm A64](https://support.arm.com/documentation/100076/0100/A64-Instruction-Set-Reference/A64-General-Instructions?lang=en), [AAPCS64](https://github.com/ARM-software/abi-aa/blob/main/aapcs64/aapcs64.rst), [Windows ARM64 ABI](https://learn.microsoft.com/en-us/cpp/build/arm64-windows-abi-conventions?view=msvc-170), [Windows x64 ABI](https://learn.microsoft.com/en-us/cpp/build/x64-calling-convention?view=msvc-170), [System V AMD64](https://gitlab.com/x86-psABIs/x86-64-ABI/-/blob/master/x86-64-ABI/low-level-sys-info.tex).

## État final pour la revue externe

- Les points 1 à 7 ont été traités ; résultats et limites détaillés ci-dessous. Le périmètre couvre Common entier, avec seulement les raccordements nécessaires hors Common.
- Contrôles Windows x64/x86 et Linux x64 réussis en Debug et Release. ARM64 : encodage vérifié, aucune exécution matérielle effectuée.
- Les 24 configurations machine conservent leurs signatures PCM, image, cycles et état avant/après. La dispersion des FPS interdit d’attribuer tous les écarts au code Common.
- Sources, scripts, binaires temporaires et BMP intermédiaires supprimés ; PNG natifs, sauvegardes et mesures conservés. Aucune compilation ou campagne supplémentaire après nettoyage.
- Aucun commit créé. Aucun nouveau backend CPU activé ; aucun algorithme des CPU ou puces consommateurs modifié.

## Installation Linux autorisée

- [x] Installer le runtime Linux x64 .NET 10 dans /opt/dotnet avec le script officiel Microsoft ; créer /usr/local/bin/dotnet.
- [x] Ajouter à Shared/NativeInfrastructureTests.cs le contrôle Linux.Unwind nécessaire, puis exécuter les contrôles ciblés sous Ubuntu en réutilisant les assemblies compilées.
- [x] Mettre à jour ce relevé avec la version installée et les résultats Linux.

- [x] Installer le SDK Linux .NET 10 dans /opt/dotnet pour disposer du lanceur VSTest Linux : le lanceur du SDK Windows retourne BadImageFormatException sous Linux.

## Résultats Linux — 6 décembre 2026

Installation autorisée par l’utilisateur : Ubuntu-26.04 WSL, x86_64. Runtime Microsoft.NETCore.App **10.0.15**, SDK **10.0.404**, installés dans `/opt/dotnet`, commande `/usr/local/bin/dotnet`. Le SDK a été nécessaire pour obtenir le lanceur VSTest Linux : celui du SDK Windows retourne BadImageFormatException. Dépendance `libicu78` installée ; aucune désactivation de la globalisation. Les scripts d’installation temporaires sont supprimés par trap après exécution. Procédure : [script officiel Microsoft](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-install-script).

Assemblies existantes réutilisées, compilation ciblée du projet de tests pour ajouter le contrôle DWARF ; aucun build global.

| Configuration Linux x64 | Résultat du filtre NativeInfrastructureTests | Durée de suite (pas une mesure de performance du composant) |
| --- | --- | --- |
| Debug | 13 réussis, 0 échec | 55 ms |
| Release | 13 réussis, 0 échec | 80 ms |

Dans chaque passage, 11 méthodes exécutent les contrôles communs/Linux ; les deux méthodes réservées à l’exécution Windows x86 et au callback Windows x64 quittent sur leur garde de plateforme. Elles ne constituent pas une validation Windows supplémentaire.

Contrôles Linux effectifs : allocation mmap RW, écriture bornée, publication mprotect RX, refus d’écriture après publication, appel natif retournant 42, durée de vie maintenue pendant un emprunt, rejet après fermeture. Le contrôle DWARF vérifie le rejet d’un enregistrement tronqué, l’inscription d’une CIE/FDE absolue valide, sa recherche par `_Unwind_Find_FDE` et son adresse de fonction, l’exécution du code avec propriétaire fermé mais emprunt actif, puis l’absence de FDE après désinscription. Il ne prétend pas effectuer un déroulement complet d’une pile de callbacks ni valider ARM64.

Installation et dépendance Linux résolues. Aucun nouveau backend CPU activé et aucun commit créé.

## Point 5 — essais ArrayPointer

Référence figée en source temporaire avant modification ; cinq paires alternées, quatre chauffes, 1 032 192 lectures par passage (copies de vue +16 et 1008 indices), valeurs identiques, tiering désactivé. Première variante : calcul d’adresse en long puis conversion contrôlée, sans test de type par lecture.
- Debug ns/lecture : A 11.279;11.350;11.484;11.920;12.183 ; B 11.464;11.663;12.000;12.292;12.521 ; médianes 11.484 / 12.000 (+4,49 %).
- Release ns/lecture : A 0.457;0.457;0.460;0.461;0.471 ; B 0.854;0.856;0.856;0.861;0.864 ; médianes 0.460 / 0.856 (+86,34 %).
- Variante non retenue en l’état. Essai suivant : index en arithmétique int contrôlée, sans supprimer la correction du débordement.

### ArrayPointer — variante retenue

- Index : `checked(_position + index * Unsafe.SizeOf<T>())`, suivi du Slice borné existant. Aucun test de type par accès. Construction : rejet des références managées et calcul de taille/position contrôlé. Déplacements : conversion contrôlée sans interdire les positions négatives temporaires. Pas d’ajout de champ ni de taille de structure.
- Release ns/lecture A : 0.454;0.456;0.456;0.458;0.459 ; B : 0.438;0.440;0.441;0.442;0.447 ; écart médian -3,19 %.
- Debug ns/lecture A : 11.064;11.347;13.498;13.674;14.140 ; B : 10.667;11.082;11.322;11.878;12.986 ; écart médian -16,12 %. Dispersion plus large : ne pas assimiler cet écart à un gain global du VDP ou des machines.
- Fidélité : checksum identique au pointeur figé, copie de vue indépendante, écritures dans le même tableau, indices négatifs valides après déplacement, Cast non aligné, différence/comparaison de pointeurs dans la même allocation et rejet des indices qui bouclaient par débordement. Les types utilisés dans le dépôt sont byte/short/ushort/int/uint et ObjectInfo (quatre ushort, sans référence). Les comparaisons entre allocations distinctes restent sans ordre stable garanti, comme des comparaisons de pointeurs étrangers ; aucun changement spéculatif de leurs appelants.
- Première exécution : le test de références managées a détecté que la substitution du constructeur n’avait pas été appliquée (motif incomplet dans le script). Le constructeur a été corrigé ; les deux tests ArrayPointer réussissent ensuite en Debug et Release. Aucun résultat attendu modifié pour masquer l’échec.

### BytePageMap — partage et invalidation

Aucun changement de code retenu : les deux accès directs à Pages dans SmsCartridge.GetNativeMemory sont des lectures. Les mappers modifient les vues via l’indexeur, qui compare Memory et appelle le callback après une modification réelle. Les tableaux ne doivent pas être clonés : ils sont partagés entre SegaBoard et SmsCartridge.

Deux écritures par propriétaire identifiées :
- SegaBoard.MapFlatZ80Memory affecte _writeMap directement. Ses appelants SC-3000/SF-7000 conservent le même ramStart ; les changements dynamiques SF-7000 modifient la visibilité IPL et passent aussi par l’indexeur z80_readmap pour les pages de lecture concernées, qui invalide la génération native. Les écritures réassignées à l’identique n’exigent pas d’invalidation supplémentaire.
- Array.Clear(_readMap/_writeMap) intervient dans le finally de destruction après Dispose du Z80 : aucun bloc vivant ne doit continuer à les utiliser.

Le test permanent vérifie le partage effectif, le callback sur changement de vue, son absence sur vue identique et sa présence à la suppression. Le tableau public reste une API empruntée : une mutation externe arbitraire ne peut pas être interceptée par un Memory<byte>[] ; aucune garantie fictive n’est annoncée pour un appelant externe ignorant ce contrat. Les usages actuels examinés ne nécessitent pas de modifier les algorithmes CPU. Aucun coût d’accès ajouté, aucun clonage.

### Register16

Déjà déplacé au point 1. Test réussi : taille Marshal de deux octets, lecture 0xABCD (High=AB, Low=CD), écriture indépendante des moitiés et conversions ushort. Aucun algorithme à remplacer ; disposition séquentielle Pack=1 inchangée. Les plateformes cibles de l’audit sont little-endian.

### NativeLiteralAccessor

Deux clients actuels : table de dispatch 68000 et table d’attributs VDP. L’IL dynamique n’est créé qu’une fois et fournit un getter optimisé hors des options MinOpts du module Debug ; ce n’est pas une génération d’IL à chaque lecture.

Essai Debug indépendant : même literal uint[16], getter dynamique existant contre détenteur d’un tableau statique avec getter AggressiveOptimization, deux millions de lectures par passage, cinq paires alternées, contenu identique.
- IL ns/lecture : 8.292;8.703;9.988;10.008;10.721.
- Table statique : 10.991;12.110;13.557;13.725;13.992.
- Médianes 9.988 / 13.557 (+35,74 %) : remplacement non retenu. La création dynamique reste justifiée dans l’implémentation Debug actuelle. Le mécanisme est absent du Release ; pas de benchmark Release sans chemin correspondant. Aucun CPU/VDP modifié pour compenser ce résultat.

## Point 6 — inventaire de mutualisation

| Client / fichiers | Déjà commun | Parties génériques identifiées et limite de substitution |
| --- | --- | --- |
| M68000/Execution/Compilation/* | X64.Emitter, X64.CodeBuffer, Native.ExecutableMemory et Windows.Unwind | Les cinq options de compilation invitées ont été sorties dans M68000.X64.CompilationContext. Émission scalaire et octets d’unwind conservés ; pas de nouvelle ABI CPU. |
| Z80/Instruction/Compilation/* | X64.Emitter et X64.CodeBuffer | StackBytes est le suivi générique de pile hôte ; il reste dans l’encodeur. Les cycles, callbacks de bus et choix de registres invités restent au Z80. |
| SH2/Compilation/Sh2X64Block.cs | X64.CodeBuffer, mémoire et unwind communs | L’encodeur SH2 fait son propre abaissement invité ; il reste local. |
| SH2/Compilation/Sh2X64RegisterBlock.cs | Ancien petit chemin registre, propriétaire VirtualAlloc privé | Allocation RW/publication RX/libération transférables à Native.ExecutableMemory, mais Execute utilise aujourd’hui un délégué typé void(registers) sans bail SafeHandle. Ce n’est pas le contrat quatre arguments de X64.CodeBuffer : ne pas le remplacer par cette signature ni modifier l’algorithme SH2. L’audit demande l’identification de ces parties, pas la réécriture du backend. |
| SH4/Sh4.X64Recompiler*, Sh4.X86Compiler*, Sh4.XbyakBaseCompiler* | X64.Emitter déjà utilisé pour les octets | Sh4.VirtualMemory combine réservations invitées, mappings multiples, adresses proches, caches réinscriptibles et invalidation. Ce n’est pas un bloc immuable Native.ExecutableMemory. Une substitution globale ferait perdre ces contrats et dépasse Common. |
| SH4/Sh4.UnwindInfo.Windows.cs | Encode la CFI locale ; P/Invoke d’enregistrement encore local | RtlAddFunctionTable/RtlDeleteFunctionTable sont transférables au service Windows.Unwind, mais le chemin SH4 conserve actuellement le booléen dans son diagnostic alors que le service commun lève en cas de rejet. Ne pas changer silencieusement le traitement d’échec ou la durée de vie des tables au cours de cette mutualisation. |
| ARM7/Arm7Di.X64Recompiler.cs | X64.Emitter | Déclaration/exécution des caches empruntée à l’infrastructure SH4 ; transférer cette dernière exige une API de cache réinscriptible et de mappings distincte de l’allocation immuable. Pas d’ajout de backends x86/ARM64 CPU. |
| AICA et SCSP DSP | X64.Emitter également réutilisé | Leurs microprogrammes et caches RW/RX conservent leurs propriétaires existants. Les noms de types ont été actualisés, sans changer l’encodage des opérations. |

Conclusion du point 6 : les mécanismes identiques (encodage, allocation immuable, publication et inscription unwind des clients du buffer commun) sont mutualisés. Les autres chevauchements sont identifiés ci-dessus ; aucune abstraction de cache dynamique inventée pour les forcer dans un contrat immuable. Aucun nouvel algorithme CPU ni changement de traitement d’échec n’est introduit à ce point.

### Contrôle du coût d’exécution natif

Premier lot : Debug 24,850 / 28,438 ns/appel (+14,44 %), Release 14,479 / 14,835 (+2,46 %, séries largement superposées). Même programme natif de six octets retournant 42, un million d’appels par passage et cinq paires alternées. Le premier écart Debug doit être expliqué avant conclusion.
- [x] Créer artifacts/common-validation/codebuffer-jit.txt pour comparer Execute/ExecuteLinked HEAD et actuel, puis consigner la comparaison et supprimer ce fichier temporaire.

Contrôle JIT Debug : Execute HEAD/actuel = 86 octets chacun ; ExecuteLinked = 387 octets chacun. Instructions et offsets du chemin normal identiques. Deux immédiats d’identification des chaînes registers/state diffèrent dans les chemins ArgumentNullException, car les métadonnées des assemblies diffèrent ; même taille et mêmes opérations. Aucun appel supplémentaire dans la boucle d’exécution. Le passage répété pendant la capture donne 24,309 / 24,386 ns/appel (+0,31 %), séries superposées : le premier +14,44 % ne se reproduit pas et n’est pas attribué à une régression de code. Aucune modification du chemin d’exécution pour poursuivre ce bruit.

Séries Debug contrôle : A 23.601;23.983;24.309;24.438;24.588 ; B 23.581;24.004;24.386;24.484;25.177.
Séries Release : A 13.384;14.325;14.479;15.025;15.337 ; B 13.476;14.126;14.835;15.223;15.389.

### Protocole machine du point 7

Quatre campagnes (avant Debug, après Debug, avant Release, après Release), chaque campagne parcourant les six familles et les deux moteurs CPU dans un même processus. Cinq passages par configuration ; chacun recharge la même sauvegarde, chauffe 50 images et mesure 200 images en dix fenêtres de vingt. Chauffe JIT préalable de 1,5 s par configuration, hors mesure. Min/max des fenêtres, FPS pondéré sur la durée totale RunFrame ; PCM collecté et hashé hors intervalle RunFrame, cycles et état final conservés. Les faibles écarts avec dispersion ne seront pas annoncés comme gains démontrés.

Références : Congo Bongo SG1000, Phantasy Star MS (état Sample existant), Sonic GG Rev 1, Sonic Mega Drive (état YM3438 existant), Final Fight CD Europe avec BIOS Mega-CD Europe v1.00 du corpus, Knuckles’ Chaotix Europe 32X. Les quatre nouvelles reprises sont préparées avec une séquence fixe (900 images, Start/bouton 1 aux images 300..307 et 600..615), puis réutilisées. Les images serviront à décrire la scène réellement atteinte, sans la qualifier arbitrairement de jouable. Le 32X emploie les bootstraps existants si les BIOS externes ne sont pas fournis ; cette condition sera identique avant/après et signalée, sans modification du bootstrap.

La référence HEAD est reconstruite par substitution des seuls fichiers de compilation depuis git show, dans des sorties isolées ; les nouvelles sources Common sont exclues de cette référence. Deux projets seulement : Chips et Sega, deux configurations. Les dépendances transitives déjà compilées sont copiées vers ces sorties pour que les références de projets pointent sur des fichiers existants. Un premier build Sega a signalé trois DLL transitives absentes dans le nouveau répertoire ; copie des trois dépendances puis compilation réussie, sans correction de production.

Scènes des nouvelles captures : Congo Bongo en jeu ; Sonic Game Gear sur l’écran de zone Green Hill ; Final Fight CD sur l’écran de copyright ; Chaotix sur l’écran titre « Push Start ». Les deux dernières références ne sont pas présentées comme des scènes de combat ou de jeu 32X actives ; elles permettent la comparaison reproductible demandée sans lancer une recherche de scènes supplémentaires. Les conclusions restent limitées à ces charges.

Le lancement séquentiel artifacts/common-validation/run-campaign.ps1 échange uniquement les deux assemblies Chips/Sega dans la sortie de tests, vérifie leurs SHA-256 et restaure les assemblies actuelles en finally. Il ne modifie aucun fichier source et ne recompile rien entre les campagnes.

Premier lancement machine arrêté par le garde du banc après les cinq passages SG1000 interpréteur : Sg1000Machine force UseDynamicCpuBlocks=false, mais conserve UseNative68000Blocks=true en mode natif ; z80_run choisit RunNative avant ce booléen managé. L’attente du banc sur le mode managé était donc incorrecte pour cette seule famille. Correction du garde suivant le constructeur existant ; garde natif maintenu. Aucun code de production changé. Les cinq mesures complètes et leurs signatures sont réutilisées, pas relancées. Le banc refuse les configurations seulement partiellement présentes dans le journal plutôt que de mélanger des passages.

## Correction de capture demandée pendant le point 7

- [x] Modifier CommonMachineTemporaryTests.cs / SaveImage : dimensions effectives VDP (OutputWidth et hauteur de viewport présentée, avec mode entrelacé), copie ligne par ligne avec le Pitch source, BMP 32 bits à la résolution native, sans redimensionnement ni modification du rendu.
- [x] Ajouter le mode captures au même banc pour recharger uniquement les reprises déjà préparées, produire les six BMP corrigés et contrôler leurs dimensions, sans rejouer les 900 images de préparation ni les campagnes FPS.
- [x] Consigner le contrôle des effacements/copies de la surface et les dimensions exportées dans ce relevé.

Origine confirmée : SaveImage utilisait la capacité allouée `resources.Width/Height` (1024×626) et copiait Framebuffer intégralement. Correction limitée au banc : `board.Video.OutputWidth`, hauteur présentée `(ViewportHeight + 2*ViewportY)` et facteur d’entrelacement lorsque demandé, puis copie de chaque ligne de `Pitch` source vers `width*4` octets BMP. Le déplacement Game Gear du viewport est déjà réalisé par le VDP avant écriture ; pas de recadrage déduit des pixels noirs ni de rescaling.

Six captures régénérées depuis les reprises existantes (une image rendue, pas les 900 images de préparation). Dimensions/longueurs du BMP vérifiées ; Game Gear et 32X inspectés après correction :
- Game Gear 160×144, 92 214 octets.
- SG1000 et Master System 256×192, 196 662 octets chacun.
- Mega Drive et Mega-CD 320×224, 286 774 octets chacun.
- 32X 320×240, 307 254 octets.

Contrôle du chemin de restitution actuel : `Vdp.Rendering.cs/render_reset` efface la totalité de `bitmap.pitch*bitmap.height` lors de `Vdp.Reset` ; ce n’est pas un effacement systématique de RunFrame. `remap_line_32` écrit la largeur du viewport, à la ligne calculée avec le pitch source. `ManagedCore.Output.cs/PublishVideo` alloue et copie `layout.Pitch*rows` de l’image présentée, ligne par ligne si le stride source diffère. Le compositeur GPU 32X utilise ses régions touchées (`_maxSourceWidth`, `_maxOutputWidth`, `regionHeight`) pour les transferts, pas la capacité entière du buffer. Aucun moteur de rendu modifié.

Le banc hashait la capacité entière une fois à la fin de chaque passage, hors intervalles RunFrame ; il n’exporte pas de BMP pendant les fenêtres FPS. La correction d’export n’est pas une optimisation du jeu et n’est pas présentée comme un gain FPS. La compilation ciblée du correctif et la régénération ont chevauché la fin de la référence Debug 32X ; tenir compte de cette charge lors de l’analyse des dispersions, sans attribuer automatiquement ces variations au code Common.

Précision sur le compositeur GPU 32X : Gpu32XFrameComposer.BeginFrame efface les anciennes lignes touchées sur `_width` éléments ; TryCaptureLine efface aussi une ligne nouvelle sur `_width` éléments. Ces nettoyages de tampon de couche peuvent donc traiter la marge droite allouée, même si les transferts GPU de FinishFrame sont bien limités à regionWidth/regionHeight. Constat statique, coût non mesuré, aucune correction du compositeur dans ce lot. Ce compositeur est absent du banc Common (Gpu32XComposer=null), donc ce constat ne doit pas servir à expliquer ses FPS logiciels.

Limite audio de la référence Final Fight CD : les cinq passages du copyright produisent des échantillons nuls (177 460 trames stéréo au total), dans les deux moteurs ; l’empreinte vérifie donc ici la cadence et le silence, pas une source CDDA/PCM active. Les autres familles mesurées produisent du PCM non nul.
- [x] Réutiliser après la campagne les cas existants AudioStateSourceTests.ActiveSourceRemainsSampleExactAcrossFourSuccessiveRestores pour vérifier les sources actives (dont PCM/CDDA) et la reprise exacte, sans chercher une nouvelle scène de jeu ni corriger d’autre puce.

### Vérification ciblée de dispersion requise

Le 32X Debug interprété donne 18,455 → 16,321 FPS médian (-11,56 %), signatures identiques. La référence baisse déjà de 18,988 à 16,006 FPS au cours du premier lot ; ne pas conclure automatiquement à une régression ou à son absence.
- [x] Après les quatre campagnes, modifier uniquement le banc temporaire pour permettre un passage et un moteur sélectionné ; exécuter A/B/B/A sur 32X Debug interpréteur, mêmes reprise/50+200 images, sans refaire les autres configurations, puis consigner la conclusion.

La campagne Release montre aussi une baisse MS interpréteur (2311,065 → 1918,844 FPS) et natif (2210,155 → 1731,812). Cette famille est sensible au VDP et les fenêtres de vingt images ne durent ici que quelques millisecondes. Ajouter au même contrôle ciblé le cas Master System Release interpréteur avec 2000 images (dix fenêtres de 200), A/B/B/A. Ne pas relancer les six familles ; les empreintes des cas alternés sont comparées entre elles, sans les confondre avec les états à 200 images.

### PNG natifs demandés

- [x] Créer images/common-reference-native.png pour les six reprises depuis les BMP recadrés, sans redimensionnement ; vérifier les dimensions IHDR des PNG sur disque et ouvrir ces nouveaux fichiers.

Les six PNG sous les nouveaux noms common-reference-native.png ont été ouverts après contrôle de leurs dimensions IHDR : 160×144, 256×192, 320×224 ou 320×240 selon le VDP. Pas de redimensionnement à la conversion BMP→PNG. Nouvelles observations : Phantasy Star est sur son écran titre ; le noir de Final Fight CD est le contenu natif du copyright dans un PNG de 320×224, pas une marge de capacité de 1024×626. Les anciennes vues trop grandes ne doivent plus être utilisées comme validation de l’export corrigé.

Confirmation A/B/B/A :
- 32X Debug interpréteur, 200 images : A1 19.184, B1 17.479, B2 18.346, A2 17.381 FPS. Signatures identiques. La paire initiale est défavorable, la paire inverse favorable ; la référence baisse elle-même de 9,40 %. Pas de régression Common isolée par ce contrôle.
- Master System Release interpréteur, 2000 images : A1 2498.631, B1 2543.357, B2 2500.333, A2 2715.523 FPS. Signatures identiques. L’effet change de signe selon la paire ; le -16,97 % du premier protocole court n’est pas reproduit comme baisse systématique.
- [x] Exécuter le seul contrôle complémentaire Master System Release natif (écart court le plus fort), A/B/B/A de 2000 images, avec le même banc déjà compilé et sans relancer les autres familles.

## Résultats machine consolidés

Machine SegaEmu complète, rendu logiciel brut, sans WPF ni périphérique sonore physique. Médianes des cinq passages à 200 images ; min/max = extrêmes des fenêtres de vingt sur les cinq passages. Les nombres ci-dessous sont des observations du protocole court, pas des gains causaux garantis. Toutes les valeurs individuelles et fenêtres sont conservées dans [Common-machines-mesures.jsonl](Common-machines-mesures.jsonl).

| Build | Famille | CPU | Avant FPS | Après FPS | Écart | Min/max fenêtres avant | Min/max fenêtres après |
| --- | --- | --- | ---: | ---: | ---: | --- | --- |
| Debug | Sg1000 | Interpréteur | 154.830 | 167.017 | +7.87 % | 130.189 / 166.868 | 139.613 / 185.390 |
| Debug | Sg1000 | Natif x64 | 226.275 | 219.962 | -2.79 % | 183.887 / 246.265 | 182.987 / 254.188 |
| Debug | MasterSystem | Interpréteur | 143.928 | 146.606 | +1.86 % | 102.869 / 162.623 | 127.703 / 170.011 |
| Debug | MasterSystem | Natif x64 | 172.460 | 195.301 | +13.24 % | 124.804 / 195.003 | 165.616 / 205.603 |
| Debug | GameGear | Interpréteur | 229.504 | 246.465 | +7.39 % | 132.265 / 259.392 | 169.702 / 260.910 |
| Debug | GameGear | Natif x64 | 323.449 | 351.725 | +8.74 % | 228.686 / 420.534 | 288.043 / 416.994 |
| Debug | MegaDrive | Interpréteur | 28.050 | 29.233 | +4.22 % | 23.391 / 30.692 | 27.038 / 31.266 |
| Debug | MegaDrive | Natif x64 | 32.450 | 33.616 | +3.59 % | 27.698 / 36.034 | 29.338 / 35.435 |
| Debug | MegaCd | Interpréteur | 32.907 | 31.661 | -3.79 % | 24.571 / 36.513 | 30.060 / 35.545 |
| Debug | MegaCd | Natif x64 | 46.720 | 46.036 | -1.46 % | 40.012 / 54.120 | 38.539 / 50.378 |
| Debug | ThirtyTwoX | Interpréteur | 18.455 | 16.321 | -11.56 % | 14.839 / 19.983 | 14.672 / 18.243 |
| Debug | ThirtyTwoX | Natif x64 | 12.284 | 11.751 | -4.34 % | 5.074 / 13.804 | 8.310 / 13.484 |
| Release | Sg1000 | Interpréteur | 4542.574 | 4442.125 | -2.21 % | 2815.751 / 5507.669 | 3138.683 / 5142.181 |
| Release | Sg1000 | Natif x64 | 4170.594 | 4069.524 | -2.42 % | 2641.485 / 4966.106 | 2518.004 / 4723.554 |
| Release | MasterSystem | Interpréteur | 2311.065 | 1918.844 | -16.97 % | 1820.781 / 2759.268 | 1299.976 / 2749.632 |
| Release | MasterSystem | Natif x64 | 2210.155 | 1731.812 | -21.64 % | 1685.914 / 2524.742 | 1351.589 / 2333.423 |
| Release | GameGear | Interpréteur | 4796.405 | 4247.538 | -11.44 % | 2861.108 / 6718.850 | 2639.288 / 6489.082 |
| Release | GameGear | Natif x64 | 3644.820 | 3303.623 | -9.36 % | 2695.599 / 5392.289 | 2177.203 / 5113.259 |
| Release | MegaDrive | Interpréteur | 324.272 | 315.560 | -2.69 % | 246.127 / 372.081 | 244.197 / 359.765 |
| Release | MegaDrive | Natif x64 | 333.008 | 315.513 | -5.25 % | 212.171 / 360.960 | 256.882 / 350.114 |
| Release | MegaCd | Interpréteur | 520.699 | 563.051 | +8.13 % | 319.513 / 709.897 | 410.385 / 723.874 |
| Release | MegaCd | Natif x64 | 690.772 | 653.334 | -5.42 % | 536.532 / 928.755 | 418.876 / 887.504 |
| Release | ThirtyTwoX | Interpréteur | 66.249 | 66.335 | +0.13 % | 56.457 / 82.891 | 55.178 / 81.071 |
| Release | ThirtyTwoX | Natif x64 | 33.254 | 34.844 | +4.78 % | 14.735 / 44.011 | 16.693 / 47.205 |

**Intégrité : 24 configurations avant/après, 240 passages du protocole principal ; PCM, image source, cycles, nombre d’échantillons et état final strictement identiques dans chaque paire de configuration.** Le hash Image porte sur la capacité brute du framebuffer, une seule fois après la mesure ; il ne désigne pas le hash du PNG recadré.

Les captures établissent les scènes exactes (titres/copyright compris) ; elles ne permettent pas de conclure à la compatibilité exhaustive des jeux ni à une validation de toutes leurs phases.

Le natif 32X est plus lent que l’interpréteur sur ce titre dans les deux versions, déjà avant Common. Aucun chantier SH2/scheduler n’est engagé pour corriger cette différence dans cet audit.

### Dernier contrôle alterné Master System Release natif

2000 images par passage : A1 2038.226, B1 2222.379, B2 1819.511, A2 2178.793 FPS. Même PCM/image/cycles/échantillons/état pour les quatre passages. L’écart change de signe selon la paire (+9,03 % puis -16,49 %) ; le -21,64 % du protocole court ne peut pas être présenté comme une régression confirmée du code Common. Aucune optimisation expérimentale ajoutée pour compenser cette dispersion.

### Références binaires

Commit de référence : 2f6ca410f. Assemblies reconstruites depuis les fichiers suivis de HEAD dans des sorties isolées ; les nouvelles classes Common ne sont pas incluses dans cette référence.
- before/Debug/retromedialab.chips.dll : SHA-256 `638588101AC85BE262F5970E73D8F666E1A94FFFE9B47FE8365F1361C81DC001`.
- before/Debug/retromedialab.emulation.sega.dll : SHA-256 `0F3FA1C6704746FD07DC1446225CDF03823C5AD719812D1DAABEAE7E5D57F37C`.
- before/Release/retromedialab.chips.dll : SHA-256 `31BBACA61C66B8CDA3CE3D095422409A55F38F1370DF80C0884739943B6B4BBA`.
- before/Release/retromedialab.emulation.sega.dll : SHA-256 `4698A4B878F24B7D9F92BCAFC367F4353F8F8B5F93AC844ED4351BA2413101B3`.
- after/Debug/retromedialab.chips.dll : SHA-256 `38DCD949664CAA42BD5A215C38DCF284FD21428B5E8E476770B672AA237BB7C4`.
- after/Debug/retromedialab.emulation.sega.dll : SHA-256 `EA26E5E9BE051DABA056D18F2C192B5512BC83AAC66F6307A80E1A939A39D49C`.
- after/Release/retromedialab.chips.dll : SHA-256 `D7048537A459A691BF1AB685F3E7DB07D5AED104EA798C50C46BD407CBDFCF88`.
- after/Release/retromedialab.emulation.sega.dll : SHA-256 `058F6C3D7CCC171217D59035E52ACE7923B81A6D8B1CEF04E38E29B7986856F2`.

## Périmètre final confirmé par l’utilisateur

L’utilisateur a précisé que le périmètre comprend **Common entier**, donc ArrayPointer et le déplacement de Register16. Les annonces intermédiaires de retrait n’ont été suivies d’aucune annulation et sont remplacées par cette clarification. Les corrections Common sont conservées ; les fichiers CPU/puces/machine hors Common n’ont que les raccordements de types/namespaces et le déplacement des cinq paramètres de compilation M68000 hors de l’encodeur générique. Aucun algorithme des autres puces ou CPU n’est modifié.

Clôture demandée : ne plus ajouter d’optimisation ou d’essai, conserver les résultats et réserves pour une revue externe.
- [x] Consigner les derniers contrôles ciblés Common et les cinq sources audio actives, puis vérifier les raccordements et le diff final.
- [x] Supprimer CommonMachineTemporaryTests.cs et artifacts/common-validation (sources HEAD, scripts, cibles et binaires temporaires) après vérification des assemblies finales restaurées ; conserver les reprises, PNG et mesures dans docs.
- [x] Actualiser l’état de clôture et les limites dans ce relevé, sans nouvelle compilation globale ni nouvelle campagne FPS.

## Validation finale et limites pour la revue externe

- Windows x64 : 33 contrôles ciblés Common/unwind réussis en Debug et 33 en Release.
- Windows x86 : 17 contrôles d’infrastructure réussis en Debug et 17 en Release, architecture du processus vérifiée.
- Linux x64 : 17 contrôles d’infrastructure réussis en Debug (111 ms de suite) et 17 en Release (59 ms). Temps de suite distinct des performances du composant.
- Les tests spécifiques à une autre plateforme quittent sur leur garde : les comptes ne constituent pas une exécution matérielle ARM64. Les instructions ARM64 ont des contrôles d’octets, sans exécution ARM64. Les callbacks natifs/managés sont exécutés sous Windows x86/x64 ; le contrôle Linux vérifie mémoire et recherche/désinscription DWARF d’une fonction feuille, pas le déroulement complet d’une pile de callbacks.
- Les cinq cas existants AudioStateSourceTests.ActiveSourceRemainsSampleExactAcrossFourSuccessiveRestores passent en Debug : PSG, FM, PCM Mega-CD, CDDA et ADPCM, avec quatre sauvegardes/restaurations successives et PCM strictement identique. Ils compensent la limite de source silencieuse du copyright Final Fight CD sans recherche de scène supplémentaire.
- Vérification automatique du diff : 54 fichiers de production hors Common ne contiennent que les changements attendus de références de types/namespaces et le raccordement au contexte d’émission M68000. Aucun changement de corps algorithmique. Le nouveau M68000.X64.CompilationContext ne contient que les cinq propriétés auparavant dans X64Emitter.
- Les deux assemblies de tests machine Chips/Sega sont restaurées aux SHA-256 finaux après chaque échange de version. L’audit original est strictement identique au fichier fourni par l’utilisateur.
- API publique : Register16 est désormais dans Common.Registers ; les utilisateurs du dépôt ont été actualisés. Le format binaire de deux octets est préservé, mais un consommateur externe utilisant l’ancien namespace doit être recompilé/adapté avant publication de ce changement.
- Les faibles écarts et les baisses non reproductibles du tableau machine ne sont pas déclarés comme des gains ou des régressions causales. Les séries courtes et confirmations alternées restent disponibles pour l’analyse externe.

### Données permettant de reprendre les références

Configuration : MachineIntegrationTests.Resources() et valeurs par défaut SystemConfiguration, 44 100 Hz, framebuffer alloué 1024×626, stride 4096 octets, XRGB8888. Paramètres supplémentaires : region_detect=2 pour MegaDrive/MegaCd/ThirtyTwoX ; MasterSystem Sound.Ym2413Mode=1 et UseOpll=false ; MegaDrive UseYm3438=true et Ym3438Type=2. Entrées mesurées nulles. Les deux booléens CPU sont sélectionnés ensemble, avec la désactivation interne des blocs managés propre au SG1000 (le trajet natif Z80 reste sélectionné par UseNative68000Blocks).

| Modèle | ROM exacte | SHA-256 du fichier source |
| --- | --- | --- |
| Sg1000 | `G:\Retro\Cartouches\Sega\SG-1000\Congo Bongo (Japan, Europe) (Rev 1).sg` | `E7F617A5F850A33DB602BBC566DB286533A64B6A35F7469C3C82D6CD840826C4` |
| MasterSystem | `G:\Retro\Cartouches\Sega\Master System - Mark III\Phantasy Star (Japan).sms` | `1D8554202F313D97C4F48C6ACF9B312853A1ACA3C04FAB9077743D7943A45EBB` |
| GameGear | `G:\Retro\Cartouches\Sega\Game Gear\Sonic The Hedgehog (World) (Rev 1).gg` | `880991DB146708AC7775DAED066D940E3BACBA498B827F815B8D25E9BA74B734` |
| MegaDrive | `G:\Retro\Cartouches\Sega\Mega Drive - Genesis\Sonic The Hedgehog (USA, Europe).md` | `46160BAA06362C711C9F1A5017CB7371026444936C8AF5E93A78996CF32FF2A6` |
| MegaCd | `G:\Retro\Cartouches\Sega\Mega CD\Final Fight CD (Europe)\Final Fight CD (Europe).cue` | `9A7EA2041572AAFE4A2D16C4BBFC0DE371BAC79B19627C644C39C7696DAE2804` |
| ThirtyTwoX | `G:\Retro\Cartouches\Sega\32X\Knuckles' Chaotix (32X) (E) [!].32x` | `569DECC257FD8FAB95B60BE581F52B4B10D3584DB941657E6D707B37629D38FE` |

BIOS Mega-CD : `G:\Retro\Cartouches\Sega\Mega Drive - Genesis\[BIOS] Mega-CD (Europe) (v1.00).md`, SHA-256 `16735DF92FCC1D0FC6A1ECED244867E95281C5006340926082B74E363E073DC4`. Pour le CD, le SHA ci-dessus identifie le CUE ; ses pistes restent celles du corpus monté, pas des pistes audio hachées individuellement. Les bootstraps 32X sont ceux du code existant.

- [x] Supprimer les six BMP intermédiaires common-reference.bmp après conversion et vérification ; conserver les PNG natifs et les sauvegardes.
