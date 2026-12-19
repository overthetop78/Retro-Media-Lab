namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed class Builder(Key key, int stateBytes, bool floatingStatusObservable = true)
    {
        internal void ClearFloatingStatus()
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            _instructions.Add(new(IrOp.ClearFloatingStatus, Value.None, Value.None, Value.None, Value.None));
        }

        internal Value ReadFloatingStatus()
        {
            floatingStatusObservable = true;
            Value result = Define(IrType.I32);
            _instructions.Add(new(IrOp.ReadFloatingStatus, result, Value.None, Value.None, Value.None));
            return result;
        }

        private readonly List<Instruction> _instructions = [];
        private readonly List<IrType> _types = [];
        private readonly List<Access> _accesses = [];
        private readonly List<CallSite> _calls = [];
        private bool _finished;

        private Value Define(IrType type)
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            var value = new Value(_types.Count, type);
            _types.Add(type);
            return value;
        }

        internal Value Constant(uint value) => Constant(IrType.I32, value);
        internal Value Constant(ulong value) => Constant(IrType.I64, value);
        internal Value Constant(IrType type, ulong low, ulong high = 0)
        {
            Value result = Define(type);
            _instructions.Add(new(IrOp.Constant, result, Value.None, Value.None, Value.None,
                type is IrType.I32 or IrType.F32 ? (uint)low : low, high));
            return result;
        }

        internal Value Unary(IrOp op, Value source, IrType type)
        {
            Value result = Define(type);
            _instructions.Add(new(op, result, source, Value.None, Value.None));
            return result;
        }

        internal Value Binary(IrOp op, Value left, Value right, IrType type)
        {
            Value result = Define(type);
            _instructions.Add(new(op, result, left, right, Value.None));
            return result;
        }

        internal Value Choose(Value condition, Value taken, Value notTaken)
        {
            Value result = Define(taken.Type);
            _instructions.Add(new(IrOp.Select, result, condition, taken, notTaken));
            return result;
        }

        internal Value LoadState(int offset, IrType type)
        {
            Value result = Define(type);
            _instructions.Add(new(IrOp.LoadState, result, Value.None, Value.None, Value.None,
                Offset: offset));
            return result;
        }

        internal void StoreState(int offset, Value value)
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            _instructions.Add(new(IrOp.StoreState, Value.None, value, Value.None, Value.None,
                Offset: offset));
        }

        internal Value Read(Value address, IrType type, Access access, uint cyclesBeforeAccess = 0)
        {
            Value result = Define(type);
            int index = _accesses.Count;
            _accesses.Add(access);
            _instructions.Add(new(IrOp.ReadMemory, result, address, Value.None, Value.None,
                Immediate: cyclesBeforeAccess, Auxiliary: index));
            return result;
        }

        internal void Write(Value address, Value value, Access access, uint cyclesBeforeAccess = 0)
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            int index = _accesses.Count;
            _accesses.Add(access);
            _instructions.Add(new(IrOp.WriteMemory, Value.None, address, value, Value.None,
                Immediate: cyclesBeforeAccess, Auxiliary: index));
        }

        internal Value Call(int helper, IrType? resultType, ReadOnlySpan<Value> arguments, uint cyclesBeforeCall = 0,
            HelperStateEffects stateEffects = HelperStateEffects.ReadWrite)
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            Value result = resultType is IrType type ? Define(type) : Value.None;
            int index = _calls.Count;
            _calls.Add(new CallSite(helper, arguments, stateEffects));
            _instructions.Add(new(IrOp.Call, result, Value.None, Value.None, Value.None,
                Immediate: cyclesBeforeCall, Auxiliary: index));
            return result;
        }

        internal void Guard(Value condition, Destination destination, Exit reason, uint cyclesBefore)
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            if (condition.Type != IrType.I32 || condition.IsNone ||
                destination.Pc.Type != IrType.I64 || destination.Pc.IsNone ||
                destination.Mode.Type != IrType.I64 || destination.Mode.IsNone ||
                destination.Variant.Type != IrType.I64 || destination.Variant.IsNone ||
                !Enum.IsDefined(reason))
                throw new ArgumentException(IrErrors.Type);
            _instructions.Add(new Instruction(IrOp.Guard, Value.None,
                condition, destination.Pc, destination.Mode,
                Immediate: cyclesBefore, High: (uint)reason, Auxiliary: destination.Variant.Id));
        }

        internal void Checkpoint(ulong guestPc, uint cyclesBefore)
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            _instructions.Add(new(IrOp.Checkpoint, Value.None, Value.None, Value.None, Value.None,
                guestPc, cyclesBefore));
        }

        internal void BeginIf(Value condition)
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            _instructions.Add(new(IrOp.If, Value.None, condition, Value.None, Value.None));
        }

        internal void EndIf()
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            _instructions.Add(new(IrOp.EndIf, Value.None, Value.None, Value.None, Value.None));
        }

        internal IrBlock Finish(Terminal terminal, ReadOnlySpan<byte> snapshot,
            ReadOnlySpan<Dependency> dependencies)
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            var block = IrBlock.FromOwnedArrays(key, stateBytes, _instructions.ToArray(), _types.ToArray(),
                _accesses.ToArray(), _calls.ToArray(), dependencies.ToArray(), snapshot, terminal,
                floatingStatusObservable);
            Verify(block);
            _finished = true;
            return block;
        }
        internal Value FusedMultiplyAdd(Value accumulator, Value left, Value right)
        {
            Value result = Define(accumulator.Type);
            _instructions.Add(new(IrOp.FloatFusedMultiplyAdd, result, accumulator, left, right));
            return result;
        }
        internal Value SignedIntegerToFloat(Value source, IrType resultType)
        {
            if (source.Type != IrType.I32 || resultType is not (IrType.F32 or IrType.F64))
                throw new ArgumentException(IrErrors.Type);
            return Unary(IrOp.SignedIntegerToFloat, source, resultType);
        }

        internal Value TruncateFloatToSignedInteger(Value source)
        {
            if (source.Type is not (IrType.F32 or IrType.F64))
                throw new ArgumentException(IrErrors.Type);
            bool wide = source.Type == IrType.F64;
            IrType integerType = wide ? IrType.I64 : IrType.I32;
            Value bits = Unary(IrOp.Bitcast, source, integerType);
            Value magnitude = Binary(IrOp.And, bits,
                Constant(integerType, wide ? 0x7FFFFFFFFFFFFFFFUL : 0x7FFFFFFFUL), integerType);
            Value limit = Constant(integerType, wide ? 0x41E0000000000000UL : 0x4F000000UL);
            Value safe = Binary(IrOp.LessUnsigned, magnitude, limit, IrType.I32);
            Value operand = Choose(safe, source, Constant(source.Type, 0));
            Value converted = Unary(IrOp.FloatToSignedIntegerInRange, operand, IrType.I32);
            return Choose(safe, converted, Constant(unchecked((uint)int.MinValue)));
        }
    }
}
