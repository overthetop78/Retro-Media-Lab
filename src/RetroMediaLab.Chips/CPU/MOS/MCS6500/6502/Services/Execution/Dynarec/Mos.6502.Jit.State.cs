using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums;
using N = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Mode = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502AddressMode;
using Op = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502Operation;
using Phase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private uint[]? _portableWords;
    private bool _portableSinglePhase;

    private uint[] PortableWords
        => _portableWords ??= GC.AllocateArray<uint>((int)N.Word.Count, pinned: true);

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
                | ((_p & Decimal) != 0 ? 1UL << N.DecimalKeyShift : 0UL)
                | (_samplesReset ? 1UL << N.ResetSamplingKeyShift : 0UL)
                | ((ulong)phase << N.PhaseKeyShift)
                | ((ulong)operation << N.OperationKeyShift)
                | ((ulong)mode << N.AddressModeKeyShift)
                | ((ulong)repeated << N.RepeatedKeyShift);
        }
    }

    private J.Key ExportPortable6502()
    {
        uint[] words = PortableWords;
        words[(int)N.Word.A] = _a;
        words[(int)N.Word.X] = _x;
        words[(int)N.Word.Y] = _y;
        words[(int)N.Word.S] = _s;
        words[(int)N.Word.P] = _p;
        words[(int)N.Word.Pc] = _pc;
        words[(int)N.Word.InstructionAddress] = _instructionAddress;
        words[(int)N.Word.Advanced] = _clockPhaseAdvanced ? 1u : 0u;
        if (cmos)
        {
            words[(int)N.Word.Phase] = (uint)_cmosPhase;
            words[(int)N.Word.FlagsBefore] = _cmosFlagsBefore;
            words[(int)N.Word.Low] = _cmosLow;
            words[(int)N.Word.Pointer] = _cmosPointer;
            words[(int)N.Word.Data] = _cmosData;
            words[(int)N.Word.Base] = _cmosBase;
            words[(int)N.Word.Address] = _cmosAddress;
            words[(int)N.Word.Vector] = _cmosVector;
            words[(int)N.Word.HardwareInterrupt] = _cmosHardwareInterrupt ? 1u : 0u;
            words[(int)N.Word.NopRemaining] = _cmosNopRemaining;
            words[(int)N.Word.OpcodeHeld] = _cmosOpcodeHeld ? 1u : 0u;
            words[(int)N.Word.ResetHeld] = _cmosResetHeld ? 1u : 0u;
            words[(int)N.Word.HeldSync] = _cmosHeldSync ? 1u : 0u;
            words[(int)N.Word.Operation] = (uint)_cmosInstruction.Operation;
            words[(int)N.Word.AddressMode] = (uint)_cmosInstruction.Mode;
            words[(int)N.Word.RepeatedCycles] = _cmosInstruction.RepeatedCycles;
        }
        else
        {
            words[(int)N.Word.Phase] = (uint)_nmosPhase;
            words[(int)N.Word.FlagsBefore] = _nmosFlagsBefore;
            words[(int)N.Word.Low] = _nmosLow;
            words[(int)N.Word.Pointer] = _nmosPointer;
            words[(int)N.Word.Data] = _nmosData;
            words[(int)N.Word.Base] = _nmosBase;
            words[(int)N.Word.Address] = _nmosAddress;
            words[(int)N.Word.Vector] = _nmosVector;
            words[(int)N.Word.HardwareInterrupt] = _nmosHardwareInterrupt ? 1u : 0u;
            words[(int)N.Word.NopRemaining] = 0;
            words[(int)N.Word.OpcodeHeld] = _nmosOpcodeHeld ? 1u : 0u;
            words[(int)N.Word.ResetHeld] = _nmosResetHeld ? 1u : 0u;
            words[(int)N.Word.HeldSync] = _nmosHeldSync ? 1u : 0u;
            words[(int)N.Word.Operation] = (uint)_nmosInstruction.Operation;
            words[(int)N.Word.AddressMode] = (uint)_nmosInstruction.Mode;
            words[(int)N.Word.RepeatedCycles] = 0;
        }
        ulong modeKey = Portable6502Mode;
        ulong variant = (_clockPresentOnly ? N.PresentOnlyVariant : 0UL)
            | (_portableSinglePhase ? N.SinglePhaseVariant : 0UL)
            | (_portableAtomicInstructions ? N.AtomicReadVariant : 0UL)
            | (_portableAtomicInstructions && (cmos ? _cmosPhase : _nmosPhase) == Phase.Opcode
                && !CanDeferReadCycles ? N.PreciseReadVariant : 0UL);
        words[(int)N.Word.ModeLow] = (uint)modeKey;
        words[(int)N.Word.ModeHigh] = (uint)(modeKey >> N.StateWordBits);
        words[(int)N.Word.VariantLow] = (uint)variant;
        words[(int)N.Word.VariantHigh] = (uint)(variant >> N.StateWordBits);
        return new(_pc, modeKey, variant);
    }

    private void ImportPortable6502()
    {
        uint[] words = PortableWords;
        _a = (byte)words[(int)N.Word.A];
        _x = (byte)words[(int)N.Word.X];
        _y = (byte)words[(int)N.Word.Y];
        _s = (byte)words[(int)N.Word.S];
        _p = (byte)words[(int)N.Word.P];
        _pc = (ushort)words[(int)N.Word.Pc];
        _instructionAddress = (ushort)words[(int)N.Word.InstructionAddress];
        _clockPhaseAdvanced = words[(int)N.Word.Advanced] != 0;
        var operation = (Op)words[(int)N.Word.Operation];
        var mode = (Mode)words[(int)N.Word.AddressMode];
        if (cmos)
        {
            _cmosPhase = (Phase)words[(int)N.Word.Phase];
            _cmosFlagsBefore = (byte)words[(int)N.Word.FlagsBefore];
            _cmosLow = (byte)words[(int)N.Word.Low];
            _cmosPointer = (byte)words[(int)N.Word.Pointer];
            _cmosData = (byte)words[(int)N.Word.Data];
            _cmosBase = (ushort)words[(int)N.Word.Base];
            _cmosAddress = (ushort)words[(int)N.Word.Address];
            _cmosVector = (ushort)words[(int)N.Word.Vector];
            _cmosHardwareInterrupt = words[(int)N.Word.HardwareInterrupt] != 0;
            _cmosNopRemaining = (byte)words[(int)N.Word.NopRemaining];
            _cmosOpcodeHeld = words[(int)N.Word.OpcodeHeld] != 0;
            _cmosResetHeld = words[(int)N.Word.ResetHeld] != 0;
            _cmosHeldSync = words[(int)N.Word.HeldSync] != 0;
            byte repeated = (byte)words[(int)N.Word.RepeatedCycles];
            if (_cmosInstruction.Operation != operation || _cmosInstruction.Mode != mode
                || _cmosInstruction.RepeatedCycles != repeated)
                _cmosInstruction = new CmosInstruction(operation, mode, repeated);
        }
        else
        {
            _nmosPhase = (Phase)words[(int)N.Word.Phase];
            _nmosFlagsBefore = (byte)words[(int)N.Word.FlagsBefore];
            _nmosLow = (byte)words[(int)N.Word.Low];
            _nmosPointer = (byte)words[(int)N.Word.Pointer];
            _nmosData = (byte)words[(int)N.Word.Data];
            _nmosBase = (ushort)words[(int)N.Word.Base];
            _nmosAddress = (ushort)words[(int)N.Word.Address];
            _nmosVector = (ushort)words[(int)N.Word.Vector];
            _nmosHardwareInterrupt = words[(int)N.Word.HardwareInterrupt] != 0;
            _nmosOpcodeHeld = words[(int)N.Word.OpcodeHeld] != 0;
            _nmosResetHeld = words[(int)N.Word.ResetHeld] != 0;
            _nmosHeldSync = words[(int)N.Word.HeldSync] != 0;
            if (_nmosInstruction.Operation != operation || _nmosInstruction.Mode != mode)
                _nmosInstruction = new NmosInstruction(operation, mode);
        }
    }
}
