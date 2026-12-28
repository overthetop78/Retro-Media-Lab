using Z80DecodeTable = RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services.Z80DecodeTable;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Enums;
using Z80CompilationArithmetic = RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services.Compilation.Z80CompilationArithmetic;
using Z80InstructionCompilationConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionCompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private static Z80InstructionCompilationConstants.Word Pair(int index, bool stack = false) => index switch
            {
                0 => Z80InstructionCompilationConstants.Word.Bc,
                1 => Z80InstructionCompilationConstants.Word.De,
                2 => Z80InstructionCompilationConstants.Word.Hl,
                _ => stack ? Z80InstructionCompilationConstants.Word.Af : Z80InstructionCompilationConstants.Word.Sp
            };
            private Dynarec.Value Condition(int condition)
                => Z80CompilationArithmetic.Condition(_b, F(), condition);
            private void AddPair(Z80InstructionCompilationConstants.Word destination, Z80InstructionCompilationConstants.Word source)
            {
                Dynarec.Value old = Load(destination);
                Dynarec.Value operand = Load(source);
                PairWord(Z80InstructionCompilationConstants.Word.Wz, Add(old, Const(1)));
                PairWord(destination, Apply(Z80CompilationArithmetic.Add16(_b, old, operand, F())));
            }
            private void Relative()
            {
                Dynarec.Value displacement = SignedByte(Argument());
                PairWord(Z80InstructionCompilationConstants.Word.Pc, Add(PairWord(Z80InstructionCompilationConstants.Word.Pc), displacement));
                PairWord(Z80InstructionCompilationConstants.Word.Wz, PairWord(Z80InstructionCompilationConstants.Word.Pc));
            }
            private void ConditionalRelative(Dynarec.Value condition)
            {
                if (_instructionBlock)
                {
                    Dynarec.Value displacement = SignedByte(Argument());
                    BeginIf(condition);
                    PairWord(Z80InstructionCompilationConstants.Word.Pc,
                        Add(PairWord(Z80InstructionCompilationConstants.Word.Pc), displacement));
                    PairWord(Z80InstructionCompilationConstants.Word.Wz,
                        PairWord(Z80InstructionCompilationConstants.Word.Pc));
                    Extra(Opcode);
                    EndIf();
                    return;
                }
                Taken(condition);
                PairWord(Z80InstructionCompilationConstants.Word.Pc, Add(PairWord(Z80InstructionCompilationConstants.Word.Pc), Const(1)));
            }
            private void Jump(Dynarec.Value condition)
            {
                Dynarec.Value target = ArgumentWord();
                Store(Z80InstructionCompilationConstants.Word.Pc, Choose(condition, target, Load(Z80InstructionCompilationConstants.Word.Pc)));
                PairWord(Z80InstructionCompilationConstants.Word.Wz, target);
            }
            private void CallConditional(Dynarec.Value condition)
            {
                Dynarec.Value target = ArgumentWord();
                Store(Z80InstructionCompilationConstants.Word.EffectiveAddress, Choose(condition, target, Load(Z80InstructionCompilationConstants.Word.EffectiveAddress)));
                PairWord(Z80InstructionCompilationConstants.Word.Wz, target);
                Taken(condition);
            }
            private void CallUnconditional()
            {
                Store(Z80InstructionCompilationConstants.Word.EffectiveAddress, ArgumentWord());
                PairWord(Z80InstructionCompilationConstants.Word.Wz, Load(Z80InstructionCompilationConstants.Word.EffectiveAddress));
                Push(Z80InstructionCompilationConstants.Word.Pc);
                Store(Z80InstructionCompilationConstants.Word.Pc, Load(Z80InstructionCompilationConstants.Word.EffectiveAddress));
            }
            private void Restart(uint target)
            {
                Push(Z80InstructionCompilationConstants.Word.Pc);
                Store(Z80InstructionCompilationConstants.Word.Pc, Const(target));
                PairWord(Z80InstructionCompilationConstants.Word.Wz, PairWord(Z80InstructionCompilationConstants.Word.Pc));
            }
            private void EmitConditionalTaken()
            {
                int opcode = Opcode;
                ref readonly var decoded = ref Z80DecodeTable.Decode(Opcode);
                if (opcode is 0x10 or 0x20 or 0x28 or 0x30 or 0x38) Relative();
                else if (decoded.Family == Z80InstructionFamily.CallConditional)
                {
                    Push(Z80InstructionCompilationConstants.Word.Pc);
                    Store(Z80InstructionCompilationConstants.Word.Pc, Load(Z80InstructionCompilationConstants.Word.EffectiveAddress));
                }
                else if (decoded.Family == Z80InstructionFamily.ReturnConditional)
                {
                    Pop(Z80InstructionCompilationConstants.Word.Pc);
                    PairWord(Z80InstructionCompilationConstants.Word.Wz, PairWord(Z80InstructionCompilationConstants.Word.Pc));
                }
                else throw new InvalidOperationException(Z80InstructionCompilationConstants.StateError);
                Extra(opcode);
            }
            private void IncrementRegister(int register, bool decrement)
            {
                if (register == 6)
                {
                    Dynarec.Value address = PairWord(Z80InstructionCompilationConstants.Word.Hl);
                    Dynarec.Value value = Read(address);
                    Write(address, Apply(Z80CompilationArithmetic.Increment(_b, FlagsAccess, value, F(), decrement)));
                }
                else Register(register, Apply(Z80CompilationArithmetic.Increment(_b, FlagsAccess, Register(register), F(), decrement)));
            }

            private bool EmitBase(byte opcode)
            {
                ref readonly var decoded = ref Z80DecodeTable.Decode(opcode);
                if (opcode < 0x40)
                {
                    int pair = decoded.Pair;
                    if (decoded.Family == Z80InstructionFamily.LoadPairImmediate) { PairWord(Pair(pair), ArgumentWord()); return true; }
                    if (decoded.Family == Z80InstructionFamily.IncrementPair) { PairWord(Pair(pair), Add(PairWord(Pair(pair)), Const(1))); return true; }
                    if (decoded.Family == Z80InstructionFamily.DecrementPair) { PairWord(Pair(pair), Sub(PairWord(Pair(pair)), Const(1))); return true; }
                    if (decoded.Family == Z80InstructionFamily.AddPair) { AddPair(Z80InstructionCompilationConstants.Word.Hl, Pair(pair)); return true; }
                    if (decoded.Family == Z80InstructionFamily.IncrementDecrementByte) { IncrementRegister(decoded.Register, (decoded.Source) == 5); return true; }
                    if (decoded.Family == Z80InstructionFamily.LoadByteImmediate)
                    {
                        int register = decoded.Register;
                        if (register == 6)
                        {
                            Dynarec.Value address = PairWord(Z80InstructionCompilationConstants.Word.Hl);
                            Write(address, Argument());
                        }
                        else Register(register, Argument());
                        return true;
                    }
                }
                if (decoded.Family == Z80InstructionFamily.LoadRegister)
                {
                    if (opcode == 0x76)
                    {
                        PairWord(Z80InstructionCompilationConstants.Word.Pc, Sub(PairWord(Z80InstructionCompilationConstants.Word.Pc), Const(1)));
                        Store(Z80InstructionCompilationConstants.Word.Halt, Const(1));
                        RepeatHalt(opcode);
                    }
                    else Register(decoded.Register, Register(decoded.Source));
                    return true;
                }
                if (decoded.Family == Z80InstructionFamily.ArithmeticRegister) { Alu(decoded.Register, Register(decoded.Source)); return true; }
                if (decoded.Family == Z80InstructionFamily.ReturnConditional) { Taken(Condition(decoded.Register)); return true; }
                if (decoded.Family == Z80InstructionFamily.PopPair) { Pop(Pair(decoded.Pair, true)); return true; }
                if (decoded.Family == Z80InstructionFamily.JumpConditional) { Jump(Condition(decoded.Register)); return true; }
                if (decoded.Family == Z80InstructionFamily.CallConditional) { CallConditional(Condition(decoded.Register)); return true; }
                if (decoded.Family == Z80InstructionFamily.PushPair) { Push(Pair(decoded.Pair, true)); return true; }
                if (decoded.Family == Z80InstructionFamily.ArithmeticImmediate) { Alu(decoded.Register, Argument()); return true; }
                if (decoded.Family == Z80InstructionFamily.Restart) { Restart((uint)decoded.RestartVector); return true; }
                switch (opcode)
                {
                    case 0x00: break;
                    case 0x02: case 0x12:
                    {
                        Z80InstructionCompilationConstants.Word pair = opcode == 0x02 ? Z80InstructionCompilationConstants.Word.Bc : Z80InstructionCompilationConstants.Word.De;
                        Write(PairWord(pair), A());
                        Low(Z80InstructionCompilationConstants.Word.Wz, Add(PairWord(pair), Const(1)));
                        High(Z80InstructionCompilationConstants.Word.Wz, A());
                        break;
                    }
                    case 0x0a: case 0x1a:
                    {
                        Z80InstructionCompilationConstants.Word pair = opcode == 0x0a ? Z80InstructionCompilationConstants.Word.Bc : Z80InstructionCompilationConstants.Word.De;
                        A(Read(PairWord(pair)));
                        PairWord(Z80InstructionCompilationConstants.Word.Wz, Add(PairWord(pair), Const(1)));
                        break;
                    }
                    case 0x07: case 0x0f: case 0x17: case 0x1f:
                        A(Apply(Z80CompilationArithmetic.Rotate(_b, FlagsAccess, opcode >> 3 & 3, A(), F(), true)));
                        break;
                    case 0x08: Exchange(Z80InstructionCompilationConstants.Word.Af, Z80InstructionCompilationConstants.Word.Af2); break;
                    case 0x10:
                        High(Z80InstructionCompilationConstants.Word.Bc, Sub(High(Z80InstructionCompilationConstants.Word.Bc), Const(1)));
                        ConditionalRelative(NonZero(High(Z80InstructionCompilationConstants.Word.Bc)));
                        break;
                    case 0x18: Relative(); break;
                    case 0x20: ConditionalRelative(NotBool(Has(ZF))); break;
                    case 0x28: ConditionalRelative(Has(ZF)); break;
                    case 0x30: ConditionalRelative(NotBool(Has(CF))); break;
                    case 0x38: ConditionalRelative(Has(CF)); break;
                    case 0x22:
                        Store(Z80InstructionCompilationConstants.Word.EffectiveAddress, ArgumentWord());
                        WritePair(Load(Z80InstructionCompilationConstants.Word.EffectiveAddress), Z80InstructionCompilationConstants.Word.Hl);
                        PairWord(Z80InstructionCompilationConstants.Word.Wz, Add(Load(Z80InstructionCompilationConstants.Word.EffectiveAddress), Const(1)));
                        break;
                    case 0x2a:
                        Store(Z80InstructionCompilationConstants.Word.EffectiveAddress, ArgumentWord());
                        ReadPair(Load(Z80InstructionCompilationConstants.Word.EffectiveAddress), Z80InstructionCompilationConstants.Word.Hl);
                        PairWord(Z80InstructionCompilationConstants.Word.Wz, Add(Load(Z80InstructionCompilationConstants.Word.EffectiveAddress), Const(1)));
                        break;
                    case 0x27: A(Apply(Z80CompilationArithmetic.DecimalAdjust(_b, FlagsAccess, A(), F()))); break;
                    case 0x2f:
                        A(Xor(A(), Const(Z80InstructionCompilationConstants.ByteMask)));
                        F(Or(Or(And(F(), SF | ZF | PF | CF), Const(HF | NF)), And(A(), YF | XF)));
                        break;
                    case 0x32:
                        Store(Z80InstructionCompilationConstants.Word.EffectiveAddress, ArgumentWord());
                        Write(Load(Z80InstructionCompilationConstants.Word.EffectiveAddress), A());
                        Low(Z80InstructionCompilationConstants.Word.Wz, Add(Load(Z80InstructionCompilationConstants.Word.EffectiveAddress), Const(1)));
                        High(Z80InstructionCompilationConstants.Word.Wz, A());
                        break;
                    case 0x37:
                        F(Z80CompilationArithmetic.ComplementCarry(_b, A(), F(), Const(0), complement: false, withHistory: true));
                        break;
                    case 0x3a:
                        Store(Z80InstructionCompilationConstants.Word.EffectiveAddress, ArgumentWord());
                        A(Read(Load(Z80InstructionCompilationConstants.Word.EffectiveAddress)));
                        PairWord(Z80InstructionCompilationConstants.Word.Wz, Add(Load(Z80InstructionCompilationConstants.Word.EffectiveAddress), Const(1)));
                        break;
                    case 0x3f:
                        F(Z80CompilationArithmetic.ComplementCarry(_b, A(), F(), Const(0), complement: true, withHistory: true));
                        break;
                    case 0xc3: Jump(Const(1)); break;
                    case 0xc9: Pop(Z80InstructionCompilationConstants.Word.Pc); PairWord(Z80InstructionCompilationConstants.Word.Wz, Load(Z80InstructionCompilationConstants.Word.Pc)); break;
                    case 0xcb: Acquire(Z80InstructionCompilationConstants.Page.Cb, true); return false;
                    case 0xcd: CallUnconditional(); break;
                    case 0xd3:
                    {
                        Dynarec.Value port = Or(Argument(), Shl(A(), Z80InstructionCompilationConstants.ByteBits));
                        Output(port, A());
                        Low(Z80InstructionCompilationConstants.Word.Wz, Add(Byte(port), Const(1)));
                        High(Z80InstructionCompilationConstants.Word.Wz, A());
                        break;
                    }
                    case 0xd9: Exchange(Z80InstructionCompilationConstants.Word.Bc, Z80InstructionCompilationConstants.Word.Bc2); Exchange(Z80InstructionCompilationConstants.Word.De, Z80InstructionCompilationConstants.Word.De2); Exchange(Z80InstructionCompilationConstants.Word.Hl, Z80InstructionCompilationConstants.Word.Hl2); break;
                    case 0xdb:
                    {
                        Dynarec.Value port = Or(Argument(), Shl(A(), Z80InstructionCompilationConstants.ByteBits));
                        A(Input(port)); PairWord(Z80InstructionCompilationConstants.Word.Wz, Add(port, Const(1)));
                        break;
                    }
                    case 0xdd: Acquire(Z80InstructionCompilationConstants.Page.Ix, true); return false;
                    case 0xe3: ExchangeStack(Z80InstructionCompilationConstants.Word.Hl); break;
                    case 0xe9: PairWord(Z80InstructionCompilationConstants.Word.Pc, PairWord(Z80InstructionCompilationConstants.Word.Hl)); break;
                    case 0xeb: Exchange(Z80InstructionCompilationConstants.Word.De, Z80InstructionCompilationConstants.Word.Hl); break;
                    case 0xed: Acquire(Z80InstructionCompilationConstants.Page.Ed, true); return false;
                    case 0xf3: Store(Z80InstructionCompilationConstants.Word.Iff1, Const(0)); Store(Z80InstructionCompilationConstants.Word.Iff2, Const(0)); break;
                    case 0xf9: PairWord(Z80InstructionCompilationConstants.Word.Sp, PairWord(Z80InstructionCompilationConstants.Word.Hl)); break;
                    case 0xfb: Store(Z80InstructionCompilationConstants.Word.Iff1, Const(1)); Store(Z80InstructionCompilationConstants.Word.Iff2, Const(1)); Store(Z80InstructionCompilationConstants.Word.AfterEi, Const(1)); break;
                    case 0xfd: Acquire(Z80InstructionCompilationConstants.Page.Iy, true); return false;
                    default: throw new InvalidOperationException(Z80InstructionCompilationConstants.StateError);
                }
                return true;
            }
        }
    }
}
