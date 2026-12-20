using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;

public sealed partial class Scu
{
    private sealed partial class DspPortableEmitter
    {
        private readonly Dynarec.RegionBuilder _b;
        private readonly Dynarec.TranslationLocation _key;
        private readonly int _entry;
        private readonly Stack<int> _joins = new();
        private static readonly Dynarec.StateField[] Fields = CreateFields();
        private int _increments;
        private bool _multiplyDirty = true;
        private bool _setsJump;
        private int _possiblePending = DspPendingBranchInstructions;

        internal DspPortableEmitter(Dynarec.TranslationLocation key)
        {
            _key = key;
            _b = new(DspPortableFrontend.FrontendIdentity, key, DspHardwareStateBytes, Fields);
            _entry = _b.CreateBlock();
            _b.SelectBlock(_entry);
        }

        private static Dynarec.StateField[] CreateFields()
        {
            var fields = new List<Dynarec.StateField>();
            foreach (DspNativeField field in DspNativeHardwareFields)
            {
                int offset = field.Size == sizeof(long) ? field.Offset : field.Offset & ~(sizeof(uint) - 1);
                Dynarec.DataType type = field.Size == sizeof(long) ? Dynarec.DataType.I64 : Dynarec.DataType.I32;
                if (!fields.Any(existing => existing.Offset == offset && existing.Type == type))
                    fields.Add(new(fields.Count, offset, type));
            }
            return fields.ToArray();
        }

        private static int Field(int offset, Dynarec.DataType type)
        {
            for (int i = 0; i < Fields.Length; i++)
                if (Fields[i].Offset == offset && Fields[i].Type == type) return i;
            throw new InvalidOperationException(DspPortableStateError);
        }

        private Dynarec.Value Load(int offset, Dynarec.DataType type)
            => _b.Emit(Dynarec.IrOp.LoadState, type, auxiliary: Field(offset, type));
        private void Store(int offset, Dynarec.Value value)
            => _b.Effect(Dynarec.IrOp.StoreState, value, Dynarec.Value.None, Dynarec.Value.None,
                auxiliary: Field(offset, value.Type));
        private Dynarec.Value C(uint value) => _b.Constant(Dynarec.DataType.I32, value);
        private Dynarec.Value K(long value) => _b.Constant(Dynarec.DataType.I64, unchecked((ulong)value));
        private Dynarec.Value Binary(Dynarec.IrOp operation, Dynarec.Value left, Dynarec.Value right, Dynarec.DataType type)
            => _b.Emit(operation, type, left, right);
        private Dynarec.Value Unary(Dynarec.IrOp operation, Dynarec.Value value, Dynarec.DataType type)
            => _b.Emit(operation, type, value);
        private Dynarec.Value B(Dynarec.IrOp operation, Dynarec.Value left, Dynarec.Value right)
            => Binary(operation, left, right, Dynarec.DataType.I64);
        private Dynarec.Value Add(Dynarec.Value a, Dynarec.Value b) => B(Dynarec.IrOp.Add, a, b);
        private Dynarec.Value Sub(Dynarec.Value a, Dynarec.Value b) => B(Dynarec.IrOp.Subtract, a, b);
        private Dynarec.Value And(Dynarec.Value a, long mask) => B(Dynarec.IrOp.And, a, K(mask));
        private Dynarec.Value Or(Dynarec.Value a, Dynarec.Value b) => B(Dynarec.IrOp.Or, a, b);
        private Dynarec.Value Xor(Dynarec.Value a, Dynarec.Value b) => B(Dynarec.IrOp.Xor, a, b);
        private Dynarec.Value Shl(Dynarec.Value value, int shift) => B(Dynarec.IrOp.ShiftLeft, value, K(shift));
        private Dynarec.Value Shr(Dynarec.Value value, int shift) => B(Dynarec.IrOp.ShiftRight, value, K(shift));
        private Dynarec.Value Bit(Dynarec.Value value, int shift) => And(Shr(value, shift), 1);
        private Dynarec.Value Compare(Dynarec.IrOp operation, Dynarec.Value left, Dynarec.Value right)
            => Unary(Dynarec.IrOp.ZeroExtend, Binary(operation, left, right, Dynarec.DataType.I32), Dynarec.DataType.I64);
        private Dynarec.Value Equal(Dynarec.Value value, long other) => Compare(Dynarec.IrOp.Equal, value, K(other));
        private Dynarec.Value Predicate(Dynarec.Value value) => Unary(Dynarec.IrOp.Truncate, value, Dynarec.DataType.I32);
        private Dynarec.Value Low32(Dynarec.Value value) => Unary(Dynarec.IrOp.Truncate, value, Dynarec.DataType.I32);
        private Dynarec.Value Sign32(Dynarec.Value value) => Unary(Dynarec.IrOp.SignExtend, Low32(value), Dynarec.DataType.I64);

        private void BeginIf(Dynarec.Value condition)
        {
            int taken = _b.CreateBlock(), join = _b.CreateBlock();
            _b.Branch(condition, taken, join);
            _joins.Push(join);
            _b.SelectBlock(taken);
        }
        private void EndIf()
        {
            int join = _joins.Pop();
            _b.Jump(join);
            _b.SelectBlock(join);
        }

        private Dynarec.Value Get(DspSlot slot)
        {
            if (!IsDspHardwareSlot((int)slot)) throw new InvalidOperationException(DspPortableStateError);
            DspNativeField field = DspNativeHardwareFields[(int)slot];
            if (field.Size == sizeof(long)) return Load(field.Offset, Dynarec.DataType.I64);
            int aligned = field.Offset & ~(sizeof(uint) - 1);
            Dynarec.Value word = Load(aligned, Dynarec.DataType.I32);
            if (field.Size == sizeof(uint))
                return Unary(field.Signed ? Dynarec.IrOp.SignExtend : Dynarec.IrOp.ZeroExtend, word, Dynarec.DataType.I64);
            int shift = (field.Offset - aligned) * 8;
            Dynarec.Value widened = Unary(Dynarec.IrOp.ZeroExtend, word, Dynarec.DataType.I64);
            return And(Shr(widened, shift), field.Size == sizeof(byte) ? byte.MaxValue : ushort.MaxValue);
        }

        private void Set(DspSlot slot, Dynarec.Value value)
        {
            if (slot is DspSlot.RX or DspSlot.RY) _multiplyDirty = true;
            if (slot == DspSlot.Jump) _setsJump = true;
            if (!IsDspHardwareSlot((int)slot)) throw new InvalidOperationException(DspPortableStateError);
            DspNativeField field = DspNativeHardwareFields[(int)slot];
            if (field.Size == sizeof(long)) { Store(field.Offset, value); return; }
            if (field.Size == sizeof(uint)) { Store(field.Offset, Low32(value)); return; }
            int aligned = field.Offset & ~(sizeof(uint) - 1);
            int shift = (field.Offset - aligned) * 8;
            long mask = field.Size == sizeof(byte) ? byte.MaxValue : ushort.MaxValue;
            Dynarec.Value old = Unary(Dynarec.IrOp.ZeroExtend, Load(aligned, Dynarec.DataType.I32), Dynarec.DataType.I64);
            Dynarec.Value merged = Or(And(old, ~(mask << shift)), Shl(And(value, mask), shift));
            Store(aligned, Low32(merged));
        }

        private Dynarec.Value RotateLeft32(Dynarec.Value value, int bits)
        {
            Dynarec.Value rotated = Binary(Dynarec.IrOp.RotateRight, Low32(value), C((uint)(32 - bits)), Dynarec.DataType.I32);
            return Unary(Dynarec.IrOp.ZeroExtend, rotated, Dynarec.DataType.I64);
        }
    }
}
