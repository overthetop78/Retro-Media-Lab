using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;

public sealed partial class Scu
{
    private sealed partial class DspPortableEmitter
    {
        private readonly J.Builder _b;
        private readonly J.Key _key;
        private int _increments;
        private bool _multiplyDirty = true;
        private bool _setsJump;
        private int _possiblePending = DspPendingBranchInstructions;

        internal DspPortableEmitter(J.Key key)
        {
            _key = key;
            _b = new J.Builder(key, DspHardwareStateBytes, floatingStatusObservable: false);
        }

        private J.Value K(long value) => _b.Constant(unchecked((ulong)value));
        private J.Value B(J.IrOp operation, J.Value left, J.Value right)
            => _b.Binary(operation, left, right, J.IrType.I64);
        private J.Value Add(J.Value a, J.Value b) => B(J.IrOp.Add, a, b);
        private J.Value Sub(J.Value a, J.Value b) => B(J.IrOp.Subtract, a, b);
        private J.Value And(J.Value a, long mask) => B(J.IrOp.And, a, K(mask));
        private J.Value Or(J.Value a, J.Value b) => B(J.IrOp.Or, a, b);
        private J.Value Xor(J.Value a, J.Value b) => B(J.IrOp.Xor, a, b);
        private J.Value Shl(J.Value value, int shift) => B(J.IrOp.ShiftLeft, value, K(shift));
        private J.Value Shr(J.Value value, int shift) => B(J.IrOp.ShiftRight, value, K(shift));
        private J.Value Bit(J.Value value, int shift) => And(Shr(value, shift), 1);
        private J.Value Compare(J.IrOp operation, J.Value left, J.Value right)
            => _b.Unary(J.IrOp.ZeroExtend, _b.Binary(operation, left, right, J.IrType.I32), J.IrType.I64);
        private J.Value Equal(J.Value value, long other) => Compare(J.IrOp.Equal, value, K(other));
        private J.Value Predicate(J.Value value) => _b.Unary(J.IrOp.Truncate, value, J.IrType.I32);
        private J.Value Low32(J.Value value) => _b.Unary(J.IrOp.Truncate, value, J.IrType.I32);
        private J.Value Sign32(J.Value value) => _b.Unary(J.IrOp.SignExtend, Low32(value), J.IrType.I64);

        private J.Value Get(DspSlot slot)
        {
            if (!IsDspHardwareSlot((int)slot)) throw new InvalidOperationException(DspPortableStateError);
            var field = DspNativeHardwareFields[(int)slot];
            if (field.Size == sizeof(long)) return _b.LoadState(field.Offset, J.IrType.I64);
            int aligned = field.Offset & ~(sizeof(uint) - 1);
            J.Value word = _b.LoadState(aligned, J.IrType.I32);
            if (field.Size == sizeof(uint))
                return _b.Unary(field.Signed ? J.IrOp.SignExtend : J.IrOp.ZeroExtend, word, J.IrType.I64);
            int shift = (field.Offset - aligned) * 8;
            J.Value widened = _b.Unary(J.IrOp.ZeroExtend, word, J.IrType.I64);
            return And(Shr(widened, shift), field.Size == sizeof(byte) ? byte.MaxValue : ushort.MaxValue);
        }

        private void Set(DspSlot slot, J.Value value)
        {
            if (slot is DspSlot.RX or DspSlot.RY) _multiplyDirty = true;
            if (slot == DspSlot.Jump) _setsJump = true;
            if (!IsDspHardwareSlot((int)slot)) throw new InvalidOperationException(DspPortableStateError);
            var field = DspNativeHardwareFields[(int)slot];
            if (field.Size == sizeof(long))
            {
                _b.StoreState(field.Offset, value);
                return;
            }
            if (field.Size == sizeof(uint))
            {
                _b.StoreState(field.Offset, Low32(value));
                return;
            }
            int aligned = field.Offset & ~(sizeof(uint) - 1);
            int shift = (field.Offset - aligned) * 8;
            long mask = field.Size == sizeof(byte) ? byte.MaxValue : ushort.MaxValue;
            J.Value old = _b.Unary(J.IrOp.ZeroExtend, _b.LoadState(aligned, J.IrType.I32), J.IrType.I64);
            J.Value merged = Or(And(old, ~(mask << shift)), Shl(And(value, mask), shift));
            _b.StoreState(aligned, Low32(merged));
        }

        private J.Value RotateLeft32(J.Value value, int bits)
        {
            J.Value rotated = _b.Binary(J.IrOp.RotateRight, Low32(value), _b.Constant((uint)(32 - bits)), J.IrType.I32);
            return _b.Unary(J.IrOp.ZeroExtend, rotated, J.IrType.I64);
        }
    }
}
