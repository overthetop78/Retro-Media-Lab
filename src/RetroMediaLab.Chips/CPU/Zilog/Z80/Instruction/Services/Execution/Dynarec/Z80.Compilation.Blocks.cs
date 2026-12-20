using RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Enums;
using Z80InstructionCompilationConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionCompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private Dynarec.Value Direction(bool backward) => Const(backward ? uint.MaxValue : 1u);

            private void BlockTransfer(bool backward)
            {
                Dynarec.Value value = Read(PairWord(Z80InstructionCompilationConstants.Word.Hl));
                Write(PairWord(Z80InstructionCompilationConstants.Word.De), value);
                Dynarec.Value sum = Add(A(), value);
                Dynarec.Value flags = Or(And(F(), SF | ZF | CF), Or(
                    Choose(NonZero(And(sum, 2)), Const(YF), Const(0)), And(sum, XF)));
                PairWord(Z80InstructionCompilationConstants.Word.Hl, Add(PairWord(Z80InstructionCompilationConstants.Word.Hl), Direction(backward)));
                PairWord(Z80InstructionCompilationConstants.Word.De, Add(PairWord(Z80InstructionCompilationConstants.Word.De), Direction(backward)));
                PairWord(Z80InstructionCompilationConstants.Word.Bc, Sub(PairWord(Z80InstructionCompilationConstants.Word.Bc), Const(1)));
                F(Or(flags, Choose(NonZero(PairWord(Z80InstructionCompilationConstants.Word.Bc)), Const(VF), Const(0))));
            }

            private void BlockCompare(bool backward)
            {
                Dynarec.Value value = Read(PairWord(Z80InstructionCompilationConstants.Word.Hl));
                Dynarec.Value result = Byte(Sub(A(), value));
                PairWord(Z80InstructionCompilationConstants.Word.Wz, Add(PairWord(Z80InstructionCompilationConstants.Word.Wz), Direction(backward)));
                PairWord(Z80InstructionCompilationConstants.Word.Hl, Add(PairWord(Z80InstructionCompilationConstants.Word.Hl), Direction(backward)));
                PairWord(Z80InstructionCompilationConstants.Word.Bc, Sub(PairWord(Z80InstructionCompilationConstants.Word.Bc), Const(1)));
                Dynarec.Value half = And(Xor(Xor(A(), value), result), HF);
                Dynarec.Value flags = Or(Or(And(F(), CF), And(FlagLookup(Z80FlagsTable.Sz, result), unchecked((uint)~(YF | XF)))),
                    Or(half, Const(NF)));
                Dynarec.Value adjusted = Choose(NonZero(half), Byte(Sub(result, Const(1))), result);
                flags = Or(flags, Or(Choose(NonZero(And(adjusted, 2)), Const(YF), Const(0)), And(adjusted, XF)));
                F(Or(flags, Choose(NonZero(PairWord(Z80InstructionCompilationConstants.Word.Bc)), Const(VF), Const(0))));
            }

            private void BlockIoFlags(Dynarec.Value value, bool input, bool backward)
            {
                Dynarec.Value b = High(Z80InstructionCompilationConstants.Word.Bc);
                Dynarec.Value sum = input
                    ? Add(Byte(Add(Low(Z80InstructionCompilationConstants.Word.Bc), Direction(backward))), value)
                    : Add(Low(Z80InstructionCompilationConstants.Word.Hl), value);
                Dynarec.Value flags = FlagLookup(Z80FlagsTable.Sz, b);
                flags = Or(flags, Choose(NonZero(And(value, SF)), Const(NF), Const(0)));
                flags = Or(flags, Choose(NonZero(And(sum, Z80InstructionCompilationConstants.ByteMask + 1)), Const(HF | CF), Const(0)));
                flags = Or(flags, And(FlagLookup(Z80FlagsTable.Parity, Xor(And(sum, Z80InstructionCompilationConstants.RegisterMask), b)), PF));
                F(flags);
            }

            private void BlockInput(bool backward)
            {
                Dynarec.Value value = Input(PairWord(Z80InstructionCompilationConstants.Word.Bc));
                PairWord(Z80InstructionCompilationConstants.Word.Wz, Add(PairWord(Z80InstructionCompilationConstants.Word.Bc), Direction(backward)));
                Extra(backward ? 0xaa : 0xa2);
                High(Z80InstructionCompilationConstants.Word.Bc, Sub(High(Z80InstructionCompilationConstants.Word.Bc), Const(1)));
                Write(PairWord(Z80InstructionCompilationConstants.Word.Hl), value);
                PairWord(Z80InstructionCompilationConstants.Word.Hl, Add(PairWord(Z80InstructionCompilationConstants.Word.Hl), Direction(backward)));
                BlockIoFlags(value, true, backward);
            }

            private void BlockOutput(bool backward)
            {
                Dynarec.Value value = Read(PairWord(Z80InstructionCompilationConstants.Word.Hl));
                High(Z80InstructionCompilationConstants.Word.Bc, Sub(High(Z80InstructionCompilationConstants.Word.Bc), Const(1)));
                PairWord(Z80InstructionCompilationConstants.Word.Wz, Add(PairWord(Z80InstructionCompilationConstants.Word.Bc), Direction(backward)));
                Output(PairWord(Z80InstructionCompilationConstants.Word.Bc), value);
                PairWord(Z80InstructionCompilationConstants.Word.Hl, Add(PairWord(Z80InstructionCompilationConstants.Word.Hl), Direction(backward)));
                BlockIoFlags(value, false, backward);
            }

            private void EmitBlock(byte opcode)
            {
                bool backward = (opcode & 8) != 0;
                int operation = opcode & 3;
                switch (operation)
                {
                    case 0: BlockTransfer(backward); break;
                    case 1: BlockCompare(backward); break;
                    case 2: BlockInput(backward); break;
                    case 3: BlockOutput(backward); break;
                }
                if ((opcode & 0x10) == 0) return;
                Dynarec.Value again = operation <= 1 ? NonZero(PairWord(Z80InstructionCompilationConstants.Word.Bc)) : NonZero(High(Z80InstructionCompilationConstants.Word.Bc));
                if (operation == 1) again = Bin(Dynarec.IrOp.And, again, NotBool(Has(ZF)));
                PairWord(Z80InstructionCompilationConstants.Word.Pc, Choose(again, Sub(PairWord(Z80InstructionCompilationConstants.Word.Pc), Const(sizeof(ushort))), PairWord(Z80InstructionCompilationConstants.Word.Pc)));
                if (operation <= 1)
                    PairWord(Z80InstructionCompilationConstants.Word.Wz, Choose(again, Add(PairWord(Z80InstructionCompilationConstants.Word.Pc), Const(1)), PairWord(Z80InstructionCompilationConstants.Word.Wz)));
                Extra(opcode, again);
            }
        }
    }
}
