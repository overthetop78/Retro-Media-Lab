using N = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionJitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private readonly J.Key _key;
            private readonly J.Builder _b;
            private J.Exit _exit = J.Exit.CodeChanged;
            private byte Opcode => (byte)(_key.Mode >> N.OpcodeKeyShift);
            private N.Page Page => (N.Page)(byte)(_key.Mode >> N.PageKeyShift);

            internal InstructionEmitter(J.Key key)
            {
                _key = key;
                _b = new J.Builder(key, N.StateBytes, false);
            }
            private J.Value Const(uint value) => _b.Constant(value);
            private J.Value Load(N.Word slot) => _b.LoadState(N.Offset(slot), J.IrType.I32);
            private void Store(N.Word slot, J.Value value) => _b.StoreState(N.Offset(slot), value);
            private J.Value Bin(J.IrOp op, J.Value a, J.Value b) => _b.Binary(op, a, b, J.IrType.I32);
            private J.Value Add(J.Value a, J.Value b) => Bin(J.IrOp.Add, a, b);
            private J.Value Sub(J.Value a, J.Value b) => Bin(J.IrOp.Subtract, a, b);
            private J.Value And(J.Value value, uint mask) => Bin(J.IrOp.And, value, Const(mask));
            private J.Value Or(J.Value a, J.Value b) => Bin(J.IrOp.Or, a, b);
            private J.Value Xor(J.Value a, J.Value b) => Bin(J.IrOp.Xor, a, b);
            private J.Value Equal(J.Value a, J.Value b) => Bin(J.IrOp.Equal, a, b);
            private J.Value NonZero(J.Value value) => Bin(J.IrOp.LessUnsigned, Const(0), value);
            private J.Value NotBool(J.Value value) => Xor(value, Const(1));
            private J.Value Byte(J.Value value) => And(value, N.ByteMask);
            private J.Value Word(J.Value value) => And(value, N.WordMask);
            private J.Value Shl(J.Value value, int bits) => Bin(J.IrOp.ShiftLeft, value, Const(checked((uint)bits)));
            private J.Value Shr(J.Value value, int bits) => Bin(J.IrOp.ShiftRight, value, Const(checked((uint)bits)));
            private J.Value SignedByte(J.Value value)
                => Bin(J.IrOp.ShiftArithmetic, Shl(Byte(value), N.StateBits - N.ByteBits), Const(N.StateBits - N.ByteBits));
            private void Call(int helper, ReadOnlySpan<J.Value> arguments) => _b.Call(helper, null, arguments);
            private J.Value CallValue(int helper, ReadOnlySpan<J.Value> arguments) => _b.Call(helper, J.IrType.I32, arguments);
            private J.Value PairWord(N.Word pair) => Word(Load(pair));
            private J.Value Low(N.Word pair) => Byte(Load(pair));
            private J.Value High(N.Word pair) => Byte(Shr(Load(pair), N.ByteBits));
            private void PairWord(N.Word pair, J.Value value)
                => Store(pair, Or(And(Load(pair), N.PairUpperMask), Word(value)));
            private void Low(N.Word pair, J.Value value)
                => Store(pair, Or(And(Load(pair), N.ByteUpperMask), Byte(value)));
            private void High(N.Word pair, J.Value value)
                => Store(pair, Or(And(Load(pair), N.PairWithoutHighByte), Shl(Byte(value), N.ByteBits)));
            private J.Value A() => High(N.Word.Af);
            private void A(J.Value value) => High(N.Word.Af, value);
            private J.Value F() => Low(N.Word.Af);
            private void F(J.Value value) => Low(N.Word.Af, value);
            private J.Value Has(uint mask) => NonZero(And(F(), mask));
            private J.Value ReadSpace(ulong space, J.Value address)
                => _b.Read(_b.Unary(J.IrOp.ZeroExtend, address, J.IrType.I64), J.IrType.I32,
                    new J.Access(space, sizeof(byte), sizeof(byte), J.ByteOrder.Little, false));
            private J.Value Read(J.Value address) => ReadSpace(N.DataReadSpace, address);
            private void Write(J.Value address, J.Value value)
                => _b.Write(_b.Unary(J.IrOp.ZeroExtend, address, J.IrType.I64), Byte(value),
                    new J.Access(N.DataWriteSpace, sizeof(byte), sizeof(byte), J.ByteOrder.Little, false));
            private J.Value Input(J.Value port) => CallValue(N.InputHelper, [port]);
            private void Output(J.Value port, J.Value value) => Call(N.OutputHelper, [port, Byte(value)]);
            private J.Value Argument()
            {
                J.Value address = Load(N.Word.Pc);
                PairWord(N.Word.Pc, Add(PairWord(N.Word.Pc), Const(1)));
                return ReadSpace(N.CodeReadSpace, address);
            }
            private J.Value ArgumentWord()
            {
                J.Value address = Load(N.Word.Pc);
                PairWord(N.Word.Pc, Add(PairWord(N.Word.Pc), Const(sizeof(ushort))));
                J.Value low = ReadSpace(N.CodeReadSpace, address);
                J.Value high = ReadSpace(N.CodeReadSpace, Word(Add(address, Const(1))));
                return Or(low, Shl(high, N.ByteBits));
            }
            private J.Value FetchOpcode()
            {
                J.Value opcode = Argument();
                Store(N.Word.LastFetch, opcode);
                return opcode;
            }
            private void Refresh() => Store(N.Word.R, Byte(Add(Load(N.Word.R), Const(1))));
            private void Charge(int table, int opcode, J.Value? enabled = null)
                => Call(N.ChargeHelper, [Const(checked((uint)table)), Const(checked((uint)opcode)), enabled ?? Const(1)]);
            private void Extra(int opcode, J.Value? enabled = null) => Charge(N.ExtraTable, opcode, enabled);
            private void Finish()
            {
                Call(N.FinishHelper, []);
                _exit = J.Exit.Stopped;
            }
            private void Acquire(N.Page page, bool refresh, bool opcodeFetch = true)
            {
                if (refresh) Refresh();
                J.Value opcode = opcodeFetch ? FetchOpcode() : Argument();
                Store(N.Word.OpcodePage, Const((uint)page));
                Store(N.Word.Opcode, opcode);
                Store(N.Word.Continuation, Const((uint)N.Stage.Execute));
            }
            private J.Destination Destination()
            {
                J.Value stage = Load(N.Word.Continuation);
                J.Value mode = _b.Choose(Equal(stage, Const((uint)N.Stage.Boundary)), Const(0),
                    Or(stage, Or(Shl(Load(N.Word.OpcodePage), N.PageKeyShift), Shl(Load(N.Word.Opcode), N.OpcodeKeyShift))));
                return new(_b.Unary(J.IrOp.ZeroExtend, Load(N.Word.Pc), J.IrType.I64),
                    _b.Unary(J.IrOp.ZeroExtend, mode, J.IrType.I64), _b.Constant(0UL));
            }
            private void Taken(J.Value condition)
            {
                Store(N.Word.Continuation, _b.Choose(condition, Const((uint)N.Stage.Conditional), Load(N.Word.Continuation)));
                _b.Guard(condition, Destination(), J.Exit.CodeChanged, 0);
            }
            private void Exchange(N.Word a, N.Word b)
            {
                J.Value first = Load(a);
                J.Value second = Load(b);
                Store(a, second);
                Store(b, first);
            }
            private J.Value ReadWordValue(J.Value address)
            {
                J.Value low = Read(address);
                J.Value high = Read(Word(Add(address, Const(1))));
                return Or(low, Shl(high, N.ByteBits));
            }
            private void ReadPair(J.Value address, N.Word pair)
            {
                Low(pair, Read(address));
                High(pair, Read(Word(Add(address, Const(1)))));
            }
            private void WritePair(J.Value address, N.Word pair)
            {
                Write(address, Low(pair));
                Write(Word(Add(address, Const(1))), High(pair));
            }
            private void Push(N.Word pair)
            {
                PairWord(N.Word.Sp, Sub(PairWord(N.Word.Sp), Const(sizeof(ushort))));
                WritePair(Load(N.Word.Sp), pair);
            }
            private void Pop(N.Word pair)
            {
                ReadPair(Load(N.Word.Sp), pair);
                PairWord(N.Word.Sp, Add(PairWord(N.Word.Sp), Const(sizeof(ushort))));
            }
            private void ExchangeStack(N.Word pair)
            {
                J.Value temporary = ReadWordValue(Load(N.Word.Sp));
                WritePair(Load(N.Word.Sp), pair);
                Store(pair, temporary);
                PairWord(N.Word.Wz, Load(pair));
            }
            private void IndexedAddress(N.Word pair)
            {
                J.Value basis = PairWord(pair);
                J.Value offset = SignedByte(Argument());
                J.Value address = Word(Add(basis, offset));
                Store(N.Word.EffectiveAddress, address);
                PairWord(N.Word.Wz, address);
            }
            private static N.Word BytePair(int register, N.Word hl = N.Word.Hl) => register switch
            {
                0 or 1 => N.Word.Bc,
                2 or 3 => N.Word.De,
                4 or 5 => hl,
                7 => N.Word.Af,
                _ => throw new ArgumentOutOfRangeException(nameof(register))
            };
            private J.Value Register(int register, N.Word hl = N.Word.Hl)
            {
                if (register == 6) return Read(PairWord(N.Word.Hl));
                N.Word pair = BytePair(register, hl);
                return register == 7 || (register & 1) == 0 ? High(pair) : Low(pair);
            }
            private void Register(int register, J.Value value, N.Word hl = N.Word.Hl)
            {
                if (register == 6) { Write(PairWord(N.Word.Hl), value); return; }
                N.Word pair = BytePair(register, hl);
                if (register == 7 || (register & 1) == 0) High(pair, value);
                else Low(pair, value);
            }
            private J.Value Apply(PortableArithmetic.Result result)
            {
                F(result.Flags);
                return result.Value;
            }
            private void Alu(int operation, J.Value operand)
            {
                J.Value result;
                if (operation <= 3 || operation == 7)
                    result = Apply(PortableArithmetic.Arithmetic(_b, A(), operand, F(),
                        operation is 2 or 3 or 7, operation is 1 or 3, operation == 7));
                else result = Apply(PortableArithmetic.Logic(_b, operation, A(), operand));
                if (operation != 7) A(result);
            }
        }
    }
}
