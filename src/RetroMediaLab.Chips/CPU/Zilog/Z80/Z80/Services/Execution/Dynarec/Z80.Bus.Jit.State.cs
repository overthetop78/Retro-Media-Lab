using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Enums;
using N = RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Constants.Z80BusJitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Services;

public sealed partial class CpuZ80
{
    private uint[]? _busJitWords;
    private N.Point _busJitPoint;

    private uint[] BusJitWords => _busJitWords ??=
        GC.AllocateArray<uint>(N.StateWords, pinned: true);

    private ulong BusJitVariant
        => (ulong)checked((byte)_profile.Silicon)
            | ((ulong)checked((byte)_profile.CarryFlagSource) << N.FieldBits)
            | ((ulong)_profile.UndocumentedOutCValue << (N.FieldBits * 2))
            | ((_profile.IrReadInterruptClearsParity ? 1UL : 0UL) << (N.FieldBits * 3))
            | ((ulong)checked((uint)_profile.Reservations) << (N.FieldBits * 4));

    private J.Key ExportBusJit()
    {
        uint[] w = BusJitWords;
        w[(int)N.Word.AF] = _registers.AF;
        w[(int)N.Word.BC] = _registers.BC;
        w[(int)N.Word.DE] = _registers.DE;
        w[(int)N.Word.HL] = _registers.HL;
        w[(int)N.Word.AlternateAF] = _registers.AlternateAF;
        w[(int)N.Word.AlternateBC] = _registers.AlternateBC;
        w[(int)N.Word.AlternateDE] = _registers.AlternateDE;
        w[(int)N.Word.AlternateHL] = _registers.AlternateHL;
        w[(int)N.Word.IX] = _registers.IX;
        w[(int)N.Word.IY] = _registers.IY;
        w[(int)N.Word.SP] = _registers.SP;
        w[(int)N.Word.PC] = _registers.PC;
        w[(int)N.Word.I] = _registers.I;
        w[(int)N.Word.R] = _registers.R;
        w[(int)N.Word.WZ] = _registers.WZ;
        w[(int)N.Word.Q] = _registers.Q;
        w[(int)N.Word.Flow] = (uint)_flow;
        w[(int)N.Word.Operation] = (uint)_operation;
        w[(int)N.Word.Index] = (uint)_index;
        w[(int)N.Word.Opcode] = _opcode;
        w[(int)N.Word.RegisterCode] = _registerCode;
        w[(int)N.Word.PairCode] = _pairCode;
        w[(int)N.Word.Low] = _low;
        w[(int)N.Word.Address] = _address;
        w[(int)N.Word.TemporaryWord] = _word;
        w[(int)N.Word.InstructionAddress] = _instructionAddress;
        w[(int)N.Word.InternalClocks] = checked((uint)_internalClocksRemaining);
        w[(int)N.Word.FlagsModified] = _instructionFlagsModified ? 1u : 0u;
        bool hasSample = _bus.TryGetSampledData(out byte sample);
        w[(int)N.Word.SampledData] = hasSample ? sample : 0u;
        w[(int)N.Word.Iff2] = _interrupts.Iff2 ? 1u : 0u;
        w[(int)N.Word.InterruptMode] = (uint)_interrupts.Mode;
        w[(int)N.Word.InterruptSequence] = _control.InterruptSequence ? 1u : 0u;
        w[(int)N.Word.Point] = (uint)_busJitPoint;
        byte keyOpcode = _opcode;
        if (_busJitPoint == N.Point.BusCompleted &&
            (_flow is CpuZ80Flow.Fetch or CpuZ80Flow.PrefixIndex or CpuZ80Flow.PrefixEd
                or CpuZ80Flow.PrefixCb or CpuZ80Flow.IndexCbOpcode
             || (_flow == CpuZ80Flow.InterruptAcknowledge && _interrupts.Mode == Z80InterruptMode.Mode0)))
            keyOpcode = hasSample ? sample : _opcode;
        uint interruptKey = (uint)_interrupts.Mode
            | (_control.InterruptSequence ? N.InterruptSequenceFlag : 0u);
        ulong mode = (ulong)_busJitPoint
            | ((ulong)checked((byte)_flow) << N.FlowShift)
            | ((ulong)keyOpcode << N.OpcodeShift)
            | ((ulong)checked((byte)_index) << N.IndexShift)
            | ((ulong)checked((byte)_operation) << N.OperationShift)
            | ((ulong)_registerCode << N.RegisterShift)
            | ((ulong)_pairCode << N.PairShift)
            | ((ulong)interruptKey << N.InterruptShift);
        MemoryMarshal.Write(MemoryMarshal.AsBytes(w.AsSpan()).Slice(N.ModeOffset), in mode);
        ulong variant = BusJitVariant;
        MemoryMarshal.Write(MemoryMarshal.AsBytes(w.AsSpan()).Slice(N.VariantOffset), in variant);
        return new(_registers.PC, mode, variant);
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
        _registers.AF = unchecked((ushort)w[(int)N.Word.AF]);
        _registers.BC = unchecked((ushort)w[(int)N.Word.BC]);
        _registers.DE = unchecked((ushort)w[(int)N.Word.DE]);
        _registers.HL = unchecked((ushort)w[(int)N.Word.HL]);
        _registers.AlternateAF = unchecked((ushort)w[(int)N.Word.AlternateAF]);
        _registers.AlternateBC = unchecked((ushort)w[(int)N.Word.AlternateBC]);
        _registers.AlternateDE = unchecked((ushort)w[(int)N.Word.AlternateDE]);
        _registers.AlternateHL = unchecked((ushort)w[(int)N.Word.AlternateHL]);
        _registers.IX = unchecked((ushort)w[(int)N.Word.IX]);
        _registers.IY = unchecked((ushort)w[(int)N.Word.IY]);
        _registers.SP = unchecked((ushort)w[(int)N.Word.SP]);
        _registers.PC = unchecked((ushort)w[(int)N.Word.PC]);
        _registers.I = unchecked((byte)w[(int)N.Word.I]);
        _registers.R = unchecked((byte)w[(int)N.Word.R]);
        _registers.WZ = unchecked((ushort)w[(int)N.Word.WZ]);
        _registers.Q = unchecked((byte)w[(int)N.Word.Q]);
        _flow = (CpuZ80Flow)w[(int)N.Word.Flow];
        _operation = (CpuZ80Operation)w[(int)N.Word.Operation];
        _index = (CpuZ80Index)w[(int)N.Word.Index];
        _opcode = unchecked((byte)w[(int)N.Word.Opcode]);
        _registerCode = unchecked((byte)w[(int)N.Word.RegisterCode]);
        _pairCode = unchecked((byte)w[(int)N.Word.PairCode]);
        _low = unchecked((byte)w[(int)N.Word.Low]);
        _address = unchecked((ushort)w[(int)N.Word.Address]);
        _word = unchecked((ushort)w[(int)N.Word.TemporaryWord]);
        _instructionAddress = unchecked((ushort)w[(int)N.Word.InstructionAddress]);
        _internalClocksRemaining = checked((int)w[(int)N.Word.InternalClocks]);
        _instructionFlagsModified = w[(int)N.Word.FlagsModified] != 0;
        _busJitPoint = (N.Point)w[(int)N.Word.Point];
    }
}
