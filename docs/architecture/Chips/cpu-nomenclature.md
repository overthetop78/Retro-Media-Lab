# Nomenclature et classement des CPU MOS et Motorola

Renommages et d�placements uniquement : contenu C#, types, namespaces et algorithmes inchang�s. Common/Dynarec exclu.

- [x] Renommer et classer les fichiers
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Constants/Cpu6502Constants.cs` en `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Constants/Mos.6502.Constants.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Contracts/Cpu6502State.cs` en `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Contracts/Mos.6502.State.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Enums/Cpu6502AddressMode.cs` en `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Enums/Mos.6502.Address.Mode.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Enums/Cpu6502BusPhase.cs` en `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Enums/Mos.6502.Bus.Phase.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Enums/Cpu6502Operation.cs` en `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Enums/Mos.6502.Operation.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Enums/Cpu6502Variant.cs` en `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Enums/Mos.6502.Variant.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Interfaces/ICpu6502.cs` en `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Interfaces/IMos.6502.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Cpu6502.Bus.cs` en `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Bus/Mos.6502.Bus.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Cpu6502.Clock.cs` en `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Clock/Mos.6502.Clock.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Cpu6502.Cmos.Bus.cs` en `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/CMOS/Mos.6502.CMOS.Bus.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Cpu6502.Cmos.cs` en `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/CMOS/Mos.6502.CMOS.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Cpu6502.Cmos.Decode.cs` en `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/CMOS/Mos.6502.CMOS.Decode.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Cpu6502.Cmos.Operations.cs` en `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/CMOS/Mos.6502.CMOS.Operations.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Cpu6502.cs` en `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Mos.6502.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Cpu6502.Decode.cs` en `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/NMOS/Mos.6502.Decode.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Cpu6502.Interrupts.cs` en `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Interrupts/Mos.6502.Interrupts.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Cpu6502.Nmos.cs` en `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/NMOS/Mos.6502.NMOS.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Cpu6502.NmosOperations.cs` en `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/NMOS/Mos.6502.NMOS.Operations.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Cpu6502.Pins.cs` en `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Pins/Mos.6502.Pins.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Cpu6502.State.cs` en `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/State/Mos.6502.State.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/65C12/Interfaces/ICpu65C12.cs` en `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/65C12/Interfaces/IMos.65C12.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/65C12/Services/Cpu65C12.cs` en `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/65C12/Services/Mos.65C12.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/65C102/Interfaces/ICpu65C102.cs` en `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/65C102/Interfaces/IMos.65C102.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/65C102/Services/Cpu65C102.cs` en `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/65C102/Services/Mos.65C102.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Constants/Cpu6809Constants.cs` en `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Constants/Motorola.6809.Constants.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Interfaces/ICpu6809.cs` en `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Interfaces/IMotorola.6809.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Interfaces/ICpu6809ClockBus.cs` en `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Interfaces/IMotorola.6809.Clock.Bus.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Cpu6809.Addressing.cs` en `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Execution/Motorola.6809.Addressing.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Cpu6809.cs` en `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Motorola.6809.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Cpu6809.Instructions.cs` en `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Execution/Motorola.6809.Instructions.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Cpu6809.Interrupts.cs` en `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Interrupts/Motorola.6809.Interrupts.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Cpu6809.Pins.cs` en `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Pins/Motorola.6809.Pins.cs`, contenu identique.
  - [x] Renommer `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Cpu6809.Unofficial.cs` en `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Execution/Motorola.6809.Unofficial.cs`, contenu identique.
  - [x] Renommer `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/6502/6502BusTests.cs` en `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/6502/Mos.6502.Bus.Tests.cs`, contenu identique.
  - [x] Renommer `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/6502/ArithmeticSpecificationTests.cs` en `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/6502/Mos.6502.Arithmetic.Specification.Tests.cs`, contenu identique.
  - [x] Renommer `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/6502/BusCyclePinsTests.cs` en `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/6502/Mos.6502.Bus.Cycle.Pins.Tests.cs`, contenu identique.
  - [x] Renommer `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/6502/ClockPhaseTests.cs` en `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/6502/Mos.6502.Clock.Phase.Tests.cs`, contenu identique.
  - [x] Renommer `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/6502/InstructionTests.cs` en `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/6502/Mos.6502.Instruction.Tests.cs`, contenu identique.
  - [x] Renommer `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/6502/NotifiedNmiRequirementsTests.cs` en `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/6502/Mos.6502.Notified.Nmi.Requirements.Tests.cs`, contenu identique.
  - [x] Renommer `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/6502/ReportedCliIrqTests.cs` en `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/6502/Mos.6502.Reported.Cli.Irq.Tests.cs`, contenu identique.
  - [x] Renommer `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/6502/StateTests.cs` en `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/6502/Mos.6502.State.Tests.cs`, contenu identique.
  - [x] Renommer `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/65C12/65C12Tests.cs` en `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/65C12/Mos.65C12.Tests.cs`, contenu identique.
  - [x] Renommer `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/65C12/ArithmeticTests.cs` en `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/65C12/Mos.65C12.Arithmetic.Tests.cs`, contenu identique.
  - [x] Renommer `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/65C12/BusCycleTests.cs` en `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/65C12/Mos.65C12.Bus.Cycle.Tests.cs`, contenu identique.
  - [x] Renommer `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/65C12/ClockPhaseTests.cs` en `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/65C12/Mos.65C12.Clock.Phase.Tests.cs`, contenu identique.
  - [x] Renommer `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/65C12/InterruptPinsTests.cs` en `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/65C12/Mos.65C12.Interrupt.Pins.Tests.cs`, contenu identique.
  - [x] Renommer `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/65C12/VariantPinsTests.cs` en `tests/RetroMediaLab.Chips.Tests/CPU/MOS/MCS6500/65C12/Mos.65C12.Variant.Pins.Tests.cs`, contenu identique.
  - [x] Renommer `tests/RetroMediaLab.Chips.Tests/CPU/Motorola/M6800/6809/6809Tests.cs` en `tests/RetroMediaLab.Chips.Tests/CPU/Motorola/M6800/6809/Motorola.6809.Tests.cs`, contenu identique.
  - [x] Renommer `tests/RetroMediaLab.Chips.Tests/CPU/Motorola/M6800/6809/Cpu6809InstructionMatrixTests.cs` en `tests/RetroMediaLab.Chips.Tests/CPU/Motorola/M6800/6809/Motorola.6809.Instruction.Matrix.Tests.cs`, contenu identique.
  - [x] Renommer `tests/RetroMediaLab.Chips.Tests/CPU/Motorola/M6800/6809/Cpu6809PinsTests.cs` en `tests/RetroMediaLab.Chips.Tests/CPU/Motorola/M6800/6809/Motorola.6809.Pins.Tests.cs`, contenu identique.
  - [x] Renommer `tests/RetroMediaLab.Chips.Tests/CPU/Motorola/M6800/6809/SystemInstructionTests.cs` en `tests/RetroMediaLab.Chips.Tests/CPU/Motorola/M6800/6809/Motorola.6809.System.Instruction.Tests.cs`, contenu identique.
- [ ] Validation cibl�e
  - [x] Modifier docs/architecture/acorn-cpu-dynarec.md : actualiser les r�f�rences aux fichiers renomm�s.
  - [x] Cr�er artifacts/cpu-naming/verification.json : comparer les SHA-256 avant/apr�s de chaque fichier et v�rifier Common/Dynarec inchang�.
  - [ ] Cr�er artifacts/cpu-naming/tests-Debug.log et tests-Release.log : compilation et tests existants des quatre CPU, sans benchmark machine pour un d�placement strictement identique.
  - [x] Modifier ce document : bilan des fichiers et r�sultats.

## Résultat

51 fichiers renommés et classés : 33 sources de production et 18 fichiers de tests existants. Préfixes Mos.6502, Mos.65C12, Mos.65C102 et Motorola.6809 ; interfaces avec préfixe I. Services classés en Bus, Clock, Execution/NMOS, Execution/CMOS, Interrupts, Pins et State selon les responsabilités présentes.

Les 51 contenus sont strictement identiques par SHA-256 avant/après. Aucun algorithme, type C#, namespace ou appel modifié. Common/Dynarec inchangé. Aucun include de projet à adapter : compilation implicite des fichiers C#.

Compilation et tests CPU ciblés : **1 275/1 275 réussis en Debug**, **1 275/1 275 en Release**. Les avertissements préexistants sont conservés dans les journaux. Aucun nouveau test permanent, aucun benchmark machine, aucun gain de performances revendiqué. Manifestes et journaux : artifacts/cpu-naming/. Aucun commit automatique.
