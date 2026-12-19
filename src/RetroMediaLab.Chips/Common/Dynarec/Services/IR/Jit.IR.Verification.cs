namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static void Verify(IrBlock block)
    {
        ArgumentNullException.ThrowIfNull(block);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(block.StateBytes);
        var defined = new bool[block.Types.Length];
        var scopes = new ConditionalScopes(block.Types.Length);
        foreach (IrType type in block.Types) Require(Enum.IsDefined(type));
        Span<Value> inputs = stackalloc Value[IrConstants.MaximumInlineOperands];
        bool checkpoint = false;
        ulong previousCycles = 0;
        ulong latestAccess = 0;
        foreach (Dependency dependency in block.Dependencies) dependency.Validate();
        foreach (Access access in block.Accesses)
        {
            if (access.Bytes is not (1 or 2 or 4 or 8 or 16) || access.Alignment <= 0 ||
                !System.Numerics.BitOperations.IsPow2((uint)access.Alignment) ||
                access.Alignment > access.Bytes || (uint)access.Order > (uint)ByteOrder.Big)
                throw new ArgumentException(IrErrors.Access);
        }

        foreach (Instruction node in block.Instructions)
        {
            if (!Enum.IsDefined(node.Op)) throw new ArgumentException(IrErrors.Operation);
            foreach (Value input in Inputs(block, node, inputs))
            {
                if ((uint)input.Id >= (uint)defined.Length || !defined[input.Id] ||
                    block.Types[input.Id] != input.Type || !scopes.CanUse(input.Id))
                    throw new ArgumentException(IrErrors.Definition);
            }
            bool effectOnly = node.Op is IrOp.StoreState or IrOp.WriteMemory or IrOp.Checkpoint or IrOp.Guard or IrOp.If or IrOp.EndIf or IrOp.ClearFloatingStatus;
            if (node.Op != IrOp.Call && effectOnly != node.Result.IsNone)
                throw new ArgumentException(IrErrors.Result);
            if (!node.Result.IsNone)
            {
                if ((uint)node.Result.Id >= (uint)defined.Length || defined[node.Result.Id] ||
                    block.Types[node.Result.Id] != node.Result.Type)
                    throw new ArgumentException(IrErrors.Definition);
            }
            switch (node.Op)
            {
                case IrOp.If:
                    Require(node.A.Type == IrType.I32 && node.B.IsNone && node.C.IsNone);
                    scopes.Enter();
                    break;
                case IrOp.EndIf:
                    Require(node.A.IsNone && node.B.IsNone && node.C.IsNone);
                    scopes.Leave();
                    break;
                case IrOp.ClearFloatingStatus:
                    Require(node.Result.IsNone && node.A.IsNone && node.B.IsNone && node.C.IsNone);
                    break;
                case IrOp.ReadFloatingStatus:
                    Require(!node.Result.IsNone && node.Result.Type == IrType.I32 &&
                        node.A.IsNone && node.B.IsNone && node.C.IsNone);
                    break;
                case IrOp.FloatFusedMultiplyAdd:
                    Require(Floating(node.A.Type) && node.A.Type == node.B.Type &&
                        node.A.Type == node.C.Type && node.A.Type == node.Result.Type);
                    break;
                case IrOp.SignedIntegerToFloat:
                    Require(node.A.Type == IrType.I32 && Floating(node.Result.Type));
                    break;
                case IrOp.FloatToSignedIntegerInRange:
                    Require(Floating(node.A.Type) && node.Result.Type == IrType.I32);
                    break;
                case IrOp.CountLeadingZeros32:
                    Require(node.A.Type == IrType.I32 && node.Result.Type == IrType.I32);
                    break;
                case IrOp.DivideWideWordUnsignedLow:
                    Require(node.A.Type == IrType.I64 && node.B.Type == IrType.I32 && node.Result.Type == IrType.I32);
                    break;
                case IrOp.Constant:
                    Require(node.A.IsNone && node.B.IsNone && node.C.IsNone);
                    Require(node.Result.Type == IrType.V128 || node.High == 0);
                    Require(node.Result.Type is not (IrType.I32 or IrType.F32) || node.Immediate <= uint.MaxValue);
                    break;
                case IrOp.Copy:
                    Require(node.Result.Type == node.A.Type);
                    break;
                case IrOp.LoadState:
                case IrOp.StoreState:
                    int width = Bytes(node.Op == IrOp.LoadState ? node.Result.Type : node.A.Type);
                    Require(node.Offset >= 0 && node.Offset <= block.StateBytes - width);
                    break;
                case IrOp.Select:
                    Require(node.A.Type == IrType.I32 && node.B.Type == node.C.Type && node.Result.Type == node.B.Type);
                    break;
                case IrOp.ZeroExtend:
                case IrOp.SignExtend:
                    Require(node.A.Type == IrType.I32 && node.Result.Type == IrType.I64);
                    break;
                case IrOp.Truncate:
                    Require(node.A.Type == IrType.I64 && node.Result.Type == IrType.I32);
                    break;
                case IrOp.Bitcast:
                    Require(Bytes(node.A.Type) == Bytes(node.Result.Type));
                    break;
                case IrOp.Not:
                case IrOp.Negate:
                    Require(Integer(node.A.Type) && node.Result.Type == node.A.Type);
                    break;
                case IrOp.Equal:
                case IrOp.LessSigned:
                case IrOp.LessUnsigned:
                    Require(Integer(node.A.Type) && node.B.Type == node.A.Type && node.Result.Type == IrType.I32);
                    break;
                case IrOp.ShiftLeft:
                case IrOp.ShiftRight:
                case IrOp.ShiftArithmetic:
                case IrOp.RotateRight:
                    Require(Integer(node.A.Type) && node.B.Type == IrType.I32 && node.Result.Type == node.A.Type);
                    break;
                case IrOp.DivideSigned32:
                case IrOp.DivideUnsigned32:
                    Require(node.A.Type == IrType.I32 && node.B.Type == IrType.I32 && node.Result.Type == IrType.I32);
                    break;
                case IrOp.Add:
                case IrOp.Subtract:
                case IrOp.Multiply:
                case IrOp.And:
                case IrOp.Or:
                case IrOp.Xor:
                    Require(Integer(node.A.Type) && node.A.Type == node.B.Type && node.Result.Type == node.A.Type);
                    break;
                case IrOp.FloatAdd:
                case IrOp.FloatSubtract:
                case IrOp.FloatMultiply:
                case IrOp.FloatDivide:
                    Require(Floating(node.A.Type) && node.A.Type == node.B.Type && node.Result.Type == node.A.Type);
                    break;
                case IrOp.FloatSqrt:
                    Require(Floating(node.A.Type) && node.Result.Type == node.A.Type);
                    break;
                case IrOp.VectorAnd:
                case IrOp.VectorOr:
                case IrOp.VectorXor:
                case IrOp.VectorAddF32:
                case IrOp.VectorMultiplyF32:
                    Require(node.A.Type == IrType.V128 && node.B.Type == IrType.V128 && node.Result.Type == IrType.V128);
                    break;
                case IrOp.ReadMemory:
                case IrOp.WriteMemory:
                    Require(checkpoint && Integer(node.A.Type) && (uint)node.Auxiliary < (uint)block.Accesses.Length);
                    ObserveCallbackTime(node);
                    Access access = block.Accesses[node.Auxiliary];
                    IrType dataType = node.Op == IrOp.ReadMemory ? node.Result.Type : node.B.Type;
                    Require(access.Bytes == Bytes(dataType) || (dataType == IrType.I32 && access.Bytes < sizeof(uint)));
                    Require(!access.SignExtend || (node.Op == IrOp.ReadMemory &&
                        dataType == IrType.I32 && access.Bytes < sizeof(uint)));
                    break;
                case IrOp.Call:
                    Require(checkpoint && (uint)node.Auxiliary < (uint)block.Calls.Length);
                    ObserveCallbackTime(node);
                    break;
                case IrOp.Guard:
                    Require(checkpoint && node.A.Type == IrType.I32 &&
                        node.B.Type == IrType.I64 && node.C.Type == IrType.I64 &&
                        node.High <= uint.MaxValue && Enum.IsDefined((Exit)(uint)node.High));
                    Require(node.Immediate >= previousCycles && node.Immediate >= latestAccess &&
                        node.Immediate <= block.Terminal.Cycles);
                    Require(node.Immediate != 0 || (Exit)(uint)node.High != Exit.Dispatch);
                    latestAccess = node.Immediate;
                    break;
                case IrOp.Checkpoint:
                    Require(scopes.IsRoot);
                    Require(node.High >= previousCycles && node.High >= latestAccess && node.High <= block.Terminal.Cycles);
                    previousCycles = node.High;
                    checkpoint = true;
                    break;
                default:
                    throw new ArgumentException(IrErrors.Operation);
            }
            if (!node.Result.IsNone)
            {
                defined[node.Result.Id] = true;
                scopes.Define(node.Result.Id);
            }
        }
        Require(scopes.IsRoot);
        if (!block.Terminal.Condition.IsNone)
            CheckTerminalValue(block.Terminal.Condition, IrType.I32);
        CheckDestination(block.Terminal.Taken);
        if (!block.Terminal.Condition.IsNone) CheckDestination(block.Terminal.NotTaken);
        Require(Enum.IsDefined(block.Terminal.Reason));
        Require(block.Terminal.Cycles != 0 || block.Terminal.Reason != Exit.Dispatch);

        void ObserveCallbackTime(Instruction node)
        {
            Require(node.Immediate <= block.Terminal.Cycles - previousCycles);
            ulong position = previousCycles + node.Immediate;
            Require(position >= latestAccess);
            latestAccess = position;
        }

        void CheckTerminalValue(Value value, IrType type)
            => Require(value.Type == type && (uint)value.Id < (uint)defined.Length && defined[value.Id] && scopes.CanUse(value.Id));
        void CheckDestination(Destination destination)
        {
            CheckTerminalValue(destination.Pc, IrType.I64);
            CheckTerminalValue(destination.Mode, IrType.I64);
            CheckTerminalValue(destination.Variant, IrType.I64);
        }
    }

    internal static bool Integer(IrType type) => type is IrType.I32 or IrType.I64;
    internal static bool Floating(IrType type) => type is IrType.F32 or IrType.F64;
    private static void Require(bool condition)
    {
        if (!condition) throw new ArgumentException(IrErrors.Type);
    }

    internal static ReadOnlySpan<Value> Inputs(IrBlock block, Instruction node, Span<Value> scratch)
    {
        if (node.Op == IrOp.Call)
        {
            if ((uint)node.Auxiliary >= (uint)block.Calls.Length)
                throw new ArgumentException(IrErrors.Access);
            return block.Calls[node.Auxiliary].Arguments;
        }
        int count = node.Op switch
        {
            IrOp.Constant or IrOp.LoadState or IrOp.Checkpoint or IrOp.EndIf or IrOp.ClearFloatingStatus or IrOp.ReadFloatingStatus => 0,
            IrOp.If or IrOp.Copy or IrOp.StoreState or IrOp.Not or IrOp.Negate or IrOp.ZeroExtend or
            IrOp.SignExtend or IrOp.Truncate or IrOp.Bitcast or IrOp.FloatSqrt or IrOp.SignedIntegerToFloat or IrOp.FloatToSignedIntegerInRange or IrOp.CountLeadingZeros32 or IrOp.ReadMemory => 1,
            IrOp.Select or IrOp.FloatFusedMultiplyAdd => 3,
            IrOp.Guard => IrConstants.MaximumInlineOperands,
            _ => 2
        };
        if (count > 0) scratch[0] = node.A;
        if (count > 1) scratch[1] = node.B;
        if (count > 2) scratch[2] = node.C;
        if (node.Op == IrOp.Guard)
            scratch[IrConstants.GuardVariantOperand] = node.GuardVariant;
        return scratch.Slice(0, count);
    }

    internal static bool HasEffects(IrBlock block, Instruction node)
        => node.HasEffects || block.FloatingStatusObservable && (node.Op is
            IrOp.FloatAdd or IrOp.FloatSubtract or IrOp.FloatMultiply or IrOp.FloatDivide or
            IrOp.FloatSqrt or IrOp.FloatFusedMultiplyAdd or IrOp.SignedIntegerToFloat or IrOp.FloatToSignedIntegerInRange or IrOp.VectorAddF32 or IrOp.VectorMultiplyF32);

}

internal static partial class Jit
{
    // Used only while verifying a block; no allocation during native execution.
    private sealed class ConditionalScopes
    {
        private readonly int[] _definitions;
        private readonly List<int> _parents = [-1];
        private int _current;

        internal ConditionalScopes(int valueCount)
        {
            _definitions = new int[valueCount];
            Array.Fill(_definitions, -1);
        }

        internal bool IsRoot => _current == 0;

        internal void Enter()
        {
            int child = _parents.Count;
            _parents.Add(_current);
            _current = child;
        }

        internal void Leave()
        {
            if (IsRoot) throw new ArgumentException(IrErrors.Definition);
            _current = _parents[_current];
        }

        internal void Define(int id) => _definitions[id] = _current;

        internal bool CanUse(int id)
        {
            int definition = _definitions[id];
            for (int scope = _current; scope >= 0; scope = _parents[scope])
                if (scope == definition) return true;
            return false;
        }
    }
}
