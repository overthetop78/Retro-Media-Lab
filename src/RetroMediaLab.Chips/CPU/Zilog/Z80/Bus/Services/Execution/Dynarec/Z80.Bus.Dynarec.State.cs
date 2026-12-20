using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Enums;
using Z80BusCompilationConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Constants.Z80BusCompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Services;

public sealed partial class CpuZ80
{
    private uint[]? _busJitWords;
    private Z80BusCompilationConstants.Point _busJitPoint;

    private uint[] BusJitWords => _busJitWords ??=
        GC.AllocateArray<uint>(Z80BusCompilationConstants.StateWords, pinned: true);

    private ulong BusJitVariant
        => (ulong)checked((byte)_profile.Silicon)
            | ((ulong)checked((byte)_profile.CarryFlagSource) << Z80BusCompilationConstants.FieldBits)
            | ((ulong)_profile.UndocumentedOutCValue << (Z80BusCompilationConstants.FieldBits * 2))
            | ((_profile.IrReadInterruptClearsParity ? 1UL : 0UL) << (Z80BusCompilationConstants.FieldBits * 3))
            | ((ulong)checked((uint)_profile.Reservations) << (Z80BusCompilationConstants.FieldBits * 4));

    private Dynarec.TranslationLocation ExportBusJit()
    {
        uint[] w = BusJitWords;
        w[(int)Z80BusCompilationConstants.Word.AF] = _registers.AF;
        w[(int)Z80BusCompilationConstants.Word.BC] = _registers.BC;
        w[(int)Z80BusCompilationConstants.Word.DE] = _registers.DE;
        w[(int)Z80BusCompilationConstants.Word.HL] = _registers.HL;
        w[(int)Z80BusCompilationConstants.Word.AlternateAF] = _registers.AlternateAF;
        w[(int)Z80BusCompilationConstants.Word.AlternateBC] = _registers.AlternateBC;
        w[(int)Z80BusCompilationConstants.Word.AlternateDE] = _registers.AlternateDE;
        w[(int)Z80BusCompilationConstants.Word.AlternateHL] = _registers.AlternateHL;
        w[(int)Z80BusCompilationConstants.Word.IX] = _registers.IX;
        w[(int)Z80BusCompilationConstants.Word.IY] = _registers.IY;
        w[(int)Z80BusCompilationConstants.Word.SP] = _registers.SP;
        w[(int)Z80BusCompilationConstants.Word.PC] = _registers.PC;
        w[(int)Z80BusCompilationConstants.Word.I] = _registers.I;
        w[(int)Z80BusCompilationConstants.Word.R] = _registers.R;
        w[(int)Z80BusCompilationConstants.Word.WZ] = _registers.WZ;
        w[(int)Z80BusCompilationConstants.Word.Q] = _registers.Q;
        w[(int)Z80BusCompilationConstants.Word.Flow] = (uint)_flow;
        w[(int)Z80BusCompilationConstants.Word.Operation] = (uint)_operation;
        w[(int)Z80BusCompilationConstants.Word.Index] = (uint)_index;
        w[(int)Z80BusCompilationConstants.Word.Opcode] = _opcode;
        w[(int)Z80BusCompilationConstants.Word.RegisterCode] = _registerCode;
        w[(int)Z80BusCompilationConstants.Word.PairCode] = _pairCode;
        w[(int)Z80BusCompilationConstants.Word.Low] = _low;
        w[(int)Z80BusCompilationConstants.Word.Address] = _address;
        w[(int)Z80BusCompilationConstants.Word.TemporaryWord] = _word;
        w[(int)Z80BusCompilationConstants.Word.InstructionAddress] = _instructionAddress;
        w[(int)Z80BusCompilationConstants.Word.InternalClocks] = checked((uint)_internalClocksRemaining);
        w[(int)Z80BusCompilationConstants.Word.FlagsModified] = _instructionFlagsModified ? 1u : 0u;
        bool hasSample = _bus.TryGetSampledData(out byte sample);
        w[(int)Z80BusCompilationConstants.Word.SampledData] = hasSample ? sample : 0u;
        w[(int)Z80BusCompilationConstants.Word.Iff2] = _interrupts.Iff2 ? 1u : 0u;
        w[(int)Z80BusCompilationConstants.Word.InterruptMode] = (uint)_interrupts.Mode;
        w[(int)Z80BusCompilationConstants.Word.InterruptSequence] = _control.InterruptSequence ? 1u : 0u;
        w[(int)Z80BusCompilationConstants.Word.Point] = (uint)_busJitPoint;
        byte keyOpcode = _opcode;
        if (_busJitPoint == Z80BusCompilationConstants.Point.BusCompleted &&
            (_flow is CpuZ80Flow.Fetch or CpuZ80Flow.PrefixIndex or CpuZ80Flow.PrefixEd
                or CpuZ80Flow.PrefixCb or CpuZ80Flow.IndexCbOpcode
             || (_flow == CpuZ80Flow.InterruptAcknowledge && _interrupts.Mode == Z80InterruptMode.Mode0)))
            keyOpcode = hasSample ? sample : _opcode;
        uint interruptKey = (uint)_interrupts.Mode
            | (_control.InterruptSequence ? Z80BusCompilationConstants.InterruptSequenceFlag : 0u);
        ulong mode = (ulong)_busJitPoint
            | ((ulong)checked((byte)_flow) << Z80BusCompilationConstants.FlowShift)
            | ((ulong)keyOpcode << Z80BusCompilationConstants.OpcodeShift)
            | ((ulong)checked((byte)_index) << Z80BusCompilationConstants.IndexShift)
            | ((ulong)checked((byte)_operation) << Z80BusCompilationConstants.OperationShift)
            | ((ulong)_registerCode << Z80BusCompilationConstants.RegisterShift)
            | ((ulong)_pairCode << Z80BusCompilationConstants.PairShift)
            | ((ulong)interruptKey << Z80BusCompilationConstants.InterruptShift);
        MemoryMarshal.Write(MemoryMarshal.AsBytes(w.AsSpan()).Slice(Z80BusCompilationConstants.ModeOffset), in mode);
        ulong variant = BusJitVariant;
        MemoryMarshal.Write(MemoryMarshal.AsBytes(w.AsSpan()).Slice(Z80BusCompilationConstants.VariantOffset), in variant);
        return new(_registers.PC, mode, variant, 0);
    }

    private bool BusJitRequiresSample => _flow is
        CpuZ80Flow.InterruptAcknowledge or CpuZ80Flow.InterruptVectorLow or CpuZ80Flow.InterruptVectorHigh
        or CpuZ80Flow.Fetch or CpuZ80Flow.PrefixIndex or CpuZ80Flow.PrefixEd or CpuZ80Flow.PrefixCb
        or CpuZ80Flow.ImmediateByte or CpuZ80Flow.ImmediateLow or CpuZ80Flow.ImmediateHigh
        or CpuZ80Flow.ReadRegister or CpuZ80Flow.ReadIndexedRegister or CpuZ80Flow.IndexDisplacement
        or CpuZ80Flow.IndexImmediate or CpuZ80Flow.IndexCbDisplacement or CpuZ80Flow.IndexCbOpcode
        or CpuZ80Flow.ExchangeLow or CpuZ80Flow.ExchangeHigh or CpuZ80Flow.ReadArithmetic
        or CpuZ80Flow.ReadBit or CpuZ80Flow.BlockReadMemory or CpuZ80Flow.BlockInput
        or CpuZ80Flow.ReadModifyWrite or CpuZ80Flow.ReadWordLow or CpuZ80Flow.ReadWordHigh
        or CpuZ80Flow.IoRead or CpuZ80Flow.IoReadRegister or CpuZ80Flow.PopLow or CpuZ80Flow.PopHigh;

    private void ImportBusJit()
    {
        uint[] w = BusJitWords;
        _registers.AF = unchecked((ushort)w[(int)Z80BusCompilationConstants.Word.AF]);
        _registers.BC = unchecked((ushort)w[(int)Z80BusCompilationConstants.Word.BC]);
        _registers.DE = unchecked((ushort)w[(int)Z80BusCompilationConstants.Word.DE]);
        _registers.HL = unchecked((ushort)w[(int)Z80BusCompilationConstants.Word.HL]);
        _registers.AlternateAF = unchecked((ushort)w[(int)Z80BusCompilationConstants.Word.AlternateAF]);
        _registers.AlternateBC = unchecked((ushort)w[(int)Z80BusCompilationConstants.Word.AlternateBC]);
        _registers.AlternateDE = unchecked((ushort)w[(int)Z80BusCompilationConstants.Word.AlternateDE]);
        _registers.AlternateHL = unchecked((ushort)w[(int)Z80BusCompilationConstants.Word.AlternateHL]);
        _registers.IX = unchecked((ushort)w[(int)Z80BusCompilationConstants.Word.IX]);
        _registers.IY = unchecked((ushort)w[(int)Z80BusCompilationConstants.Word.IY]);
        _registers.SP = unchecked((ushort)w[(int)Z80BusCompilationConstants.Word.SP]);
        _registers.PC = unchecked((ushort)w[(int)Z80BusCompilationConstants.Word.PC]);
        _registers.I = unchecked((byte)w[(int)Z80BusCompilationConstants.Word.I]);
        _registers.R = unchecked((byte)w[(int)Z80BusCompilationConstants.Word.R]);
        _registers.WZ = unchecked((ushort)w[(int)Z80BusCompilationConstants.Word.WZ]);
        _registers.Q = unchecked((byte)w[(int)Z80BusCompilationConstants.Word.Q]);
        _flow = (CpuZ80Flow)w[(int)Z80BusCompilationConstants.Word.Flow];
        _operation = (CpuZ80Operation)w[(int)Z80BusCompilationConstants.Word.Operation];
        _index = (CpuZ80Index)w[(int)Z80BusCompilationConstants.Word.Index];
        _opcode = unchecked((byte)w[(int)Z80BusCompilationConstants.Word.Opcode]);
        _registerCode = unchecked((byte)w[(int)Z80BusCompilationConstants.Word.RegisterCode]);
        _pairCode = unchecked((byte)w[(int)Z80BusCompilationConstants.Word.PairCode]);
        _low = unchecked((byte)w[(int)Z80BusCompilationConstants.Word.Low]);
        _address = unchecked((ushort)w[(int)Z80BusCompilationConstants.Word.Address]);
        _word = unchecked((ushort)w[(int)Z80BusCompilationConstants.Word.TemporaryWord]);
        _instructionAddress = unchecked((ushort)w[(int)Z80BusCompilationConstants.Word.InstructionAddress]);
        _internalClocksRemaining = checked((int)w[(int)Z80BusCompilationConstants.Word.InternalClocks]);
        _instructionFlagsModified = w[(int)Z80BusCompilationConstants.Word.FlagsModified] != 0;
        _busJitPoint = (Z80BusCompilationConstants.Point)w[(int)Z80BusCompilationConstants.Word.Point];
    }
}
