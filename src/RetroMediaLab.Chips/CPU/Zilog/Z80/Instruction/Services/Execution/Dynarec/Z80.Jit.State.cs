using N = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionJitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private uint[]? _portableWords;
    private uint _portableTarget;
    private uint[] PortableWords => _portableWords ??= GC.AllocateArray<uint>(N.StateWords, pinned: true);

    private ulong PortableMode
    {
        get
        {
            uint[] words = PortableWords;
            if ((N.Stage)words[(int)N.Word.Continuation] == N.Stage.Boundary)
                return (uint)N.Stage.Boundary;
            return words[(int)N.Word.Continuation]
                | (ulong)words[(int)N.Word.OpcodePage] << N.PageKeyShift
                | (ulong)words[(int)N.Word.Opcode] << N.OpcodeKeyShift;
        }
    }

    private J.Key ExportPortable()
    {
        uint[] words = PortableWords;
        words[(int)N.Word.Pc] = unchecked((uint)_state.pc.Data);
        words[(int)N.Word.Sp] = unchecked((uint)_state.sp.Data);
        words[(int)N.Word.Af] = unchecked((uint)_state.af.Data);
        words[(int)N.Word.Bc] = unchecked((uint)_state.bc.Data);
        words[(int)N.Word.De] = unchecked((uint)_state.de.Data);
        words[(int)N.Word.Hl] = unchecked((uint)_state.hl.Data);
        words[(int)N.Word.Ix] = unchecked((uint)_state.ix.Data);
        words[(int)N.Word.Iy] = unchecked((uint)_state.iy.Data);
        words[(int)N.Word.Wz] = unchecked((uint)_state.wz.Data);
        words[(int)N.Word.Af2] = unchecked((uint)_state.af2.Data);
        words[(int)N.Word.Bc2] = unchecked((uint)_state.bc2.Data);
        words[(int)N.Word.De2] = unchecked((uint)_state.de2.Data);
        words[(int)N.Word.Hl2] = unchecked((uint)_state.hl2.Data);
        words[(int)N.Word.R] = unchecked((uint)_state.r);
        words[(int)N.Word.R2] = unchecked((uint)_state.r2);
        words[(int)N.Word.Iff1] = unchecked((uint)_state.iff1);
        words[(int)N.Word.Iff2] = unchecked((uint)_state.iff2);
        words[(int)N.Word.Halt] = unchecked((uint)_state.halt);
        words[(int)N.Word.Im] = unchecked((uint)_state.im);
        words[(int)N.Word.I] = unchecked((uint)_state.i);
        words[(int)N.Word.NmiState] = unchecked((uint)_state.nmi_state);
        words[(int)N.Word.NmiPending] = unchecked((uint)_state.nmi_pending);
        words[(int)N.Word.IrqState] = unchecked((uint)_state.irq_state);
        words[(int)N.Word.AfterEi] = unchecked((uint)_state.after_ei);
        words[(int)N.Word.Cycles] = _state.cycles;
        words[(int)N.Word.EffectiveAddress] = unchecked((uint)EA);
        words[(int)N.Word.LastFetch] = LastFetch;
        ulong mode = PortableMode;
        int offset = N.ModeOffset / sizeof(uint);
        words[offset] = (uint)mode;
        words[offset + 1] = (uint)(mode >> N.StateBits);
        offset = N.VariantOffset / sizeof(uint);
        words[offset] = words[offset + 1] = 0;
        return new(unchecked((uint)PCD), mode, 0);
    }

    private void ImportPortable()
    {
        uint[] words = PortableWords;
        _state.pc.Data = unchecked((int)words[(int)N.Word.Pc]);
        _state.sp.Data = unchecked((int)words[(int)N.Word.Sp]);
        _state.af.Data = unchecked((int)words[(int)N.Word.Af]);
        _state.bc.Data = unchecked((int)words[(int)N.Word.Bc]);
        _state.de.Data = unchecked((int)words[(int)N.Word.De]);
        _state.hl.Data = unchecked((int)words[(int)N.Word.Hl]);
        _state.ix.Data = unchecked((int)words[(int)N.Word.Ix]);
        _state.iy.Data = unchecked((int)words[(int)N.Word.Iy]);
        _state.wz.Data = unchecked((int)words[(int)N.Word.Wz]);
        _state.af2.Data = unchecked((int)words[(int)N.Word.Af2]);
        _state.bc2.Data = unchecked((int)words[(int)N.Word.Bc2]);
        _state.de2.Data = unchecked((int)words[(int)N.Word.De2]);
        _state.hl2.Data = unchecked((int)words[(int)N.Word.Hl2]);
        _state.r = unchecked((int)words[(int)N.Word.R]);
        _state.r2 = unchecked((int)words[(int)N.Word.R2]);
        _state.iff1 = unchecked((int)words[(int)N.Word.Iff1]);
        _state.iff2 = unchecked((int)words[(int)N.Word.Iff2]);
        _state.halt = unchecked((int)words[(int)N.Word.Halt]);
        _state.im = unchecked((int)words[(int)N.Word.Im]);
        _state.i = unchecked((int)words[(int)N.Word.I]);
        _state.nmi_state = unchecked((int)words[(int)N.Word.NmiState]);
        _state.nmi_pending = unchecked((int)words[(int)N.Word.NmiPending]);
        _state.irq_state = unchecked((int)words[(int)N.Word.IrqState]);
        _state.after_ei = unchecked((int)words[(int)N.Word.AfterEi]);
        _state.cycles = words[(int)N.Word.Cycles];
        EA = unchecked((int)words[(int)N.Word.EffectiveAddress]);
        LastFetch = (byte)words[(int)N.Word.LastFetch];
    }

    private void AbandonPortable()
    {
        if (_portableWords is { } words)
            words[(int)N.Word.Continuation] = (uint)N.Stage.Boundary;
    }
}
