using N = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionJitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private J.Value Direction(bool backward) => Const(backward ? uint.MaxValue : 1u);

            private void BlockTransfer(bool backward)
            {
                J.Value value = Read(PairWord(N.Word.Hl));
                Write(PairWord(N.Word.De), value);
                J.Value sum = Add(A(), value);
                J.Value flags = Or(And(F(), SF | ZF | CF), Or(
                    _b.Choose(NonZero(And(sum, 2)), Const(YF), Const(0)), And(sum, XF)));
                PairWord(N.Word.Hl, Add(PairWord(N.Word.Hl), Direction(backward)));
                PairWord(N.Word.De, Add(PairWord(N.Word.De), Direction(backward)));
                PairWord(N.Word.Bc, Sub(PairWord(N.Word.Bc), Const(1)));
                F(Or(flags, _b.Choose(NonZero(PairWord(N.Word.Bc)), Const(VF), Const(0))));
            }

            private void BlockCompare(bool backward)
            {
                J.Value value = Read(PairWord(N.Word.Hl));
                J.Value result = Byte(Sub(A(), value));
                PairWord(N.Word.Wz, Add(PairWord(N.Word.Wz), Direction(backward)));
                PairWord(N.Word.Hl, Add(PairWord(N.Word.Hl), Direction(backward)));
                PairWord(N.Word.Bc, Sub(PairWord(N.Word.Bc), Const(1)));
                J.Value half = And(Xor(Xor(A(), value), result), HF);
                J.Value flags = Or(Or(And(F(), CF), And(FlagLookup(N.FlagsTable.Sz, result), unchecked((uint)~(YF | XF)))),
                    Or(half, Const(NF)));
                J.Value adjusted = _b.Choose(NonZero(half), Byte(Sub(result, Const(1))), result);
                flags = Or(flags, Or(_b.Choose(NonZero(And(adjusted, 2)), Const(YF), Const(0)), And(adjusted, XF)));
                F(Or(flags, _b.Choose(NonZero(PairWord(N.Word.Bc)), Const(VF), Const(0))));
            }

            private void BlockIoFlags(J.Value value, bool input, bool backward)
            {
                J.Value b = High(N.Word.Bc);
                J.Value sum = input
                    ? Add(Byte(Add(Low(N.Word.Bc), Direction(backward))), value)
                    : Add(Low(N.Word.Hl), value);
                J.Value flags = FlagLookup(N.FlagsTable.Sz, b);
                flags = Or(flags, _b.Choose(NonZero(And(value, SF)), Const(NF), Const(0)));
                flags = Or(flags, _b.Choose(NonZero(And(sum, N.ByteMask + 1)), Const(HF | CF), Const(0)));
                flags = Or(flags, And(FlagLookup(N.FlagsTable.Parity, Xor(And(sum, N.RegisterMask), b)), PF));
                F(flags);
            }

            private void BlockInput(bool backward)
            {
                J.Value value = Input(PairWord(N.Word.Bc));
                PairWord(N.Word.Wz, Add(PairWord(N.Word.Bc), Direction(backward)));
                Extra(backward ? 0xaa : 0xa2);
                High(N.Word.Bc, Sub(High(N.Word.Bc), Const(1)));
                Write(PairWord(N.Word.Hl), value);
                PairWord(N.Word.Hl, Add(PairWord(N.Word.Hl), Direction(backward)));
                BlockIoFlags(value, true, backward);
            }

            private void BlockOutput(bool backward)
            {
                J.Value value = Read(PairWord(N.Word.Hl));
                High(N.Word.Bc, Sub(High(N.Word.Bc), Const(1)));
                PairWord(N.Word.Wz, Add(PairWord(N.Word.Bc), Direction(backward)));
                Output(PairWord(N.Word.Bc), value);
                PairWord(N.Word.Hl, Add(PairWord(N.Word.Hl), Direction(backward)));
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
                J.Value again = operation <= 1 ? NonZero(PairWord(N.Word.Bc)) : NonZero(High(N.Word.Bc));
                if (operation == 1) again = Bin(J.IrOp.And, again, NotBool(Has(ZF)));
                PairWord(N.Word.Pc, _b.Choose(again, Sub(PairWord(N.Word.Pc), Const(sizeof(ushort))), PairWord(N.Word.Pc)));
                if (operation <= 1)
                    PairWord(N.Word.Wz, _b.Choose(again, Add(PairWord(N.Word.Pc), Const(1)), PairWord(N.Word.Wz)));
                Extra(opcode, again);
            }
        }
    }
}
