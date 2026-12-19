namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal enum IrType : byte { I32, I64, F32, F64, V128 }
    internal enum IrOp : byte
    {
        Constant, Copy, LoadState, StoreState,
        Add, Subtract, Multiply, And, Or, Xor, Not, Negate,
        ShiftLeft, ShiftRight, ShiftArithmetic, RotateRight,
        Equal, LessSigned, LessUnsigned, Select,
        ZeroExtend, SignExtend, Truncate, Bitcast,
        FloatAdd, FloatSubtract, FloatMultiply, FloatDivide, FloatSqrt,
        VectorAnd, VectorOr, VectorXor, VectorAddF32, VectorMultiplyF32,
        ReadMemory, WriteMemory, Call, Checkpoint, Guard, DivideSigned32, DivideUnsigned32, If, EndIf, ClearFloatingStatus, ReadFloatingStatus, FloatFusedMultiplyAdd, SignedIntegerToFloat, FloatToSignedIntegerInRange, CountLeadingZeros32, DivideWideWordUnsignedLow
    }

    internal readonly record struct Value(int Id, IrType Type)
    {
        internal static Value None => new(-1, default);
        internal bool IsNone => Id < 0;
    }

    internal readonly record struct Key(ulong Pc, ulong Mode, ulong Variant);
    internal readonly record struct Dependency(ulong Space, ulong Address, ulong Length)
    {
        internal bool Overlaps(Dependency other)
            => Space == other.Space && Length != 0 && other.Length != 0 &&
               (Address <= other.Address ? other.Address - Address < Length
                                        : Address - other.Address < other.Length);
        internal void Validate()
        {
            if (Length == 0 || Length - 1 > ulong.MaxValue - Address)
                throw new ArgumentOutOfRangeException(nameof(Length));
        }
    }

    internal enum ByteOrder : byte { Little, Big }
    internal enum Exit : uint { Dispatch, Budget, Interrupt, Fault, CodeChanged, Interpret, Halt, Stopped }
    internal readonly record struct Access(
        ulong Space, int Bytes, int Alignment, ByteOrder Order, bool SignExtend);
    internal readonly record struct Destination(Value Pc, Value Mode, Value Variant);
    internal readonly record struct Terminal(
        Value Condition, Destination Taken, Destination NotTaken, uint Cycles, Exit Reason);

    internal readonly record struct Instruction(
        IrOp Op, Value Result, Value A, Value B, Value C,
        ulong Immediate = 0, ulong High = 0, int Offset = 0, int Auxiliary = 0)
    {
        internal bool HasEffects => Op is IrOp.StoreState or IrOp.ReadMemory
            or IrOp.WriteMemory or IrOp.Call or IrOp.Checkpoint or IrOp.Guard or IrOp.If or IrOp.EndIf or IrOp.ClearFloatingStatus or IrOp.ReadFloatingStatus;
        internal Value GuardVariant => new(Auxiliary, IrType.I64);
        internal bool IsBarrier => Op is IrOp.ReadMemory or IrOp.WriteMemory or IrOp.Call or IrOp.If or IrOp.EndIf;
    }

    [Flags]
    internal enum HelperStateEffects : byte
    {
        None = 0,
        Read = 1,
        Write = 2,
        ReadWrite = Read | Write
    }

    internal sealed class CallSite
    {
        private readonly Value[] _arguments;
        internal int Helper { get; }
        internal HelperStateEffects StateEffects { get; }
        internal ReadOnlySpan<Value> Arguments => _arguments;
        internal CallSite(int helper, ReadOnlySpan<Value> arguments,
            HelperStateEffects stateEffects = HelperStateEffects.ReadWrite)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(helper);
            if ((stateEffects & ~HelperStateEffects.ReadWrite) != 0)
                throw new ArgumentException(IrErrors.Type);
            Helper = helper;
            StateEffects = stateEffects;
            _arguments = arguments.ToArray();
        }
    }

    internal sealed class IrBlock
    {
        internal Key Key { get; }
        internal int StateBytes { get; }
        internal Instruction[] Instructions { get; }
        internal IrType[] Types { get; }
        internal Access[] Accesses { get; }
        internal CallSite[] Calls { get; }
        internal bool FloatingStatusObservable { get; }
        internal Dependency[] Dependencies { get; }
        internal byte[] GuestSnapshot { get; }
        internal Terminal Terminal { get; }

        internal IrBlock(Key key, int stateBytes, Instruction[] instructions,
            IrType[] types, Access[] accesses, CallSite[] calls, Dependency[] dependencies,
            ReadOnlySpan<byte> guestSnapshot, Terminal terminal, bool floatingStatusObservable = true)
            : this(key, stateBytes, instructions, types, accesses, calls, dependencies,
                guestSnapshot, terminal, floatingStatusObservable, takeOwnership: false)
        {
        }

        // Only use with freshly allocated arrays exclusively owned by the caller.
        internal static IrBlock FromOwnedArrays(Key key, int stateBytes, Instruction[] instructions,
            IrType[] types, Access[] accesses, CallSite[] calls, Dependency[] dependencies,
            ReadOnlySpan<byte> guestSnapshot, Terminal terminal, bool floatingStatusObservable)
            => new(key, stateBytes, instructions, types, accesses, calls, dependencies,
                guestSnapshot, terminal, floatingStatusObservable, takeOwnership: true);

        private IrBlock(Key key, int stateBytes, Instruction[] instructions,
            IrType[] types, Access[] accesses, CallSite[] calls, Dependency[] dependencies,
            ReadOnlySpan<byte> guestSnapshot, Terminal terminal, bool floatingStatusObservable,
            bool takeOwnership)
        {
            Key = key;
            StateBytes = stateBytes;
            Instructions = takeOwnership ? instructions : (Instruction[])instructions.Clone();
            Types = takeOwnership ? types : (IrType[])types.Clone();
            Accesses = takeOwnership ? accesses : (Access[])accesses.Clone();
            Calls = takeOwnership ? calls : (CallSite[])calls.Clone();
            foreach (CallSite call in Calls)
                ArgumentNullException.ThrowIfNull(call);
            FloatingStatusObservable = floatingStatusObservable;
            Dependencies = takeOwnership ? dependencies : (Dependency[])dependencies.Clone();
            GuestSnapshot = guestSnapshot.ToArray();
            Terminal = terminal;
        }
    }

    internal static int Bytes(IrType type) => type switch
    {
        IrType.I32 or IrType.F32 => sizeof(uint),
        IrType.I64 or IrType.F64 => sizeof(ulong),
        IrType.V128 => 2 * sizeof(ulong),
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };
}
