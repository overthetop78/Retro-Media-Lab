# Application et corrections — dynarec des puces, SegaEmu et AcornEmu

Référence inchangée : [Dynarec.Chips.SegaEmu.AcornEmu.Raccordements.md](Dynarec.Chips.SegaEmu.AcornEmu.Raccordements.md).

Ce fichier contient le suivi des modifications réellement appliquées et les corrections nécessaires découvertes pendant leur intégration. Les cases ne sont cochées qu’après écriture effective des fichiers. Les actions de production et l’adaptation SCU prévues sont appliquées ; Chips compile maintenant en Debug et Release, sans erreur ni avertissement, après application des douze correctifs ci-dessous. Les trois tentatives Debug précédentes ont servi à relever les défauts ; le dernier échec comptait 29 erreurs. Aucune validation fonctionnelle n’a encore été exécutée pour ce lot.

## Application dans l’ordre du document

- [ ] Appliquer les changements proposés aux puces programmables et aux deux émulateurs.
  - [x] Appliquer le point 3.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.IR.Arithmetic.cs` avec le contenu et les changements du point 3.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.IR.Shifter.cs` avec le contenu et les changements du point 3.
  - [x] Appliquer le point 4.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Jit.IR.Constants.cs` avec le contenu et les changements du point 4.
    - [x] Remplacer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.IR.Contracts.cs` avec le contenu et les changements du point 4.
    - [x] Remplacer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Builder.cs` avec le contenu et les changements du point 4.
    - [x] Remplacer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Verification.cs` avec le contenu et les changements du point 4.
    - [x] Remplacer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Dead.Code.cs` avec le contenu et les changements du point 4.
    - [x] Remplacer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Identity.cs` avec le contenu et les changements du point 4.
    - [x] Remplacer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.State.Forwarding.cs` avec le contenu et les changements du point 4.
    - [x] Remplacer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Liveness.cs` avec le contenu et les changements du point 4.
    - [x] Remplacer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Register.Allocator.cs` avec le contenu et les changements du point 4.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Guard.cs` avec le contenu et les changements du point 4.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Guard.cs` avec le contenu et les changements du point 4.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Guard.cs` avec le contenu et les changements du point 4.
    - [x] Remplacer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Compiler.cs` avec le contenu et les changements du point 4.
    - [x] Remplacer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Compiler.cs` avec le contenu et les changements du point 4.
    - [x] Remplacer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Compiler.cs` avec le contenu et les changements du point 4.
    - [x] Remplacer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Run.cs` avec le contenu et les changements du point 4.
  - [x] Appliquer le point 6.
    - [x] Remplacer `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Frontend.cs` avec le contenu et les changements du point 6.
    - [x] Remplacer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Callback.Bridge.cs` avec le contenu et les changements du point 6.
  - [x] Appliquer le point 7.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Jit.Compilation.Policy.Constants.cs` avec le contenu et les changements du point 7.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Compilation.Pool.cs` avec le contenu et les changements du point 7.
  - [x] Appliquer le point 8.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Constants/Arm26.Jit.Constants.cs` avec le contenu et les changements du point 8.
    - [x] Remplacer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Arm26.cs` avec le contenu et les changements du point 8.
    - [x] Remplacer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/State/Arm26.State.Capture.cs` avec le contenu et les changements du point 8.
    - [x] Remplacer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/State/Arm26.State.Validation.cs` avec le contenu et les changements du point 8.
    - [x] Remplacer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/State/Arm26.State.Restore.cs` avec le contenu et les changements du point 8.
  - [x] Appliquer le point 9.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Jit.Hardware.cs` avec le contenu et les changements du point 9.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Jit.Frontend.cs` avec le contenu et les changements du point 9.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Jit.Callbacks.cs` avec le contenu et les changements du point 9.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Jit.Observation.cs` avec le contenu et les changements du point 9.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Jit.Translation.cs` avec le contenu et les changements du point 9.
    - [x] Remplacer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Dynarec.cs` avec le contenu et les changements du point 9.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Arm26.Execution.cs` avec le contenu et les changements du point 9.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Dynarec.Block.cs` avec le contenu et les changements du point 9.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Dynarec.Block.Compiler.cs` avec le contenu et les changements du point 9.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Dynarec.Compiler.cs` avec le contenu et les changements du point 9.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Dynarec.Compiler.X86.cs` avec le contenu et les changements du point 9.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Dynarec.Compiler.X64.cs` avec le contenu et les changements du point 9.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Dynarec.Compiler.Arm64.cs` avec le contenu et les changements du point 9.
  - [x] Appliquer le point 10.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Jit.Control.cs` avec le contenu et les changements du point 10.
  - [x] Appliquer le point 11.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Jit.Memory.cs` avec le contenu et les changements du point 11.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.IR.Transfer.Single.cs` avec le contenu et les changements du point 11.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.IR.Transfer.Block.cs` avec le contenu et les changements du point 11.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.IR.Transfer.Swap.cs` avec le contenu et les changements du point 11.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.IR.Multiply.cs` avec le contenu et les changements du point 11.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Jit.Cycles.cs` avec le contenu et les changements du point 11.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Jit.Coprocessor.cs` avec le contenu et les changements du point 11.
  - [x] Appliquer le point 13.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Constants/Mos.6502.Jit.Constants.cs` avec le contenu et les changements du point 13.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.IR.Arithmetic.cs` avec le contenu et les changements du point 13.
  - [x] Appliquer le point 14.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.State.cs` avec le contenu et les changements du point 14.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Decode.Table.cs` avec le contenu et les changements du point 14.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Frontend.cs` avec le contenu et les changements du point 14.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Clock.cs` avec le contenu et les changements du point 14.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Callbacks.cs` avec le contenu et les changements du point 14.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.IR.Operations.cs` avec le contenu et les changements du point 14.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.IR.Addressing.cs` avec le contenu et les changements du point 14.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.IR.Phases.cs` avec le contenu et les changements du point 14.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Execution/Dynarec/Mos.6502.Jit.Control.cs` avec le contenu et les changements du point 14.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Mos.6502.cs` avec le contenu et les changements du point 14.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/Clock/Mos.6502.Clock.cs` avec le contenu et les changements du point 14.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/MOS/MCS6500/6502/Services/State/Mos.6502.State.cs` avec le contenu et les changements du point 14.
  - [x] Appliquer le point 15.
    - [x] Créer `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Constants/Mos.6502.Execution.Constants.cs` avec le contenu et les changements du point 15.
    - [x] Créer `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Functions/Mos.6502.Execution.Functions.cs` avec le contenu et les changements du point 15.
    - [x] Modifier `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Factories/AcornEmuMachineFactory.cs` avec le contenu et les changements du point 15.
    - [x] Modifier `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Services/EmulatorCore.cs` avec le contenu et les changements du point 15.
    - [x] Créer `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornAtom/Services/Atom.Board.Execution.cs` avec le contenu et les changements du point 15.
    - [x] Créer `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornElectron/Services/Electron.Board.Execution.cs` avec le contenu et les changements du point 15.
    - [x] Modifier `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/BbcMicroMachine.cs` avec le contenu et les changements du point 15.
    - [x] Remplacer `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMaster/Tube/Services/TurboBoard.cs` avec le contenu et les changements du point 15.
    - [x] Modifier `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornSystem/Common/Services/AcornSystemMachine.cs` avec le contenu et les changements du point 15.
    - [x] Modifier `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornAtom/Atom.Board.cs` avec le contenu et les changements du point 15.
    - [x] Modifier `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/AcornElectron/Electron.Board.cs` avec le contenu et les changements du point 15.
    - [x] Créer `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMicro/Common/Services/BbcMicroMachine.Execution.cs` avec le contenu et les changements du point 15.
  - [x] Appliquer le point 16.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Constants/Motorola.6809.Jit.Constants.cs` avec le contenu et les changements du point 16.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Execution/Dynarec/Motorola.6809.IR.Arithmetic.cs` avec le contenu et les changements du point 16.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Execution/Dynarec/Motorola.6809.Jit.State.cs` avec le contenu et les changements du point 16.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Execution/Dynarec/Motorola.6809.Jit.Frontend.cs` avec le contenu et les changements du point 16.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Execution/Dynarec/Motorola.6809.Jit.Callbacks.cs` avec le contenu et les changements du point 16.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Motorola.6809.cs` avec le contenu et les changements du point 16.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Execution/Dynarec/Motorola.6809.IR.Builder.cs` avec le contenu et les changements du point 16.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Execution/Dynarec/Motorola.6809.IR.Addressing.cs` avec le contenu et les changements du point 16.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Execution/Dynarec/Motorola.6809.IR.Stack.cs` avec le contenu et les changements du point 16.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Execution/Dynarec/Motorola.6809.IR.Transfer.cs` avec le contenu et les changements du point 16.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Execution/Dynarec/Motorola.6809.IR.Data.cs` avec le contenu et les changements du point 16.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Execution/Dynarec/Motorola.6809.IR.Unofficial.cs` avec le contenu et les changements du point 16.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Execution/Dynarec/Motorola.6809.IR.Unary.cs` avec le contenu et les changements du point 16.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Execution/Dynarec/Motorola.6809.IR.Control.cs` avec le contenu et les changements du point 16.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Execution/Dynarec/Motorola.6809.IR.Compiler.cs` avec le contenu et les changements du point 16.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M6800/6809/Services/Execution/Dynarec/Motorola.6809.Jit.Control.cs` avec le contenu et les changements du point 16.
  - [x] Appliquer le point 17.
    - [x] Créer `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Constants/Motorola.6809.Execution.Constants.cs` avec le contenu et les changements du point 17.
    - [x] Créer `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Functions/Motorola.6809.Execution.Functions.cs` avec le contenu et les changements du point 17.
  - [x] Appliquer le point 18.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Constants/Cpu.80186.Jit.Constants.cs` avec le contenu et les changements du point 18.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Services/Execution/Dynarec/Cpu.80186.IR.Arithmetic.cs` avec le contenu et les changements du point 18.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Services/Execution/Dynarec/Cpu.80186.IR.Shift.cs` avec le contenu et les changements du point 18.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Services/Execution/Dynarec/Cpu.80186.Jit.State.cs` avec le contenu et les changements du point 18.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Services/Execution/Dynarec/Cpu.80186.Jit.Hardware.cs` avec le contenu et les changements du point 18.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Services/Execution/Dynarec/Cpu.80186.Jit.Callbacks.cs` avec le contenu et les changements du point 18.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Services/Execution/Dynarec/Cpu.80186.Jit.Frontend.cs` avec le contenu et les changements du point 18.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Services/Execution/Dynarec/Cpu.80186.IR.Builder.cs` avec le contenu et les changements du point 18.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Services/Execution/Dynarec/Cpu.80186.IR.Addressing.cs` avec le contenu et les changements du point 18.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Services/Execution/Dynarec/Cpu.80186.IR.Strings.cs` avec le contenu et les changements du point 18.
  - [x] Appliquer le point 19.
    - [x] Remplacer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Constant.Folding.cs` avec le contenu et les changements du point 19.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Integer.Division.Constants.cs` avec le contenu et les changements du point 19.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/X86.Emitter.Division.cs` avec le contenu et les changements du point 19.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Division.cs` avec le contenu et les changements du point 19.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Arm64.Emitter.Division.cs` avec le contenu et les changements du point 19.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Division.cs` avec le contenu et les changements du point 19.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Division.cs` avec le contenu et les changements du point 19.
  - [x] Appliquer le point 20.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Services/Execution/Dynarec/Cpu.80186.IR.Multiply.Divide.cs` avec le contenu et les changements du point 20.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Services/Execution/Dynarec/Cpu.80186.IR.Decimal.cs` avec le contenu et les changements du point 20.
  - [x] Appliquer le point 21.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Services/Execution/Dynarec/Cpu.80186.IR.Groups.cs` avec le contenu et les changements du point 21.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Services/Execution/Dynarec/Cpu.80186.IR.Memory.cs` avec le contenu et les changements du point 21.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Services/Execution/Dynarec/Cpu.80186.IR.Control.cs` avec le contenu et les changements du point 21.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Services/Execution/Dynarec/Cpu.80186.IR.Compiler.cs` avec le contenu et les changements du point 21.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Services/Execution/Dynarec/Cpu.80186.Jit.Control.cs` avec le contenu et les changements du point 21.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Intel/MCS80x86/80186/Services/Cpu.80186.cs` avec le contenu et les changements du point 21.
  - [x] Appliquer le point 22.
    - [x] Créer `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Constants/Intel.80186.Execution.Constants.cs` avec le contenu et les changements du point 22.
    - [x] Remplacer `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Machines/BbcMaster/Tube/Services/Master512Board.cs` avec le contenu et les changements du point 22.
    - [x] Créer `src/RetroMediaLab.Emulation.Acorn/Emulators/AcornEmu/Functions/Intel.80186.Execution.Functions.cs` avec le contenu et les changements du point 22.
  - [x] Appliquer le point 23.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Constants/Z80.Jit.Constants.cs` avec le contenu et les changements du point 23.
    - [x] Remplacer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Z80.Arithmetic.cs` avec le contenu et les changements du point 23.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Jit.Flag.Tables.cs` avec le contenu et les changements du point 23.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.IR.Arithmetic.cs` avec le contenu et les changements du point 23.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Jit.State.cs` avec le contenu et les changements du point 23.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Jit.Frontend.cs` avec le contenu et les changements du point 23.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Jit.Callbacks.cs` avec le contenu et les changements du point 23.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.IR.Builder.cs` avec le contenu et les changements du point 23.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.IR.Base.cs` avec le contenu et les changements du point 23.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.IR.Indexed.cs` avec le contenu et les changements du point 23.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.IR.Bits.cs` avec le contenu et les changements du point 23.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.IR.Extended.cs` avec le contenu et les changements du point 23.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.IR.Blocks.cs` avec le contenu et les changements du point 23.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.IR.Compiler.cs` avec le contenu et les changements du point 23.
  - [x] Appliquer le point 24.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Jit.Memory.Windows.cs` avec le contenu et les changements du point 24.
  - [x] Appliquer le point 25.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Jit.Control.cs` avec le contenu et les changements du point 25.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Z80.cs` avec le contenu et les changements du point 25.
  - [x] Appliquer le point 26.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Functions/CpuConfigurationFunctions.cs` avec le contenu et les changements du point 26.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Boards/Sega.Board.cs` avec le contenu et les changements du point 26.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Buses/Sega.Board.Chip.Wiring.cs` avec le contenu et les changements du point 26.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Boards/SegaBoard.Composition.cs` avec le contenu et les changements du point 26.
  - [x] Appliquer le point 27.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Diagnostics.cs` avec le contenu et les changements du point 27.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Binding.Registry.cs` avec le contenu et les changements du point 27.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Compilation.Work.cs` avec le contenu et les changements du point 27.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Compilation.Queue.cs` avec le contenu et les changements du point 27.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Compilation.cs` avec le contenu et les changements du point 27.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Jit.Diagnostics.cs` avec le contenu et les changements du point 27.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/CpuZ80.DynamicBlocks.cs` avec le contenu et les changements du point 27.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Z80.Dynamic.Handlers.cs` avec le contenu et les changements du point 27.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/CpuZ80.NativeBlocks.cs` avec le contenu et les changements du point 27.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Compilation/Z80NativeDecoder.cs` avec le contenu et les changements du point 27.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Compilation/Z80X64Block.cs` avec le contenu et les changements du point 27.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Compilation/Z80X64ContextEmitter.cs` avec le contenu et les changements du point 27.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Compilation/Z80X64InstructionEmitter.Arithmetic.cs` avec le contenu et les changements du point 27.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Compilation/Z80X64InstructionEmitter.cs` avec le contenu et les changements du point 27.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Compilation/Z80X64InstructionEmitter.Ed.cs` avec le contenu et les changements du point 27.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Compilation/Z80X64InstructionEmitter.Memory.cs` avec le contenu et les changements du point 27.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Compilation/Z80X64Layout.cs` avec le contenu et les changements du point 27.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Compilation/Z80X64MemoryMap.cs` avec le contenu et les changements du point 27.
  - [x] Appliquer le point 29.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Constants/Z80.Bus.Jit.Constants.cs` avec le contenu et les changements du point 29.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Services/Execution/Dynarec/Z80.Bus.Jit.State.cs` avec le contenu et les changements du point 29.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Services/Execution/Dynarec/Z80.Bus.IR.Arithmetic.cs` avec le contenu et les changements du point 29.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Services/Execution/Dynarec/Z80.Bus.IR.Builder.cs` avec le contenu et les changements du point 29.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Services/Execution/Dynarec/Z80.Bus.IR.Base.cs` avec le contenu et les changements du point 29.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Services/Execution/Dynarec/Z80.Bus.IR.Prefixes.cs` avec le contenu et les changements du point 29.
  - [x] Appliquer le point 30.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Services/Execution/Dynarec/Z80.Bus.IR.Memory.cs` avec le contenu et les changements du point 30.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Services/Execution/Dynarec/Z80.Bus.IR.Blocks.cs` avec le contenu et les changements du point 30.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Services/Execution/Dynarec/Z80.Bus.IR.Continuations.cs` avec le contenu et les changements du point 30.
  - [x] Appliquer le point 31.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Services/Execution/Dynarec/Z80.Bus.IR.Compiler.cs` avec le contenu et les changements du point 31.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Services/Execution/Dynarec/Z80.Bus.Jit.Callbacks.cs` avec le contenu et les changements du point 31.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Services/Execution/Dynarec/Z80.Bus.Jit.Frontend.cs` avec le contenu et les changements du point 31.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Services/Execution/Dynarec/Z80.Bus.Jit.Control.cs` avec le contenu et les changements du point 31.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Services/Z80.Bus.Sequencer.cs` avec le contenu et les changements du point 31.
    - [x] Remplacer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Services/Z80.Bus.cs` avec le contenu et les changements du point 31.
    - [x] Remplacer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Services/Z80.Internal.cs` avec le contenu et les changements du point 31.
    - [x] Remplacer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Services/Z80.cs` avec le contenu et les changements du point 31.
    - [x] Remplacer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Services/Z80.Clock.cs` avec le contenu et les changements du point 31.
    - [x] Remplacer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Services/Z80.Clock.Source.cs` avec le contenu et les changements du point 31.
    - [x] Remplacer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Services/Z80.Bus.Range.cs` avec le contenu et les changements du point 31.
    - [x] Remplacer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Services/Z80.State.cs` avec le contenu et les changements du point 31.
    - [x] Remplacer `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Bus/Interfaces/Z80.cs` avec le contenu et les changements du point 31.
  - [x] Appliquer le point 33.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Common/Constants/M68000.IR.Constants.cs` avec le contenu et les changements du point 33.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Common/Services/Dynarec/M68000.IR.Arithmetic.cs` avec le contenu et les changements du point 33.
  - [x] Appliquer le point 34.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Constants/M68000.Jit.Constants.cs` avec le contenu et les changements du point 34.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.Jit.State.cs` avec le contenu et les changements du point 34.
    - [x] Remplacer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Cpu68000.cs` avec le contenu et les changements du point 34.
  - [x] Appliquer le point 35.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.Jit.Instruction.Metadata.cs` avec le contenu et les changements du point 35.
  - [x] Appliquer le point 36.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.IR.Builder.cs` avec le contenu et les changements du point 36.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.IR.Addressing.cs` avec le contenu et les changements du point 36.
  - [x] Appliquer le point 37.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.Jit.Callbacks.cs` avec le contenu et les changements du point 37.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.Jit.Register.Window.cs` avec le contenu et les changements du point 37.
  - [x] Appliquer le point 38.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.IR.Transfers.cs` avec le contenu et les changements du point 38.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.IR.Arithmetic.cs` avec le contenu et les changements du point 38.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.IR.Logical.cs` avec le contenu et les changements du point 38.
  - [x] Appliquer le point 39.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.IR.Unary.cs` avec le contenu et les changements du point 39.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.IR.Bits.cs` avec le contenu et les changements du point 39.
  - [x] Appliquer le point 40.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.IR.Status.cs` avec le contenu et les changements du point 40.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.IR.System.cs` avec le contenu et les changements du point 40.
  - [x] Appliquer le point 41.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.IR.Control.cs` avec le contenu et les changements du point 41.
  - [x] Appliquer le point 42.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.IR.Multiply.Divide.cs` avec le contenu et les changements du point 42.
  - [x] Appliquer le point 43.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.IR.Decimal.cs` avec le contenu et les changements du point 43.
  - [x] Appliquer le point 44.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Conditional.Scopes.cs` avec le contenu et les changements du point 44.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Conditional.cs` avec le contenu et les changements du point 44.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Conditional.cs` avec le contenu et les changements du point 44.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Conditional.cs` avec le contenu et les changements du point 44.
  - [x] Appliquer le point 45.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.IR.Multiple.cs` avec le contenu et les changements du point 45.
  - [x] Appliquer le point 46.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.IR.Shifts.Memory.cs` avec le contenu et les changements du point 46.
  - [x] Appliquer le point 47.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.IR.Shifts.cs` avec le contenu et les changements du point 47.
  - [x] Appliquer le point 48.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.IR.Compiler.cs` avec le contenu et les changements du point 48.
  - [x] Appliquer le point 49.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.Jit.Frontend.cs` avec le contenu et les changements du point 49.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.IR.Memory.cs` avec le contenu et les changements du point 49.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.Jit.Memory.Windows.cs` avec le contenu et les changements du point 49.
  - [x] Appliquer le point 50.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Engine.cs` avec le contenu et les changements du point 50.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Compilation.Queue.cs` avec le contenu et les changements du point 50.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Dependency.Index.cs` avec le contenu et les changements du point 50.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Native.Memory.Kernel.cs` avec le contenu et les changements du point 50.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Memory.Context.cs` avec le contenu et les changements du point 50.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Binding.Registry.cs` avec le contenu et les changements du point 50.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Block.Binding.cs` avec le contenu et les changements du point 50.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Ownership.cs` avec le contenu et les changements du point 50.
  - [x] Appliquer le point 51.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Cpu68000.Tables.cs` avec le contenu et les changements du point 51.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.Jit.Lifecycle.cs` avec le contenu et les changements du point 51.
  - [x] Appliquer le point 52.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.Code.Identity.cs` avec le contenu et les changements du point 52.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Optimization.cs` avec le contenu et les changements du point 52.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Values.cs` avec le contenu et les changements du point 52.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Values.cs` avec le contenu et les changements du point 52.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Values.cs` avec le contenu et les changements du point 52.
  - [x] Appliquer le point 53.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.Jit.Diagnostics.cs` avec le contenu et les changements du point 53.
  - [x] Appliquer le point 54.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.Jit.Certified.Read.cs` avec le contenu et les changements du point 54.
  - [x] Appliquer le point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000.X64.CompilationContext.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000InstructionDecoder.Arithmetic.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000InstructionDecoder.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000InstructionDecoder.Immediate.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000InstructionDecoder.Miscellaneous.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000NativeCodeMap.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000OperandDecoder.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000X64BitInstructionEmitter.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000X64Block.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000X64BlockLinks.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000X64BusEmitter.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000X64ContextEmitter.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000X64ControlInstructionEmitter.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000X64DecimalInstructionEmitter.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000X64DivideInstructionEmitter.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000X64ExtendInstructionEmitter.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000X64InstructionEmitter.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000X64MemoryInstructionEmitter.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000X64MemoryInstructionEmitter.Transfers.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000X64MemoryMap.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000X64MultiplyInstructionEmitter.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000X64RefreshEmitter.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000X64RotateInstructionEmitter.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000X64ShiftInstructionEmitter.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000X64StatusInstructionEmitter.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Compilation/M68000X64SystemInstructionEmitter.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Cpu68000.DynamicBlocks.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Cpu68000.NativeBlocks.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Cpu68000.NativeBus.cs` avec le contenu et les changements du point 55.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Cpu68000.NativeInterrupts.cs` avec le contenu et les changements du point 55.
  - [x] Appliquer le point 56.
    - [x] Remplacer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/C68k.State.cs` avec le contenu et les changements du point 56.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Constants/C68k.Jit.Constants.cs` avec le contenu et les changements du point 56.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.Jit.State.cs` avec le contenu et les changements du point 56.
  - [x] Appliquer le point 57.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.Jit.Opcode.Map.cs` avec le contenu et les changements du point 57.
  - [x] Appliquer le point 58.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.Jit.Opcode.Metadata.cs` avec le contenu et les changements du point 58.
  - [x] Appliquer le point 59.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.IR.Builder.cs` avec le contenu et les changements du point 59.
  - [x] Appliquer le point 60.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.IR.Addressing.cs` avec le contenu et les changements du point 60.
  - [x] Appliquer le point 61.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.IR.Immediate.cs` avec le contenu et les changements du point 61.
  - [x] Appliquer le point 62.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.IR.Arithmetic.cs` avec le contenu et les changements du point 62.
  - [x] Appliquer le point 63.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.IR.Logical.cs` avec le contenu et les changements du point 63.
  - [x] Appliquer le point 64.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.IR.Transfers.cs` avec le contenu et les changements du point 64.
  - [x] Appliquer le point 65.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.IR.Fetch.cs` avec le contenu et les changements du point 65.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.Jit.Memory.cs` avec le contenu et les changements du point 65.
  - [x] Appliquer le point 66.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.IR.Unary.cs` avec le contenu et les changements du point 66.
  - [x] Appliquer le point 67.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.IR.Bits.cs` avec le contenu et les changements du point 67.
  - [x] Appliquer le point 68.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.IR.Movep.cs` avec le contenu et les changements du point 68.
  - [x] Appliquer le point 69.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.IR.Stack.cs` avec le contenu et les changements du point 69.
  - [x] Appliquer le point 70.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.IR.Exceptions.cs` avec le contenu et les changements du point 70.
  - [x] Appliquer le point 71.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.IR.Status.cs` avec le contenu et les changements du point 71.
  - [x] Appliquer le point 72.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.IR.Control.cs` avec le contenu et les changements du point 72.
  - [x] Appliquer le point 73.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.IR.Control.Address.cs` avec le contenu et les changements du point 73.
  - [x] Appliquer le point 74.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.IR.Branches.cs` avec le contenu et les changements du point 74.
  - [x] Appliquer le point 75.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.IR.Multiply.Divide.cs` avec le contenu et les changements du point 75.
  - [x] Appliquer le point 76.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.IR.Decimal.cs` avec le contenu et les changements du point 76.
  - [x] Appliquer le point 77.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.IR.Multiple.cs` avec le contenu et les changements du point 77.
  - [x] Appliquer le point 78.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.IR.Shifts.Memory.cs` avec le contenu et les changements du point 78.
  - [x] Appliquer le point 79.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.IR.Shifts.Register.cs` avec le contenu et les changements du point 79.
  - [x] Appliquer le point 80.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.IR.Compiler.cs` avec le contenu et les changements du point 80.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.Jit.Callbacks.cs` avec le contenu et les changements du point 80.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.Jit.Frontend.cs` avec le contenu et les changements du point 80.
  - [x] Appliquer le point 81.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Motorola/M68000/C68k.Execution.cs` avec le contenu et les changements du point 81.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Services/Dynarec/C68k.Jit.Execution.cs` avec le contenu et les changements du point 81.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Motorola/M68000/C68k.Interface.cs` avec le contenu et les changements du point 81.
  - [x] Appliquer le point 82.
    - [x] Modifier `src/RetroMediaLab.Chips/Audio/Yamaha/SCSP/Services/Scsp.cs` avec le contenu et les changements du point 82.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Saturn.Machine.cs` avec le contenu et les changements du point 82.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Constants/Option.Constants.cs` avec le contenu et les changements du point 82.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Services/Managed.Core.cs` avec le contenu et les changements du point 82.
  - [x] Appliquer le point 84.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.State.cs` avec le contenu et les changements du point 84.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Constants/Sh2.Jit.Constants.cs` avec le contenu et les changements du point 84.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Jit.State.cs` avec le contenu et les changements du point 84.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Instruction.Kind.cs` avec le contenu et les changements du point 84.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.IR.Builder.cs` avec le contenu et les changements du point 84.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.IR.Arithmetic.cs` avec le contenu et les changements du point 84.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.IR.Logical.cs` avec le contenu et les changements du point 84.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.IR.Transfers.cs` avec le contenu et les changements du point 84.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.IR.Branches.cs` avec le contenu et les changements du point 84.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.IR.System.cs` avec le contenu et les changements du point 84.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.IR.Compiler.cs` avec le contenu et les changements du point 84.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Interpreter.cs` avec le contenu et les changements du point 84.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Jit.Frontend.cs` avec le contenu et les changements du point 84.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Core.cs` avec le contenu et les changements du point 84.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Jit.Execution.cs` avec le contenu et les changements du point 84.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Jit.Callbacks.cs` avec le contenu et les changements du point 84.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Saturn/Saturn.Machine.cs` avec le contenu et les changements du point 84.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Constants/Option.Constants.cs` avec le contenu et les changements du point 84.
  - [x] Appliquer le point 85.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Generic.Instruction.Kind.cs` avec le contenu et les changements du point 85.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.cs` avec le contenu et les changements du point 85.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Constants/Sh2.Generic.Jit.Constants.cs` avec le contenu et les changements du point 85.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Generic.Jit.State.cs` avec le contenu et les changements du point 85.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Generic.IR.Builder.cs` avec le contenu et les changements du point 85.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Generic.IR.Arithmetic.cs` avec le contenu et les changements du point 85.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Generic.IR.Transfers.cs` avec le contenu et les changements du point 85.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Generic.IR.Control.cs` avec le contenu et les changements du point 85.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Generic.IR.Compiler.cs` avec le contenu et les changements du point 85.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Constants/Sh2.Generic.Jit.Memory.Constants.cs` avec le contenu et les changements du point 85.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Generic.IR.Read.Fast.cs` avec le contenu et les changements du point 85.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Generic.Jit.Memory.cs` avec le contenu et les changements du point 85.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Generic.Jit.Memory.Policy.cs` avec le contenu et les changements du point 85.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Generic.Jit.Frontend.cs` avec le contenu et les changements du point 85.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Generic.Execution.Pipeline.cs` avec le contenu et les changements du point 85.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Generic.Jit.Execution.cs` avec le contenu et les changements du point 85.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH7095/Services/Sh7095.cs` avec le contenu et les changements du point 85.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/ThirtyTwoX/Hardware/Mega32X.cs` avec le contenu et les changements du point 85.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Generic.Jit.Callbacks.cs` avec le contenu et les changements du point 85.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.BlockDecoder.cs` avec le contenu et les changements du point 85.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.BlockInliner.cs` avec le contenu et les changements du point 85.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Blocks.cs` avec le contenu et les changements du point 85.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.CompilationProfile.cs` avec le contenu et les changements du point 85.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Direct.Dispatch.cs` avec le contenu et les changements du point 85.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.LiveNativeBlocks.cs` avec le contenu et les changements du point 85.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.LiveNativeContext.cs` avec le contenu et les changements du point 85.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.NativeBlocks.cs` avec le contenu et les changements du point 85.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.NativeCachedReads.cs` avec le contenu et les changements du point 85.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.NativeIdle.cs` avec le contenu et les changements du point 85.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.NativeMappedReads.cs` avec le contenu et les changements du point 85.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.NativeRuntime.cs` avec le contenu et les changements du point 85.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.NativeTimingProfile.cs` avec le contenu et les changements du point 85.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Compilation/Sh2X64RegisterBlock.cs` avec le contenu et les changements du point 85.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Compilation/Sh2X64Context.cs` avec le contenu et les changements du point 85.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Compilation/Sh2X64Block.Memory.cs` avec le contenu et les changements du point 85.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Compilation/Sh2X64Block.Idle.cs` avec le contenu et les changements du point 85.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Compilation/Sh2X64Block.Execution.cs` avec le contenu et les changements du point 85.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Compilation/Sh2X64Block.cs` avec le contenu et les changements du point 85.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Compilation/Sh2X64Block.Control.cs` avec le contenu et les changements du point 85.
  - [x] Appliquer le point 86.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Arm7Di.cs` avec le contenu et les changements du point 86.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Constants/Arm7Di.Jit.Constants.cs` avec le contenu et les changements du point 86.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Services/Dynarec/Arm7Di.Jit.State.cs` avec le contenu et les changements du point 86.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Services/Dynarec/Arm7Di.IR.Builder.cs` avec le contenu et les changements du point 86.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Services/Dynarec/Arm7Di.IR.Shifter.cs` avec le contenu et les changements du point 86.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Services/Dynarec/Arm7Di.IR.Data.cs` avec le contenu et les changements du point 86.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Services/Dynarec/Arm7Di.IR.Transfers.cs` avec le contenu et les changements du point 86.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Services/Dynarec/Arm7Di.IR.Control.cs` avec le contenu et les changements du point 86.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Services/Dynarec/Arm7Di.IR.Compiler.cs` avec le contenu et les changements du point 86.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Services/Dynarec/Arm7Di.Jit.Status.cs` avec le contenu et les changements du point 86.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Services/Dynarec/Arm7Di.Jit.Callbacks.cs` avec le contenu et les changements du point 86.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Services/Dynarec/Arm7Di.Jit.Frontend.cs` avec le contenu et les changements du point 86.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Services/Dynarec/Arm7Di.Jit.Execution.cs` avec le contenu et les changements du point 86.
    - [x] Modifier `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Aica.Machine.cs` avec le contenu et les changements du point 86.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Arm7Di.Recompiler.cs` avec le contenu et les changements du point 86.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Arm7Di.Recompiler.Contracts.cs` avec le contenu et les changements du point 86.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Arm7Di.X64Recompiler.cs` avec le contenu et les changements du point 86.
  - [x] Corriger le classement de trois actions SH-4 dans le suivi.
    - [x] Modifier `docs/chips/Common/Dynarec.Chips.SegaEmu.AcornEmu.Application.Corrections.md` pour rattacher Sh4.Mmu.Core.cs, Sh4.FastMmu.cs et Sh4.CacheAndTlbController.cs au point 88, où leur code est effectivement fourni, avant application.
  - [x] Appliquer le point 87.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.IR.Builder.cs` avec le contenu et les changements du point 87.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.IR.Integer.cs` avec le contenu et les changements du point 87.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.IR.Integer.Carry.cs` avec le contenu et les changements du point 87.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.IR.Integer.Compare.cs` avec le contenu et les changements du point 87.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Constants/Sh4.Portable.Constants.cs` avec le contenu et les changements du point 87.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.IR.Integer.Division.cs` avec le contenu et les changements du point 87.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.IR.Floating.cs` avec le contenu et les changements du point 87.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.IR.Memory.cs` avec le contenu et les changements du point 87.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Jit.Memory.cs` avec le contenu et les changements du point 87.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.IR.Control.cs` avec le contenu et les changements du point 87.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.IR.Floating.Special.cs` avec le contenu et les changements du point 87.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Jit.Floating.cs` avec le contenu et les changements du point 87.
  - [x] Appliquer le point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.IR.Contracts.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Builder.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Verification.cs` avec le contenu et les changements du point 88.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Floating.Status.cs` avec le contenu et les changements du point 88.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Floating.Status.cs` avec le contenu et les changements du point 88.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Floating.Status.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Compiler.cs` pour ajouter le dispatch de ClearFloatingStatus et ReadFloatingStatus du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Compiler.cs` pour ajouter le dispatch de ClearFloatingStatus et ReadFloatingStatus du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Compiler.cs` pour ajouter le dispatch de ClearFloatingStatus et ReadFloatingStatus du point 88.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.IR.Floating.Status.cs` avec le contenu et les changements du point 88.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.IR.Compiler.cs` avec le contenu et les changements du point 88.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Jit.State.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.CoreRegisters.cs` avec le contenu et les changements du point 88.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Jit.Callbacks.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.Contracts.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Run.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.Execution.cs` avec le contenu et les changements du point 88.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Jit.Frontend.cs` avec le contenu et les changements du point 88.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.IR.Code.Guard.cs` avec le contenu et les changements du point 88.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Jit.Code.Memory.cs` avec le contenu et les changements du point 88.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Memory/AddressSpace/Sh4.Address.Space.Code.View.cs` avec le contenu et les changements du point 88.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Jit.Capture.cs` avec le contenu et les changements du point 88.
    - [x] Remplacer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.RecompilerDriver.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/Memory/Flash/DreamcastFlash.Contracts.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/Memory/Flash/Dreamcast.Nv.Memory.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Interfaces/ISh4.Memory.Map.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Hardware/Memory/Dreamcast.Memory.Area0.cs` avec le contenu et les changements du point 88.
    - [x] Créer `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/Dreamcast/Hardware/Memory/Constants/Dreamcast.Memory.Code.Constants.cs` avec le contenu et les changements du point 88.
    - [x] Créer `src/RetroMediaLab.Chips/Memory/Flash/Constants/Dreamcast.Nv.Memory.Code.Constants.cs` avec le contenu et les changements du point 88.
    - [x] Remplacer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.BlockManager.Contracts.cs` avec le contenu et les changements du point 88.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Jit.Entry.cs` avec le contenu et les changements du point 88.
    - [x] Remplacer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.BlockManager.cs` avec le contenu et les changements du point 88.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Jit.Invalidation.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.DreamcastAudioClock.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Machine.Memory.Map.cs` avec le contenu et les changements du point 88.
    - [x] Remplacer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.ShilCanonical.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Shil.Contracts.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interface.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Virtual.Memory.Windows.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Virtual.Memory.Posix.cs` avec le contenu et les changements du point 88.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Memory/AddressSpace/Sh4.Address.Space.Compilation.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Execution.cs` avec le contenu et les changements du point 88.
    - [x] Remplacer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Fault.Handler.Windows.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Host.Runtime.Posix.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Mmu.Contracts.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Machine.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Services/Managed.Core.Dreamcast.Lifecycle.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Memory/AddressSpace/Sh4.Address.Space.Managed.Write.cs` avec le contenu et les changements du point 88.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Native.Backend.Contracts.cs` avec le contenu et les changements du point 88.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.NativeTranslationInvalidation.cs` avec le contenu et les changements du point 88.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.SsaRegisterAllocator.cs` avec le contenu et les changements du point 88.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64.Recompiler.cs` avec le contenu et les changements du point 88.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.BlockChecks.cs` avec le contenu et les changements du point 88.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.Exceptions.cs` avec le contenu et les changements du point 88.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.FloatingPoint.cs` avec le contenu et les changements du point 88.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.Integer.cs` avec le contenu et les changements du point 88.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.MainLoop.cs` avec le contenu et les changements du point 88.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.Memory.cs` avec le contenu et les changements du point 88.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64Recompiler.Registers.cs` avec le contenu et les changements du point 88.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X64RegisterAllocator.cs` avec le contenu et les changements du point 88.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X86.Compiler.cs` avec le contenu et les changements du point 88.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X86Compiler.Contracts.cs` avec le contenu et les changements du point 88.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X86Compiler.Opcodes.cs` avec le contenu et les changements du point 88.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.X86RegisterAllocator.cs` avec le contenu et les changements du point 88.
    - [x] Supprimer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.XbyakBaseCompiler.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Decoder.cs` pour retirer uniquement l’enveloppe extérieure SH4_DYNAREC_NONE du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Ssa.Optimizer.cs` pour retirer uniquement l’enveloppe extérieure SH4_DYNAREC_NONE du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.SsaOptimizer.Contracts.cs` pour retirer uniquement l’enveloppe extérieure SH4_DYNAREC_NONE du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Shil.cs` pour retirer uniquement l’enveloppe extérieure SH4_DYNAREC_NONE du point 88.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Services/Managed.Core.Dreamcast.Configuration.cs` pour rendre ConfigureDreamcastExecution void et retirer son retour, conformément au point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Mmu.Core.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.FastMmu.cs` avec le contenu et les changements du point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.CacheAndTlbController.cs` avec le contenu et les changements du point 88.
  - [x] Corriger les deux écarts d’application identifiés après le point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Execution.Run.cs` pour appliquer les compteurs et durées du point 27 omis du manifeste, et aligner le bloc de contrôle de progression appliqué au point 88.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Interpreter.Execution.cs` pour placer ExecutePortableColdInstruction dans Sh4Interpreter, qui possède ExecuteOpcode et ReadNextOpcode, et retirer sa déclaration ajoutée par erreur à Sh4Executor.
  - [x] Appliquer le point 89.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.IR.Contracts.cs` pour ajouter FloatFusedMultiplyAdd et son contrat du point 89.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Builder.cs` pour ajouter FloatFusedMultiplyAdd et son contrat du point 89.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Verification.cs` pour ajouter FloatFusedMultiplyAdd et son contrat du point 89.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Jit.Register.Pools.cs` avec le contenu et les changements du point 89.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.Register.Allocator.cs` pour réserver le troisième registre scratch seulement aux blocs FMA, selon le point 89.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Native.Fma.Encoding.cs` avec le contenu et les changements du point 89.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/X64.Emitter.Fma.cs` avec le contenu et les changements du point 89.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/X86.Emitter.Fma.cs` avec le contenu et les changements du point 89.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Arm64.Emitter.Fma.cs` avec le contenu et les changements du point 89.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Fma.cs` avec le contenu et les changements du point 89.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Fma.cs` avec le contenu et les changements du point 89.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Fma.cs` avec le contenu et les changements du point 89.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Compiler.cs` pour ajouter le dispatch FMA du point 89.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Compiler.cs` pour ajouter le dispatch FMA du point 89.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Compiler.cs` pour ajouter le dispatch FMA du point 89.
  - [x] Appliquer le point 90.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.IR.Contracts.cs` avec le contenu et les changements du point 90.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Builder.cs` avec le contenu et les changements du point 90.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Verification.cs` avec le contenu et les changements du point 90.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Native.Conversion.Encoding.cs` avec le contenu et les changements du point 90.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/X64.Emitter.Conversion.cs` avec le contenu et les changements du point 90.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/X86.Emitter.Conversion.cs` avec le contenu et les changements du point 90.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Arm64.Emitter.Conversion.cs` avec le contenu et les changements du point 90.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Floating.Conversion.cs` avec le contenu et les changements du point 90.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Floating.Conversion.cs` avec le contenu et les changements du point 90.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Floating.Conversion.cs` avec le contenu et les changements du point 90.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Compiler.cs` pour ajouter les deux conversions flottantes natives du point 90.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Compiler.cs` pour ajouter les deux conversions flottantes natives du point 90.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Compiler.cs` pour ajouter les deux conversions flottantes natives du point 90.
  - [x] Appliquer le point 91.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Samsung/SSP1601/Constants/Ssp1601.Dynarec.Constants.cs` avec le contenu et les changements du point 91.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Samsung/SSP1601/Services/Dynarec/Ssp1601.IR.Registers.cs` avec le contenu et les changements du point 91.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Samsung/SSP1601/Services/Dynarec/Ssp1601.IR.Addressing.cs` avec le contenu et les changements du point 91.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Samsung/SSP1601/Services/Dynarec/Ssp1601.IR.Instructions.cs` avec le contenu et les changements du point 91.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Samsung/SSP1601/Services/Dynarec/Ssp1601.IR.Block.cs` avec le contenu et les changements du point 91.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Samsung/SSP1601/Services/Dynarec/Ssp1601.Jit.Frontend.cs` avec le contenu et les changements du point 91.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Samsung/SSP1601/Ssp1601.Instructions.cs` avec le contenu et les changements du point 91.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Samsung/SSP1601/Services/Dynarec/Ssp1601.Dynarec.Lifecycle.cs` avec le contenu et les changements du point 91.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Samsung/SSP1601/Ssp1601.cs` avec le contenu et les changements du point 91.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Samsung/SSP1601/ISsp1601Bus.cs` avec le contenu et les changements du point 91.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Cartridge/Svp.cs` avec le contenu et les changements du point 91.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Cartridge/Svp.Memory.cs` avec le contenu et les changements du point 91.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Cartridge/MdCartridge.Context.cs` avec le contenu et les changements du point 91.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Cartridge/Md.Cartridge.cs` avec le contenu et les changements du point 91.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Constants/Option.Constants.cs` avec le contenu et les changements du point 91.
    - [x] Modifier `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Services/Managed.Core.Options.cs` avec le contenu et les changements du point 91.
  - [x] Appliquer le point 92.
    - [x] Créer `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/Constants/Scu.Dsp.Portable.Constants.cs` avec le bloc et les trois compléments de constantes du point 92.
    - [x] Créer `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/Services/Dsp/Compilation/Scu.Dsp.IR.State.cs` avec le contenu et les changements du point 92.
    - [x] Créer `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/Services/Dsp/Compilation/Scu.Dsp.IR.Alu.cs` avec le contenu et les changements du point 92.
    - [x] Créer `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/Services/Dsp/Compilation/Scu.Dsp.IR.Transfer.cs` avec le contenu et les changements du point 92.
    - [x] Créer `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/Services/Dsp/Compilation/Scu.Dsp.IR.Control.cs` avec le contenu et les changements du point 92.
    - [x] Créer `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/Services/Dsp/Compilation/Scu.Dsp.IR.Compiler.cs` avec le contenu et les changements du point 92.
    - [x] Créer `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/Services/Dsp/Compilation/Scu.Dsp.Jit.Frontend.cs` avec le contenu et les changements du point 92.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/Services/Dsp/Execution/Interpreter/Scu.Dsp.Interpreter.cs` avec le contenu et les changements du point 92.
    - [x] Remplacer `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/Services/Dsp/Compilation/Scu.Dsp.Native.Runtime.cs` avec le contenu et les changements du point 92.
    - [x] Supprimer `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/Services/Dsp/Compilation/Scu.Dsp.Native.Translation.cs` avec le contenu et les changements du point 92.
    - [x] Supprimer `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/Services/Dsp/Compilation/X64/Scu.Dsp.X64.Compiler.cs` avec le contenu et les changements du point 92.
    - [x] Supprimer `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/Services/Dsp/Compilation/X64/Scu.Dsp.X64.Unwind.cs` avec le contenu et les changements du point 92.
    - [x] Supprimer `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/Services/Dsp/Compilation/X86/Scu.Dsp.X86.Compiler.cs` avec le contenu et les changements du point 92.
    - [x] Supprimer `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/Services/Dsp/Compilation/Arm64/Scu.Dsp.Arm64.Compiler.cs` avec le contenu et les changements du point 92.
    - [x] Remplacer `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/Contracts/Scu.Dsp.Native.Operation.cs` avec le contenu et les changements du point 92.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/Contracts/Scu.Dsp.Native.Layout.cs` pour retirer DspWorkOffset et DspWorkIndex du point 92.
    - [x] Modifier `src/RetroMediaLab.Chips/Controllers/Yamaha/SCU/Constants/Scu.Dsp.Compilation.Constants.cs` pour retirer uniquement les sept constantes obsolètes énumérées au point 92.
  - [x] Appliquer le point 93.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.IR.Contracts.cs` pour déclarer et vérifier CountLeadingZeros32 selon le point 93.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Verification.cs` pour déclarer et vérifier CountLeadingZeros32 selon le point 93.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Constants/Native.Leading.Zeros.Encoding.cs` avec le contenu et les changements du point 93.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/X64.Emitter.Leading.Zeros.cs` avec le contenu et les changements du point 93.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/X86/Services/X86.Emitter.Leading.Zeros.cs` avec le contenu et les changements du point 93.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Arm64/Services/Arm64.Emitter.Leading.Zeros.cs` avec le contenu et les changements du point 93.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Leading.Zeros.cs` avec le contenu et les changements du point 93.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Leading.Zeros.cs` avec le contenu et les changements du point 93.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Leading.Zeros.cs` avec le contenu et les changements du point 93.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Compiler.cs` pour ajouter le dispatch CountLeadingZeros32 du point 93.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Compiler.cs` pour ajouter le dispatch CountLeadingZeros32 du point 93.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Compiler.cs` pour ajouter le dispatch CountLeadingZeros32 du point 93.
  - [x] Appliquer le point 94.
    - [x] Créer `src/RetroMediaLab.Chips/Audio/Yamaha/SCSP/Services/Dsp/Scsp.Dsp.IR.State.cs` avec le contenu et les changements du point 94.
    - [x] Créer `src/RetroMediaLab.Chips/Audio/Yamaha/SCSP/Constants/Scsp.Dsp.Portable.Constants.cs` avec le contenu et les changements du point 94.
    - [x] Créer `src/RetroMediaLab.Chips/Audio/Yamaha/SCSP/Services/Dsp/Scsp.Dsp.IR.Sample.Format.cs` avec le contenu et les changements du point 94.
    - [x] Créer `src/RetroMediaLab.Chips/Audio/Yamaha/SCSP/Services/Dsp/Scsp.Dsp.IR.Compiler.cs` avec le contenu et les changements du point 94.
    - [x] Créer `src/RetroMediaLab.Chips/Audio/Yamaha/SCSP/Services/Dsp/Scsp.Dsp.Jit.Frontend.cs` avec le contenu et les changements du point 94.
    - [x] Remplacer `src/RetroMediaLab.Chips/Audio/Yamaha/SCSP/Services/Dsp/Scsp.Dsp.Dynarec.cs` avec le contenu et les changements du point 94.
    - [x] Modifier `src/RetroMediaLab.Chips/Audio/Yamaha/SCSP/Services/Dsp/Scsp.Dsp.State.cs` avec le contenu et les changements du point 94.
    - [x] Supprimer `src/RetroMediaLab.Chips/Audio/Yamaha/SCSP/Services/Dsp/Scsp.Dsp.Compiler.cs` avec le contenu et les changements du point 94.
    - [x] Supprimer `src/RetroMediaLab.Chips/Audio/Yamaha/SCSP/Services/Dsp/Scsp.Dsp.X64.cs` avec le contenu et les changements du point 94.
    - [x] Supprimer `src/RetroMediaLab.Chips/Audio/Yamaha/SCSP/Services/Dsp/Scsp.Dsp.X86.cs` avec le contenu et les changements du point 94.
  - [x] Appliquer le point 95.
    - [x] Créer `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Constants/Aica.Dsp.Portable.Constants.cs` avec le contenu et les changements du point 95.
    - [x] Créer `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Dsp/Aica.Dsp.IR.Compiler.cs` avec le contenu et les changements du point 95.
    - [x] Créer `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Dsp/Aica.Dsp.Jit.Frontend.cs` avec le contenu et les changements du point 95.
    - [x] Modifier `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Aica.Machine.cs` avec le contenu et les changements du point 95.
    - [x] Supprimer `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Dsp/AicaDsp.X64.cs` avec le contenu et les changements du point 95.
    - [x] Supprimer `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Dsp/AicaDsp.X86.cs` avec le contenu et les changements du point 95.
    - [x] Renommer `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Contracts/AicaDspInstruction.cs` vers `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Contracts/Aica.Dsp.Instruction.cs` et appliquer le contenu du point 95.
    - [x] Renommer `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Contracts/AicaDspRegisters.cs` vers `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Contracts/Aica.Dsp.Registers.cs` et appliquer le contenu du point 95.
    - [x] Renommer `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Contracts/AicaDspState.cs` vers `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Contracts/Aica.Dsp.State.cs` et appliquer le contenu du point 95.
    - [x] Renommer `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Dsp/AicaDsp.Decoder.cs` vers `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Dsp/Aica.Dsp.Decoder.cs` et appliquer le contenu du point 95.
    - [x] Renommer `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Dsp/AicaDsp.Dynarec.cs` vers `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Dsp/Aica.Dsp.Dynarec.cs` et appliquer le contenu du point 95.
    - [x] Renommer `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Dsp/AicaDsp.Interpreter.cs` vers `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Dsp/Aica.Dsp.Interpreter.cs` et appliquer le contenu du point 95.
    - [x] Renommer `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Dsp/AicaDsp.SampleFormat.cs` vers `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Dsp/Aica.Dsp.Sample.Format.cs` et appliquer le contenu du point 95.
    - [x] Renommer `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Dsp/AicaDsp.cs` vers `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Services/Dsp/Aica.Dsp.cs` et appliquer le contenu du point 95.
  - [x] Appliquer le point 98.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Jit.Ram.Views.cs` avec le contenu et les changements du point 98.
    - [x] Créer `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Memory/AddressSpace/Sh4.Address.Space.Fast.Ram.cs` avec le contenu et les changements du point 98.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Memory.cs` avec le contenu et les changements du point 98.
  - [x] Appliquer le point 99.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Contracts/Jit.IR.Contracts.cs` pour déclarer et vérifier DivideWideWordUnsignedLow au point 99.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Jit.IR.Verification.cs` pour déclarer et vérifier DivideWideWordUnsignedLow au point 99.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Division.Wide.Word.cs` avec le contenu et les changements du point 99.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Division.Wide.Word.cs` avec le contenu et les changements du point 99.
    - [x] Créer `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Division.Wide.Word.cs` avec le contenu et les changements du point 99.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Compiler.cs` pour ajouter le dispatch DivideWideWordUnsignedLow du point 99.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X86/Jit.X86.Compiler.cs` pour ajouter le dispatch DivideWideWordUnsignedLow du point 99.
    - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/Arm64/Jit.Arm64.Compiler.cs` pour ajouter le dispatch DivideWideWordUnsignedLow du point 99.
  - [x] Appliquer le complément de stockage du point 101.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Samsung/SSP1601/Ssp1601.cs` pour étendre le stockage privé à StateBytes et limiter RegisterState au préfixe ContextSize, selon le point 101.
  - [x] Appliquer le point 105.
    - [x] Modifier `tests/RetroMediaLab.Chips.Tests/Controllers/Yamaha/SCU/Scu.Dsp.Compilation.Tests.cs` avec le contenu et les changements du point 105.
  - [x] Compiler Chips et corriger les défauts d’intégration constatés.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Services/Dynarec/Arm7Di.IR.Builder.cs` dans WriteArithmeticFlags pour fermer l’appel Register : parenthèse manquante signalée par CS1026 à la ligne 83.
    - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Generic.IR.Transfers.cs` pour retirer les deux copies identiques de CallValue et Call, déjà définies dans Sh2.Generic.IR.Builder.cs (CS0111).
    - [x] Créer `artifacts/Tests_Chips/Common/Dynarec/Current/Debug/retromedialab.chips.dll` par compilation ciblée du projet Chips et écrire le résultat dans `artifacts/Tests_Chips/Common/Dynarec/Results/Dynarec.Chips.Build.Debug.log`.
  - [ ] Consolider la validation et les résultats après application.
    - [ ] Modifier ce fichier de suivi avec le diff réellement appliqué, les compilations ciblées et les tests existants pertinents exécutés, ainsi que toute limitation restant constatée.


## Corrections nécessaires constatées pendant l’intégration

Le manifeste rattachait trois modifications MMU SH-4 au point 87, alors que leurs instructions figurent au point 88. Le suivi est corrigé ; le document de référence n’est pas modifié. Les défauts de compilation établis sont détaillés avec leur code correctif ci-dessous. Chaque défaut constaté sera inscrit ici avec le fichier concerné et l’action précise avant sa correction ; aucun défaut hypothétique n’est déclaré acquis.

Les actions de dispatch FP commun, de suppression des enveloppes SHIL et de signature ConfigureDreamcastExecution étaient décrites en prose mais absentes du manifeste dédupliqué. Elles sont ajoutées au suivi avant leur application, sans modifier la référence.

Les compléments FMA (contrats, builder, vérification, allocation et dispatchs) et les dispatchs de conversion décrits en prose aux points 89–90 sont également ajoutés au suivi avant application.

Écarts constatés : le complément de Run() au point 27 n’avait pas d’entrée dans le manifeste ; le fichier Sh4.Interpreter.Execution.cs contient deux classes et le helper froid a été ajouté dans la seconde au lieu de sa propriétaire Sh4Interpreter. Ces deux corrections portent sur l’application du lot, pas sur un défaut préexistant.

Les constantes SCU et la suppression de son ancien espace de travail, ainsi que les branchements communs CLZ et le stockage SSP1601 du point 101, sont ajoutés au suivi : leur contenu figurait dans la référence mais leur action était absente du manifeste.

Première compilation ciblée Chips Debug : échec sur CS1026 dans Arm7Di.IR.Builder.cs, ligne 83. Le code repris du document contient une parenthèse fermante manquante dans WriteArithmeticFlags. Aucun test exécuté.

Après correction de la syntaxe ARM7DI, la compilation signale deux déclarations identiques Call/CallValue dans les partials du générateur SH-2 générique. La définition du builder est conservée ; les copies du fichier de transferts sont retirées.

## Plan de rédaction des correctifs reproductibles

- [x] Compléter ce document avec le code exact, sans modifier la référence ni les sources pendant cette rédaction.
  - [x] Modifier `docs/chips/Common/Dynarec.Chips.SegaEmu.AcornEmu.Application.Corrections.md` pour ajouter les blocs avant/après des défauts de compilation, les compléments de constantes omis et leur état réel d’application.

## Code exact des corrections

Les blocs suivants complètent le document de référence sans le modifier. « À appliquer » signifie que le code ci-dessous est proposé dans ce document, mais pas encore écrit dans les sources. Après leur application, les compilations ciblées Chips Debug et Release réussissent sans erreur ni avertissement. Cette compilation ne constitue pas une validation fonctionnelle des moteurs.

### src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Services/Dynarec/Arm7Di.IR.Builder.cs

**État : déjà appliqué ; compilation suivante passée au contrôle des autres fichiers.** Fermer l’appel Register dans WriteArithmeticFlags (CS1026).

Remplacer :
```csharp
        private void WriteArithmeticFlags(J.Value result, J.Value carry, J.Value overflow)
        {
            J.Value nz = Or(And(result, N.Negative), _b.Choose(Equal(result, 0), U(N.Zero), U(0)));
            Register(R.RN_PSR_FLAGS, Or(And(Flags, ~N.FlagsMask), Or(nz,
                Or(_b.Choose(carry, U(N.Carry), U(0)), _b.Choose(overflow, U(N.Overflow), U(0)))));
        }
```

Par :
```csharp
        private void WriteArithmeticFlags(J.Value result, J.Value carry, J.Value overflow)
        {
            J.Value nz = Or(And(result, N.Negative), _b.Choose(Equal(result, 0), U(N.Zero), U(0)));
            Register(R.RN_PSR_FLAGS, Or(And(Flags, ~N.FlagsMask), Or(nz,
                Or(_b.Choose(carry, U(N.Carry), U(0)), _b.Choose(overflow, U(N.Overflow), U(0))))));
        }
```

### src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Generic.IR.Transfers.cs

**État : déjà appliqué.** Supprimer uniquement les définitions dupliquées de `CallValue` et `Call` dans le partial Transfers. Ne pas supprimer leurs appels. Les définitions uniques conservées dans `Sh2.Generic.IR.Builder.cs` sont :
```csharp
        private J.Value CallValue(N.Helper helper, params J.Value[] arguments)
            => _b.Call((int)helper, J.IrType.I32, arguments);
        private void Call(N.Helper helper, params J.Value[] arguments)
            => _b.Call((int)helper, null, arguments);
```

### src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/X64.Emitter.Leading.Zeros.cs

**État : appliqué.** Les méthodes Condition et Arithmetic masquent les énumérations. Remplacer intégralement ce fichier par :

```csharp
namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class X64
{
    internal partial class Emitter
    {
        internal void CountLeadingZeros32(Register source, Register destination)
        {
            if ((uint)source >= 16 || (uint)destination >= 16) throw new ArgumentOutOfRangeException();
            Prefix(Width.Dword, destination, source);
            Byte(NativeLeadingZerosEncoding.Escape);
            Byte(NativeLeadingZerosEncoding.BitScanReverse);
            Byte(NativeLeadingZerosEncoding.RegisterForm |
                (((int)destination & NativeLeadingZerosEncoding.RegisterMask) << NativeLeadingZerosEncoding.RegisterShift) |
                ((int)source & NativeLeadingZerosEncoding.RegisterMask));
            int zero = ReserveJump(X64.Condition.Zero);
            BinaryImmediate(X64.Arithmetic.Xor, NativeLeadingZerosEncoding.HighestWordBit, destination, Width.Dword);
            int done = ReserveJump();
            PatchJump(zero, Position);
            MoveImmediate(NativeLeadingZerosEncoding.ZeroResult, destination, Width.Dword);
            PatchJump(done, Position);
        }
    }
}
```

### src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Conditional.cs

**État : appliqué.** Utiliser le membre réellement déclaré par X64.Condition (CS0117).

Remplacer :
```csharp
X64.Condition.Equal
```

Par :
```csharp
X64.Condition.Zero
```

### src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Constants/Aica.Dsp.Portable.Constants.cs

**État : appliqué.** Complément déjà fourni au point 95, omis lors de l’application ; valeurs reprises exactement de la référence.

Ajouter les membres suivants dans la classe existante, au même niveau que ses constantes actuelles :
```csharp
private const int PortableDataAddressBits = 13;
private const uint PortableHotThreshold = 2;
private const uint PortableRetryDispatches = 64;
private const int PortableMaximumBindings = 1;
```

### src/RetroMediaLab.Chips/Audio/Yamaha/SCSP/Constants/Scsp.Dsp.Portable.Constants.cs

**État : appliqué.** Complément du point 94, à placer dans la classe imbriquée Dsp.

Ajouter les membres suivants dans la classe existante, au même niveau que ses constantes actuelles :
```csharp
private const int PortableAddressBits = 20;
private const uint PortableHotThreshold = 2;
private const uint PortableRetryDispatches = 64;
private const int PortableMaximumBindings = 1;
```

### src/RetroMediaLab.Chips/CPU/Samsung/SSP1601/Constants/Ssp1601.Dynarec.Constants.cs

**État : appliqué.** Deux compléments du point 91 omis lors de l’application ; conserver les autres constantes.

Ajouter les membres suivants dans la classe existante, au même niveau que ses constantes actuelles :
```csharp
internal const int ProgramBytes = 0x20000;
internal const int CodePageShift = 12;
internal const int CodePageBytes = 1 << CodePageShift;
internal const int MaximumBlockInstructions = 32;
internal const uint HotThreshold = 2;
internal const uint RetryDispatches = 64;
internal const int MaximumBindings = 4096;
```

### src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Jit.Translation.cs

**État : appliqué.** Convertir explicitement l’offset int vers le paramètre uint ; valeurs inchangées (CS1503).

Remplacer :
```csharp
pcOffset: registerShift ? C.StoredPcOffset : C.OperandPcOffset
```

Par :
```csharp
pcOffset: checked((uint)(registerShift ? C.StoredPcOffset : C.OperandPcOffset))
```

### src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Jit.Memory.Windows.cs

**État : appliqué.** Parenthéser le quotient qui constitue le discriminant du switch (CS0034).

Remplacer :
```csharp
slot / N.WindowPageCount switch
```

Par :
```csharp
(slot / N.WindowPageCount) switch
```

### src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.IR.Base.cs

**État : appliqué.** Rendre explicite le type non signé du masque (CS0266).

Remplacer :
```csharp
uint mask = condition < 2 ? ZF : condition < 4 ? CF : condition < 6 ? PF : SF;
```

Par :
```csharp
uint mask = (uint)(condition < 2 ? ZF : condition < 4 ? CF : condition < 6 ? PF : SF);
```

### src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.IR.Extended.cs

**État : appliqué.** Éviter la promotion du masque en long (CS1503).

Remplacer :
```csharp
N.ByteMask & ~N.NibbleMask
```

Par :
```csharp
N.ByteMask & ~(uint)N.NibbleMask
```

### src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.CoreRegisters.cs

**État : appliqué.** Appliquer le vrai remplacement de la méthode du point 88. La signature sans paramètre est restée en place ; le callback natif demande updateHostMode: false (CS1739).

Remplacer :
```csharp
    internal void UpdateFpscr()
    {
        Fpscr.Full &= ~0x3F000u;
        if (Fpscr.Fr != OldFpscr.Fr)
        {
            Span<uint> registers = MemoryMarshal.Cast<float, uint>(FloatingRegisters);
            Span<uint> extended = MemoryMarshal.Cast<float, uint>(ExtendedFloatingRegisters);
            for (int index = 0; index < 16; index++)
                (registers[index], extended[index]) = (extended[index], registers[index]);
        }

        OldFpscr = Fpscr;
        SetHostRoundingMode(Fpscr.RoundingMode, Fpscr.Dn ? 1u : 0u);
    }
```

Par :
```csharp
    internal void UpdateFpscr(bool updateHostMode = true)
    {
        Fpscr.Full &= ~0x3F000u;
        if (Fpscr.Fr != OldFpscr.Fr)
        {
            Span<uint> registers = MemoryMarshal.Cast<float, uint>(FloatingRegisters);
            Span<uint> extended = MemoryMarshal.Cast<float, uint>(ExtendedFloatingRegisters);
            for (int index = 0; index < 16; index++)
                (registers[index], extended[index]) = (extended[index], registers[index]);
        }

        OldFpscr = Fpscr;
        if (updateHostMode)
            SetHostRoundingMode(Fpscr.RoundingMode, Fpscr.Dn ? 1u : 0u);
    }
```

### src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Constants/Sh4.Portable.Constants.cs

**État : appliqué.** Complément du point 98 omis lors de l’application.

Ajouter les membres suivants dans la classe existante, au même niveau que ses constantes actuelles :
```csharp
internal const int VirtualRegionShift = 29;
internal const uint ControlRegion = 7;
```

### src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.IR.Shifts.cs

**État : appliqué.** Renommer seulement la variable locale de cette branche pour éviter le conflit de portée avec carry dans la méthode englobante (CS0136).

Remplacer :
```csharp
                WriteSized(destination, Const(0), bits);
                J.Value carry = Const(0);
                if (left && arithmetic || bits == C.LongBits)
                {
                    J.Value last = left ? And(source, 1) : ShiftRight(source, C.LongBits - 1);
                    carry = _b.Choose(Equal(count, (uint)bits), ShiftLeft(last, C.CarryShift), Const(0));
                }
                ShiftResultFlags(Const(0), bits, carry,
                    left && arithmetic ? ShiftLeft(NonZero(source), 7) : Const(0), extend: true);
```

Par :
```csharp
                WriteSized(destination, Const(0), bits);
                J.Value tailCarry = Const(0);
                if (left && arithmetic || bits == C.LongBits)
                {
                    J.Value last = left ? And(source, 1) : ShiftRight(source, C.LongBits - 1);
                    tailCarry = _b.Choose(Equal(count, (uint)bits), ShiftLeft(last, C.CarryShift), Const(0));
                }
                ShiftResultFlags(Const(0), bits, tailCarry,
                    left && arithmetic ? ShiftLeft(NonZero(source), 7) : Const(0), extend: true);
```

## Application des correctifs documentés

- [x] Appliquer les douze correctifs restants dans leur ordre de rédaction.
  - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/X64/Services/X64.Emitter.Leading.Zeros.cs` avec le bloc correctif de la section correspondante ci-dessus.
  - [x] Modifier `src/RetroMediaLab.Chips/Common/Dynarec/Services/Compilation/X64/Jit.X64.Conditional.cs` avec le bloc correctif de la section correspondante ci-dessus.
  - [x] Modifier `src/RetroMediaLab.Chips/Audio/Yamaha/AICA/Constants/Aica.Dsp.Portable.Constants.cs` avec le bloc correctif de la section correspondante ci-dessus.
  - [x] Modifier `src/RetroMediaLab.Chips/Audio/Yamaha/SCSP/Constants/Scsp.Dsp.Portable.Constants.cs` avec le bloc correctif de la section correspondante ci-dessus.
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Samsung/SSP1601/Constants/Ssp1601.Dynarec.Constants.cs` avec le bloc correctif de la section correspondante ci-dessus.
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/ARM/Common/ARM26/Services/Execution/Dynarec/Arm26.Jit.Translation.cs` avec le bloc correctif de la section correspondante ci-dessus.
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.Jit.Memory.Windows.cs` avec le bloc correctif de la section correspondante ci-dessus.
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.IR.Base.cs` avec le bloc correctif de la section correspondante ci-dessus.
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Zilog/Z80/Instruction/Services/Execution/Dynarec/Z80.IR.Extended.cs` avec le bloc correctif de la section correspondante ci-dessus.
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.CoreRegisters.cs` avec le bloc correctif de la section correspondante ci-dessus.
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Constants/Sh4.Portable.Constants.cs` avec le bloc correctif de la section correspondante ci-dessus.
  - [x] Modifier `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.IR.Shifts.cs` avec le bloc correctif de la section correspondante ci-dessus.
- [x] Compiler Chips en Debug puis Release.
  - [x] Créer les binaires ciblés dans `artifacts/Tests_Chips/Common/Dynarec/Current/Debug/` et le journal `artifacts/Tests_Chips/Common/Dynarec/Results/Dynarec.Chips.Build.Debug.log`.
  - [x] Créer les binaires ciblés dans `artifacts/Tests_Chips/Common/Dynarec/Current/Release/` et le journal `artifacts/Tests_Chips/Common/Dynarec/Results/Dynarec.Chips.Build.Release.log`.

## Résultat de cette application

Les douze correctifs restants sont écrits dans leurs fichiers sources et comparés aux blocs de ce document (12/12 conformes). `dotnet build --no-restore` du projet Chips réussit en Debug et Release : zéro erreur, zéro avertissement. Les deux DLL et leurs journaux sont conservés aux emplacements du plan. Aucun test fonctionnel, benchmark, build Acorn/Sega ou commit n’a été exécuté pendant cette application ciblée. Le document de référence est inchangé.

## Complément de compilation DebugOptimized

- [x] Conserver les builds Chips dans les trois configurations Debug, DebugOptimized et Release.
  - [x] Créer `artifacts/Tests_Chips/Common/Dynarec/Current/DebugOptimized/retromedialab.chips.dll` par compilation ciblée Chips DebugOptimized et écrire le journal `artifacts/Tests_Chips/Common/Dynarec/Results/Dynarec.Chips.Build.DebugOptimized.log`, en conservant les builds Debug et Release existants.
  - [x] Modifier `docs/chips/Common/Dynarec.Chips.SegaEmu.AcornEmu.Application.Corrections.md` pour consigner le résultat et la présence des trois builds.

DebugOptimized : compilation ciblée réussie, zéro erreur et zéro avertissement. Présence des trois DLL vérifiée dans `Current/Debug/`, `Current/DebugOptimized/` et `Current/Release/`. Les builds et journaux précédents sont conservés ; aucune recompilation redondante de Debug ou Release.

## Raccordements au moteur refondu — adaptation des puces

Les extensions de division, de flottants et de `MayExit` ajoutées au moteur commun ont été retirées par l’utilisateur. Le raccordement doit utiliser le contrat Common existant. Les modifications ci-dessous appartiennent aux puces ; les résultats historiques des sections précédentes ne les valident pas.

Le 80186 sélectionne dans sa table la réciproque du radix AAM connu à la traduction ; la séquence émise utilise multiplication et décalage. Le radix zéro garde son traitement d’exception. Les rotations avec extension du 68000 utilisent les réciproques des périodes 9, 17 et 33 dans le commun de cette famille, pour des comptes préalablement limités à 63.

Les divisions variables sont exprimées par des opérations entières disponibles dans l’IR. Les boucles C# de construction déroulent une séquence arithmétique native finie ; elles n’appellent pas un interpréteur d’instructions invitées. Les exceptions et ajustements architecturaux restent dans les traducteurs 80186, 68000 et SH4. Le coût de ces séquences n’est pas mesuré.

Les manipulations de bits flottants SH4 et les comparaisons ordinaires restent traduites en opérations entières natives. Les autres traitements FPU passent par les services de la puce et ses traitements d’opcode existants ; il ne s’agit pas d’un second moteur natif. Cette voie ne constitue pas une accélération démontrée de la FPU. La traduction de FPSCR vers `FloatingEnvironment` est effectuée dans le SH4, sans `WithMode` ajouté à Common.

Le raccordement SH4 sauvegarde désormais les résultats des accès et services dans son contexte, avec une clé de continuation. Les fichiers `Sh4.Compilation.Continuation.cs` et `Sh4.Dynarec.Continuation.cs` construisent et consomment cette reprise afin de poursuivre après l’effet déjà effectué. Le frontend conserve les recettes de traduction et termine l’instruction avant de rendre la main. Le service d’interruption de fin de bloc publie son PC final dans sa sortie. Cette implémentation source reste en cours de vérification statique ; son fonctionnement n’est pas encore validé par exécution.

Les appels 6502, Z80 par instructions, 6809 et 80186 utilisent une borne de budget acceptée par le runtime signé. Le contrôle 6502 ne référence plus la plateforme de l'ancien moteur.

Modifications de sources uniquement : aucune compilation, aucun test ni benchmark exécuté pour cette reprise. Les résultats des sections précédentes ne valident pas ces nouveaux raccordements.


## Nomenclature des fichiers Acorn — complément appliqué

Les fichiers ci-dessous sont renommés sans changement de type, namespace, algorithme ou valeur : les octets source sont conservés par le déplacement. Les références de chemins identifiables sont actualisées. Les anciennes mentions ambiguës de noms de fichiers génériques restent historiques ; le document de raccordements gelé reste inchangé.

| Ancien chemin | Nouveau chemin |
|---|---|
| `Services/EmulatorCore.TapeSound.cs` | `Services/Emulator.Core.Tape.Sound.cs` |
| `Services/EmulatorCore.State.cs` | `Services/Emulator.Core.State.cs` |
| `Services/EmulatorCore.StartupAudio.cs` | `Services/Emulator.Core.Startup.Audio.cs` |
| `Services/EmulatorCore.Network.cs` | `Services/Emulator.Core.Network.cs` |
| `Services/EmulatorCore.MechanicalSoundSettings.cs` | `Services/Emulator.Core.Mechanical.Sound.Settings.cs` |
| `Services/EmulatorCore.Keyboard.cs` | `Services/Emulator.Core.Keyboard.cs` |
| `Services/EmulatorCore.HardDiskSound.cs` | `Services/Emulator.Core.Hard.Disk.Sound.cs` |
| `Services/EmulatorCore.HardDisks.cs` | `Services/Emulator.Core.Hard.Disks.cs` |
| `Services/EmulatorCore.FloppySound.cs` | `Services/Emulator.Core.Floppy.Sound.cs` |
| `Services/EmulatorCore.Disks.cs` | `Services/Emulator.Core.Disks.cs` |
| `Services/EconetTransport.cs` | `Services/Econet.Transport.cs` |
| `Services/EconetAun.cs` | `Services/Econet.Aun.cs` |
| `Services/AnalogTape.cs` | `Services/Analog.Tape.cs` |
| `Dictionaries/ModelCatalog.cs` | `Dictionaries/Model.Catalog.cs` |
| `Dictionaries/HardDiskFormats.cs` | `Dictionaries/Hard.Disk.Formats.cs` |
| `Dictionaries/FloppyDriveModels.cs` | `Dictionaries/Floppy.Drive.Models.cs` |
| `Functions/VideoStandardFunctions.cs` | `Functions/Video.Standard.Functions.cs` |
| `Functions/SystemFunctions.Storage.cs` | `Functions/System.Functions.Storage.cs` |
| `Functions/SystemFunctions.Firmware.cs` | `Functions/System.Functions.Firmware.cs` |
| `Functions/SystemFunctions.cs` | `Functions/System.Functions.cs` |
| `Functions/StorageFunctions.HardDisks.cs` | `Functions/Storage.Functions.Hard.Disks.cs` |
| `Functions/StorageFunctions.cs` | `Functions/Storage.Functions.cs` |
| `Functions/SidewaysExpansionFunctions.cs` | `Functions/Sideways.Expansion.Functions.cs` |
| `Functions/PointerInputFunctions.cs` | `Functions/Pointer.Input.Functions.cs` |
| `Functions/NetworkFunctions.cs` | `Functions/Network.Functions.cs` |
| `Functions/ModelBPlusFunctions.cs` | `Functions/ModelBPlus.Functions.cs` |
| `Functions/ModelAIoFunctions.cs` | `Functions/ModelA.Io.Functions.cs` |
| `Functions/MemoryExtensionFunctions.cs` | `Functions/Memory.Extension.Functions.cs` |
| `Functions/FloppyExtensionFunctions.cs` | `Functions/Floppy.Extension.Functions.cs` |
| `Functions/FirmwareFunctions.cs` | `Functions/Firmware.Functions.cs` |
| `Functions/ElectronFunctions.Storage.cs` | `Functions/Electron.Functions.Storage.cs` |
| `Functions/ElectronFunctions.Firmware.cs` | `Functions/Electron.Functions.Firmware.cs` |
| `Functions/ElectronFunctions.cs` | `Functions/Electron.Functions.cs` |
| `Functions/AudioMixerFunctions.cs` | `Functions/Audio.Mixer.Functions.cs` |
| `Functions/AtomFunctions.Storage.cs` | `Functions/Atom.Functions.Storage.cs` |
| `Functions/AtomFunctions.Firmware.cs` | `Functions/Atom.Functions.Firmware.cs` |
| `Functions/AtomFunctions.cs` | `Functions/Atom.Functions.cs` |
| `Machines/BbcMaster/Tube/Enums/MasterCoprocessor.cs` | `Machines/BbcMaster/Tube/Enums/Master.Coprocessor.cs` |
| `Machines/BbcMaster/Common/Dictionaries/AcornEmuMasterModelCatalog.cs` | `Machines/BbcMaster/Common/Dictionaries/Acorn.Emu.Master.Model.Catalog.cs` |
| `Machines/BbcMicro/Common/Enums/BbcNmiSources.cs` | `Machines/BbcMicro/Common/Enums/Bbc.Nmi.Sources.cs` |
| `Machines/BbcMicro/Common/Enums/BbcInterruptSources.cs` | `Machines/BbcMicro/Common/Enums/Bbc.Interrupt.Sources.cs` |
| `Machines/BbcMicro/Common/Services/UserPortPointer.cs` | `Machines/BbcMicro/Common/Services/User.Port.Pointer.cs` |
| `Machines/BbcMicro/Common/Services/SidewaysRoms.State.cs` | `Machines/BbcMicro/Common/Services/Sideways.Roms.State.cs` |
| `Machines/BbcMicro/Common/Services/SidewaysRoms.cs` | `Machines/BbcMicro/Common/Services/Sideways.Roms.cs` |
| `Machines/BbcMicro/Common/Services/MemoryExtension.State.cs` | `Machines/BbcMicro/Common/Services/Memory.Extension.State.cs` |
| `Machines/BbcMicro/Common/Services/MemoryExtension.cs` | `Machines/BbcMicro/Common/Services/Memory.Extension.cs` |
| `Machines/BbcMicro/Common/Contracts/BbcMicro.State.cs` | `Machines/BbcMicro/Common/Contracts/Bbc.Micro.State.cs` |
| `Machines/BbcMicro/Common/Constants/VideoConstants.cs` | `Machines/BbcMicro/Common/Constants/Video.Constants.cs` |
| `Machines/BbcMicro/Common/Constants/UserPortPointerConstants.cs` | `Machines/BbcMicro/Common/Constants/User.Port.Pointer.Constants.cs` |
| `Machines/BbcMicro/Common/Constants/TapeConstants.cs` | `Machines/BbcMicro/Common/Constants/Tape.Constants.cs` |
| `Machines/BbcMicro/Common/Constants/DiskConstants.cs` | `Machines/BbcMicro/Common/Constants/Disk.Constants.cs` |
| `Machines/BbcMicro/Common/Constants/AudioConstants.cs` | `Machines/BbcMicro/Common/Constants/Audio.Constants.cs` |
| `Machines/BbcMicro/Common/Hardware/Winchester/Services/Winchester.TrackSignals.Mechanics.cs` | `Machines/BbcMicro/Common/Hardware/Winchester/Services/Winchester.Track.Signals.Mechanics.cs` |
| `Machines/BbcMicro/Common/Hardware/Winchester/Services/Winchester.TrackSignals.cs` | `Machines/BbcMicro/Common/Hardware/Winchester/Services/Winchester.Track.Signals.cs` |
| `Machines/BbcMicro/Common/Hardware/Winchester/Scsi/Services/Scsi.HostAdapter.cs` | `Machines/BbcMicro/Common/Hardware/Winchester/Scsi/Services/Scsi.Host.Adapter.cs` |
| `Machines/BbcMicro/Common/Hardware/Winchester/Scsi/Interfaces/IScsi.HostAdapter.cs` | `Machines/BbcMicro/Common/Hardware/Winchester/Scsi/Interfaces/IScsi.Host.Adapter.cs` |

Aucun build, test ou benchmark exécuté pour ces renommages.


## Retrait du cœur SH2 antérieur à la composition SH7095

Les machines Saturn et 32X utilisent l’API de leurs instances SH7095, avec le cœur interne de `CPU/Hitachi/SH2/Common`. L’ancien `Sh2Core`, son `Sh2Bus`, son cache, son interpréteur et son frontend natif n’avaient plus de consommateur de production. Ils sont retirés, sans toucher aux fichiers de Common ni de Contracts.

Fichiers supprimés :

- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Bus.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Cache.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Cache.State.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Core.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Idle.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.Interpreter.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Sh2.State.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Constants/Sh2.Compilation.Constants.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Sh2.Cpu.Access.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Compilation.Arithmetic.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Compilation.Branches.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Compilation.Builder.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Compilation.Compiler.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Compilation.Logical.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Compilation.System.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Compilation.Transfers.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Dynarec.Execution.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Dynarec.Frontend.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Dynarec.Services.cs`
- `src/RetroMediaLab.Chips/CPU/Hitachi/SH2/Services/Dynarec/Sh2.Dynarec.State.cs`

Les deux fixtures `tests/RetroMediaLab.Chips.Tests/CPU/Hitachi/SH2/Sh2.Idle.Tests.cs` et `Sh2.Bus.Wait.Tests.cs` sont également retirées : elles instancient exclusivement l’ancien cœur, testent son optimisation d’attente et son ancienne API de bus. Les fixtures existantes du cœur Common et du SH7095 restent présentes ; aucune équivalence de couverture supplémentaire n’est revendiquée. Aucun attendu de test n’est modifié.

Le type privé `Mega32X.Sh2Bus` reste un bus de carte distinct ; il ne s’agit pas de l’ancien type Chips supprimé. Les tables de classification des instructions, le décodeur et le frontend réellement utilisés par SH7095 et SH7034 restent dans Common. Les handlers du cœur courant sont conservés à l’identique.

Aucun build, test ou benchmark exécuté pour ce retrait.
