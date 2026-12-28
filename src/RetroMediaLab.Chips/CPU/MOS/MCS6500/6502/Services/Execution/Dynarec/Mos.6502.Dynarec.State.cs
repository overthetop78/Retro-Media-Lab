using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums;
using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Mode = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502AddressMode;
using Op = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502Operation;
using Phase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private uint[]? _portableWords;
    private bool _portableSinglePhase;

    private uint[] PortableWords
        => _portableWords ??= GC.AllocateArray<uint>((int)Cpu6502CompilationConstants.Word.Count, pinned: true);

    private ulong Portable6502Mode
    {
        get
        {
            uint phase = (uint)(cmos ? _cmosPhase : _nmosPhase);
            uint operation = (uint)(cmos ? _cmosInstruction.Operation : _nmosInstruction.Operation);
            uint mode = (uint)(cmos ? _cmosInstruction.Mode : _nmosInstruction.Mode);
            uint repeated = cmos ? _cmosInstruction.RepeatedCycles : 0u;
            // The previous instruction's descriptor does not specialize an opcode-entry block.
            if (phase == (uint)Phase.Opcode)
                operation = mode = repeated = 0;
            return (uint)Variant
                | ((_p & Decimal) != 0 ? 1UL << Cpu6502CompilationConstants.DecimalKeyShift : 0UL)
                | (_samplesReset ? 1UL << Cpu6502CompilationConstants.ResetSamplingKeyShift : 0UL)
                | ((ulong)phase << Cpu6502CompilationConstants.PhaseKeyShift)
                | ((ulong)operation << Cpu6502CompilationConstants.OperationKeyShift)
                | ((ulong)mode << Cpu6502CompilationConstants.AddressModeKeyShift)
                | ((ulong)repeated << Cpu6502CompilationConstants.RepeatedKeyShift);
        }
    }

    private Dynarec.TranslationLocation ExportPortable6502()
    {
        uint[] words = PortableWords;
        words[(int)Cpu6502CompilationConstants.Word.A] = _a;
        words[(int)Cpu6502CompilationConstants.Word.X] = _x;
        words[(int)Cpu6502CompilationConstants.Word.Y] = _y;
        words[(int)Cpu6502CompilationConstants.Word.S] = _s;
        words[(int)Cpu6502CompilationConstants.Word.P] = _p;
        words[(int)Cpu6502CompilationConstants.Word.Pc] = _pc;
        words[(int)Cpu6502CompilationConstants.Word.InstructionAddress] = _instructionAddress;
        words[(int)Cpu6502CompilationConstants.Word.Advanced] = _clockPhaseAdvanced ? 1u : 0u;
        if (cmos)
        {
            words[(int)Cpu6502CompilationConstants.Word.Phase] = (uint)_cmosPhase;
            words[(int)Cpu6502CompilationConstants.Word.FlagsBefore] = _cmosFlagsBefore;
            words[(int)Cpu6502CompilationConstants.Word.Low] = _cmosLow;
            words[(int)Cpu6502CompilationConstants.Word.Pointer] = _cmosPointer;
            words[(int)Cpu6502CompilationConstants.Word.Data] = _cmosData;
            words[(int)Cpu6502CompilationConstants.Word.Base] = _cmosBase;
            words[(int)Cpu6502CompilationConstants.Word.Address] = _cmosAddress;
            words[(int)Cpu6502CompilationConstants.Word.Vector] = _cmosVector;
            words[(int)Cpu6502CompilationConstants.Word.HardwareInterrupt] = _cmosHardwareInterrupt ? 1u : 0u;
            words[(int)Cpu6502CompilationConstants.Word.NopRemaining] = _cmosNopRemaining;
            words[(int)Cpu6502CompilationConstants.Word.OpcodeHeld] = _cmosOpcodeHeld ? 1u : 0u;
            words[(int)Cpu6502CompilationConstants.Word.ResetHeld] = _cmosResetHeld ? 1u : 0u;
            words[(int)Cpu6502CompilationConstants.Word.HeldSync] = _cmosHeldSync ? 1u : 0u;
            words[(int)Cpu6502CompilationConstants.Word.Operation] = (uint)_cmosInstruction.Operation;
            words[(int)Cpu6502CompilationConstants.Word.AddressMode] = (uint)_cmosInstruction.Mode;
            words[(int)Cpu6502CompilationConstants.Word.RepeatedCycles] = _cmosInstruction.RepeatedCycles;
        }
        else
        {
            words[(int)Cpu6502CompilationConstants.Word.Phase] = (uint)_nmosPhase;
            words[(int)Cpu6502CompilationConstants.Word.FlagsBefore] = _nmosFlagsBefore;
            words[(int)Cpu6502CompilationConstants.Word.Low] = _nmosLow;
            words[(int)Cpu6502CompilationConstants.Word.Pointer] = _nmosPointer;
            words[(int)Cpu6502CompilationConstants.Word.Data] = _nmosData;
            words[(int)Cpu6502CompilationConstants.Word.Base] = _nmosBase;
            words[(int)Cpu6502CompilationConstants.Word.Address] = _nmosAddress;
            words[(int)Cpu6502CompilationConstants.Word.Vector] = _nmosVector;
            words[(int)Cpu6502CompilationConstants.Word.HardwareInterrupt] = _nmosHardwareInterrupt ? 1u : 0u;
            words[(int)Cpu6502CompilationConstants.Word.NopRemaining] = 0;
            words[(int)Cpu6502CompilationConstants.Word.OpcodeHeld] = _nmosOpcodeHeld ? 1u : 0u;
            words[(int)Cpu6502CompilationConstants.Word.ResetHeld] = _nmosResetHeld ? 1u : 0u;
            words[(int)Cpu6502CompilationConstants.Word.HeldSync] = _nmosHeldSync ? 1u : 0u;
            words[(int)Cpu6502CompilationConstants.Word.Operation] = (uint)_nmosInstruction.Operation;
            words[(int)Cpu6502CompilationConstants.Word.AddressMode] = (uint)_nmosInstruction.Mode;
            words[(int)Cpu6502CompilationConstants.Word.RepeatedCycles] = 0;
        }
        return PublishPortable6502Location();
    }

    private Dynarec.TranslationLocation PublishPortable6502Location()
    {
        uint[] words = PortableWords;
        uint phase = words[(int)Cpu6502CompilationConstants.Word.Phase];
        bool opcode = phase == (uint)Phase.Opcode;
        ulong modeKey = (uint)Variant
            | ((words[(int)Cpu6502CompilationConstants.Word.P] & Decimal) != 0
                ? 1UL << Cpu6502CompilationConstants.DecimalKeyShift : 0UL)
            | (_samplesReset ? 1UL << Cpu6502CompilationConstants.ResetSamplingKeyShift : 0UL)
            | ((ulong)phase << Cpu6502CompilationConstants.PhaseKeyShift);
        if (!opcode)
            modeKey |= (ulong)words[(int)Cpu6502CompilationConstants.Word.Operation] << Cpu6502CompilationConstants.OperationKeyShift
                | (ulong)words[(int)Cpu6502CompilationConstants.Word.AddressMode] << Cpu6502CompilationConstants.AddressModeKeyShift
                | (ulong)words[(int)Cpu6502CompilationConstants.Word.RepeatedCycles] << Cpu6502CompilationConstants.RepeatedKeyShift;
        bool direct = !_portableAtomicInstructions || !opcode || CanDeferReadCyclesFor(
            words[(int)Cpu6502CompilationConstants.Word.OpcodeHeld] != 0,
            words[(int)Cpu6502CompilationConstants.Word.ResetHeld] != 0,
            words[(int)Cpu6502CompilationConstants.Word.HeldSync] != 0);
        ulong variant = (_clockPresentOnly ? Cpu6502CompilationConstants.PresentOnlyVariant : 0UL)
            | (_portableSinglePhase ? Cpu6502CompilationConstants.SinglePhaseVariant : 0UL)
            | (_portableAtomicInstructions ? Cpu6502CompilationConstants.AtomicReadVariant : 0UL)
            | (_portableAtomicInstructions && opcode && !direct
                ? Cpu6502CompilationConstants.PreciseReadVariant : 0UL);
        words[(int)Cpu6502CompilationConstants.Word.ModeLow] = (uint)modeKey;
        words[(int)Cpu6502CompilationConstants.Word.ModeHigh] = (uint)(modeKey >> Cpu6502CompilationConstants.StateWordBits);
        words[(int)Cpu6502CompilationConstants.Word.VariantLow] = (uint)variant;
        words[(int)Cpu6502CompilationConstants.Word.VariantHigh] = (uint)(variant >> Cpu6502CompilationConstants.StateWordBits);
        // A single phase fetches at the live PC and never captures an opcode.
        return new(opcode && !_portableSinglePhase ? unchecked((ushort)words[(int)Cpu6502CompilationConstants.Word.Pc])
            : Cpu6502CompilationConstants.PhaseRecipeKeyPc, modeKey, variant, 0);
    }

    private void ImportPortable6502()
    {
        uint[] words = PortableWords;
        _a = (byte)words[(int)Cpu6502CompilationConstants.Word.A];
        _x = (byte)words[(int)Cpu6502CompilationConstants.Word.X];
        _y = (byte)words[(int)Cpu6502CompilationConstants.Word.Y];
        _s = (byte)words[(int)Cpu6502CompilationConstants.Word.S];
        _p = (byte)words[(int)Cpu6502CompilationConstants.Word.P];
        _pc = (ushort)words[(int)Cpu6502CompilationConstants.Word.Pc];
        _instructionAddress = (ushort)words[(int)Cpu6502CompilationConstants.Word.InstructionAddress];
        _clockPhaseAdvanced = words[(int)Cpu6502CompilationConstants.Word.Advanced] != 0;
        var operation = (Op)words[(int)Cpu6502CompilationConstants.Word.Operation];
        var mode = (Mode)words[(int)Cpu6502CompilationConstants.Word.AddressMode];
        if (cmos)
        {
            _cmosPhase = (Phase)words[(int)Cpu6502CompilationConstants.Word.Phase];
            _cmosFlagsBefore = (byte)words[(int)Cpu6502CompilationConstants.Word.FlagsBefore];
            _cmosLow = (byte)words[(int)Cpu6502CompilationConstants.Word.Low];
            _cmosPointer = (byte)words[(int)Cpu6502CompilationConstants.Word.Pointer];
            _cmosData = (byte)words[(int)Cpu6502CompilationConstants.Word.Data];
            _cmosBase = (ushort)words[(int)Cpu6502CompilationConstants.Word.Base];
            _cmosAddress = (ushort)words[(int)Cpu6502CompilationConstants.Word.Address];
            _cmosVector = (ushort)words[(int)Cpu6502CompilationConstants.Word.Vector];
            _cmosHardwareInterrupt = words[(int)Cpu6502CompilationConstants.Word.HardwareInterrupt] != 0;
            _cmosNopRemaining = (byte)words[(int)Cpu6502CompilationConstants.Word.NopRemaining];
            _cmosOpcodeHeld = words[(int)Cpu6502CompilationConstants.Word.OpcodeHeld] != 0;
            _cmosResetHeld = words[(int)Cpu6502CompilationConstants.Word.ResetHeld] != 0;
            _cmosHeldSync = words[(int)Cpu6502CompilationConstants.Word.HeldSync] != 0;
            byte repeated = (byte)words[(int)Cpu6502CompilationConstants.Word.RepeatedCycles];
            if (_cmosInstruction.Operation != operation || _cmosInstruction.Mode != mode
                || _cmosInstruction.RepeatedCycles != repeated)
                _cmosInstruction = new CmosInstruction(operation, mode, repeated);
        }
        else
        {
            _nmosPhase = (Phase)words[(int)Cpu6502CompilationConstants.Word.Phase];
            _nmosFlagsBefore = (byte)words[(int)Cpu6502CompilationConstants.Word.FlagsBefore];
            _nmosLow = (byte)words[(int)Cpu6502CompilationConstants.Word.Low];
            _nmosPointer = (byte)words[(int)Cpu6502CompilationConstants.Word.Pointer];
            _nmosData = (byte)words[(int)Cpu6502CompilationConstants.Word.Data];
            _nmosBase = (ushort)words[(int)Cpu6502CompilationConstants.Word.Base];
            _nmosAddress = (ushort)words[(int)Cpu6502CompilationConstants.Word.Address];
            _nmosVector = (ushort)words[(int)Cpu6502CompilationConstants.Word.Vector];
            _nmosHardwareInterrupt = words[(int)Cpu6502CompilationConstants.Word.HardwareInterrupt] != 0;
            _nmosOpcodeHeld = words[(int)Cpu6502CompilationConstants.Word.OpcodeHeld] != 0;
            _nmosResetHeld = words[(int)Cpu6502CompilationConstants.Word.ResetHeld] != 0;
            _nmosHeldSync = words[(int)Cpu6502CompilationConstants.Word.HeldSync] != 0;
            if (_nmosInstruction.Operation != operation || _nmosInstruction.Mode != mode)
                _nmosInstruction = new NmosInstruction(operation, mode);
        }
    }
}
