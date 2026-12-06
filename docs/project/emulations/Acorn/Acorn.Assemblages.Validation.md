# Exécution de l’audit Controllers/Acorn

Référence : Acorn-audit.md conservé intégralement. Périmètre de production : src/RetroMediaLab.Chips/Controllers/Acorn uniquement. Aucun ajout de dynarec ; types publics conservés ; fichiers composant.fonction.sous-fonction. Avancer composant par composant dans l’ordre de l’audit. Aucune modification TTL, ROM, CPU ou AcornEmu pour compenser les contrôleurs.

- [ ] 1. SystemClock.
  - [x] Préserver dans artifacts/acorn-controllers-review/reference/{Debug,Release}/ les assemblies Chips finales de 4d5ef4cb0 et consigner leurs hachages dans ce relevé pour la validation machine finale.
  - [x] Créer Shared/AcornSystemClockBaselineTemporary/ et Shared/AcornControllersPerformanceTemporaryTests.cs : copie figée du SystemClock actuel, comparaison alternée de périodes scalaires, indépendantes et différées, Debug/Release, états identiques ; conserver les résultats.
  - [x] Déplacer les fichiers SystemClockGenerator*.cs vers SystemClock.cs, SystemClock.Clock.Stable.cs, SystemClock.Clock.Periodic.cs, SystemClock.Clock.Deferred.cs et SystemClock.Clock.Pattern.cs ; renommer SystemClockConstants.cs en SystemClock.Constants.cs.
  - [x] Répartir SystemClock.cs en SystemClock.Inputs.cs, SystemClock.Outputs.cs et SystemClock.Clock.cs, sans extraire de nouvelle méthode ni changer un corps ; conserver les signatures publiques.
  - [ ] Modifier SystemClockGeneratorTests.cs uniquement pour les défauts de couverture identifiés ; exécuter les contrôles existants de fronts/compteurs et consigner les temps avant/après découpage.
  - [ ] Modifier SystemClock.Clock.Stable.cs : RequireReceiverBoundary dans Clock12MHzCanGroup ; contrôler lectures différées, réentrance et exceptions, corriger seulement les défauts démontrés, avec tests dans le fichier existant.
  - [ ] Modifier les seuls chemins SystemClock d’avance/resolution si l’analyse et une mesure séparée prouvent une réduction du travail ; préserver les trois captures avant résolution, retirer tout candidat défavorable ; consigner chaque décision et mesure.
  - [ ] Supprimer Shared/AcornSystemClockBaselineTemporary/ et les seules méthodes temporaires de mesure SystemClock après consolidation ; conserver les résultats et les tests utiles.
- [ ] 2. SystemCpuClock.
  - [ ] Compléter ce relevé avec le banc avant/après puis créer ses méthodes temporaires dans AcornControllersPerformanceTemporaryTests.cs.
  - [ ] Déplacer SystemCpuClockControl.cs en SystemCpuClock.cs, SystemCpuClock.Inputs.cs et SystemCpuClock.Clock.cs et renommer la constante SystemCpuClock.Constants.cs, sans changer les corps.
  - [ ] Modifier SetMemoryReady/AdvanceRepresentedClockPeriods seulement si le gain est démontré ; contrôler WAIT/READY/BUSREQ/PH0 avec SystemCpuClockControlTests.cs, consigner chiffres et retirer les essais défavorables.
  - [ ] Supprimer les seules méthodes temporaires de mesure SystemCpuClock après consolidation.
- [ ] 3. SystemKeyboard.
  - [ ] Compléter ce relevé avec le banc puis créer les méthodes temporaires de comparaison des événements clavier.
  - [ ] Répartir SystemKeyboardOutput.cs et SystemKeyboardRepeat.cs dans SystemKeyboard.Output.cs, SystemKeyboard.Output.Timing.cs, SystemKeyboard.Repeat.cs et SystemKeyboard.Repeat.Timing.cs ; renommer les constantes SystemKeyboard.Output.Constants.cs et SystemKeyboard.Repeat.Constants.cs.
  - [ ] Documenter Strobe logique/NSTROBE électrique et les raccordements vérifiés dans ce relevé ; modifier les notifications/regroupements seulement après preuve d’équivalence ; contrôler rollover, relâchement, codes et répétition avec les tests existants et mesurer.
  - [ ] Supprimer les seules méthodes temporaires de mesure clavier après consolidation.
- [ ] 4. SystemTape.
  - [ ] Compléter ce relevé avec le banc puis créer les méthodes temporaires de comparaison cassette.
  - [ ] Répartir SystemTapeInterface.cs en SystemTape.cs, SystemTape.Inputs.cs, SystemTape.Outputs.cs, SystemTape.Counters.cs et SystemTape.Timing.cs ; renommer SystemTape.Constants.cs, sans changement de corps.
  - [ ] Modifier SystemTape.Timing.cs pour les débordements établis et étudier séparément la réutilisation des quotients/restes ; contrôler CASIN/CASOUT/NHITONE avec SystemTapeTests.cs et consigner les mesures.
  - [ ] Supprimer les seules méthodes temporaires de mesure cassette après consolidation.
- [ ] 5. Vdu80CharacterGenerator.
  - [ ] Compléter ce relevé avec le banc puis créer les méthodes temporaires de comparaison caractères/dots.
  - [ ] Déplacer/découper Vdu80CharacterGenerator*.cs en Vdu80.cs, Vdu80.Inputs.cs, Vdu80.Outputs.cs, Vdu80.Clock.cs, Vdu80.Clock.Stable.cs, Vdu80.Character.cs et Vdu80.Character.Settled.cs ; renommer le curseur Vdu80.Cursor.cs et les constantes Vdu80.Constants.cs.
  - [ ] Modifier AdvanceLocalTime pour distinguer l’absence d’événement à long.MaxValue ; comparer les chemins scalaires/regroupés avec les tests VDU existants, y compris valeurs inconnues, ROM, latch, curseur, DE.
  - [ ] Modifier DotPeriodsBefore/recalculs/publication/regroupements seulement après preuve d’équivalence et mesure séparée ; consigner résultats et retirer les essais défavorables.
  - [ ] Supprimer les seules méthodes temporaires de mesure VDU après consolidation.
- [ ] 6. Winchester/Scsi.
  - [ ] Compléter ce relevé avec le banc de transactions avant/après en réutilisant ScsiHostAdapterCostTests.cs.
  - [ ] Répartir ScsiHostAdapter.cs entre ScsiHostAdapter.cs, ScsiHostAdapter.Registers.cs, ScsiHostAdapter.Signals.cs et ScsiHostAdapter.Interrupts.cs ; renommer ScsiHostAdapter.Constants.cs et ScsiHostAdapter.Bus.Signals.cs.
  - [ ] Documenter les sources matérielles et la chronologie Read/ACK, réentrance IRQ/SCSI et usages IScsiStorage ; modifier seulement les défauts confirmés, mesurer le tuple/état compact séparément et vérifier les transactions existantes.
- [ ] 7. Intégration et clôture.
  - [ ] Compléter ce relevé avec les modèles réellement raccordés et moteurs CPU disponibles, scènes et protocoles retenus, avant de créer le banc machine temporaire.
  - [ ] Créer le banc machine temporaire dans LocalEmulationTests pour les profils matériels distincts ; comparer les références préservées et le lot final Debug/Release, FPS/images/PCM/cycles/états ; consigner tous les résultats et limites sans toucher AcornEmu.
  - [ ] Supprimer les sources/bancs/binaires temporaires après consolidation et restauration des assemblies finales ; conserver les preuves utiles dans docs.
  - [ ] Compléter le bilan final de ce relevé et vérifier le diff limité au périmètre, sans commit automatique.

Les actions générales des groupes suivants seront précisées avec leurs chemins/méthodes et contenus avant leur exécution. Aucun défaut seulement potentiel n’est présenté comme établi.

## Référence avant audit

Commit 4d5ef4cb0 ; seules les assemblies Chips sont copiées, aucune reconstruction globale.
- Debug SHA-256 : `FE2EC752C3322ECB07E6D1A2C22D4733A03DA07503BBDE795B266BED2979351E`.
- Release SHA-256 : `68BDD17DCB86074C7B2FC934F366C060D19A0799149D416EDD738B77FB5F362A`.

## SystemClock — référence initiale

61 contrôles Debug réussis (60 cas existants SystemClock + le banc), avant toute modification de production. Les contrôles existants comparent fronts datés, phases, compteurs, reprises différées et récepteurs indépendants. Le temps de suite n’est pas un temps par période.

Trois charges : 0 = 65520 périodes scalaires ; 1 = récepteur indépendant sur 65520 périodes ; 2 = 32 avances représentées de 65520 périodes après alignement. La charge 2 inclut initialisation/alignement/résolution finale : son ns/période représentée est un coût amorti, pas celui d’une transition simulée. Sept paires alternées, trois chauffes, tiering désactivé, sommes identiques. Le témoin figé et l’original ont déjà des écarts sans modification : ne pas attribuer leur rapport brut à une optimisation ; comparer les séries de référence et post-modification, et l’IL pour le découpage.

| Build | Charge | Témoin figé ns/période médian | Original ns/période médian |
| --- | --- | ---: | ---: |
| debug | 0 | 111.242369 | 93.936203 |
| debug | 1 | 47.402320 | 41.166056 |
| debug | 2 | 0.006630 | 0.006582 |
| release | 0 | 20.131258 | 19.726801 |
| release | 1 | 23.153236 | 24.023199 |
| release | 2 | 0.002719 | 0.002814 |

## Arrêt de cet audit

Audit arrêté explicitement par l’utilisateur après la réorganisation SystemClock ; aucune correction/optimisation matérielle appliquée. Nouvelle demande : déplacer les assemblages vers AcornEmu, suivie dans Acorn-deplacement.md. Les groupes non terminés ci-dessus ne sont pas repris. Bancs temporaires supprimés, résultats historiques conservés.
