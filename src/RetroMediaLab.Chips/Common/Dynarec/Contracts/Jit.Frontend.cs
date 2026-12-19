namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal enum CaptureStatus : byte { Ready, Temporary, Unsupported }

    internal readonly record struct CaptureResult(CaptureStatus Status, IrBlock? Block)
    {
        internal void Validate()
        {
            if (!Enum.IsDefined(Status) || (Status == CaptureStatus.Ready) != (Block is not null))
                throw new InvalidOperationException(IrErrors.Capture);
        }
    }

    internal sealed class HelperSignature
    {
        private readonly IrType[] _arguments;
        internal IrType? Result { get; }
        internal HelperStateEffects StateEffects { get; }
        internal ReadOnlySpan<IrType> Arguments => _arguments;
        internal HelperSignature(IrType? result, ReadOnlySpan<IrType> arguments,
            HelperStateEffects stateEffects = HelperStateEffects.ReadWrite)
        {
            if (result is IrType type && !Enum.IsDefined(type))
                throw new ArgumentException(IrErrors.Type);
            foreach (IrType argument in arguments)
            {
                if (!Enum.IsDefined(argument))
                    throw new ArgumentException(IrErrors.Type);
            }
            if ((stateEffects & ~HelperStateEffects.ReadWrite) != 0)
                throw new ArgumentException(IrErrors.Type);
            StateEffects = stateEffects;
            Result = result;
            _arguments = arguments.ToArray();
        }
    }

    internal readonly record struct StepResult(uint Cycles, Exit Reason, bool CyclesCommitted);
    internal readonly record struct ExecutionResult(ulong Cycles, Exit Reason);

    internal readonly record struct FloatingEnvironment(uint Mxcsr, ulong Fpcr, ulong Fpsr)
    {
        internal static FloatingEnvironment Default
            => new(Native.FloatingConstants.MxcsrExceptionMasks, 0, 0);
    }

    internal interface IFrontend
    {
        FrontendContract Contract { get; }
        // False only for frontends using integer IR exclusively and callbacks
        // which do not change the host floating-point control environment.
        bool UsesGuestFloatingEnvironment => true;
        nint StatePointer { get; }
        int StateBytes { get; }
        IReadOnlyList<HelperSignature> Helpers { get; }
        Key GetKey();
        void CommitKey(Key key);
        void SetInstructionPoint(Key instruction);
        void PrepareHelper(int helper, Key instruction) => SetInstructionPoint(instruction);
        // Opt-in frontends guarantee that writable helpers export canonical state.
        // Legacy frontends retain their full synchronization through this default.
        void PrepareHelper(int helper, Key instruction, bool stateDirty) => PrepareHelper(helper, instruction);
        CaptureResult Capture(Key key);
        StepResult InterpretInstruction();
        StepResult HandleFault();
        StepResult HandleInterrupts();
        // False only when CyclesUntilEvent is always ulong.MaxValue
        // throughout the lifetime of this frontend.
        bool UsesEventDeadline => true;
        ulong CyclesUntilEvent { get; }
        void AdvanceCycles(ulong cycles);
        FloatingEnvironment GetFloatingEnvironment(Native.Target target);
        void SetFloatingEnvironment(Native.Target target, FloatingEnvironment environment);
        CallbackEffect InvokeHelper(int helper, ReadOnlySpan<Slot> arguments, out Slot result);
        CallbackEffect ReadMemorySlow(Access access, ulong address, Span<byte> bytes);
        CallbackEffect WriteMemorySlow(Access access, ulong address, ReadOnlySpan<byte> bytes);
        void AttachMemory(MemoryContext context);
        void DetachMemory(MemoryContext context);
    }
}
