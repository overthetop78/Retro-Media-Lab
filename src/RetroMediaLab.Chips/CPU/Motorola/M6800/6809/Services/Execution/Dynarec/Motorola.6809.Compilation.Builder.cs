using Cpu6809Constants = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809Constants;
using Cpu6809NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;

public sealed partial class Cpu6809
{
    private sealed partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private readonly Dynarec.RegionBuilder _b;
            private readonly Dynarec.TranslationLocation _key;
            private uint _baseCycles;
            private readonly int _entry;
            private static readonly Dynarec.StateField[] Fields = CreateFields();

            private static Dynarec.StateField[] CreateFields()
            {
                var fields = new List<Dynarec.StateField>();
                for (int word = 0; word < (int)Cpu6809NativeConstants.Word.Count; word++)
                {
                    bool wide = word == (int)Cpu6809NativeConstants.Word.StartProcessorLow ||
                        word == (int)Cpu6809NativeConstants.Word.ModeLow ||
                        word == (int)Cpu6809NativeConstants.Word.VariantLow;
                    fields.Add(new(fields.Count, word * sizeof(uint),
                        wide ? Dynarec.DataType.I64 : Dynarec.DataType.I32));
                    if (wide) word++;
                }
                return fields.ToArray();
            }
            private static int Field(Cpu6809NativeConstants.Word slot, Dynarec.DataType type)
            {
                int offset = Cpu6809NativeConstants.Offset(slot);
                for (int field = 0; field < Fields.Length; field++)
                    if (Fields[field].Offset == offset && Fields[field].Type == type) return field;
                throw new InvalidOperationException(Cpu6809NativeConstants.StateError);
            }

            internal InstructionEmitter(Dynarec.TranslationLocation key)
            {
                _key = key;
                _b = new(FrontendIdentity, key, Cpu6809NativeConstants.StateBytes, Fields);
                _entry = _b.CreateBlock();
                _b.SelectBlock(_entry);
                _b.Effect(Dynarec.IrOp.BudgetGuard, Dynarec.Value.None, Dynarec.Value.None,
                    Dynarec.Value.None, immediate: Cpu6809NativeConstants.ContinuationBudget,
                    auxiliary: _b.AddExit(key, [], false));
            }

            private Dynarec.Value Const(uint value) => _b.Constant(Dynarec.DataType.I32, value);
            private Dynarec.Value Load(Cpu6809NativeConstants.Word slot)
                => _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I32,
                    auxiliary: Field(slot, Dynarec.DataType.I32));
            private Dynarec.Value LoadWide(Cpu6809NativeConstants.Word slot)
                => _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I64,
                    auxiliary: Field(slot, Dynarec.DataType.I64));
            private void Store(Cpu6809NativeConstants.Word slot, Dynarec.Value value)
                => _b.Effect(Dynarec.IrOp.StoreState, value, Dynarec.Value.None, Dynarec.Value.None,
                    auxiliary: Field(slot, value.Type));
            private Dynarec.Value Binary(Dynarec.IrOp op, Dynarec.Value a, Dynarec.Value b)
                => _b.Emit(op, Dynarec.DataType.I32, a, b);
            private Dynarec.Value Unary(Dynarec.IrOp op, Dynarec.Value value, Dynarec.DataType type)
                => _b.Emit(op, type, value);
            private Dynarec.Value Choose(Dynarec.Value condition, Dynarec.Value taken, Dynarec.Value other)
                => _b.Emit(Dynarec.IrOp.Select, taken.Type, condition, taken, other);
            private Dynarec.Value Add(Dynarec.Value a, Dynarec.Value b) => Binary(Dynarec.IrOp.Add, a, b);
            private Dynarec.Value Sub(Dynarec.Value a, Dynarec.Value b) => Binary(Dynarec.IrOp.Subtract, a, b);
            private Dynarec.Value And(Dynarec.Value value, uint mask) => Binary(Dynarec.IrOp.And, value, Const(mask));
            private Dynarec.Value Or(Dynarec.Value a, Dynarec.Value b) => Binary(Dynarec.IrOp.Or, a, b);
            private Dynarec.Value Xor(Dynarec.Value a, Dynarec.Value b) => Binary(Dynarec.IrOp.Xor, a, b);
            private Dynarec.Value Equal(Dynarec.Value a, Dynarec.Value b) => Binary(Dynarec.IrOp.Equal, a, b);
            private Dynarec.Value ShiftLeft(Dynarec.Value value, int bits)
                => Binary(Dynarec.IrOp.ShiftLeft, value, Const(checked((uint)bits)));
            private Dynarec.Value ShiftRight(Dynarec.Value value, int bits)
                => Binary(Dynarec.IrOp.ShiftRight, value, Const(checked((uint)bits)));
            private Dynarec.Value Byte(Dynarec.Value value) => And(value, Cpu6809NativeConstants.ByteMask);
            private Dynarec.Value Word(Dynarec.Value value) => And(value, Cpu6809NativeConstants.WordMask);
            private Dynarec.Value SignedByte(Dynarec.Value value)
                => Binary(Dynarec.IrOp.ShiftArithmetic,
                    ShiftLeft(Byte(value), Cpu6809NativeConstants.StateWordBits - Cpu6809Constants.ByteBits),
                    Const(Cpu6809NativeConstants.StateWordBits - Cpu6809Constants.ByteBits));
            private Dynarec.Value SignedWord(Dynarec.Value value)
                => Binary(Dynarec.IrOp.ShiftArithmetic,
                    ShiftLeft(Word(value), Cpu6809NativeConstants.StateWordBits - 2 * Cpu6809Constants.ByteBits),
                    Const(Cpu6809NativeConstants.StateWordBits - 2 * Cpu6809Constants.ByteBits));
            private Dynarec.Value D()
                => Or(ShiftLeft(Load(Cpu6809NativeConstants.Word.A), Cpu6809Constants.ByteBits), Load(Cpu6809NativeConstants.Word.B));
            private void SetD(Dynarec.Value value)
            {
                Store(Cpu6809NativeConstants.Word.A, Byte(ShiftRight(value, Cpu6809Constants.ByteBits)));
                Store(Cpu6809NativeConstants.Word.B, Byte(value));
            }

            private Dynarec.Value CallService(int helper, Dynarec.DataType? type,
                ReadOnlySpan<Dynarec.Value> arguments)
            {
                int before = _b.AddExit(_key, [], false);
                int after = _b.AddExit(_key, [], true);
                Dynarec.Value result = _b.Call(helper, arguments, type, before, out int site);
                _b.SetCallSuccessExit(site, after);
                return result;
            }
            private void Call(int helper, ReadOnlySpan<Dynarec.Value> arguments)
                => CallService(helper, null, arguments);

            private Dynarec.Value Read(Dynarec.Value address)
            {
                Dynarec.Value result = CallService(Cpu6809NativeConstants.ReadHelper, Dynarec.DataType.I32,
                    [Word(address)]);
                _baseCycles = checked(_baseCycles + 1);
                return Byte(result);
            }

            private void Write(Dynarec.Value address, Dynarec.Value value)
            {
                Call(Cpu6809NativeConstants.WriteHelper, [Word(address), Byte(value)]);
                _baseCycles = checked(_baseCycles + 1);
            }

            private Dynarec.Value Fetch()
            {
                Dynarec.Value address = Load(Cpu6809NativeConstants.Word.Pc);
                // Le code existant utilise Read(PC++) : publier PC avant le bus.
                Store(Cpu6809NativeConstants.Word.Pc, Word(Add(address, Const(1))));
                return Read(address);
            }

            private Dynarec.Value FetchWord()
            {
                Dynarec.Value high = Fetch();
                Dynarec.Value low = Fetch();
                return Or(ShiftLeft(high, Cpu6809Constants.ByteBits), low);
            }

            private Dynarec.Value ReadWord(Dynarec.Value address)
            {
                Dynarec.Value high = Read(address);
                Dynarec.Value low = Read(Word(Add(address, Const(1))));
                return Or(ShiftLeft(high, Cpu6809Constants.ByteBits), low);
            }

            private void WriteWord(Dynarec.Value address, Dynarec.Value value)
            {
                Write(address, ShiftRight(value, Cpu6809Constants.ByteBits));
                Write(Word(Add(address, Const(1))), value);
            }

            private void Idle(uint count = 1) => Call(Cpu6809NativeConstants.IdleHelper, [Const(count)]);
            private void AddIndexedCycles(uint count)
                => Store(Cpu6809NativeConstants.Word.IndexedCycles, Add(Load(Cpu6809NativeConstants.Word.IndexedCycles), Const(count)));
            private static Cpu6809NativeConstants.Word IndexSlot(int register) => register switch
            {
                0 => Cpu6809NativeConstants.Word.X,
                1 => Cpu6809NativeConstants.Word.Y,
                2 => Cpu6809NativeConstants.Word.U,
                _ => Cpu6809NativeConstants.Word.S
            };
        }
    }
}
