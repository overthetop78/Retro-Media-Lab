using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Arithmetic = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationArithmetic;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private int BranchCondition => (_opcode >> C68kConstants.ConditionShift) & C68kConstants.ConditionMask;
        private Dynarec.Value WordBranchTarget()
        {
            Dynarec.Value origin = Pc;
            Dynarec.Value displacement = M68000Arithmetic.SignExtend(_b, FetchWord(origin), M68000Constants.WordBits);
            return Sub(Add(origin, displacement), Load(C68kConstants.Word.FetchBias));
        }
        private bool TryEmitBranch()
        {
            if ((_tag & C68kConstants.FamilyMask) != C68kConstants.BranchFamily) return false;
            int condition = BranchCondition;
            bool word = (_opcode & M68000Constants.ByteMask) == 0;
            uint byteDisplacement = unchecked((uint)(sbyte)_opcode);
            if (condition == 1)
            {
                if (word)
                {
                    Dynarec.Value displacement = M68000Arithmetic.SignExtend(_b, FetchWord(Pc), M68000Constants.WordBits);
                    // The source converts its local PC before entering callbacks.
                    SetPc(Sub(Pc, Load(C68kConstants.Word.FetchBias)));
                    PreIo();
                    PushLong(Add(Pc, U(sizeof(ushort))));
                    Jump(Add(Pc, displacement));
                    PostIo();
                }
                else
                {
                    PreIo();
                    PushLong(Sub(Pc, Load(C68kConstants.Word.FetchBias)));
                    SetPc(Add(Pc, U(byteDisplacement)));
                    PostIo();
                }
                Ret(U(C68kConstants.BranchSubroutineDebit));
                return true;
            }
            if (condition == 0)
            {
                if (word) Jump(WordBranchTarget());
                else SetPc(Add(Pc, U(byteDisplacement)));
                Ret(U(C68kConstants.BranchTakenDebit));
                return true;
            }
            BeginIf(Condition(condition));
            if (word) Jump(WordBranchTarget());
            else SetPc(Add(Pc, U(byteDisplacement)));
            Ret(U(C68kConstants.BranchTakenDebit));
            EndIf();
            if (word) SetPc(Add(Pc, U(sizeof(ushort))));
            Ret(U(word ? C68kConstants.BranchNotTakenWordDebit : C68kConstants.BranchNotTakenByteDebit));
            return true;
        }
        private bool TryEmitDecrementBranch()
        {
            if ((_tag & C68kConstants.FamilyMask) != (ushort)C68kConstants.Family.Quick || SourceMode != 1 ||
                ((_opcode >> C68kConstants.InstructionSizeShift) & C68kConstants.InstructionSizeMask) != C68kConstants.InstructionSizeMask)
                return false;
            BeginIf(Condition(BranchCondition));
            SetPc(Add(Pc, U(sizeof(ushort))));
            Ret(U(C68kConstants.DbConditionTrueDebit));
            EndIf();

            Dynarec.Value count = Sub(ReadRegister(false, SourceRegister, M68000Constants.WordBits), U(1));
            WriteRegisterSized(false, SourceRegister, count, M68000Constants.WordBits);
            BeginIf(Equal(count, uint.MaxValue));
            SetPc(Add(Pc, U(sizeof(ushort))));
            Ret(U(C68kConstants.DbExpiredDebit));
            EndIf();
            Jump(WordBranchTarget());
            Ret(U(C68kConstants.BranchTakenDebit));
            return true;
        }
        private bool TryEmitSetCondition()
        {
            if ((_tag & C68kConstants.FamilyMask) != (ushort)C68kConstants.Family.Quick || SourceMode == 1 ||
                ((_opcode >> C68kConstants.InstructionSizeShift) & C68kConstants.InstructionSizeMask) != C68kConstants.InstructionSizeMask)
                return false;
            OperandLocation destination = ResolveOperand(SourceMode, SourceRegister, M68000Constants.ByteBits);
            Dynarec.Value condition = Condition(BranchCondition);
            Dynarec.Value result = Choose(condition, U(M68000Constants.ByteMask), U(0));
            if (destination.IsMemory) PreIo();
            WriteOperand(destination, result, M68000Constants.ByteBits);
            if (destination.IsMemory)
            {
                PostIo();
                Ret();
            }
            else
            {
                Ret(Choose(condition, U(C68kConstants.SetConditionTrueDebit), U(C68kConstants.SetConditionFalseDebit)));
            }
            return true;
        }
    }
}
