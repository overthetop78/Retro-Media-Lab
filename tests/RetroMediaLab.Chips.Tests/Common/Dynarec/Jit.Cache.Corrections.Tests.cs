using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;

namespace RetroMediaLab.Chips.Tests.Common.Dynarec;

[CollectionDefinition("NativeCodeCapacity", DisableParallelization = true)]
public sealed class NativeCodeCapacityCollection { }

[Collection("NativeCodeCapacity")]
public sealed unsafe class CacheCorrectionsTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AliasMappingChangeInvalidatesTheOldPhysicalTicket(bool unmap)
    {
        object instance = new();
        int owner = Environment.CurrentManagedThreadId;
        void* bytes = NativeMemory.AllocZeroed(4096);
        try
        {
            using var memory = new J.NativeMemoryKernel(instance,
                [new J.MemoryLayout(1, 16, 12, true)], owner, 12);
            var index = new J.DependencyIndex(instance, owner, 12, memory.ObservationChanged);
            memory.AttachIndex(index);
            var page = new J.FastPage
            {
                Host = (nint)bytes, Flags = J.PageFlags.Read, ValidBytes = 4096,
                PhysicalSpace = 2, PhysicalAddress = 0x8000
            };
            memory.Map(1, 0x1000, page, _ => { });
            using var old = index.Capture([new J.Dependency(2, 0x8000, 1)]);
            using var other = index.Capture([new J.Dependency(2, 0xA000, 1)]);
            Assert.True(old.IsCurrent);
            if (unmap)
                memory.Unmap(1, 0x1000, _ => { });
            else
            {
                page.PhysicalAddress = 0x9000;
                memory.Map(1, 0x1000, page, _ => { });
            }
            Assert.False(old.IsCurrent);
            Assert.True(other.IsCurrent);
        }
        finally { NativeMemory.Free(bytes); }
    }

    [Fact]
    public void TrimmingIdleCodePreservesActiveLeases()
    {
        var frontend = new Frontend();
        using var service = new J.CompilationService(1);
        using var engine = service.CreateEngine(frontend, Native.Platform.Current,
            new(true, true, true), new(1, 1, 2, 1, 12), []);
        var bindings = Field<J.BindingRegistry>(engine, "_bindings");
        var cache = Field<Native.SharedCodeCache<J.CodeIdentity>>(engine, "_code");
        var binding = Install(engine, frontend, 0);
        J.CodeIdentity identity = binding.Identity;
        Assert.True(cache.TryAcquire(identity, out var active));
        using (active!)
        {
            nint address = active!.Address;
            bindings.Retire(binding);
            cache.TrimIdle();
            Assert.Equal(address, active.Address);
        }
        Assert.True(cache.TryAcquire(identity, out var retained));
        retained!.Dispose();
        cache.TrimIdle();
        Assert.False(cache.TryAcquire(identity, out _));
    }

    [Fact]
    public void FullRegistryReplacesOldBindingAndDetachesItsIncomingLinks()
    {
        var frontend = new Frontend();
        using var service = new J.CompilationService(1);
        using var engine = service.CreateEngine(frontend, Native.Platform.Current,
            new(true, true, true), new(1, 1, 2, 1, 12), []);
        var bindings = Field<J.BindingRegistry>(engine, "_bindings");
        var first = Install(engine, frontend, 0);
        var second = Install(engine, frontend, 1);
        bindings.LinkMiss(second.Links, 0, first);
        Assert.NotEqual(0, Marshal.ReadIntPtr(second.Links, J.LinkOffsets.Entry));
        Install(engine, frontend, 2);
        Assert.True(first.IsRetired);
        Assert.Equal(0, Marshal.ReadIntPtr(second.Links, J.LinkOffsets.Entry));
        Assert.False(bindings.TryGet(new(0, 0, 0), out _));
        Assert.True(bindings.TryGet(new(1, 0, 0), out _));
        Assert.True(bindings.TryGet(new(2, 0, 0), out _));
        Assert.Equal(2, bindings.Count);
        // Re-linking proves the source is still valid after target retirement.
        bindings.LinkMiss(second.Links, 0, second);
        Assert.Equal(3, bindings.Installations);
        Assert.Equal(1, bindings.Retirements);
    }

    [Fact]
    public void UnsupportedKeysKeepHeatAndReplacementQueueBounded()
    {
        var frontend = new Frontend();
        using var service = new J.CompilationService(1);
        using var engine = service.CreateEngine(frontend, Native.Platform.Current,
            new(true, true, true), new(1, 1, 4, 1, 12), []);
        Assert.Equal(100UL, engine.Run(100).Cycles);
        Assert.Equal(4, Field<Dictionary<J.Key, uint>>(engine, "_heat").Count);
        Assert.Equal(4, Field<Queue<J.Key>>(engine, "_heatOrder").Count);
        engine.InvalidateCode();
        Assert.Empty(Field<Dictionary<J.Key, uint>>(engine, "_heat"));
        Assert.Empty(Field<Queue<J.Key>>(engine, "_heatOrder"));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    public void NonWritingHelperPreservesKnownStateLoads(int effectBits)
    {
        var effects = (J.HelperStateEffects)effectBits;
        var builder = new J.Builder(new(0, 0, 0), sizeof(uint), false);
        builder.Checkpoint(0, 0);
        var first = builder.LoadState(0, J.IrType.I32);
        builder.Call(0, null, [], stateEffects: effects);
        var second = builder.LoadState(0, J.IrType.I32);
        var next = new J.Destination(builder.Unary(J.IrOp.ZeroExtend, second, J.IrType.I64),
            builder.Constant(0UL), builder.Constant(0UL));
        var block = builder.Finish(new(J.Value.None, next, next, 1, J.Exit.Dispatch), [], []);
        var forwarded = J.ForwardState(block);
        Assert.Contains(forwarded.Instructions, node => node.Op == J.IrOp.Copy && node.A == first);
    }

    [Fact]
    public void ReadOnlyHelperKeepsTheStoreItObserves()
    {
        var builder = new J.Builder(new(0, 0, 0), sizeof(uint), false);
        builder.Checkpoint(0, 0);
        builder.StoreState(0, builder.Constant(1u));
        builder.Call(0, null, [], stateEffects: J.HelperStateEffects.Read);
        builder.StoreState(0, builder.Constant(2u));
        var next = new J.Destination(builder.Constant(0UL), builder.Constant(0UL), builder.Constant(0UL));
        var block = builder.Finish(new(J.Value.None, next, next, 1, J.Exit.Dispatch), [], []);
        Assert.Equal(2, J.ForwardState(block).Instructions.Count(node => node.Op == J.IrOp.StoreState));
    }

    [Fact]
    public void RunLeaseKeepsItsFrameWhenPublishedCodeNeedsLargerBuffers()
    {
        using var memory = new J.FrameMemory();
        using var lease = memory.Acquire(16, 1);
        var frame = lease.Pointer;
        lease.EnsureCapacity(1024, 8);
        Assert.True(frame == lease.Pointer);
        Assert.True(frame->HomeBytes >= 1024);
        Assert.True(frame->ArgumentCapacity >= 8);
        frame->Arguments[7].Low = 123;
        Assert.Equal(123UL, lease.Pointer->Arguments[7].Low);
        Assert.Throws<InvalidOperationException>(() => { using var busy = memory.Acquire(0, 0); });
    }

    [Fact]
    public void CapacityProbeAccountsForContiguousSpaceAndCoalescedReleases()
    {
        var allocator = new Native.RegionAllocator(64);
        int first = allocator.Allocate(16);
        int middle = allocator.Allocate(32);
        allocator.Allocate(16);
        Assert.False(allocator.CanAllocate(1));
        allocator.Free(first, 16);
        Assert.False(allocator.CanAllocate(32));
        allocator.Free(middle, 32);
        Assert.True(allocator.CanAllocate(48));
        Assert.False(allocator.CanAllocate(49));
    }

    [Fact]
    public void ClosingCompletedQueueDoesNotRethrowRetryableArenaPressure()
    {
        object instance = new();
        var index = new J.DependencyIndex(instance, Environment.CurrentManagedThreadId, 12, (_, _) => { });
        using var slots = new SemaphoreSlim(1);
        var cache = new Native.SharedCodeCache<J.CodeIdentity>(_ => throw new Native.CodePool.CapacityException(32));
        using var queue = new J.CompilationQueue(Environment.CurrentManagedThreadId, 1, cache, slots);
        var builder = new J.Builder(new(0, 0, 0), sizeof(uint), false);
        builder.Checkpoint(0, 0);
        var next = new J.Destination(builder.Constant(0UL), builder.Constant(0UL), builder.Constant(0UL));
        var block = builder.Finish(new(J.Value.None, next, next, 1, J.Exit.Dispatch), [], []);
        var identity = new J.CodeIdentity(new Frontend().Contract, Native.Platform.Current, new(true, true, true), [], block);
        var ticket = index.Capture([]);
        bool transferred = false;
        try
        {
            transferred = queue.Request(identity, ticket, 1);
            Assert.True(transferred);
            var work = Assert.Single(Field<Dictionary<J.Key, J.CompilationWork>>(queue, "_pending")).Value;
            Assert.True(SpinWait.SpinUntil(() => work.Completion.IsCompleted, TimeSpan.FromSeconds(10)));
            Assert.IsType<Native.CodePool.CapacityException>(work.Error);
            queue.Dispose();
        }
        finally
        {
            if (!transferred) ticket.Dispose();
        }
    }

    [Fact]
    public void FullExecutableArenaReclaimsBindingsAndContinuesWithoutLosingKeys()
    {
        Native.CodePool.Configure(64 * 1024);
        try
        {
            var frontend = new Frontend { CapturesCode = true };
            using var service = new J.CompilationService(1);
            using var engine = service.CreateEngine(frontend, Native.Platform.Current,
                new(true, true, true), new(1, 1, 1024, 1, 12), []);
            int pressureEvents = 0;
            var observe = engine.GetType().GetMethod("ObserveForCompilation", BindingFlags.NonPublic | BindingFlags.Instance)!;
            var queue = Field<J.CompilationQueue>(engine, "_compilations");
            for (int pc = 0; pc < 512; pc++)
            {
                observe.Invoke(engine, [frontend.GetKey()]);
                foreach (var work in Field<Dictionary<J.Key, J.CompilationWork>>(queue, "_pending").Values)
                {
                    Assert.True(SpinWait.SpinUntil(() => work.Completion.IsCompleted, TimeSpan.FromSeconds(10)));
                    if (work.Error is Native.CodePool.CapacityException) pressureEvents++;
                }
                Assert.Equal(1UL, engine.Run(1).Cycles);
                Assert.Equal((ulong)pc + 1, frontend.GetKey().Pc);
            }
            Assert.True(pressureEvents > 0);
            Assert.True(engine.GetDiagnostics().Retirements > 0);
            Assert.True(engine.GetDiagnostics().Entries > 0);
        }
        finally
        {
            Native.CodePool.Configure(Native.MappingConstants.DefaultArenaBytes);
        }
    }

    [Fact]
    public void ParameterizedKernelSharesCodeButKeepsEachBindingsActualPc()
    {
        var frontend = new Frontend();
        using var service = new J.CompilationService(1);
        var options = new J.CodeOptions(true, true, true, GuestFloatingEnvironment: false, ParameterizedPc: true);
        using var engine = service.CreateEngine(frontend, Native.Platform.Current,
            options, new(1, 1, 4, 1, 12), []);
        J.CodeIdentity Identity(ulong pc)
        {
            var builder = new J.Builder(new(pc, 0, 0), sizeof(uint), false);
            builder.Checkpoint(pc, 0);
            var value = builder.Binary(J.IrOp.Add, builder.LoadState(0, J.IrType.I32), builder.Constant(1u), J.IrType.I32);
            builder.StoreState(0, value);
            var next = new J.Destination(builder.Unary(J.IrOp.ZeroExtend, value, J.IrType.I64),
                builder.Constant(0UL), builder.Constant(0UL));
            var block = builder.Finish(new(J.Value.None, next, next, 1, J.Exit.Dispatch), [], []);
            return new(frontend.Contract, Native.Platform.Current, options, [], block);
        }
        var first = Identity(0);
        var second = Identity(100);
        Assert.Equal(first, second);
        Assert.NotEqual(first.Key, second.Key);
        var cache = Field<Native.SharedCodeCache<J.CodeIdentity>>(engine, "_code");
        var bindings = Field<J.BindingRegistry>(engine, "_bindings");
        var firstCode = cache.Acquire(first);
        nint firstAddress = firstCode.Address;
        Assert.True(bindings.Install(1, first, firstCode, out var firstBinding));
        var secondCode = cache.Acquire(second);
        nint secondAddress = secondCode.Address;
        Assert.True(bindings.Install(1, second, secondCode, out var secondBinding));
        Assert.Same(firstBinding!.Identity, secondBinding!.Identity);
        Assert.NotEqual(firstBinding.Key, secondBinding.Key);
        Assert.Equal(firstAddress, secondAddress);
        Assert.Equal(1UL, engine.Run(1).Cycles);
        Assert.Equal(1UL, frontend.GetKey().Pc);
        frontend.CommitKey(new(100, 0, 0));
        Assert.Equal(1UL, engine.Run(1).Cycles);
        Assert.Equal(101UL, frontend.GetKey().Pc);
        Assert.Equal(2, engine.GetDiagnostics().Entries);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 2)]
    [InlineData(2, 0)]
    public void ValuesCrossingCallsPreferRegistersPreservedByTheSelectedAbi(int targetIndex, int requiredSaves)
    {
        Native.Target target = targetIndex switch
        {
            0 => new(Native.Architecture.X64, Native.CallingConvention.WindowsX64, Native.HostFeatures.Sse2),
            1 => new(Native.Architecture.X64, Native.CallingConvention.LinuxX64SystemV, Native.HostFeatures.Sse2),
            _ => new(Native.Architecture.Arm64, Native.CallingConvention.WindowsArm64, Native.HostFeatures.Neon)
        };
        var builder = new J.Builder(new(0, 0, 0), 5 * sizeof(uint), false);
        builder.Checkpoint(0, 0);
        var values = Enumerable.Range(0, 5).Select(index => builder.LoadState(index * sizeof(uint), J.IrType.I32)).ToArray();
        builder.Call(0, null, []);
        var sum = values[0];
        for (int index = 1; index < values.Length; index++)
            sum = builder.Binary(J.IrOp.Add, sum, values[index], J.IrType.I32);
        var next = new J.Destination(builder.Unary(J.IrOp.ZeroExtend, sum, J.IrType.I64),
            builder.Constant(0UL), builder.Constant(0UL));
        var block = builder.Finish(new(J.Value.None, next, next, 1, J.Exit.Dispatch), [], []);
        var plan = new J.RegisterAllocator(block, target).Build();
        int call = Array.FindIndex(block.Instructions, node => node.Op == J.IrOp.Call);
        Assert.Equal(5, plan.Instructions[call].AcrossCall.Length);
        Assert.Equal(requiredSaves, plan.Instructions[call].AcrossCall.Count(value => J.SaveAcrossCallback(target.Abi, value)));
    }

    [Fact]
    public void StateSynchronizationStaysDirtyUntilAnUnconditionalWritableHelper()
    {
        var builder = new J.Builder(new(0, 0, 0), sizeof(uint), false);
        builder.Checkpoint(0, 0);
        builder.Call(0, null, []);
        builder.Call(0, null, []);
        builder.StoreState(0, builder.Constant(1u));
        builder.Call(0, null, [], stateEffects: J.HelperStateEffects.Read);
        builder.Call(0, null, []);
        builder.Call(0, null, []);
        var next = new J.Destination(builder.Constant(0UL), builder.Constant(0UL), builder.Constant(0UL));
        var block = builder.Finish(new(J.Value.None, next, next, 1, J.Exit.Dispatch), [], []);
        var dirty = J.HelperStateSynchronization.Analyze(block);
        Assert.Equal(new[] { true, false, true, true, false },
            block.Instructions.Select((node, index) => (node, index)).Where(item => item.node.Op == J.IrOp.Call)
                .Select(item => dirty[item.index]));
    }

    [Fact]
    public void NativeCallbacksReceiveTheCompiledStateSynchronizationMarkers()
    {
        var frontend = new Frontend();
        using var service = new J.CompilationService(1);
        var options = new J.CodeOptions(true, true, true, TrackHelperStateWrites: true);
        using var engine = service.CreateEngine(frontend, Native.Platform.Current,
            options, new(1, 1, 4, 1, 12), []);
        var builder = new J.Builder(new(0, 0, 0), sizeof(uint), false);
        builder.Checkpoint(0, 0);
        builder.Call(0, null, []);
        builder.Call(0, null, []);
        var next = new J.Destination(builder.Constant(1UL), builder.Constant(0UL), builder.Constant(0UL));
        var block = builder.Finish(new(J.Value.None, next, next, 1, J.Exit.Dispatch), [], []);
        var identity = new J.CodeIdentity(frontend.Contract, Native.Platform.Current, options, [], block);
        var code = Field<Native.SharedCodeCache<J.CodeIdentity>>(engine, "_code");
        Assert.True(Field<J.BindingRegistry>(engine, "_bindings").Install(1, identity, code.Acquire(identity), out _));
        Assert.Equal(1UL, engine.Run(1).Cycles);
        Assert.Equal(new[] { true, false }, frontend.HelperStateChanges);
        Assert.Equal(1, engine.GetDiagnostics().Entries);
    }

    private static J.BlockBinding Install(J.ExecutionEngine engine, Frontend frontend, ulong pc)
    {
        var key = new J.Key(pc, 0, 0);
        var builder = new J.Builder(key, sizeof(uint), false);
        builder.Checkpoint(pc, 0);
        var next = new J.Destination(builder.Constant(pc + 1), builder.Constant(0UL), builder.Constant(0UL));
        var block = builder.Finish(new(J.Value.None, next, next, 1, J.Exit.Dispatch), [], []);
        var identity = new J.CodeIdentity(frontend.Contract, Native.Platform.Current,
            Field<J.CodeOptions>(engine, "_options"), [], block);
        var code = Field<Native.SharedCodeCache<J.CodeIdentity>>(engine, "_code");
        var bindings = Field<J.BindingRegistry>(engine, "_bindings");
        Assert.True(bindings.Install(1, identity, code.Acquire(identity), out var binding));
        return binding!;
    }

    private static T Field<T>(object instance, string name)
        => (T)instance.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(instance)!;

    private sealed class Frontend : J.IFrontend
    {
        private readonly uint[] _state = GC.AllocateArray<uint>(1, pinned: true);
        internal bool CapturesCode { get; init; }
        public J.FrontendContract Contract => new(new Guid("ac8c0ea6-97a3-4f20-a2ce-d1d17c37c345"), 1, 1, 1);
        public nint StatePointer => (nint)Unsafe.AsPointer(ref MemoryMarshal.GetArrayDataReference(_state));
        public int StateBytes => sizeof(uint);
        private static readonly J.HelperSignature[] Signatures = [new(null, [])];
        public IReadOnlyList<J.HelperSignature> Helpers => Signatures;
        internal List<bool> HelperStateChanges { get; } = [];
        public void PrepareHelper(int helper, J.Key instruction, bool stateDirty)
            => HelperStateChanges.Add(stateDirty);
        public J.Key GetKey() => new(_state[0], 0, 0);
        public void CommitKey(J.Key key) => _state[0] = checked((uint)key.Pc);
        public void SetInstructionPoint(J.Key key) { }
        public J.CaptureResult Capture(J.Key key)
        {
            if (!CapturesCode) return new(J.CaptureStatus.Unsupported, null);
            var builder = new J.Builder(key, sizeof(uint), false);
            builder.Checkpoint(key.Pc, 0);
            var next = new J.Destination(builder.Constant(key.Pc + 1), builder.Constant(0UL), builder.Constant(0UL));
            return new(J.CaptureStatus.Ready,
                builder.Finish(new(J.Value.None, next, next, 1, J.Exit.Dispatch), [], []));
        }
        public J.StepResult InterpretInstruction() { _state[0]++; return new(1, J.Exit.Dispatch, false); }
        public J.StepResult HandleFault() => throw new InvalidOperationException();
        public J.StepResult HandleInterrupts() => new(0, J.Exit.Dispatch, false);
        public ulong CyclesUntilEvent => ulong.MaxValue;
        public void AdvanceCycles(ulong cycles) { }
        public J.FloatingEnvironment GetFloatingEnvironment(Native.Target target) => J.FloatingEnvironment.Default;
        public void SetFloatingEnvironment(Native.Target target, J.FloatingEnvironment environment) { }
        public J.CallbackEffect InvokeHelper(int helper, ReadOnlySpan<J.Slot> arguments, out J.Slot result)
            { result = default; return new(J.CallbackResult.Completed); }
        public J.CallbackEffect ReadMemorySlow(J.Access access, ulong address, Span<byte> bytes) => throw new InvalidOperationException();
        public J.CallbackEffect WriteMemorySlow(J.Access access, ulong address, ReadOnlySpan<byte> bytes) => throw new InvalidOperationException();
        public void AttachMemory(J.MemoryContext context) { }
        public void DetachMemory(J.MemoryContext context) { }
    }
}
