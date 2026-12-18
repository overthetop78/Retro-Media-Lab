using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using A = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrArithmetic;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kJitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private int BranchCondition => (_opcode >> N.ConditionShift) & N.ConditionMask;
        private J.Value WordBranchTarget()
        {
            J.Value origin = Pc;
            J.Value displacement = A.SignExtend(_b, FetchWord(origin), C.WordBits);
            return Sub(Add(origin, displacement), Load(N.Word.FetchBias));
        }
        private bool TryEmitBranch()
        {
            if ((_tag & N.FamilyMask) != N.BranchFamily) return false;
            int condition = BranchCondition;
            bool word = (_opcode & C.ByteMask) == 0;
            uint byteDisplacement = unchecked((uint)(sbyte)_opcode);
            if (condition == 1)
            {
                if (word)
                {
                    J.Value displacement = A.SignExtend(_b, FetchWord(Pc), C.WordBits);
                    // The source converts its local PC before entering callbacks.
                    SetPc(Sub(Pc, Load(N.Word.FetchBias)));
                    PreIo();
                    PushLong(Add(Pc, U(sizeof(ushort))));
                    Jump(Add(Pc, displacement));
                    PostIo();
                }
                else
                {
                    PreIo();
                    PushLong(Sub(Pc, Load(N.Word.FetchBias)));
                    SetPc(Add(Pc, U(byteDisplacement)));
                    PostIo();
                }
                Ret(U(N.BranchSubroutineDebit));
                return true;
            }
            if (condition == 0)
            {
                if (word) Jump(WordBranchTarget());
                else SetPc(Add(Pc, U(byteDisplacement)));
                Ret(U(N.BranchTakenDebit));
                return true;
            }
            _b.BeginIf(Condition(condition));
            if (word) Jump(WordBranchTarget());
            else SetPc(Add(Pc, U(byteDisplacement)));
            Ret(U(N.BranchTakenDebit));
            _b.EndIf();
            if (word) SetPc(Add(Pc, U(sizeof(ushort))));
            Ret(U(word ? N.BranchNotTakenWordDebit : N.BranchNotTakenByteDebit));
            return true;
        }
        private bool TryEmitDecrementBranch()
        {
            if ((_tag & N.FamilyMask) != (ushort)N.Family.Quick || SourceMode != 1 ||
                ((_opcode >> N.InstructionSizeShift) & N.InstructionSizeMask) != N.InstructionSizeMask)
                return false;
            _b.BeginIf(Condition(BranchCondition));
            SetPc(Add(Pc, U(sizeof(ushort))));
            Ret(U(N.DbConditionTrueDebit));
            _b.EndIf();

            J.Value count = Sub(ReadRegister(false, SourceRegister, C.WordBits), U(1));
            WriteRegisterSized(false, SourceRegister, count, C.WordBits);
            _b.BeginIf(Equal(count, uint.MaxValue));
            SetPc(Add(Pc, U(sizeof(ushort))));
            Ret(U(N.DbExpiredDebit));
            _b.EndIf();
            Jump(WordBranchTarget());
            Ret(U(N.BranchTakenDebit));
            return true;
        }
        private bool TryEmitSetCondition()
        {
            if ((_tag & N.FamilyMask) != (ushort)N.Family.Quick || SourceMode == 1 ||
                ((_opcode >> N.InstructionSizeShift) & N.InstructionSizeMask) != N.InstructionSizeMask)
                return false;
            OperandLocation destination = ResolveOperand(SourceMode, SourceRegister, C.ByteBits);
            J.Value condition = Condition(BranchCondition);
            J.Value result = _b.Choose(condition, U(C.ByteMask), U(0));
            if (destination.IsMemory) PreIo();
            WriteOperand(destination, result, C.ByteBits);
            if (destination.IsMemory)
            {
                PostIo();
                Ret();
            }
            else
            {
                Ret(_b.Choose(condition, U(N.SetConditionTrueDebit), U(N.SetConditionFalseDebit)));
            }
            return true;
        }
    }
}
