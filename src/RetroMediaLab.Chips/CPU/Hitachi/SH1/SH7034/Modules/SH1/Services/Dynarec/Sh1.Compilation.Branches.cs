using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh1CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.SH1.Sh1CompilationConstants;
using InstructionKind = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Enums.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.SH1;

internal sealed partial class Sh1NativeInstructionEmitter
{
    private void RequestDelay(Dynarec.Value address)
    {
        Store(Sh1CompilationConstants.Word.DelayAddress, address);
        Store(Sh1CompilationConstants.Word.Point, U((uint)Sh1CompilationConstants.Point.DelaySlot));
        Store(Sh1CompilationConstants.Word.Mode, Constant((ulong)Sh1CompilationConstants.Point.DelaySlot | ((ulong)_opcode << Sh1CompilationConstants.PointBits)));
        Store(Sh1CompilationConstants.Word.Variant, Unary(Dynarec.IrOp.ZeroExtend, Load(Sh1CompilationConstants.Word.Profile), Dynarec.DataType.I64));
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
                Store(Sh1CompilationConstants.Word.ProgramCounter, Add(origin, U(unchecked(displacement + sizeof(uint)))));
                Charge(delayed ? Sh1CompilationConstants.DelayedBranchCycles : Sh1CompilationConstants.BranchTakenCycles);
                if (delayed) RequestDelay(Add(origin, U(sizeof(ushort))));
                else Complete();
                EndIf();
                Sequential();
                return true;
            }
            case InstructionKind.Bra: case InstructionKind.Bsr:
            {
                uint raw = (uint)_opcode & Sh1CompilationConstants.BranchDisplacementMask;
                int displacement = (int)(raw << (32 - Sh1CompilationConstants.BranchDisplacementBits)) >> (32 - Sh1CompilationConstants.BranchDisplacementBits);
                Dynarec.Value origin = Pc;
                if (_kind == InstructionKind.Bsr) Store(Sh1CompilationConstants.Word.Procedure, Add(origin, U(sizeof(uint))));
                Store(Sh1CompilationConstants.Word.ProgramCounter, Add(origin, U(unchecked((uint)((displacement << 1) + sizeof(uint))))));
                Charge(Sh1CompilationConstants.DelayedBranchCycles);
                RequestDelay(Add(origin, U(sizeof(ushort))));
                return true;
            }
            case InstructionKind.Braf: case InstructionKind.Bsrf:
            {
                Dynarec.Value origin = Pc;
                if (_kind == InstructionKind.Bsrf) Store(Sh1CompilationConstants.Word.Procedure, Add(origin, U(sizeof(uint))));
                Store(Sh1CompilationConstants.Word.ProgramCounter, Add(origin, Add(Register(Rn), U(sizeof(uint)))));
                Charge(Sh1CompilationConstants.DelayedBranchCycles);
                RequestDelay(Add(origin, U(sizeof(ushort))));
                return true;
            }
            case InstructionKind.Jmp: case InstructionKind.Jsr:
            {
                Dynarec.Value origin = Pc;
                if (_kind == InstructionKind.Jsr) Store(Sh1CompilationConstants.Word.Procedure, Add(origin, U(sizeof(uint))));
                Store(Sh1CompilationConstants.Word.ProgramCounter, Register(Rn));
                Charge(Sh1CompilationConstants.DelayedBranchCycles);
                RequestDelay(Add(origin, U(sizeof(ushort))));
                return true;
            }
            case InstructionKind.Rts:
            {
                Dynarec.Value origin = Pc;
                Store(Sh1CompilationConstants.Word.ProgramCounter, Load(Sh1CompilationConstants.Word.Procedure));
                Charge(Sh1CompilationConstants.DelayedBranchCycles);
                RequestDelay(Add(origin, U(sizeof(ushort))));
                return true;
            }
            case InstructionKind.Rte:
            {
                Dynarec.Value origin = Pc;
                Store(Sh1CompilationConstants.Word.ProgramCounter, ReadBus(Register(Sh1CompilationConstants.RegisterCount - 1), sizeof(uint)));
                Register(Sh1CompilationConstants.RegisterCount - 1, Add(Register(Sh1CompilationConstants.RegisterCount - 1), U(sizeof(uint))));
                Store(Sh1CompilationConstants.Word.Status, And(ReadBus(Register(Sh1CompilationConstants.RegisterCount - 1), sizeof(uint)), Sh1CompilationConstants.StatusMask));
                Register(Sh1CompilationConstants.RegisterCount - 1, Add(Register(Sh1CompilationConstants.RegisterCount - 1), U(sizeof(uint))));
                Charge(Sh1CompilationConstants.ExceptionReturnCycles);
                RequestDelay(Add(origin, U(sizeof(ushort))));
                return true;
            }
            default: return false;
        }
    }
}
