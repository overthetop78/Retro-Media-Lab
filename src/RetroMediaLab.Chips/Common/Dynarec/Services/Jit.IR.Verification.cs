namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static void Verify(IrBlock block)
    {
        ArgumentNullException.ThrowIfNull(block);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(block.StateBytes);
        var defined = new bool[block.Types.Length];
        foreach (IrType type in block.Types) Require(Enum.IsDefined(type));
        Span<Value> inputs = stackalloc Value[3];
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
                    block.Types[input.Id] != input.Type)
                    throw new ArgumentException(IrErrors.Definition);
            }
            bool effectOnly = node.Op is IrOp.StoreState or IrOp.WriteMemory or IrOp.Checkpoint;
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
                case IrOp.Checkpoint:
                    Require(node.High >= previousCycles && node.High >= latestAccess && node.High <= block.Terminal.Cycles);
                    previousCycles = node.High;
                    checkpoint = true;
                    break;
                default:
                    throw new ArgumentException(IrErrors.Operation);
            }
            if (!node.Result.IsNone) defined[node.Result.Id] = true;
        }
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
            => Require(value.Type == type && (uint)value.Id < (uint)defined.Length && defined[value.Id]);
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
            IrOp.Constant or IrOp.LoadState or IrOp.Checkpoint => 0,
            IrOp.Copy or IrOp.StoreState or IrOp.Not or IrOp.Negate or IrOp.ZeroExtend or
            IrOp.SignExtend or IrOp.Truncate or IrOp.Bitcast or IrOp.FloatSqrt or IrOp.ReadMemory => 1,
            IrOp.Select => 3,
            _ => 2
        };
        if (count > 0) scratch[0] = node.A;
        if (count > 1) scratch[1] = node.B;
        if (count > 2) scratch[2] = node.C;
        return scratch.Slice(0, count);
    }

    internal static bool HasEffects(IrBlock block, Instruction node)
        => node.HasEffects || block.FloatingStatusObservable && (node.Op is
            IrOp.FloatAdd or IrOp.FloatSubtract or IrOp.FloatMultiply or IrOp.FloatDivide or
            IrOp.FloatSqrt or IrOp.VectorAddF32 or IrOp.VectorMultiplyF32);

}
