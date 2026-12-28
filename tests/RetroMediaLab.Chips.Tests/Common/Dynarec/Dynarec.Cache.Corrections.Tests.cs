using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Common.Dynarec;
using NativeEngine = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Location = RetroMediaLab.Chips.Common.Dynarec.Dynarec.TranslationLocation;

namespace RetroMediaLab.Chips.Tests.Common.Dynarec;

public sealed unsafe class DynarecCacheCorrectionsTests
{
    private sealed class State : SafeHandle
    {
        internal State() : base(0, true) => SetHandle((nint)NativeMemory.AllocZeroed(16));
        public override bool IsInvalid => handle == 0;

        protected override bool ReleaseHandle()
        {
            NativeMemory.Free((void*)handle);
            return true;
        }
    }

    private sealed class Frontend(bool revoke = false) : NativeEngine.IRegionFrontend
    {
        public NativeEngine.ExecutionTimingModel TimingModel => NativeEngine.ExecutionTimingModel.GuestCounter;
        public NativeEngine.TranslationIdentity Identity => new(new Guid("a61baa27-c9a8-4578-861a-46d60f42134f"), 1, 1, 1);
        public int StateBytes => 16;
        public bool IsCurrent(NativeEngine.CodeDependency dependency) => true;

        public NativeEngine.IrRegion Translate(Location location, NativeEngine.GuestMemory memory)
        {
            var builder = new NativeEngine.RegionBuilder(Identity, location, StateBytes, [new(0, 0, NativeEngine.DataType.I32)]);
            builder.AddDependency(new(1, location.Pc, 4, 0));
            int entry = builder.CreateBlock();
            builder.SelectBlock(entry);
            if (revoke)
            {
                int before = builder.AddExit(location, [], false);
                builder.Call(0, [], null, before, out int site);
                builder.SetCallSuccessExit(site, builder.AddExit(location, [], true));
            }
            builder.Exit(NativeEngine.ExitReason.Stop, builder.AddExit(location, [], true));
            var secondary = Secondary(location);
            int next = builder.CreateBlock();
            builder.AddEntry(secondary, next);
            builder.SelectBlock(next);
            builder.Exit(NativeEngine.ExitReason.Stop, builder.AddExit(secondary, [], true));
            return builder.Finish(entry);
        }
    }

    private sealed class ServiceExitFrontend : NativeEngine.IRegionFrontend
    {
        public NativeEngine.ExecutionTimingModel TimingModel => NativeEngine.ExecutionTimingModel.GuestCounter;
        public NativeEngine.TranslationIdentity Identity => new(new Guid("40e6b353-62f6-4d4a-8a50-f1f9bac79445"), 1, 1, 1);
        public int StateBytes => 16;
        public bool IsCurrent(NativeEngine.CodeDependency dependency) => true;

        public NativeEngine.IrRegion Translate(Location location, NativeEngine.GuestMemory memory)
        {
            var builder = new NativeEngine.RegionBuilder(Identity, location, StateBytes,
                [new(0, 4, NativeEngine.DataType.I32)]);
            builder.AddDependency(new(1, location.Pc, 4, 0));
            int entry = builder.CreateBlock();
            builder.SelectBlock(entry);
            var prior = builder.Constant(NativeEngine.DataType.I32, 11);
            int fault = builder.AddExit(location, [new(0, prior)], false);
            var value = builder.Call(0, [], NativeEngine.DataType.I32, fault, out int site);
            var next = Secondary(location);
            builder.SetCallSuccessExit(site, builder.AddExit(next, [new(0, value)], true));
            var final = builder.Constant(NativeEngine.DataType.I32, 33);
            builder.Exit(NativeEngine.ExitReason.Stop, builder.AddExit(Secondary(next), [new(0, final)], true));
            return builder.Finish(entry);
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvCdecl)])]
    private static uint RequestExit(NativeEngine.NativeContext* context)
    {
        int request = *(int*)context->State;
        if ((request & 1) != 0)
            Interlocked.Or(ref context->PendingFlags, (int)NativeEngine.Pending.Stop);
        if ((request & 2) != 0)
            context->Reason = NativeEngine.ExitReason.Interrupt;
        if ((request & 4) != 0)
            NativeEngine.ReportFault(context, new InvalidOperationException());
        return 22;
    }

    [Theory]
    [InlineData(0, 4, 33)]
    [InlineData(1, 2, 22)]
    [InlineData(2, 2, 22)]
    [InlineData(3, 2, 22)]
    [InlineData(4, 0, 11)]
    [InlineData(7, 0, 11)]
    public void ServiceExitPreservesFaultAndSuccessSnapshots(int request, int pc, int marker)
    {
        using var state = new State();
        using var execution = new NativeEngine.ExecutionStorage();
        using var memory = new NativeEngine.GuestMemory(execution, [new(1, 32, 12)]);
        var effects = new NativeEngine.ServiceEffects(NativeEngine.FieldSet.Empty, NativeEngine.FieldSet.Empty,
            NativeEngine.MemoryEffects.Observable, NativeEngine.TimingEffects.None, true, false);
        using var services = new NativeEngine.ServiceSet([new(0,
            (nint)(delegate* unmanaged[Cdecl]<NativeEngine.NativeContext*, uint>)&RequestExit,
            NativeEngine.DataType.I32, [], effects, true)]);
        using var runtime = new NativeEngine.NativeRuntime(execution, memory, services, new ServiceExitFrontend(),
            NativeEngine.CreateBackend(), new(32, 1), 4 * 1024 * 1024, false, false);
        int* data = (int*)state.DangerousGetHandle();
        data[0] = request;
        NativeEngine.NativeExecutionResult Run() => runtime.Run(state, 16, null, default, NativeEngine.FloatingEnvironment.Default);
        if ((request & 4) != 0)
        {
            var fault = Assert.ThrowsAny<Exception>(() => Run());
            Assert.IsType<InvalidOperationException>(fault.InnerException);
        }
        else
        {
            var result = Run();
            Assert.Equal((ulong)pc, result.Location.Pc);
            Assert.Equal((request & 1) != 0 ? NativeEngine.Pending.Stop : NativeEngine.Pending.None, result.Pending);
            Assert.Equal((request & 2) != 0 ? NativeEngine.ExitReason.Interrupt : NativeEngine.ExitReason.Stop, result.Reason);
        }
        Assert.Equal(marker, data[1]);
    }

    private sealed class ReadFrontend(ulong? address) : NativeEngine.IRegionFrontend
    {
        public NativeEngine.ExecutionTimingModel TimingModel => NativeEngine.ExecutionTimingModel.GuestCounter;
        public NativeEngine.TranslationIdentity Identity => new(new Guid("9d79abf2-ee8a-4157-bb55-f2c3dd73a912"), 1, 1, 1);
        public int StateBytes => 16;
        public int Translations { get; private set; }
        public bool IsCurrent(NativeEngine.CodeDependency dependency) => true;

        public NativeEngine.IrRegion Translate(Location location, NativeEngine.GuestMemory memory)
        {
            Translations++;
            var builder = new NativeEngine.RegionBuilder(Identity, location, StateBytes,
                [new(0, 0, NativeEngine.DataType.I64), new(1, 8, NativeEngine.DataType.I32)]);
            builder.AddDependency(new(1, location.Pc, 1, 0));
            int entry = builder.CreateBlock();
            builder.SelectBlock(entry);
            var source = address.HasValue
                ? builder.Constant(NativeEngine.DataType.I64, address.Value)
                : builder.Emit(NativeEngine.IrOp.LoadState, NativeEngine.DataType.I64, auxiliary: 0);
            int before = builder.AddExit(location, [], false);
            int after = builder.AddExit(location, [], true);
            var value = builder.Emit(NativeEngine.IrOp.LoadMemory, NativeEngine.DataType.I32, source,
                immediate: (ulong)before, high: (ulong)after,
                auxiliary: builder.AddMemoryAccess(new(2, 2, 1, false, false, ReadService: 0)));
            builder.Effect(NativeEngine.IrOp.StoreState, value, NativeEngine.Value.None, NativeEngine.Value.None, auxiliary: 1);
            builder.Exit(NativeEngine.ExitReason.Stop, after);
            return builder.Finish(entry);
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvCdecl)])]
    private static uint SlowRead(NativeEngine.NativeContext* context, ulong address) => 0x8000 | (uint)address;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CompiledReadsFollowLiveMappingsAndCheckTheEntireWord(bool constantAddress)
    {
        using var state = new State();
        using var execution = new NativeEngine.ExecutionStorage();
        using var memory = new NativeEngine.GuestMemory(execution, [new(1, 16, 8), new(2, 16, 8)]);
        var effects = new NativeEngine.ServiceEffects(NativeEngine.FieldSet.Every, NativeEngine.FieldSet.Every,
            NativeEngine.MemoryEffects.Read, NativeEngine.TimingEffects.None, false, false);
        using var services = new NativeEngine.ServiceSet([new(0,
            (nint)(delegate* unmanaged[Cdecl]<NativeEngine.NativeContext*, ulong, uint>)&SlowRead,
            NativeEngine.DataType.I32, [NativeEngine.DataType.I64], effects, true)]);
        var frontend = new ReadFrontend(constantAddress ? 0x1feUL : null);
        using var runtime = new NativeEngine.NativeRuntime(execution, memory, services, frontend,
            NativeEngine.CreateBackend(), new(16, 0), 4 * 1024 * 1024, false, false);
        uint Read(ulong address)
        {
            var data = (byte*)state.DangerousGetHandle();
            *(ulong*)data = address;
            *(uint*)(data + 8) = 0;
            runtime.Run(state, 16, null, new(0, 0, 0, 0), NativeEngine.FloatingEnvironment.Default);
            return *(uint*)(data + 8);
        }

        Assert.Equal(0x81feu, Read(0x1fe));
        byte[] bytes = new byte[256];
        bytes[254] = 0x12;
        bytes[255] = 0x34;
        memory.MapRom(2, 0x100, bytes);
        Assert.Equal(0x3412u, Read(0x1fe));
        if (!constantAddress)
        {
            memory.MapRam(2, 0x200, new byte[256]);
            Assert.Equal(0x81ffu, Read(0x1ff));
        }
        memory.MapRam(2, 0x100, bytes.AsMemory(0, 255));
        Assert.Equal(0x81feu, Read(0x1fe));
        byte[] replacement = new byte[256];
        replacement[255] = 0x56;
        memory.MapRam(2, 0x100, replacement);
        Assert.Equal(0x5600u, Read(0x1fe));
        memory.Unmap(2, 0x100);
        Assert.Equal(0x81feu, Read(0x1fe));
        Assert.Equal(1, frontend.Translations);
    }

    private sealed class LinkedFrontend(ulong target, bool dynamicTarget = false, bool dynamicMode = false) : NativeEngine.IRegionFrontend
    {
        public NativeEngine.ExecutionTimingModel TimingModel => NativeEngine.ExecutionTimingModel.RuntimeBudget;
        public NativeEngine.TranslationIdentity Identity => new(new Guid("2dd51b78-f157-4cc7-a39b-e8d20a9e3b63"), 1, 1, 1);
        public int StateBytes => 16;
        public bool IsCurrent(NativeEngine.CodeDependency dependency) => true;

        public NativeEngine.IrRegion Translate(Location location, NativeEngine.GuestMemory memory)
        {
            var builder = new NativeEngine.RegionBuilder(Identity, location, StateBytes,
                dynamicMode ? [new(0, 0, NativeEngine.DataType.I64), new(1, 8, NativeEngine.DataType.I64)] :
                dynamicTarget ? [new(0, 0, NativeEngine.DataType.I64)] : []);
            builder.AddDependency(new(1, location.Pc == 0 ? 0u : 4096u, 2, 0));
            int entry = builder.CreateBlock();
            builder.SelectBlock(entry);
            builder.Effect(NativeEngine.IrOp.BudgetGuard, NativeEngine.Value.None, NativeEngine.Value.None,
                NativeEngine.Value.None, immediate: 1, auxiliary: builder.AddExit(location, [], false));
            builder.Effect(NativeEngine.IrOp.ChargeCycles, NativeEngine.Value.None,
                NativeEngine.Value.None, NativeEngine.Value.None, immediate: 1);
            if (dynamicTarget)
            {
                var pc = builder.Emit(NativeEngine.IrOp.LoadState, NativeEngine.DataType.I64, auxiliary: 0);
                int exit = dynamicMode
                    ? builder.AddExit(location, [], true, [new(NativeEngine.LocationField.Pc, pc),
                        new(NativeEngine.LocationField.Mode, builder.Emit(NativeEngine.IrOp.LoadState, NativeEngine.DataType.I64, auxiliary: 1))])
                    : builder.AddExit(location, [], true, [new(NativeEngine.LocationField.Pc, pc)]);
                builder.Exit(NativeEngine.ExitReason.None, exit);
            }
            else
                builder.Exit(NativeEngine.ExitReason.None, builder.AddExit(new Location(location.Pc == 0 ? target : 0, 0, 0, 0), [], true));
            return builder.Finish(entry);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(257)]
    [InlineData(65536)]
    [InlineData(131073)]
    public void DirectSlotsRejectMisalignmentAndIndicesOutsideTheirAllocation(int count)
    {
        using var execution = new NativeEngine.ExecutionStorage();
        using var table = new NativeEngine.NativeAddressTable(execution, NativeEngine.DispatchGeometry.Indexed(count, 1), 1);
        ulong last = (ulong)(count - 1) << 1;
        Assert.Equal(table.Address + (count - 1) * IntPtr.Size, table.SlotAddress(last));
        Assert.IsAssignableFrom<IDynarecDiagnostic>(Record.Exception(() => table.SlotAddress(last + 1)));
        Assert.IsAssignableFrom<IDynarecDiagnostic>(Record.Exception(() => table.SlotAddress(last + 2)));
        Assert.IsAssignableFrom<IDynarecDiagnostic>(Record.Exception(() => table.SlotAddress(1UL << 48)));
    }

    [Theory]
    [InlineData(257)]
    [InlineData(65536)]
    [InlineData(131073)]
    public void DirectDynamicLinksObserveRevocationAndStayLocalToTheOwner(int count)
    {
        Location first = new(0, 0, 0, 0), last = new((ulong)(count - 1) << 1, 0, 0, 0);
        void WithOwner(Action<NativeEngine.NativeRuntime, Func<ulong, Location>> exercise)
        {
            using var state = new State();
            using var execution = new NativeEngine.ExecutionStorage();
            using var memory = new NativeEngine.GuestMemory(execution, [new(1, 32, 12)]);
            using var services = new NativeEngine.ServiceSet([]);
            using var runtime = new NativeEngine.NativeRuntime(execution, memory, services, new LinkedFrontend(0, true),
                NativeEngine.CreateBackend(), NativeEngine.DispatchGeometry.Indexed(count, 1), 4 * 1024 * 1024, false, false);
            exercise(runtime, target =>
            {
                *(ulong*)state.DangerousGetHandle() = target;
                var result = runtime.Run(state, 16, null, first, 3, 3, NativeEngine.FloatingEnvironment.Default);
                Assert.Equal(3UL, result.Executed);
                return result.Location;
            });
        }
        WithOwner((left, runLeft) => WithOwner((right, runRight) =>
        {
            Assert.Equal(last, runLeft(last.Pc));
            Assert.Equal(last, runRight(last.Pc));
            left.Invalidate(1, 4096, 2);
            Assert.True(left.HasEntry(first));
            Assert.False(left.HasEntry(last));
            Assert.True(right.HasEntry(last));
            Assert.Equal(last, runLeft(last.Pc));
            Assert.True(left.HasEntry(last));
            Assert.Equal(first, runRight(0));
        }));
    }

    [Theory]
    [InlineData(0, 1, 257)]
    [InlineData(0, 3, 65536)]
    [InlineData(16, 0, 0)]
    [InlineData(32, 1, 0)]
    [InlineData(64, 4, 0)]
    public void DynamicLinksPreserveTheFullAddressAcrossModeChanges(int bits, int shift, int entries)
    {
        var geometry = entries == 0 ? new NativeEngine.DispatchGeometry(bits, shift)
            : NativeEngine.DispatchGeometry.Indexed(entries, shift);
        ulong last = entries != 0 ? (ulong)(entries - 1) << shift
            : (ulong.MaxValue >> (64 - bits)) & ~((1UL << shift) - 1);
        using var state = new State();
        using var execution = new NativeEngine.ExecutionStorage();
        using var memory = new NativeEngine.GuestMemory(execution, [new(1, 32, 12)]);
        using var services = new NativeEngine.ServiceSet([]);
        using var runtime = new NativeEngine.NativeRuntime(execution, memory, services,
            new LinkedFrontend(0, dynamicTarget: true, dynamicMode: true),
            NativeEngine.CreateBackend(), geometry, 4 * 1024 * 1024, false, false);

        void Check(ulong target, ulong mode)
        {
            var fields = (ulong*)state.DangerousGetHandle();
            fields[0] = target;
            fields[1] = mode;
            var result = runtime.Run(state, 16, null, default, 3, 3, NativeEngine.FloatingEnvironment.Default);
            Assert.Equal(NativeEngine.ExitReason.Budget, result.Reason);
            Assert.Equal(3UL, result.Executed);
            Assert.Equal(new Location(target, mode, 0, 0), result.Location);
            Assert.True(runtime.HasEntry(result.Location));
        }

        Check(last, 0);
        Check(last, 5);
        Check(1UL << shift, 0);
        Check(0, 5);

        void Reject(ulong target)
        {
            var fields = (ulong*)state.DangerousGetHandle();
            fields[0] = target;
            fields[1] = 0;
            Assert.IsAssignableFrom<IDynarecDiagnostic>(Record.Exception(() =>
                runtime.Run(state, 16, null, default, 2, 2, NativeEngine.FloatingEnvironment.Default)));
            Assert.False(runtime.HasEntry(new(target, 0, 0, 0)));
        }

        if (shift != 0) Reject(last | 1);
        if (bits < 64) Reject(last + (1UL << shift));
        Check(last, 0);
    }

    internal static void WithLinks(int bits, Action<NativeEngine.NativeRuntime, Func<ulong, NativeEngine.NativeExecutionResult>> exercise)
    {
        using var state = new State();
        using var execution = new NativeEngine.ExecutionStorage();
        using var memory = new NativeEngine.GuestMemory(execution, [new(1, 32, 12)]);
        using var services = new NativeEngine.ServiceSet([]);
        using var runtime = new NativeEngine.NativeRuntime(execution, memory, services, new LinkedFrontend(1UL << (bits - 1)),
            NativeEngine.CreateBackend(), new(bits, 1), 4 * 1024 * 1024, false, false);
        exercise(runtime, count => runtime.Run(state, 16, null, new(0, 0, 0, 0), count, count, NativeEngine.FloatingEnvironment.Default));
    }

    [Theory]
    [InlineData(9)]
    [InlineData(32)]
    [InlineData(52)]
    public void ConstantLinksObserveTargetRevocationAndArePrivateToEachOwner(int bits)
    {
        Location start = new(0, 0, 0, 0), next = new(1UL << (bits - 1), 0, 0, 0);
        WithLinks(bits, (left, runLeft) => WithLinks(bits, (right, runRight) =>
        {
            Assert.Equal(next, runLeft(9).Location);
            Assert.Equal(start, runRight(10).Location);
            left.Invalidate(1, 4096, 2);
            Assert.True(left.HasEntry(start));
            Assert.False(left.HasEntry(next));
            Assert.True(right.HasEntry(next));
            var resumed = runLeft(10);
            Assert.Equal(10ul, resumed.Executed);
            Assert.Equal(start, resumed.Location);
            Assert.True(left.HasEntry(next));
            right.Invalidate(1, 0, 8192);
            Assert.False(right.HasEntry(start));
            Assert.False(right.HasEntry(next));
            Assert.Equal(start, runLeft(4).Location);
            Assert.Equal(next, runRight(7).Location);
        }));
    }

    internal static void WithStableOwner(bool bind,
        Action<NativeEngine.NativeRuntime, SafeHandle, SafeHandle> exercise)
    {
        using var state = new State();
        using var service = new State();
        using var execution = new NativeEngine.ExecutionStorage();
        using var memory = new NativeEngine.GuestMemory(execution, [new(1, 32, 12)]);
        using var services = new NativeEngine.ServiceSet([]);
        using var runtime = new NativeEngine.NativeRuntime(execution, memory, services, new Frontend(),
            NativeEngine.CreateBackend(), new(32, 1), 4 * 1024 * 1024, false, false,
            boundState: bind ? state : null, boundServiceOwner: bind ? service : null);
        exercise(runtime, state, service);
    }

    private sealed class BorrowedView : SafeHandle
    {
        internal BorrowedView(State source) : base(0, true) => Bind(source);
        internal void Bind(State? source) => SetHandle(source?.DangerousGetHandle() ?? 0);
        public override bool IsInvalid => handle == 0;
        protected override bool ReleaseHandle() { handle = 0; return true; }
    }

    [Fact]
    public void BoundExecutionReadsTheCurrentAddressOnlyDuringTheActiveSlice()
    {
        using var first = new State();
        using var second = new State();
        *(ulong*)second.DangerousGetHandle() = 2;
        using var state = new BorrowedView(first);
        using var execution = new NativeEngine.ExecutionStorage();
        using var memory = new NativeEngine.GuestMemory(execution, [new(1, 32, 12)]);
        using var services = new NativeEngine.ServiceSet([]);
        using var runtime = new NativeEngine.NativeRuntime(execution, memory, services, new LinkedFrontend(0, true),
            NativeEngine.CreateBackend(), new(32, 1), 4 * 1024 * 1024, false, false, boundState: state);
        ulong Run() => runtime.Run(state, 16, null, new(0, 0, 0, 0), 3, 3,
            NativeEngine.FloatingEnvironment.Default).Location.Pc;

        Assert.Equal(0UL, Run());
        state.Bind(second);
        Assert.Equal(2UL, Run());
        state.Bind(null);
        Assert.IsAssignableFrom<IDynarecDiagnostic>(Record.Exception(() => Run()));
        state.Bind(first);
        Assert.Equal(0UL, Run());
    }

    [Fact]
    public void BoundExecutionRejectsAnotherOwnerOrStateBeforeRunningCode()
    {
        WithStableOwner(true, (runtime, state, service) =>
        {
            using var other = new State();
            Location start = new(0, 0, 0, 0);
            var env = NativeEngine.FloatingEnvironment.Default;
            Assert.Equal("DYN0006", Assert.IsAssignableFrom<IDynarecDiagnostic>(Record.Exception(() => runtime.Run(other, 16, service, start, env))).DiagnosticId);
            Assert.Equal("DYN0006", Assert.IsAssignableFrom<IDynarecDiagnostic>(Record.Exception(() => runtime.Run(state, 16, other, start, env))).DiagnosticId);
            Assert.False(runtime.HasEntry(start));
            Assert.Equal(NativeEngine.ExitReason.Stop, runtime.Run(state, 16, service, start, env).Reason);
        });
    }

    private sealed class InvalidationOwner(NativeEngine.NativeRuntime runtime) : SafeHandle(0, true)
    {
        public override bool IsInvalid => handle == 0;
        internal void Bind() => SetHandle(GCHandle.ToIntPtr(GCHandle.Alloc(runtime)));
        protected override bool ReleaseHandle()
        {
            GCHandle.FromIntPtr(handle).Free();
            return true;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvCdecl)])]
    private static void RevokeActiveCode(NativeEngine.NativeContext* context)
    {
        try
        {
            var runtime = (NativeEngine.NativeRuntime)GCHandle.FromIntPtr(context->ServiceOwner).Target!;
            runtime.Invalidate(1, 0, 1);
            Assert.Equal(1, runtime.DomainCount);
            Assert.False(runtime.HasEntry(new(0, 0, 0, 0)));
        }
        catch (Exception error) { NativeEngine.ReportFault(context, error); }
    }

    [Fact]
    public void RevokingActiveCodeReleasesTheTableOnlyAfterTheNativeCallReturns()
    {
        using var state = new State();
        using var execution = new NativeEngine.ExecutionStorage();
        using var memory = new NativeEngine.GuestMemory(execution, [new(1, 32, 12)]);
        var effects = new NativeEngine.ServiceEffects(NativeEngine.FieldSet.Every, NativeEngine.FieldSet.Every,
            NativeEngine.MemoryEffects.Write | NativeEngine.MemoryEffects.Observable,
            NativeEngine.TimingEffects.None, false, false);
        using var services = new NativeEngine.ServiceSet([new(0,
            (nint)(delegate* unmanaged[Cdecl]<NativeEngine.NativeContext*, void>)&RevokeActiveCode,
            null, [], effects, true)]);
        using var runtime = new NativeEngine.NativeRuntime(execution, memory, services, new Frontend(true),
            NativeEngine.CreateBackend(), new(32, 1), 4 * 1024 * 1024, false, false);
        using var owner = new InvalidationOwner(runtime);
        owner.Bind();
        for (int pass = 0; pass < 2; pass++)
        {
            var result = runtime.Run(state, 16, owner, new(0, 0, 0, 0), NativeEngine.FloatingEnvironment.Default);
            Assert.True((result.Pending & NativeEngine.Pending.Invalidated) != 0 ||
                result.Reason == NativeEngine.ExitReason.Invalidated);
            Assert.Equal(0, runtime.DomainCount);
        }
    }

    private static Location Secondary(Location root) => new(root.Pc + 2, root.Mode, root.Variant, root.MemoryView);

    internal static void WithRuntime(Action<NativeEngine.NativeRuntime, NativeEngine.GuestMemory, Action<Location>> exercise,
        int maximumBindings = int.MaxValue)
    {
        using var state = new State();
        using var execution = new NativeEngine.ExecutionStorage();
        using var memory = new NativeEngine.GuestMemory(execution, [new(1, 32, 12), new(2, 32, 12)]);
        using var services = new NativeEngine.ServiceSet([]);
        using var runtime = new NativeEngine.NativeRuntime(execution, memory, services, new Frontend(),
            NativeEngine.CreateBackend(), new(32, 1), 4 * 1024 * 1024, false, false, maximumBindings: maximumBindings);
        exercise(runtime, memory, location =>
        {
            var result = runtime.Run(state, 16, null, location, NativeEngine.FloatingEnvironment.Default);
            if (result.Reason != NativeEngine.ExitReason.Stop)
                Assert.Equal(NativeEngine.ExitReason.Stop, result.Reason);
        });
    }

    [Fact]
    public void CapacityRetiresOneOwnerAndItsSecondaryEntryWithoutInvalidatingOtherModes()
    {
        WithRuntime((runtime, _, install) =>
        {
            var first = new Location(0, 0, 0, 0);
            var second = new Location(0, 1, 0, 0);
            var third = new Location(8, 0, 0, 0);
            install(first);
            install(second);
            install(Secondary(first));
            install(third);
            Assert.False(runtime.HasEntry(first));
            Assert.False(runtime.HasEntry(Secondary(first)));
            Assert.True(runtime.HasEntry(second));
            Assert.True(runtime.HasEntry(Secondary(second)));
            Assert.True(runtime.HasEntry(third));

            runtime.Invalidate(1, 8, 1);
            install(first);
            Assert.True(runtime.HasEntry(second));
            Assert.True(runtime.HasEntry(Secondary(first)));
            runtime.Invalidate(1, 2, 1);
            Assert.False(runtime.HasEntry(first));
            Assert.False(runtime.HasEntry(second));
            install(second);
            install(third);
            Assert.True(runtime.HasEntry(second));
            Assert.True(runtime.HasEntry(third));
        }, maximumBindings: 2);
    }

    [Fact]
    public void OnlyDomainsThatStillOwnCodeKeepTheirDispatchTable()
    {
        WithRuntime((runtime, memory, install) =>
        {
            byte[] ram = new byte[4096];
            memory.MapRam(1, 0, ram);
            Assert.True(memory.TryReadCode(1, 0, out _, out _));
            var first = new Location(0, 0, 0, 0);
            var second = new Location(4, 1, 0, 0);
            var third = new Location(8, 2, 0, 0);
            install(first);
            install(second);
            install(third);
            Assert.Equal(2, runtime.DomainCount);
            Assert.False(runtime.HasEntry(Secondary(first)));
            memory.NotifyWrite(1, 5, 1);
            Assert.Equal(1, runtime.DomainCount);
            Assert.True(runtime.HasEntry(Secondary(third)));
            runtime.Invalidate(1, 8, 1);
            Assert.Equal(0, runtime.DomainCount);
            install(first);
            Assert.True(runtime.HasEntry(Secondary(first)));
            Assert.Equal(1, runtime.DomainCount);
        }, maximumBindings: 2);
    }

    [Fact]
    public void CrossingPageWriteRevokesAllDependentEntriesOnlyInTheAffectedInstance()
    {
        var root = new Location(0xffe, 0, 0, 0);
        var otherMode = new Location(root.Pc, 1, 0, 0);
        var nearby = new Location(0x1004, 0, 0, 0);
        WithRuntime((second, _, installSecond) =>
        {
            installSecond(root);
            WithRuntime((first, _, install) =>
            {
                install(root);
                install(otherMode);
                install(nearby);
                first.Invalidate(2, 0xffe, 4);
                first.Invalidate(1, 0xffe, 0);
                first.Invalidate(1, 0x1002, 2);
                Assert.True(first.HasEntry(root));
                Assert.True(first.HasEntry(Secondary(root)));
                Assert.True(first.HasEntry(Secondary(otherMode)));

                first.Invalidate(1, 0x1001, 1);
                Assert.False(first.HasEntry(root));
                Assert.False(first.HasEntry(Secondary(root)));
                Assert.False(first.HasEntry(otherMode));
                Assert.False(first.HasEntry(Secondary(otherMode)));
                Assert.True(first.HasEntry(nearby));
                Assert.True(first.HasEntry(Secondary(nearby)));
                install(root);
                Assert.True(first.HasEntry(Secondary(root)));
            });
            Assert.True(second.HasEntry(root));
            Assert.True(second.HasEntry(Secondary(root)));
            installSecond(Secondary(root));
        });
    }

    [Fact]
    public void SparsePurgeIncludesBothEndsOfTheAddressSpace()
    {
        WithRuntime((runtime, _, install) =>
        {
            var low = new Location(0, 0, 0, 0);
            var high = new Location(0xffff_fffc, 0, 0, 0);
            install(low);
            install(high);
            runtime.Invalidate(1, 1, 0xffff_fffb);
            Assert.False(runtime.HasEntry(low));
            Assert.True(runtime.HasEntry(high));
            install(low);
            runtime.Invalidate(1, 0, 1UL << 32);
            Assert.False(runtime.HasEntry(Secondary(low)));
            Assert.False(runtime.HasEntry(high));
            Assert.False(runtime.HasEntry(Secondary(high)));
        });
    }

    [Fact]
    public void AliasedRamWriteRevokesCodeEntriesButKeepsAdjacentBytes()
    {
        WithRuntime((runtime, memory, install) =>
        {
            byte[] ram = new byte[4096];
            memory.MapRam(1, 0, ram);
            memory.MapRam(2, 0x8000, ram);
            Assert.True(memory.TryReadCode(1, 0, out _, out _));
            var root = new Location(0, 0, 0, 0);
            var next = new Location(4, 0, 0, 0);
            install(root);
            install(next);
            ram[3] = 42;
            memory.NotifyWrite(2, 0x8003, 1);
            Assert.False(runtime.HasEntry(root));
            Assert.False(runtime.HasEntry(Secondary(root)));
            Assert.True(runtime.HasEntry(next));
        });
    }
}
