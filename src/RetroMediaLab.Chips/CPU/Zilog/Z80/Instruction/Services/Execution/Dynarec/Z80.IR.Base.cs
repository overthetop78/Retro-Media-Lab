using N = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionJitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private static N.Word Pair(int index, bool stack = false) => index switch
            {
                0 => N.Word.Bc,
                1 => N.Word.De,
                2 => N.Word.Hl,
                _ => stack ? N.Word.Af : N.Word.Sp
            };
            private J.Value Condition(int condition)
            {
                uint mask = (uint)(condition < 2 ? ZF : condition < 4 ? CF : condition < 6 ? PF : SF);
                J.Value active = Has(mask);
                return (condition & 1) != 0 ? active : NotBool(active);
            }
            private void AddPair(N.Word destination, N.Word source)
            {
                J.Value old = Load(destination);
                J.Value operand = Load(source);
                PairWord(N.Word.Wz, Add(old, Const(1)));
                PairWord(destination, Apply(PortableArithmetic.Add16(_b, old, operand, F())));
            }
            private void Relative()
            {
                J.Value displacement = SignedByte(Argument());
                PairWord(N.Word.Pc, Add(PairWord(N.Word.Pc), displacement));
                PairWord(N.Word.Wz, PairWord(N.Word.Pc));
            }
            private void ConditionalRelative(J.Value condition)
            {
                Taken(condition);
                PairWord(N.Word.Pc, Add(PairWord(N.Word.Pc), Const(1)));
            }
            private void Jump(J.Value condition)
            {
                J.Value target = ArgumentWord();
                Store(N.Word.Pc, _b.Choose(condition, target, Load(N.Word.Pc)));
                PairWord(N.Word.Wz, target);
            }
            private void CallConditional(J.Value condition)
            {
                J.Value target = ArgumentWord();
                Store(N.Word.EffectiveAddress, _b.Choose(condition, target, Load(N.Word.EffectiveAddress)));
                PairWord(N.Word.Wz, target);
                Taken(condition);
            }
            private void CallUnconditional()
            {
                Store(N.Word.EffectiveAddress, ArgumentWord());
                PairWord(N.Word.Wz, Load(N.Word.EffectiveAddress));
                Push(N.Word.Pc);
                Store(N.Word.Pc, Load(N.Word.EffectiveAddress));
            }
            private void Restart(uint target)
            {
                Push(N.Word.Pc);
                Store(N.Word.Pc, Const(target));
                PairWord(N.Word.Wz, PairWord(N.Word.Pc));
            }
            private void EmitConditionalTaken()
            {
                int opcode = Opcode;
                if (opcode is 0x10 or 0x20 or 0x28 or 0x30 or 0x38) Relative();
                else if ((opcode & 0xc7) == 0xc4)
                {
                    Push(N.Word.Pc);
                    Store(N.Word.Pc, Load(N.Word.EffectiveAddress));
                }
                else if ((opcode & 0xc7) == 0xc0)
                {
                    Pop(N.Word.Pc);
                    PairWord(N.Word.Wz, PairWord(N.Word.Pc));
                }
                else throw new InvalidOperationException(N.StateError);
                Extra(opcode);
            }
            private void IncrementRegister(int register, bool decrement)
            {
                if (register == 6)
                {
                    J.Value address = PairWord(N.Word.Hl);
                    J.Value value = Read(address);
                    Write(address, Apply(PortableArithmetic.Increment(_b, value, F(), decrement)));
                }
                else Register(register, Apply(PortableArithmetic.Increment(_b, Register(register), F(), decrement)));
            }

            private bool EmitBase(byte opcode)
            {
                if (opcode < 0x40)
                {
                    int pair = opcode >> 4 & 3;
                    if ((opcode & 0xcf) == 0x01) { PairWord(Pair(pair), ArgumentWord()); return true; }
                    if ((opcode & 0xcf) == 0x03) { PairWord(Pair(pair), Add(PairWord(Pair(pair)), Const(1))); return true; }
                    if ((opcode & 0xcf) == 0x0b) { PairWord(Pair(pair), Sub(PairWord(Pair(pair)), Const(1))); return true; }
                    if ((opcode & 0xcf) == 0x09) { AddPair(N.Word.Hl, Pair(pair)); return true; }
                    if ((opcode & 7) is 4 or 5) { IncrementRegister(opcode >> 3 & 7, (opcode & 7) == 5); return true; }
                    if ((opcode & 7) == 6)
                    {
                        int register = opcode >> 3 & 7;
                        if (register == 6)
                        {
                            J.Value address = PairWord(N.Word.Hl);
                            Write(address, Argument());
                        }
                        else Register(register, Argument());
                        return true;
                    }
                }
                if (opcode is >= 0x40 and <= 0x7f)
                {
                    if (opcode == 0x76)
                    {
                        PairWord(N.Word.Pc, Sub(PairWord(N.Word.Pc), Const(1)));
                        Store(N.Word.Halt, Const(1));
                    }
                    else Register(opcode >> 3 & 7, Register(opcode & 7));
                    return true;
                }
                if (opcode is >= 0x80 and <= 0xbf) { Alu(opcode >> 3 & 7, Register(opcode & 7)); return true; }
                if ((opcode & 0xc7) == 0xc0) { Taken(Condition(opcode >> 3 & 7)); return true; }
                if ((opcode & 0xcf) == 0xc1) { Pop(Pair(opcode >> 4 & 3, true)); return true; }
                if ((opcode & 0xc7) == 0xc2) { Jump(Condition(opcode >> 3 & 7)); return true; }
                if ((opcode & 0xc7) == 0xc4) { CallConditional(Condition(opcode >> 3 & 7)); return true; }
                if ((opcode & 0xcf) == 0xc5) { Push(Pair(opcode >> 4 & 3, true)); return true; }
                if ((opcode & 0xc7) == 0xc6) { Alu(opcode >> 3 & 7, Argument()); return true; }
                if ((opcode & 0xc7) == 0xc7) { Restart((uint)opcode & 0x38); return true; }
                switch (opcode)
                {
                    case 0x00: break;
                    case 0x02: case 0x12:
                    {
                        N.Word pair = opcode == 0x02 ? N.Word.Bc : N.Word.De;
                        Write(PairWord(pair), A());
                        Low(N.Word.Wz, Add(PairWord(pair), Const(1)));
                        High(N.Word.Wz, A());
                        break;
                    }
                    case 0x0a: case 0x1a:
                    {
                        N.Word pair = opcode == 0x0a ? N.Word.Bc : N.Word.De;
                        A(Read(PairWord(pair)));
                        PairWord(N.Word.Wz, Add(PairWord(pair), Const(1)));
                        break;
                    }
                    case 0x07: case 0x0f: case 0x17: case 0x1f:
                        A(Apply(PortableArithmetic.Rotate(_b, opcode >> 3 & 3, A(), F(), true)));
                        break;
                    case 0x08: Exchange(N.Word.Af, N.Word.Af2); break;
                    case 0x10:
                        High(N.Word.Bc, Sub(High(N.Word.Bc), Const(1)));
                        ConditionalRelative(NonZero(High(N.Word.Bc)));
                        break;
                    case 0x18: Relative(); break;
                    case 0x20: ConditionalRelative(NotBool(Has(ZF))); break;
                    case 0x28: ConditionalRelative(Has(ZF)); break;
                    case 0x30: ConditionalRelative(NotBool(Has(CF))); break;
                    case 0x38: ConditionalRelative(Has(CF)); break;
                    case 0x22:
                        Store(N.Word.EffectiveAddress, ArgumentWord());
                        WritePair(Load(N.Word.EffectiveAddress), N.Word.Hl);
                        PairWord(N.Word.Wz, Add(Load(N.Word.EffectiveAddress), Const(1)));
                        break;
                    case 0x2a:
                        Store(N.Word.EffectiveAddress, ArgumentWord());
                        ReadPair(Load(N.Word.EffectiveAddress), N.Word.Hl);
                        PairWord(N.Word.Wz, Add(Load(N.Word.EffectiveAddress), Const(1)));
                        break;
                    case 0x27: A(Apply(PortableArithmetic.DecimalAdjust(_b, A(), F()))); break;
                    case 0x2f:
                        A(Xor(A(), Const(N.ByteMask)));
                        F(Or(Or(And(F(), SF | ZF | PF | CF), Const(HF | NF)), And(A(), YF | XF)));
                        break;
                    case 0x32:
                        Store(N.Word.EffectiveAddress, ArgumentWord());
                        Write(Load(N.Word.EffectiveAddress), A());
                        Low(N.Word.Wz, Add(Load(N.Word.EffectiveAddress), Const(1)));
                        High(N.Word.Wz, A());
                        break;
                    case 0x37: F(Or(Or(And(F(), SF | ZF | YF | XF | PF), Const(CF)), And(A(), YF | XF))); break;
                    case 0x3a:
                        Store(N.Word.EffectiveAddress, ArgumentWord());
                        A(Read(Load(N.Word.EffectiveAddress)));
                        PairWord(N.Word.Wz, Add(Load(N.Word.EffectiveAddress), Const(1)));
                        break;
                    case 0x3f:
                        F(Xor(Or(Or(And(F(), SF | ZF | YF | XF | PF | CF), Shl(And(F(), CF), 4)), And(A(), YF | XF)), Const(CF)));
                        break;
                    case 0xc3: Jump(Const(1)); break;
                    case 0xc9: Pop(N.Word.Pc); PairWord(N.Word.Wz, Load(N.Word.Pc)); break;
                    case 0xcb: Acquire(N.Page.Cb, true); return false;
                    case 0xcd: CallUnconditional(); break;
                    case 0xd3:
                    {
                        J.Value port = Or(Argument(), Shl(A(), N.ByteBits));
                        Output(port, A());
                        Low(N.Word.Wz, Add(Byte(port), Const(1)));
                        High(N.Word.Wz, A());
                        break;
                    }
                    case 0xd9: Exchange(N.Word.Bc, N.Word.Bc2); Exchange(N.Word.De, N.Word.De2); Exchange(N.Word.Hl, N.Word.Hl2); break;
                    case 0xdb:
                    {
                        J.Value port = Or(Argument(), Shl(A(), N.ByteBits));
                        A(Input(port)); PairWord(N.Word.Wz, Add(port, Const(1)));
                        break;
                    }
                    case 0xdd: Acquire(N.Page.Ix, true); return false;
                    case 0xe3: ExchangeStack(N.Word.Hl); break;
                    case 0xe9: PairWord(N.Word.Pc, PairWord(N.Word.Hl)); break;
                    case 0xeb: Exchange(N.Word.De, N.Word.Hl); break;
                    case 0xed: Acquire(N.Page.Ed, true); return false;
                    case 0xf3: Store(N.Word.Iff1, Const(0)); Store(N.Word.Iff2, Const(0)); break;
                    case 0xf9: PairWord(N.Word.Sp, PairWord(N.Word.Hl)); break;
                    case 0xfb: Store(N.Word.Iff1, Const(1)); Store(N.Word.Iff2, Const(1)); Store(N.Word.AfterEi, Const(1)); break;
                    case 0xfd: Acquire(N.Page.Iy, true); return false;
                    default: throw new InvalidOperationException(N.StateError);
                }
                return true;
            }
        }
    }
}
