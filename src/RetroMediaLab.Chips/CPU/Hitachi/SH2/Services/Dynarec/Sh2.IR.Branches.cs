using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2JitConstants;
using K = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

internal sealed partial class Sh2NativeInstructionEmitter
{
    private void RequestDelay(J.Value address)
    {
        Store(N.Word.DelayAddress, address);
        Store(N.Word.Point, U((uint)N.Point.DelaySlot));
        _b.StoreState(_layout[N.Word.Mode], _b.Constant((ulong)N.Point.DelaySlot | ((ulong)_opcode << N.PointBits)));
        _b.StoreState(_layout[N.Word.Variant], _b.Unary(J.IrOp.ZeroExtend, Load(N.Word.Profile), J.IrType.I64));
        _b.Guard(U(1), Destination(), J.Exit.Stopped, 0);
    }
    private bool TryEmitBranches()
    {
        switch (_kind)
        {
            case K.Bt: case K.Bf: case K.Bts: case K.Bfs:
            {
                bool whenSet = _kind is K.Bt or K.Bts;
                bool delayed = _kind is K.Bts or K.Bfs;
                uint displacement = unchecked((uint)((sbyte)_opcode << 1));
                J.Value condition = whenSet ? T : Equal(T, 0);
                _b.BeginIf(condition);
                J.Value origin = Pc;
                Store(N.Word.ProgramCounter, Add(origin, U(unchecked(displacement + sizeof(uint)))));
                Charge(delayed ? N.DelayedBranchCycles : N.BranchTakenCycles);
                if (delayed) RequestDelay(Add(origin, U(sizeof(ushort))));
                else Complete();
                _b.EndIf();
                Sequential();
                return true;
            }
            case K.Bra: case K.Bsr:
            {
                uint raw = (uint)_opcode & N.BranchDisplacementMask;
                int displacement = (int)(raw << (32 - N.BranchDisplacementBits)) >> (32 - N.BranchDisplacementBits);
                J.Value origin = Pc;
                if (_kind == K.Bsr) Store(N.Word.Procedure, Add(origin, U(sizeof(uint))));
                Store(N.Word.ProgramCounter, Add(origin, U(unchecked((uint)((displacement << 1) + sizeof(uint))))));
                Charge(N.DelayedBranchCycles);
                RequestDelay(Add(origin, U(sizeof(ushort))));
                return true;
            }
            case K.Braf: case K.Bsrf:
            {
                J.Value origin = Pc;
                if (_kind == K.Bsrf) Store(N.Word.Procedure, Add(origin, U(sizeof(uint))));
                Store(N.Word.ProgramCounter, Add(origin, Add(Register(Rn), U(sizeof(uint)))));
                Charge(N.DelayedBranchCycles);
                RequestDelay(Add(origin, U(sizeof(ushort))));
                return true;
            }
            case K.Jmp: case K.Jsr:
            {
                J.Value origin = Pc;
                if (_kind == K.Jsr) Store(N.Word.Procedure, Add(origin, U(sizeof(uint))));
                Store(N.Word.ProgramCounter, Register(Rn));
                Charge(N.DelayedBranchCycles);
                RequestDelay(Add(origin, U(sizeof(ushort))));
                return true;
            }
            case K.Rts:
            {
                J.Value origin = Pc;
                Store(N.Word.ProgramCounter, Load(N.Word.Procedure));
                Charge(N.DelayedBranchCycles);
                RequestDelay(Add(origin, U(sizeof(ushort))));
                return true;
            }
            case K.Rte:
            {
                J.Value origin = Pc;
                Store(N.Word.ProgramCounter, ReadBus(Register(N.RegisterCount - 1), sizeof(uint)));
                Register(N.RegisterCount - 1, Add(Register(N.RegisterCount - 1), U(sizeof(uint))));
                Store(N.Word.Status, And(ReadBus(Register(N.RegisterCount - 1), sizeof(uint)), N.StatusMask));
                Register(N.RegisterCount - 1, Add(Register(N.RegisterCount - 1), U(sizeof(uint))));
                Charge(N.ExceptionReturnCycles);
                RequestDelay(Add(origin, U(sizeof(ushort))));
                return true;
            }
            default: return false;
        }
    }
}
