using DynarecApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Sh2JitConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2JitConstants;
using InstructionKind = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

internal sealed partial class Sh2NativeInstructionEmitter
{
    private void RequestDelay(DynarecApi.Value address)
    {
        Store(Sh2JitConstants.Word.DelayAddress, address);
        Store(Sh2JitConstants.Word.Point, U((uint)Sh2JitConstants.Point.DelaySlot));
        _b.StoreState(_layout[Sh2JitConstants.Word.Mode], _b.Constant((ulong)Sh2JitConstants.Point.DelaySlot | ((ulong)_opcode << Sh2JitConstants.PointBits)));
        _b.StoreState(_layout[Sh2JitConstants.Word.Variant], _b.Unary(DynarecApi.IrOp.ZeroExtend, Load(Sh2JitConstants.Word.Profile), DynarecApi.IrType.I64));
        _b.Guard(U(1), Destination(), DynarecApi.Exit.Stopped, 0);
    }
    private bool TryEmitBranches()
    {
        switch (_kind)
        {
            case InstructionKind.Bt: case InstructionKind.Bf: case InstructionKind.Bts: case InstructionKind.Bfs:
            {
                bool whenSet = _kind is InstructionKind.Bt or InstructionKind.Bts;
                bool delayed = _kind is InstructionKind.Bts or InstructionKind.Bfs;
                uint displacement = unchecked((uint)((sbyte)_opcode << 1));
                DynarecApi.Value condition = whenSet ? T : Equal(T, 0);
                _b.BeginIf(condition);
                DynarecApi.Value origin = Pc;
                Store(Sh2JitConstants.Word.ProgramCounter, Add(origin, U(unchecked(displacement + sizeof(uint)))));
                Charge(delayed ? Sh2JitConstants.DelayedBranchCycles : Sh2JitConstants.BranchTakenCycles);
                if (delayed) RequestDelay(Add(origin, U(sizeof(ushort))));
                else Complete();
                _b.EndIf();
                Sequential();
                return true;
            }
            case InstructionKind.Bra: case InstructionKind.Bsr:
            {
                uint raw = (uint)_opcode & Sh2JitConstants.BranchDisplacementMask;
                int displacement = (int)(raw << (32 - Sh2JitConstants.BranchDisplacementBits)) >> (32 - Sh2JitConstants.BranchDisplacementBits);
                DynarecApi.Value origin = Pc;
                if (_kind == InstructionKind.Bsr) Store(Sh2JitConstants.Word.Procedure, Add(origin, U(sizeof(uint))));
                Store(Sh2JitConstants.Word.ProgramCounter, Add(origin, U(unchecked((uint)((displacement << 1) + sizeof(uint))))));
                Charge(Sh2JitConstants.DelayedBranchCycles);
                RequestDelay(Add(origin, U(sizeof(ushort))));
                return true;
            }
            case InstructionKind.Braf: case InstructionKind.Bsrf:
            {
                DynarecApi.Value origin = Pc;
                if (_kind == InstructionKind.Bsrf) Store(Sh2JitConstants.Word.Procedure, Add(origin, U(sizeof(uint))));
                Store(Sh2JitConstants.Word.ProgramCounter, Add(origin, Add(Register(Rn), U(sizeof(uint)))));
                Charge(Sh2JitConstants.DelayedBranchCycles);
                RequestDelay(Add(origin, U(sizeof(ushort))));
                return true;
            }
            case InstructionKind.Jmp: case InstructionKind.Jsr:
            {
                DynarecApi.Value origin = Pc;
                if (_kind == InstructionKind.Jsr) Store(Sh2JitConstants.Word.Procedure, Add(origin, U(sizeof(uint))));
                Store(Sh2JitConstants.Word.ProgramCounter, Register(Rn));
                Charge(Sh2JitConstants.DelayedBranchCycles);
                RequestDelay(Add(origin, U(sizeof(ushort))));
                return true;
            }
            case InstructionKind.Rts:
            {
                DynarecApi.Value origin = Pc;
                Store(Sh2JitConstants.Word.ProgramCounter, Load(Sh2JitConstants.Word.Procedure));
                Charge(Sh2JitConstants.DelayedBranchCycles);
                RequestDelay(Add(origin, U(sizeof(ushort))));
                return true;
            }
            case InstructionKind.Rte:
            {
                DynarecApi.Value origin = Pc;
                Store(Sh2JitConstants.Word.ProgramCounter, ReadBus(Register(Sh2JitConstants.RegisterCount - 1), sizeof(uint)));
                Register(Sh2JitConstants.RegisterCount - 1, Add(Register(Sh2JitConstants.RegisterCount - 1), U(sizeof(uint))));
                Store(Sh2JitConstants.Word.Status, And(ReadBus(Register(Sh2JitConstants.RegisterCount - 1), sizeof(uint)), Sh2JitConstants.StatusMask));
                Register(Sh2JitConstants.RegisterCount - 1, Add(Register(Sh2JitConstants.RegisterCount - 1), U(sizeof(uint))));
                Charge(Sh2JitConstants.ExceptionReturnCycles);
                RequestDelay(Add(origin, U(sizeof(ushort))));
                return true;
            }
            default: return false;
        }
    }
}
