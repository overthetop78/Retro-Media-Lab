namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed class Builder(Key key, int stateBytes, bool floatingStatusObservable = true)
    {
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

        internal Value Call(int helper, IrType? resultType, ReadOnlySpan<Value> arguments, uint cyclesBeforeCall = 0)
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            Value result = resultType is IrType type ? Define(type) : Value.None;
            int index = _calls.Count;
            _calls.Add(new CallSite(helper, arguments));
            _instructions.Add(new(IrOp.Call, result, Value.None, Value.None, Value.None,
                Immediate: cyclesBeforeCall, Auxiliary: index));
            return result;
        }

        internal void Checkpoint(ulong guestPc, uint cyclesBefore)
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            _instructions.Add(new(IrOp.Checkpoint, Value.None, Value.None, Value.None, Value.None,
                guestPc, cyclesBefore));
        }

        internal IrBlock Finish(Terminal terminal, ReadOnlySpan<byte> snapshot,
            ReadOnlySpan<Dependency> dependencies)
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            var block = new IrBlock(key, stateBytes, _instructions.ToArray(), _types.ToArray(),
                _accesses.ToArray(), _calls.ToArray(), dependencies.ToArray(), snapshot, terminal,
                floatingStatusObservable);
            Verify(block);
            _finished = true;
            return block;
        }
    }
}
