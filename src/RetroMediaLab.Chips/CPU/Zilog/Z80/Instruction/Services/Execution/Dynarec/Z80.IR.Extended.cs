using N = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionJitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private J.Value FlagLookup(N.FlagsTable table, J.Value value) => PortableFlags.Read(_b, table, value);

            private void NibbleRotate(bool left)
            {
                J.Value value = Read(PairWord(N.Word.Hl));
                PairWord(N.Word.Wz, Add(PairWord(N.Word.Hl), Const(1)));
                J.Value memory = left
                    ? Or(Shl(value, 4), And(A(), N.NibbleMask))
                    : Or(Shr(value, 4), Shl(A(), 4));
                Write(PairWord(N.Word.Hl), memory);
                A(Or(And(A(), N.ByteMask & ~(uint)N.NibbleMask), left ? Shr(value, 4) : And(value, N.NibbleMask)));
                F(Or(And(F(), CF), FlagLookup(N.FlagsTable.Parity, A())));
            }

            private void EmitExtended(byte opcode)
            {
                if (opcode is >= 0x40 and <= 0x7f)
                {
                    int register = opcode >> 3 & 7;
                    N.Word pair = Pair(opcode >> 4 & 3);
                    switch (opcode & 7)
                    {
                        case 0:
                        {
                            J.Value value = Input(PairWord(N.Word.Bc));
                            if (register != 6) Register(register, value);
                            J.Value readBack = register == 6 ? value : Register(register);
                            F(Or(And(F(), CF), FlagLookup(N.FlagsTable.Parity, readBack)));
                            if (register == 7) PairWord(N.Word.Wz, Add(PairWord(N.Word.Bc), Const(1)));
                            return;
                        }
                        case 1:
                            Output(PairWord(N.Word.Bc), register == 6 ? Const(0) : Register(register));
                            if (register == 7) PairWord(N.Word.Wz, Add(PairWord(N.Word.Bc), Const(1)));
                            return;
                        case 2:
                        {
                            J.Value destination = Load(N.Word.Hl);
                            J.Value source = Load(pair);
                            PairWord(N.Word.Wz, Add(PairWord(N.Word.Hl), Const(1)));
                            PairWord(N.Word.Hl, Apply(PortableArithmetic.Carry16(_b, destination, source, F(), (opcode & 8) == 0)));
                            return;
                        }
                        case 3:
                            Store(N.Word.EffectiveAddress, ArgumentWord());
                            if ((opcode & 8) == 0) WritePair(Load(N.Word.EffectiveAddress), pair);
                            else ReadPair(Load(N.Word.EffectiveAddress), pair);
                            PairWord(N.Word.Wz, Add(Load(N.Word.EffectiveAddress), Const(1)));
                            return;
                        case 4:
                        {
                            J.Value original = A();
                            A(Const(0));
                            Alu(2, original);
                            return;
                        }
                        case 5:
                            Pop(N.Word.Pc);
                            PairWord(N.Word.Wz, PairWord(N.Word.Pc));
                            Store(N.Word.Iff1, Byte(Load(N.Word.Iff2)));
                            return;
                        case 6:
                        {
                            int mode = opcode >> 3 & 3;
                            Store(N.Word.Im, Const(mode < 2 ? 0u : (uint)(mode - 1)));
                            return;
                        }
                    }
                    switch (opcode)
                    {
                        case 0x47: Store(N.Word.I, Byte(A())); break;
                        case 0x4f:
                            Store(N.Word.R, Byte(A()));
                            Store(N.Word.R2, And(A(), N.RefreshHighBit));
                            break;
                        case 0x57:
                            A(Load(N.Word.I));
                            F(Or(Or(And(F(), CF), FlagLookup(N.FlagsTable.Sz, A())), Shl(Load(N.Word.Iff2), 2)));
                            break;
                        case 0x5f:
                            A(Or(And(Load(N.Word.R), N.RefreshValueMask), Load(N.Word.R2)));
                            F(Or(Or(And(F(), CF), FlagLookup(N.FlagsTable.Sz, A())), Shl(Load(N.Word.Iff2), 2)));
                            break;
                        case 0x67: NibbleRotate(false); break;
                        case 0x6f: NibbleRotate(true); break;
                    }
                    return;
                }
                switch (opcode)
                {
                    case 0xa0: case 0xa1: case 0xa2: case 0xa3:
                    case 0xa8: case 0xa9: case 0xaa: case 0xab:
                    case 0xb0: case 0xb1: case 0xb2: case 0xb3:
                    case 0xb8: case 0xb9: case 0xba: case 0xbb:
                        EmitBlock(opcode);
                        break;
                }
            }
        }
    }
}
