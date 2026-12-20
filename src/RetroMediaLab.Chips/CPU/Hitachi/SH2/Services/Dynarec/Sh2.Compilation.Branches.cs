using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh2CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2CompilationConstants;
using InstructionKind = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Enums.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

internal sealed partial class Sh2NativeInstructionEmitter
{
    private void RequestDelay(Dynarec.Value address)
    {
        Store(Sh2CompilationConstants.Word.DelayAddress, address);
        Store(Sh2CompilationConstants.Word.Point, U((uint)Sh2CompilationConstants.Point.DelaySlot));
        Store(Sh2CompilationConstants.Word.Mode, Constant((ulong)Sh2CompilationConstants.Point.DelaySlot | ((ulong)_opcode << Sh2CompilationConstants.PointBits)));
        Store(Sh2CompilationConstants.Word.Variant, Unary(Dynarec.IrOp.ZeroExtend, Load(Sh2CompilationConstants.Word.Profile), Dynarec.DataType.I64));
        FinishBody();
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
                Dynarec.Value condition = whenSet ? T : Equal(T, 0);
                BeginIf(condition);
                Dynarec.Value origin = Pc;
                Store(Sh2CompilationConstants.Word.ProgramCounter, Add(origin, U(unchecked(displacement + sizeof(uint)))));
                Charge(delayed ? Sh2CompilationConstants.DelayedBranchCycles : Sh2CompilationConstants.BranchTakenCycles);
                if (delayed) RequestDelay(Add(origin, U(sizeof(ushort))));
                else Complete();
                EndIf();
                Sequential();
                return true;
            }
            case InstructionKind.Bra: case InstructionKind.Bsr:
            {
                uint raw = (uint)_opcode & Sh2CompilationConstants.BranchDisplacementMask;
                int displacement = (int)(raw << (32 - Sh2CompilationConstants.BranchDisplacementBits)) >> (32 - Sh2CompilationConstants.BranchDisplacementBits);
                Dynarec.Value origin = Pc;
                if (_kind == InstructionKind.Bsr) Store(Sh2CompilationConstants.Word.Procedure, Add(origin, U(sizeof(uint))));
                Store(Sh2CompilationConstants.Word.ProgramCounter, Add(origin, U(unchecked((uint)((displacement << 1) + sizeof(uint))))));
                Charge(Sh2CompilationConstants.DelayedBranchCycles);
                RequestDelay(Add(origin, U(sizeof(ushort))));
                return true;
            }
            case InstructionKind.Braf: case InstructionKind.Bsrf:
            {
                Dynarec.Value origin = Pc;
                if (_kind == InstructionKind.Bsrf) Store(Sh2CompilationConstants.Word.Procedure, Add(origin, U(sizeof(uint))));
                Store(Sh2CompilationConstants.Word.ProgramCounter, Add(origin, Add(Register(Rn), U(sizeof(uint)))));
                Charge(Sh2CompilationConstants.DelayedBranchCycles);
                RequestDelay(Add(origin, U(sizeof(ushort))));
                return true;
            }
            case InstructionKind.Jmp: case InstructionKind.Jsr:
            {
                Dynarec.Value origin = Pc;
                if (_kind == InstructionKind.Jsr) Store(Sh2CompilationConstants.Word.Procedure, Add(origin, U(sizeof(uint))));
                Store(Sh2CompilationConstants.Word.ProgramCounter, Register(Rn));
                Charge(Sh2CompilationConstants.DelayedBranchCycles);
                RequestDelay(Add(origin, U(sizeof(ushort))));
                return true;
            }
            case InstructionKind.Rts:
            {
                Dynarec.Value origin = Pc;
                Store(Sh2CompilationConstants.Word.ProgramCounter, Load(Sh2CompilationConstants.Word.Procedure));
                Charge(Sh2CompilationConstants.DelayedBranchCycles);
                RequestDelay(Add(origin, U(sizeof(ushort))));
                return true;
            }
            case InstructionKind.Rte:
            {
                Dynarec.Value origin = Pc;
                Store(Sh2CompilationConstants.Word.ProgramCounter, ReadBus(Register(Sh2CompilationConstants.RegisterCount - 1), sizeof(uint)));
                Register(Sh2CompilationConstants.RegisterCount - 1, Add(Register(Sh2CompilationConstants.RegisterCount - 1), U(sizeof(uint))));
                Store(Sh2CompilationConstants.Word.Status, And(ReadBus(Register(Sh2CompilationConstants.RegisterCount - 1), sizeof(uint)), Sh2CompilationConstants.StatusMask));
                Register(Sh2CompilationConstants.RegisterCount - 1, Add(Register(Sh2CompilationConstants.RegisterCount - 1), U(sizeof(uint))));
                Charge(Sh2CompilationConstants.ExceptionReturnCycles);
                RequestDelay(Add(origin, U(sizeof(ushort))));
                return true;
            }
            default: return false;
        }
    }
}
