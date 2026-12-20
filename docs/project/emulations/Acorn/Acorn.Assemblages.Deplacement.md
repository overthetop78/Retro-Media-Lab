# Déplacement des assemblages Acorn vers leurs machines

Demande actuelle : déplacement structurel exclusivement ; l’audit d’optimisation précédent est arrêté. Les corps de méthodes et types publics sont conservés. SystemClock est regroupé dans les cinq fichiers Generator demandés, sans changement de corps. Aucun dossier Hardware à la racine d’AcornEmu.

- [x] 1. Contrat de stockage et nettoyage des bancs abandonnés.
  - [x] Déplacer Chips/Controllers/Acorn/Winchester/Scsi/Interfaces/IScsiStorage.cs vers Chips/Controllers/Adaptec/ACB4000/ACB4000/Interfaces/IScsiStorage.cs ; remplacer son namespace/import chez l’ACB4000 et ses utilisateurs sans changement de contenu fonctionnel.
  - [x] Supprimer Shared/AcornSystemClockBaselineTemporary/ et Shared/AcornControllersPerformanceTemporaryTests.cs, devenus inutiles après arrêt de l’audit ; conserver les mesures existantes et noter l’arrêt dans Acorn-validation.md.
- [x] 2. Cinq assemblages Acorn System.
  - [x] Déplacer Chips/Controllers/Acorn/{SystemClock,SystemCpuClock,SystemKeyboard,SystemTape,Vdu80CharacterGenerator}/ vers src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornSystem/Common/Hardware/, en conservant leurs sous-dossiers ; remplacer les namespaces/imports dans les utilisateurs.
  - [x] Déplacer les huit fichiers de tests de ces cinq assemblages vers tests/RetroMediaLab.LocalEmulationTests/Emulation/AcornEmu/Machines/AcornSystem/Common/Hardware/ et actualiser les namespaces.
- [x] 3. Winchester BBC.
  - [x] Déplacer l’adaptateur SCSI restant sous Machines/BbcMicro/Common/Hardware/Winchester/Scsi/ avec ses constantes, interfaces, signaux et services ; actualiser les namespaces/imports, supprimer les trois imports globaux Acorn devenus invalides dans Chips.
  - [x] Déplacer Winchester.cs, WinchesterController.cs, WinchesterStorage.cs et WinchesterTrackSignals*.cs vers Hardware/Winchester/Services/ avec les noms Winchester.cs, Winchester.Controller.cs, Winchester.Storage.cs, Winchester.Track.Signals.cs et Winchester.Track.Signals.Mechanics.cs ; déplacer les deux constantes sous Hardware/Winchester/Constants/Winchester.{Drive,Model}.Constants.cs et raccorder leurs utilisateurs.
  - [x] Déplacer les trois fichiers de tests de l’hôte SCSI vers LocalEmulationTests/Emulation/AcornEmu/Machines/BbcMicro/Common/Hardware/Winchester/Scsi/.
- [x] 4. Tests de raccordement mixtes.
  - [x] Déplacer uniquement PhysicalClockAndWaitReadyCircuitSuspendAWriteAndReleaseTheExternalBus de ClockPhaseTests.cs vers le groupe Acorn System de LocalEmulationTests, avec son fixture de bus ; laisser les autres cas CPU à leur emplacement.
  - [x] Déplacer uniquement AcornHostLatchClosesAllFourHandshakeEdgesInBothDirections et ses deux helpers de Acb4000BusTests.cs vers le groupe Winchester de LocalEmulationTests ; laisser les cas ACB4000 purs dans Chips.
  - [x] Actualiser uniquement les imports nécessaires dans les tests de machine existants, sans affaiblir d’assertion ni ajouter de référence de Chips vers AcornEmu.
- [x] 5. Validation et clôture.
  - [x] Compiler Chips et Acorn uniquement en Debug/Release, puis le projet de tests existant sans reconstruire ses autres références ; exécuter les tests déplacés et les contrôles existants de raccordement Acorn System/Winchester pertinents.
  - [x] Vérifier automatiquement les contenus déplacés (hors namespaces/imports), les dépendances, le diff et l’absence de Controllers/Acorn ; supprimer ses dossiers vides et consigner résultats/limites dans ce fichier. Aucun benchmark de machine supplémentaire ni commit automatique.

Chemins Chips abrégés : src/RetroMediaLab.Chips/. Chemins de tests abrégés sous tests/. Les modifications de références ACB4000 sont exclusivement des imports du contrat déplacé ; son émulation reste dans Chips.

IScsiStorage reste auprès d’ACB4000 : six fichiers de ses services dépendent du contrat, dont le constructeur et les chemins formatage/paramètres/recherche/positionnement/traduction. Aucun contenu fonctionnel du contrat n’est modifié.

## Complément de nomenclature demandé

Les fichiers suivent exactement la nomenclature précisée par l’utilisateur, interfaces et tests compris. Les types publics restent inchangés, sauf IScsiStorage → IAcb4000Storage demandé explicitement. Les trois découpes supplémentaires non commitées SystemClock.{Inputs,Outputs,Clock}.cs sont réunies dans SystemClock.Generator.cs pour retrouver les cinq fichiers Generator demandés, sans changement de corps.

- [x] Renommer les fichiers des cinq ensembles, les interfaces et les tests suivant les arbres fournis ; déplacer Vdu80CharacterGenerator/ vers Vdu80/ et actualiser ses namespaces.
- [x] Renommer le contrat Interfaces/IScsiStorage.cs en IAcb4000.Storage.cs et le type en IAcb4000Storage dans tous ses utilisateurs.
- [x] Ajouter à Chips.csproj uniquement InternalsVisibleTo retromedialab.emulation.acorn : les opérations existantes de capture/résolution simultanée SN74S163 sont internes ; ne modifier ni leur visibilité publique ni leurs algorithmes.
- [x] Déplacer les sept documents de docs/chips/Controllers vers docs/project/emulations/Acorn/{Acorn System,BBC Micro}/Common/Hardware/ et mettre à jour les liens ; conserver les relevés d’audit arrêté comme historique, hors docs/chips.
- [x] Mesurer avant/après déplacement avec le même banc SystemClock et les contrôles/coûts SCSI existants, sans optimisation ni nouvelle campagne machine.

Validation initiale du déplacement : Chips Debug et Acorn Debug compilent ; 278 tests ciblés Debug réussis (30 s de suite), incluant tous les tests déplacés, les deux raccordements extraits et les contrôles existants monochrome/IRQ/Winchester. Ce temps n’est pas une performance par événement.

Les types publics restent SystemClockGenerator, SystemCpuClockControl, SystemKeyboardOutput/Repeat, SystemTapeInterface, Vdu80CharacterGenerator et ScsiHostAdapter. Seul le type du contrat change de nom : IAcb4000Storage. Aucun algorithme n’est modifié ; le regroupement SystemClock reprend exactement son fichier principal de HEAD, avec nouveau namespace.

### Banc temporaire du déplacement
- [x] Créer LocalEmulationTests/Emulation/AcornEmu/Acorn.Assemblages.Move.Performance.Temporary.Tests.cs : charger la référence Chips préservée dans un contexte isolé et comparer via délégués typés aux types déplacés, sans réflexion dans les boucles ; sept paires alternées et états identiques, Debug/Release, SystemClock/CPUClock/clavier sortie et répétition/cassette/VDU/SCSI.
- [x] Consigner les mesures et supprimer ce fichier temporaire, son contexte chargé étant déchargé dans finally ; conserver les mesures.

Validation des deux horloges de machine existantes : 29 cas Debug réussis (SystemClockTests et SystemPrivateClockTests). Le premier lancement groupant ces cas et le banc ponctuel a signalé un échec du banc après écriture de toutes ses mesures ; la sortie minimale ne fournissait pas la cause. Relancement isolé avec les paramètres explicites et sortie détaillée : mesure et déchargement du contexte réussis, aucune attente ni assertion affaiblie. Les deux séries sont conservées et ne servent pas à conclure prématurément à un gain.

Un import inutilisé de l’ancien namespace SCSI dans Acb4000CommandTests.cs a été retiré : ces tests restent dans Chips.Tests et ne doivent pas référencer AcornEmu. Les partiels qui utilisent le contrat importent le nouveau namespace Adaptec.

Les mesures locales retenues sont exécutées seules : aucun test de machine ou autre suite en parallèle. Le CSV du premier lancement groupé Debug est conservé comme essai non retenu ; move-debug-confirm.csv est le passage isolé exploitable. Le passage Release groupé sert à la validation fonctionnelle, son éventuel CSV n’est pas utilisé pour comparer les performances.
- [x] Exécuter uniquement MeasureBeforeAndAfterMove en Release après la fin des tests fonctionnels ; conserver move-release-isolated.csv.

Contrôles fonctionnels Release : 307/307 réussis. L’unique échec du lancement groupé était le contrôle de déchargement du contexte du banc temporaire (Assert.False(weak.IsAlive)), pas un comportement matériel. Le même contrôle réussit dans les exécutions isolées Debug et Release ; les mesures groupées sont exclues.

- [x] Ajouter au banc temporaire un filtre de composant et un contrôle de signature IL de SystemTape pour examiner le surcoût mesuré ; relancer uniquement SystemTape isolé, avec désassemblage JIT, sans modification de production.

Diagnostic cassette : IL identique après résolution des références de méthodes/champs/chaînes. Le désassemblage Debug révèle un biais du banc : le témoin chargé dans un contexte déchargeable produit des appels directs, tandis que le type déplacé dans le contexte normal produit des appels indirects (SetOutputBit : 161 contre 164 octets). Ce n’est donc pas une comparaison symétrique du seul déplacement. Corriger le banc, pas le circuit : charger aussi l’assembly après déplacement dans un contexte isolé déchargeable, puis reprendre uniquement les mesures locales. Aucun algorithme de production n’est touché.
- [x] Modifier le banc temporaire pour utiliser deux contextes déchargeables symétriques et contrôler leur déchargement ; mesurer les sept charges seules Debug/Release, sans relancer les tests fonctionnels réussis.

Contrôle mécanique des déplacements : 41/41 fichiers de production identiques hors namespaces/imports et renommage du contrat ; les onze fichiers de tests déplacés sont également identiques hors imports/namespaces. Les deux tests de raccordement extraits gardent leurs corps et assertions ; les autres cas CPU/ACB4000 restent dans Chips.Tests.

## Résultats finaux

Chips et Acorn compilent en Debug et Release ; seuls ces projets de production ont été reconstruits. Les messages NU1900 concernent les données d’audit NuGet indisponibles, pas des erreurs de compilation.

307 contrôles fonctionnels distincts passent en Debug (278 puis 29) et 307 en Release : fronts/compteurs, WAIT/READY/BUSREQ, clavier/strobe/rollover, cassette, caractères/dots/curseur/ROM, registres SCSI, IRQ, bus et relais Winchester. 400 contrôles purs ACB4000 passent en Debug et 400 en Release dans Chips.Tests après renommage du contrat. Aucun corps d’algorithme ACB4000 ou TTL modifié.

### Performances locales du déplacement

Deux assemblies dans deux contextes déchargeables symétriques, délégués typés, aucune réflexion dans les boucles ; trois chauffes et sept paires alternées, tiering désactivé. États finaux identiques pour chaque paire. Initialisation/réflexion et lecture des états hors chronométrage. Charges synthétiques, pas des FPS de machine complète.

| Build | Charge | Unité | Avant médian | Après médian | Écart |
| --- | --- | --- | ---: | ---: | ---: |
| debug | SystemClock | ns/période source | 90.267 | 90.042 | -0.25 % |
| debug | SystemCpuClock | ns/cycle entrée + READY | 97.207 | 96.773 | -0.45 % |
| debug | KeyboardOutput | ns/pression-avance-relâchement | 289.105 | 281.047 | -2.79 % |
| debug | KeyboardRepeat | ns/pression-avance-relâchement | 193.572 | 122.433 | -36.75 % |
| debug | SystemTape | ns/couple CASOUT/comparateur | 205.969 | 213.711 | +3.76 % |
| debug | Vdu80 | ns/caractère + 8 dots | 610.340 | 742.280 | +21.62 % |
| debug | Scsi | ns/lecture FC40 | 32.767 | 32.688 | -0.24 % |
| release | SystemClock | ns/période source | 21.268 | 25.284 | +18.88 % |
| release | SystemCpuClock | ns/cycle entrée + READY | 16.708 | 21.173 | +26.72 % |
| release | KeyboardOutput | ns/pression-avance-relâchement | 43.853 | 42.978 | -2.00 % |
| release | KeyboardRepeat | ns/pression-avance-relâchement | 24.131 | 24.067 | -0.27 % |
| release | SystemTape | ns/couple CASOUT/comparateur | 43.215 | 42.394 | -1.90 % |
| release | Vdu80 | ns/caractère + 8 dots | 169.130 | 153.970 | -8.96 % |
| release | Scsi | ns/lecture FC40 | 4.180 | 4.316 | +3.25 % |

**Réserve :** les coûts Release SystemClock (+18,88 %) et SystemCpuClock (+26,72 %), ainsi que Vdu80 Debug (+21,62 %), sont visibles dans ce protocole et ne sont pas masqués par la réussite fonctionnelle. Les contextes isolés et la disposition/JIT/liaison diffèrent : leur transposition aux FPS et leur attribution définitive au déplacement ne sont pas démontrées. Les avances indépendantes/différées ne sont pas mesurées par cette charge scalaire SystemClock. Aucun changement de comportement ni optimisation ajouté pour compenser ; les optimisations de ces assemblages restent un lot ultérieur demandé par l’utilisateur.

Les premières comparaisons asymétriques et le diagnostic JIT cassette sont conservés comme essais exclus : appels directs/indirects différents entre types chargés dans un contexte déchargeable et contexte normal. Le contrôle IL résout méthodes, champs et chaînes ; après correction de la résolution initialement omise des chaînes, il confirme l’équivalence cassette. Seules les séries move-symmetric-* alimentent le tableau final. Les contextes sont déchargés dans finally et leurs références faibles vérifiées dans les exécutions isolées.

### Traçabilité et nettoyage
- [x] Créer Acorn.Assemblages.Deplacement.Mesures.jsonl à côté de ce relevé : conserver toutes les paires CSV avec nom de série et ligne brute, sans perte des virgules des états SCSI.
- [x] Supprimer Acorn.Assemblages.Move.Performance.Temporary.Tests.cs et les copies binaires sous artifacts/acorn-controllers-review/reference après consolidation ; conserver CSV et désassemblages utiles.
- [x] Vérifier absence des anciens chemins/noms dans les sources, des anciens dossiers Acorn Chips/Chips.Tests, des liens documentaires cassés par ces déplacements et de référence d’assembly Chips vers AcornEmu ; cocher après vérification, sans nouvelle compilation de nettoyage.

Aucun commit automatique.

Contrôles de clôture : anciens dossiers source/tests/documents Acorn de Chips absents ; aucun ancien namespace Controllers.Acorn ni IScsiStorage dans les sources ; aucun lien local cassé dans les sept fiches déplacées. Métadonnées de retromedialab.chips.dll : aucune référence d’assembly vers retromedialab.emulation.acorn. InternalsVisibleTo autorise le câblage existant des vrais TTL par le module, sans référence de projet inverse ni modification de leurs méthodes.

Les copies binaires de comparaison et les sources temporaires sont supprimées. Les mesures/JIT sont conservés ; aucune compilation supplémentaire après ce nettoyage. Aucun commit créé.
