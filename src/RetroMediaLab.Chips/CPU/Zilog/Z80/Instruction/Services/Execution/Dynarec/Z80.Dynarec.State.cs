using Z80InstructionCompilationConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionCompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private uint[]? _portableWords;
    private uint _portableTarget;
    private uint[] PortableWords => _portableWords ??= GC.AllocateArray<uint>(Z80InstructionCompilationConstants.StateWords, pinned: true);

    private ulong PortableVariant => (_cycleRatio << Z80InstructionCompilationConstants.CycleRatioShift)
        | checked((uint)_cycleShift);

    private ulong PortableMode
    {
        get
        {
            uint[] words = PortableWords;
            if ((Z80InstructionCompilationConstants.Stage)words[(int)Z80InstructionCompilationConstants.Word.Continuation] == Z80InstructionCompilationConstants.Stage.Boundary)
                return (uint)Z80InstructionCompilationConstants.Stage.Boundary;
            return words[(int)Z80InstructionCompilationConstants.Word.Continuation]
                | (ulong)words[(int)Z80InstructionCompilationConstants.Word.OpcodePage] << Z80InstructionCompilationConstants.PageKeyShift
                | (ulong)words[(int)Z80InstructionCompilationConstants.Word.Opcode] << Z80InstructionCompilationConstants.OpcodeKeyShift;
        }
    }

    private Dynarec.TranslationLocation ExportPortable()
    {
        uint[] words = PortableWords;
        words[(int)Z80InstructionCompilationConstants.Word.Pc] = unchecked((uint)_state.pc.Data);
        words[(int)Z80InstructionCompilationConstants.Word.Sp] = unchecked((uint)_state.sp.Data);
        words[(int)Z80InstructionCompilationConstants.Word.Af] = unchecked((uint)_state.af.Data);
        words[(int)Z80InstructionCompilationConstants.Word.Bc] = unchecked((uint)_state.bc.Data);
        words[(int)Z80InstructionCompilationConstants.Word.De] = unchecked((uint)_state.de.Data);
        words[(int)Z80InstructionCompilationConstants.Word.Hl] = unchecked((uint)_state.hl.Data);
        words[(int)Z80InstructionCompilationConstants.Word.Ix] = unchecked((uint)_state.ix.Data);
        words[(int)Z80InstructionCompilationConstants.Word.Iy] = unchecked((uint)_state.iy.Data);
        words[(int)Z80InstructionCompilationConstants.Word.Wz] = unchecked((uint)_state.wz.Data);
        words[(int)Z80InstructionCompilationConstants.Word.Af2] = unchecked((uint)_state.af2.Data);
        words[(int)Z80InstructionCompilationConstants.Word.Bc2] = unchecked((uint)_state.bc2.Data);
        words[(int)Z80InstructionCompilationConstants.Word.De2] = unchecked((uint)_state.de2.Data);
        words[(int)Z80InstructionCompilationConstants.Word.Hl2] = unchecked((uint)_state.hl2.Data);
        words[(int)Z80InstructionCompilationConstants.Word.R] = unchecked((uint)_state.r);
        words[(int)Z80InstructionCompilationConstants.Word.R2] = unchecked((uint)_state.r2);
        words[(int)Z80InstructionCompilationConstants.Word.Iff1] = unchecked((uint)_state.iff1);
        words[(int)Z80InstructionCompilationConstants.Word.Iff2] = unchecked((uint)_state.iff2);
        words[(int)Z80InstructionCompilationConstants.Word.Halt] = unchecked((uint)_state.halt);
        words[(int)Z80InstructionCompilationConstants.Word.Im] = unchecked((uint)_state.im);
        words[(int)Z80InstructionCompilationConstants.Word.I] = unchecked((uint)_state.i);
        words[(int)Z80InstructionCompilationConstants.Word.NmiState] = unchecked((uint)_state.nmi_state);
        words[(int)Z80InstructionCompilationConstants.Word.NmiPending] = unchecked((uint)_state.nmi_pending);
        words[(int)Z80InstructionCompilationConstants.Word.IrqState] = unchecked((uint)_state.irq_state);
        words[(int)Z80InstructionCompilationConstants.Word.AfterEi] = unchecked((uint)_state.after_ei);
        words[(int)Z80InstructionCompilationConstants.Word.Cycles] = _state.cycles;
        words[(int)Z80InstructionCompilationConstants.Word.EffectiveAddress] = unchecked((uint)EA);
        words[(int)Z80InstructionCompilationConstants.Word.LastFetch] = LastFetch;
        ulong mode = PortableMode;
        int offset = Z80InstructionCompilationConstants.ModeOffset / sizeof(uint);
        words[offset] = (uint)mode;
        words[offset + 1] = (uint)(mode >> Z80InstructionCompilationConstants.StateBits);
        offset = Z80InstructionCompilationConstants.VariantOffset / sizeof(uint);
        ulong variant = PortableVariant;
        words[offset] = (uint)variant;
        words[offset + 1] = (uint)(variant >> Z80InstructionCompilationConstants.StateBits);
        words[(int)Z80InstructionCompilationConstants.Word.Target] = _portableTarget;
        return new(unchecked((uint)PCD), mode, variant, 0);
    }

    private void ImportPortable()
    {
        uint[] words = PortableWords;
        _state.pc.Data = unchecked((int)words[(int)Z80InstructionCompilationConstants.Word.Pc]);
        _state.sp.Data = unchecked((int)words[(int)Z80InstructionCompilationConstants.Word.Sp]);
        _state.af.Data = unchecked((int)words[(int)Z80InstructionCompilationConstants.Word.Af]);
        _state.bc.Data = unchecked((int)words[(int)Z80InstructionCompilationConstants.Word.Bc]);
        _state.de.Data = unchecked((int)words[(int)Z80InstructionCompilationConstants.Word.De]);
        _state.hl.Data = unchecked((int)words[(int)Z80InstructionCompilationConstants.Word.Hl]);
        _state.ix.Data = unchecked((int)words[(int)Z80InstructionCompilationConstants.Word.Ix]);
        _state.iy.Data = unchecked((int)words[(int)Z80InstructionCompilationConstants.Word.Iy]);
        _state.wz.Data = unchecked((int)words[(int)Z80InstructionCompilationConstants.Word.Wz]);
        _state.af2.Data = unchecked((int)words[(int)Z80InstructionCompilationConstants.Word.Af2]);
        _state.bc2.Data = unchecked((int)words[(int)Z80InstructionCompilationConstants.Word.Bc2]);
        _state.de2.Data = unchecked((int)words[(int)Z80InstructionCompilationConstants.Word.De2]);
        _state.hl2.Data = unchecked((int)words[(int)Z80InstructionCompilationConstants.Word.Hl2]);
        _state.r = unchecked((int)words[(int)Z80InstructionCompilationConstants.Word.R]);
        _state.r2 = unchecked((int)words[(int)Z80InstructionCompilationConstants.Word.R2]);
        _state.iff1 = unchecked((int)words[(int)Z80InstructionCompilationConstants.Word.Iff1]);
        _state.iff2 = unchecked((int)words[(int)Z80InstructionCompilationConstants.Word.Iff2]);
        _state.halt = unchecked((int)words[(int)Z80InstructionCompilationConstants.Word.Halt]);
        _state.im = unchecked((int)words[(int)Z80InstructionCompilationConstants.Word.Im]);
        _state.i = unchecked((int)words[(int)Z80InstructionCompilationConstants.Word.I]);
        _state.nmi_state = unchecked((int)words[(int)Z80InstructionCompilationConstants.Word.NmiState]);
        _state.nmi_pending = unchecked((int)words[(int)Z80InstructionCompilationConstants.Word.NmiPending]);
        _state.irq_state = unchecked((int)words[(int)Z80InstructionCompilationConstants.Word.IrqState]);
        _state.after_ei = unchecked((int)words[(int)Z80InstructionCompilationConstants.Word.AfterEi]);
        _state.cycles = words[(int)Z80InstructionCompilationConstants.Word.Cycles];
        EA = unchecked((int)words[(int)Z80InstructionCompilationConstants.Word.EffectiveAddress]);
        LastFetch = (byte)words[(int)Z80InstructionCompilationConstants.Word.LastFetch];
    }

    private void AbandonPortable()
    {
        if (_portableWords is { } words)
            words[(int)Z80InstructionCompilationConstants.Word.Continuation] = (uint)Z80InstructionCompilationConstants.Stage.Boundary;
    }
}
