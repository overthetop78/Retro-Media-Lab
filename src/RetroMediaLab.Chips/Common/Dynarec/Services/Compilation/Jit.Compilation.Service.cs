namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    private static void PrepareCompilation(CodeIdentity identity, Native.Architecture architecture,
        out IrBlock block, out RegisterPlan plan, out bool[] helperStateDirty,
        out bool hasCallbacks, out uint[] callbackLimits)
    {
        ValidateExecutionTarget(identity.Target);
        if (identity.Target.Architecture != architecture)
            throw new ArgumentException(Native.AbiErrors.Platform);

        IrBlock captured = identity.ReadCompilationBlock();
        block = identity.Options.Optimize
            ? OptimizeVerified(captured, identity.Options.ForwardGuestState)
            : captured;
        plan = new RegisterAllocator(block, identity.Target, verify: false).Build();
        helperStateDirty = identity.Options.TrackHelperStateWrites
            ? HelperStateSynchronization.Analyze(block) : [];

        hasCallbacks = false;
        foreach (Instruction node in block.Instructions)
        {
            if (!node.IsBarrier)
                continue;
            hasCallbacks = true;
            break;
        }

        if (!hasCallbacks)
        {
            callbackLimits = [];
            return;
        }

        callbackLimits = new uint[block.Instructions.Length];
        uint limit = block.Terminal.Cycles;
        for (int position = block.Instructions.Length - 1; position >= 0; position--)
        {
            callbackLimits[position] = limit;
            if (block.Instructions[position].Op == IrOp.Checkpoint)
                limit = checked((uint)block.Instructions[position].High);
        }
    }

    internal sealed class CompilationService : IDisposable
    {
        private readonly object _gate = new();
        private readonly SemaphoreSlim _slots;
        private readonly Native.SharedCodeCache<Native.Target> _entries = new(BuildEntry);
        private readonly Native.SharedCodeCache<Native.Target> _compactEntries =
            new(static target => BuildX64Entry(target, compactEntry: true));
        private readonly Native.SharedCodeCache<CodeIdentity> _code = new(CompileBody,
            CompilationPolicy.MaximumIdleCodeEntries, CompilationPolicy.MaximumIdleCodeBytes);
        private int _clients;
        private bool _closing;

        internal CompilationService(int concurrentCompilations)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(concurrentCompilations);
            _slots = new SemaphoreSlim(concurrentCompilations, concurrentCompilations);
        }

        private static Native.MachineImage CompileBody(CodeIdentity identity)
            => identity.Target.Architecture switch
            {
                Native.Architecture.X86 => new X86BlockCompiler(identity).Compile(),
                Native.Architecture.X64 => new X64BlockCompiler(identity).Compile(),
                Native.Architecture.Arm64 => new Arm64BlockCompiler(identity).Compile(),
                _ => throw new Native.UnavailableException(Native.UnavailableReason.UnsupportedAbi)
            };

        internal ExecutionEngine CreateEngine(IFrontend frontend, Native.Target target,
            CodeOptions options, RuntimePolicy policy, ReadOnlySpan<MemoryLayout> memoryLayouts)
        {
            ClientLease lease = AcquireClient();
            ExecutionEngine? engine = null;
            bool adopted = false;
            try
            {
                engine = new ExecutionEngine(frontend, target, options, policy,
                    memoryLayouts, _entries, _code, _slots, _compactEntries);
                engine.AdoptCompilationOwner(lease);
                adopted = true;
                return engine;
            }
            finally
            {
                if (!adopted)
                {
                    try
                    {
                        engine?.Dispose();
                    }
                    finally
                    {
                        lease.Dispose();
                    }
                }
            }
        }

        private ClientLease AcquireClient()
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_closing, this);
                var lease = new ClientLease(this);
                _clients = checked(_clients + 1);
                return lease;
            }
        }
        private void ReleaseClient()
        {
            bool close;
            lock (_gate)
            {
                if (_clients <= 0)
                    throw new InvalidOperationException(IrErrors.Compilation);
                _clients--;
                close = _closing && _clients == 0;
            }
            if (close)
                CloseResources();
        }
        public void Dispose()
        {
            bool close;
            lock (_gate)
            {
                if (_closing)
                    return;
                _closing = true;
                close = _clients == 0;
            }
            if (close)
                CloseResources();
        }
        private void CloseResources()
        {
            try { _code.Dispose(); }
            finally
            {
                try { _entries.Dispose(); }
                finally
                {
                    try { _compactEntries.Dispose(); }
                    finally { _slots.Dispose(); }
                }
            }
        }

        private sealed class ClientLease(CompilationService owner) : IDisposable
        {
            private CompilationService? _owner = owner;
            public void Dispose()
                => Interlocked.Exchange(ref _owner, null)?.ReleaseClient();
        }
    }
}
