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
    [Fact]
    public void CapacityTrimKeepsIdleEntriesWhenThePoolAlreadyHasSpace()
        => WithCodeArena(4, () =>
        {
            using var cache = new Native.SharedCodeCache<int>(CapacityImage, 8, 8L * Environment.SystemPageSize);
            int requested;
            using (var first = cache.Acquire(0)) requested = Reserved(first);
            using (cache.Acquire(1)) { }
            Assert.True(Native.CodePool.HasCapacity(requested));
            cache.TrimIdleForCapacity(requested);
            Assert.True(CacheContains(cache, 0));
            Assert.True(CacheContains(cache, 1));
        });

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void CapacityTrimReleasesOnlyTheOldestEntriesNeeded(int requiredSlots)
        => WithCodeArena(4, () =>
        {
            using var cache = new Native.SharedCodeCache<int>(CapacityImage, 8, 8L * Environment.SystemPageSize);
            int reserved;
            using (var first = cache.Acquire(0)) reserved = Reserved(first);
            using (cache.Acquire(1)) { }
            using var activeSecond = cache.Acquire(2);
            using var activeThird = cache.Acquire(3);
            nint activeAddress = activeThird.Address;
            int requested = checked(requiredSlots * reserved);
            Assert.False(Native.CodePool.HasCapacity(requested));
            cache.TrimIdleForCapacity(requested);
            Assert.True(Native.CodePool.HasCapacity(requested));
            Assert.False(CacheContains(cache, 0));
            Assert.Equal(requiredSlots == 1, CacheContains(cache, 1));
            Assert.Equal(activeAddress, activeThird.Address);
            Assert.True(CacheContains(cache, 2));
            Assert.True(CacheContains(cache, 3));
        });

    [Fact]
    public void CapacityTrimDoesNotMistakeFragmentedFreeBytesForAContiguousRegion()
        => WithCodeArena(4, () =>
        {
            using var cache = new Native.SharedCodeCache<int>(CapacityImage, 8, 8L * Environment.SystemPageSize);
            int reserved;
            using (var first = cache.Acquire(0)) reserved = Reserved(first);
            using var middle = cache.Acquire(1);
            using (cache.Acquire(2)) { }
            using var last = cache.Acquire(3);
            nint lastAddress = last.Address;
            int requested = checked(2 * reserved);
            cache.TrimIdleForCapacity(requested);
            Assert.False(Native.CodePool.HasCapacity(requested));
            Assert.False(CacheContains(cache, 0));
            Assert.False(CacheContains(cache, 2));
            Assert.Equal(lastAddress, last.Address);
            middle.Dispose();
            cache.TrimIdleForCapacity(requested);
            Assert.True(Native.CodePool.HasCapacity(requested));
            Assert.False(CacheContains(cache, 1));
            Assert.Equal(lastAddress, last.Address);
        });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CapacityReclaimPreservesTheLegacyCallbackAndPrefersTheCapacityCallback(bool useCapacityCallback)
        => WithCodeArena(1, () =>
        {
            int bytes = Environment.SystemPageSize;
            using var occupied = Native.CodePool.Allocate(bytes);
            object instance = new();
            var index = new J.DependencyIndex(instance, Environment.CurrentManagedThreadId, 12, (_, _) => { });
            int legacy = 0, targeted = 0;
            using var bindings = new J.BindingRegistry(instance, 1, index, () => { },
                () => { legacy++; occupied.Dispose(); },
                useCapacityCallback ? request => { Assert.Equal(bytes, request); targeted++; occupied.Dispose(); } : null);
            bindings.BeginNative();
            try { Assert.False(bindings.ReclaimCapacity(bytes)); }
            finally { bindings.EndNative(); }
            Assert.Equal(0, legacy + targeted);
            Assert.True(bindings.ReclaimCapacity(bytes));
            Assert.Equal(useCapacityCallback ? 0 : 1, legacy);
            Assert.Equal(useCapacityCallback ? 1 : 0, targeted);
        });

    [Fact]
    public void CapacityTrimKeepsCodeHeldByAnotherEngineExecutable()
        => WithCodeArena(8, () =>
        {
            var firstFrontend = new Frontend();
            var secondFrontend = new Frontend();
            using var service = new J.CompilationService(1);
            using var first = service.CreateEngine(firstFrontend, Native.Platform.Current,
                new(true, true, true), new(1, 1, 4, 1, 12), []);
            using var second = service.CreateEngine(secondFrontend, Native.Platform.Current,
                new(true, true, true), new(1, 1, 4, 1, 12), []);
            var firstBinding = Install(first, firstFrontend, 0);
            var secondBinding = Install(second, secondFrontend, 0);
            var cache = Field<Native.SharedCodeCache<J.CodeIdentity>>(first, "_code");
            Assert.Same(cache, Field<Native.SharedCodeCache<J.CodeIdentity>>(second, "_code"));
            Field<J.BindingRegistry>(first, "_bindings").Retire(firstBinding);
            cache.TrimIdleForCapacity(8 * Environment.SystemPageSize);
            Assert.False(secondBinding.IsRetired);
            Assert.Equal(1UL, second.Run(1).Cycles);
            Assert.Equal(1UL, secondFrontend.GetKey().Pc);
        });

    [Fact]
    public void CapacityTrimRetainsPagesUntilFailedWindowsUnwindRemovalCanBeRetried()
    {
        if (!OperatingSystem.IsWindows() || Native.Platform.Architecture != Native.Architecture.X64) return;
        WithCodeArena(4, () =>
        {
            using var cache = new Native.SharedCodeCache<int>(CapacityImage, 8, 8L * Environment.SystemPageSize);
            using var anchor = cache.Acquire(0);
            using var failed = cache.Acquire(1);
            using var other = cache.Acquire(2);
            using var last = cache.Acquire(3);
            var owner = Field<Native.CodeOwner>(Field<object>(failed, "_entry"), "Code");
            var allocation = Field<Native.CodePool.Allocation>(owner, "_allocation");
            nint table = Field<nint>(owner, "_windowsTable");
            nint address = failed.Address;
            int requested = Reserved(failed);
            int pending = Native.PendingReleases.Count;
            bool removed = false;
            try
            {
                Assert.True(RetroMediaLab.Chips.Common.Dynarec.Windows.Unwind.Unregister(table));
                removed = true;
                failed.Dispose();
                cache.TrimIdleForCapacity(requested);
                Assert.Equal(pending + 1, Native.PendingReleases.Count);
                Assert.False(Field<bool>(allocation, "_disposed"));
                Assert.False(Native.CodePool.HasCapacity(requested));
                RetroMediaLab.Chips.Common.Dynarec.Windows.Unwind.Register(table, address);
                removed = false;
                Assert.Equal(1, Native.PendingReleases.Drain());
                Assert.True(Field<bool>(allocation, "_disposed"));
                Assert.True(Native.CodePool.HasCapacity(requested));
            }
            finally
            {
                if (removed) RetroMediaLab.Chips.Common.Dynarec.Windows.Unwind.Register(table, address);
                Native.PendingReleases.Drain();
            }
        });
    }

    private static void WithCodeArena(int pages, Action action)
    {
        int previous = (int)typeof(Native.CodePool).GetField("_capacity", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        Native.CodePool.Configure(checked(pages * Environment.SystemPageSize));
        try { action(); }
        finally { Native.PendingReleases.Drain(); Native.CodePool.Configure(previous); }
    }

    private static bool CacheContains(Native.SharedCodeCache<int> cache, int key)
    {
        bool found = cache.TryAcquire(key, out var lease);
        try { return found; }
        finally { lease?.Dispose(); }
    }

    private static int Reserved(Native.SharedCodeCache<int>.Lease lease)
        => Field<int>(Field<Native.CodePool.Allocation>(
            Field<Native.CodeOwner>(Field<object>(lease, "_entry"), "Code"), "_allocation"), "_reserved");

    internal static Native.MachineImage CapacityImage(int key)
    {
        var target = Native.Platform.Current;
        var builder = new J.Builder(new((ulong)key, 0, 0), sizeof(uint), false);
        builder.Checkpoint((ulong)key, 0);
        var next = new J.Destination(builder.Constant((ulong)key + 1), builder.Constant(0UL), builder.Constant(0UL));
        var block = builder.Finish(new(J.Value.None, next, next, 1, J.Exit.Dispatch), [], []);
        var identity = new J.CodeIdentity(new Frontend().Contract, target, new(true, true, true), [], block);
        var image = target.Architecture switch
        {
            Native.Architecture.X64 => new J.X64BlockCompiler(identity).Compile(),
            Native.Architecture.X86 => new J.X86BlockCompiler(identity).Compile(),
            Native.Architecture.Arm64 => new J.Arm64BlockCompiler(identity).Compile(),
            _ => throw new PlatformNotSupportedException()
        };
        byte[] bytes = new byte[Environment.SystemPageSize - 256];
        Assert.InRange(image.Bytes.Length, 1, bytes.Length);
        image.Bytes.CopyTo(bytes);
        return new(target, bytes, 0, image.Fixups, image.Unwind with { CodeBytes = bytes.Length });
    }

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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AtomicFrameAcquirePreservesPointerAndDeferredClosing(bool closeWhileLeased)
    {
        using var memory = new J.FrameMemory();
        var lease = memory.Acquire(16, 1, out var frame);
        try
        {
            Assert.True(frame == lease.Pointer);
            frame->Homes[0].Low = 17;
            Assert.Equal(17UL, lease.Pointer->Homes[0].Low);
            lease.EnsureCapacity(1024, 8);
            Assert.True(frame == lease.Pointer);
            Assert.True(frame->HomeBytes >= 1024);
            Assert.True(frame->ArgumentCapacity >= 8);
            frame->Arguments[7].Low = 123;
            Assert.Equal(123UL, lease.Pointer->Arguments[7].Low);
            Assert.Throws<InvalidOperationException>(() => { using var busy = memory.Acquire(0, 0, out _); });
            if (closeWhileLeased)
            {
                memory.Dispose();
                Assert.False(memory.IsInvalid);
                Assert.True(frame == lease.Pointer);
                Assert.Equal(123UL, frame->Arguments[7].Low);
            }
        }
        finally { lease.Dispose(); }
        if (closeWhileLeased)
        {
            Assert.True(memory.IsInvalid);
            Assert.Throws<ObjectDisposedException>(() => { using var closed = memory.Acquire(0, 0, out _); });
        }
        else
        {
            using var next = memory.Acquire(0, 0, out var nextFrame);
            Assert.True(nextFrame == next.Pointer);
        }
    }

    [Fact]
    public void AtomicFrameAcquireRejectsInvalidSizesWithoutTakingTheLease()
    {
        using var memory = new J.FrameMemory();
        Assert.Throws<ArgumentOutOfRangeException>(() => { using var invalid = memory.Acquire(-1, 0, out _); });
        Assert.Throws<ArgumentOutOfRangeException>(() => { using var invalid = memory.Acquire(0, -1, out _); });
        using var valid = memory.Acquire(0, 0, out var frame);
        Assert.True(frame == valid.Pointer);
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

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void PumpLeavesAnUnfinishedHeadQueuedAndPreservesCompletedOutcomes(int outcome)
    {
        object instance = new();
        var index = new J.DependencyIndex(instance, Environment.CurrentManagedThreadId, 12, (_, _) => { });
        using var slots = new SemaphoreSlim(1);
        using var cache = new Native.SharedCodeCache<J.CodeIdentity>(_ => throw new InvalidOperationException());
        using var queue = new J.CompilationQueue(Environment.CurrentManagedThreadId, 2, cache, slots);
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var first = QueuedWork(0, index);
        using var second = QueuedWork(1, index);
        first.Completion = completion.Task;
        var pending = Field<Dictionary<J.Key, J.CompilationWork>>(queue, "_pending");
        var ready = Field<System.Collections.Concurrent.ConcurrentQueue<J.CompilationWork>>(queue, "_ready");
        pending.Add(first.Identity.Key, first);
        pending.Add(second.Identity.Key, second);
        ready.Enqueue(first);
        ready.Enqueue(second);
        var installed = new List<ulong>();
        void Install(J.CompilationWork work)
        {
            Assert.Equal(7UL, work.Generation);
            Assert.True(work.Ticket.IsCurrent);
            installed.Add(work.Identity.Key.Pc);
        }
        // A regression must fail rather than leave the test runner blocked forever.
        var watchdog = new Timer(_ => completion.TrySetResult(), null,
            TimeSpan.FromSeconds(5), Timeout.InfiniteTimeSpan);
        try
        {
            Assert.False(queue.CanAccept);
            queue.Pump(Install);
            Assert.False(completion.Task.IsCompleted);
            Assert.Empty(installed);
            Assert.Equal(2, pending.Count);
            Assert.True(ready.TryPeek(out var head));
            Assert.Same(first, head);
            Assert.True(first.Ticket.IsCurrent);
            Assert.True(second.Ticket.IsCurrent);
            if (outcome == 1)
            {
                completion.SetException(new InvalidOperationException());
                Assert.Throws<InvalidOperationException>(() => queue.Pump(Install));
            }
            else if (outcome == 2)
            {
                completion.SetCanceled();
                Assert.Throws<TaskCanceledException>(() => queue.Pump(Install));
            }
            else
            {
                completion.SetResult();
                queue.Pump(Install);
            }
            queue.Pump(Install);
            Assert.Equal(outcome == 0 ? new ulong[] { 0, 1 } : new ulong[] { 1 }, installed);
            Assert.Empty(pending);
            Assert.True(ready.IsEmpty);
            Assert.False(first.Ticket.IsCurrent);
            Assert.False(second.Ticket.IsCurrent);
            Assert.True(queue.CanAccept);
            queue.Pump(Install);
            Assert.Equal(outcome == 0 ? 2 : 1, installed.Count);
        }
        finally
        {
            completion.TrySetResult();
            using var callbacksEnded = new ManualResetEvent(false);
            watchdog.Dispose(callbacksEnded);
            callbacksEnded.WaitOne();
        }
    }

    private static J.CompilationWork QueuedWork(ulong pc, J.DependencyIndex index)
    {
        var builder = new J.Builder(new(pc, 0, 0), sizeof(uint), false);
        builder.Checkpoint(pc, 0);
        var next = new J.Destination(builder.Constant(pc + 1), builder.Constant(0UL), builder.Constant(0UL));
        var block = builder.Finish(new(J.Value.None, next, next, 1, J.Exit.Dispatch), [], []);
        var identity = new J.CodeIdentity(new Frontend().Contract, Native.Platform.Current,
            new(true, true, true), [], block);
        return new(identity, index.Capture([]), 7);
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
