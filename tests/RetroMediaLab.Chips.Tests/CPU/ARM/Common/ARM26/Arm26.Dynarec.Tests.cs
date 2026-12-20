using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Collections;
using System.Buffers.Binary;
using RetroMediaLab.Chips.Common.Dynarec;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;

namespace RetroMediaLab.Chips.Tests.CPU.ARM.Common.ARM26;

public sealed partial class Arm26Tests
{
    [Fact]
    public void EveryConditionAndFlagCombinationMatchesTheBooleanDefinition()
    {
        for (int flags = 0; flags < 16; flags++)
        for (int condition = 0; condition < 16; condition++)
        {
            var (cpu, _) = Machine(((uint)condition << 28) | 0x03a00001u);
            using var lifetime = cpu;
            var context = cpu.SaveContext();
            BinaryPrimitives.WriteUInt32LittleEndian(context.AsSpan(context.Length - 66),
                (cpu.Status & 0x0fffffffu) | ((uint)flags << 28));
            cpu.LoadContext(context);
            bool n = (flags & 8) != 0, z = (flags & 4) != 0;
            bool c = (flags & 2) != 0, v = (flags & 1) != 0;
            bool expected = condition switch
            {
                0 => z, 1 => !z, 2 => c, 3 => !c, 4 => n, 5 => !n,
                6 => v, 7 => !v, 8 => c && !z, 9 => !c || z,
                10 => n == v, 11 => n != v, 12 => !z && n == v,
                13 => z || n != v, 14 => true, _ => false
            };
            cpu.Step();
            Assert.Equal(expected ? 1u : 0u, cpu.GetRegister(0));
            Assert.Equal((uint)flags << 28, cpu.Status & 0xf0000000u);
        }
    }

    [Theory]
    [InlineData(Arm26Model.Arm2)]
    [InlineData(Arm26Model.Arm3)]
    [InlineData(Arm26Model.Arm250)]
    public void NativeExecutionPreservesIrqFiqAndPrefetchAbort(Arm26Model model)
    {
        var (native, busN) = Machine(model, 0xe33ff003u, 0xe2800001u, 0xeafffffdu);
        var (reference, busI) = Machine(model, 0xe33ff003u, 0xe2800001u, 0xeafffffdu);
        using var nativeLifetime = native;
        using var referenceLifetime = reference;
        busN.Words[24] = busI.Words[24] = 0xeafffff9u;
        busN.Words[28] = busI.Words[28] = 0xeafffff8u;
        native.UseDynarec = true;
        for (int step = 0; step < 220; step++)
        {
            busN.Irq = busI.Irq = step == 100;
            busN.Fiq = busI.Fiq = step == 130;
            if (step == 160) busN.AbortRead = busI.AbortRead = 8;
            native.Step();
            reference.Step();
            Assert.Equal(reference.SaveContext(), native.SaveContext());
        }
        Assert.True(native.NativeInstructions > 0);
        Assert.Equal(busI.Accesses, busN.Accesses);
        Assert.Equal(busI.SequentialAccesses, busN.SequentialAccesses);
    }

    [Fact]
    public void CompiledMoveDoesNotBypassTheArm2DeferredRegisterBank()
    {
        var (native, bus) = Machine(0xe1a02008u, 0xeafffffdu);
        using var lifetime = native;
        native.UseDynarec = true;
        Run(native, 100);
        Assert.True(native.NativeInstructions > 0);
        uint[] program = [0xe3a08055, 0xe33ff001, 0xe3a08066, 0xe3a00c01,
            0xe8c00100, 0xe33ff003, 0xe1a02008, 0xe1a01008];
        for (int i = 0; i < program.Length; i++) bus.Words[(uint)i * 4] = program[i];
        native.Reset();
        var (reference, referenceBus) = Machine(program);
        using var referenceLifetime = reference;
        Run(native, program.Length);
        Run(reference, program.Length);
        Assert.Equal(0x66u, native.GetRegister(2));
        Assert.Equal(0x55u, native.GetRegister(1));
        Assert.Equal(reference.SaveContext(), native.SaveContext());
        Assert.Equal(referenceBus.Words[256], bus.Words[256]);
    }

    [Fact]
    public void NativeExecutionKeepsActiveArm3CacheAndBidirectionalContexts()
    {
        var (native, busN) = CachedLoad(0, 0xe2800001, 0xeafffffd);
        var (reference, busI) = CachedLoad(0, 0xe2800001, 0xeafffffd);
        using var nativeLifetime = native;
        using var referenceLifetime = reference;
        native.UseDynarec = true;
        for (int step = 0; step < 120; step++)
        {
            native.Step(); reference.Step();
            Assert.Equal(reference.SaveContext(), native.SaveContext());
        }
        Assert.True(native.NativeInstructions > 0);
        Assert.Equal(busI.Accesses, busN.Accesses);
        int readsI = busI.Accesses.Count, readsN = busN.Accesses.Count;
        reference.LoadContext(native.SaveContext());
        native.LoadContext(reference.SaveContext());
        Assert.Equal(readsI, busI.Accesses.Count);
        Assert.Equal(readsN, busN.Accesses.Count);
        Run(native, 20); Run(reference, 20);
        Assert.Equal(reference.SaveContext(), native.SaveContext());
    }

    [Theory]
    [InlineData(Arm26Model.Arm2)]
    [InlineData(Arm26Model.Arm3)]
    [InlineData(Arm26Model.Arm250)]
    public void NativeDataInstructionsMatchInterpreterWithIdenticalBusAndContext(Arm26Model model)
    {
        if (!(OperatingSystem.IsWindows() || OperatingSystem.IsLinux()) ||
            RuntimeInformation.ProcessArchitecture is not (Architecture.X86 or Architecture.X64 or Architecture.Arm64))
            return;

        int[] operations = [0, 1, 2, 3, 4, 12, 13, 14, 15];
        foreach (var operation in operations)
        foreach (var immediate in new[] { false, true })
        {
            uint instruction = 0xe0000000u | ((uint)operation << 21) |
                (immediate ? 0x02000102u : 1u);
            uint[] program = [0xe3a000a5u, 0xe3a01037u, instruction, 0xeafffffdu];
            var (interpreter, busI) = Machine(model, program);
            var (native, busN) = Machine(model, program);
            using var nativeLifetime = native;
            native.UseDynarec = true;
            for (int step = 0; step < 80; step++)
            {
                interpreter.Step();
                native.Step();
                Assert.Equal(interpreter.GetRegister(0), native.GetRegister(0));
                Assert.Equal(interpreter.Status, native.Status);
                Assert.Equal(interpreter.Cycles, native.Cycles);
                Assert.Equal(interpreter.PC, native.PC);
            }
            Assert.True(native.NativeInstructions > 0);
            Assert.Equal(interpreter.SaveContext(), native.SaveContext());
            Assert.Equal(busI.Accesses, busN.Accesses);
            Assert.Equal(busI.SequentialAccesses, busN.SequentialAccesses);

            var context = interpreter.SaveContext();
            native.LoadContext(context);
            native.UseDynarec = false;
            Run(interpreter, 8);
            Run(native, 8);
            Assert.Equal(interpreter.SaveContext(), native.SaveContext());
        }
    }

    [Fact]
    public void NativeModeNeverBypassesInstructionFetchAfterCodeChange()
    {
        if (!(OperatingSystem.IsWindows() || OperatingSystem.IsLinux()) ||
            RuntimeInformation.ProcessArchitecture is not (Architecture.X86 or Architecture.X64 or Architecture.Arm64))
            return;
        var (native, bus) = Machine(0xe2800001u, 0xeafffffdu);
        using var nativeLifetime = native;
        native.UseDynarec = true;
        Run(native, 80);
        Assert.True(native.NativeInstructions > 0);
        // Franchir la branche avant de modifier le mot évite toute ambiguïté
        // sur le mot déjà présent dans le pipeline de deux instructions.
        var (interpreter, referenceBus) = Machine(0xe2800001u, 0xeafffffdu);
        Run(interpreter, 80);
        bus.Words[0] = referenceBus.Words[0] = 0xe2800007u;
        Run(native, 40);
        Run(interpreter, 40);
        Assert.Equal(interpreter.SaveContext(), native.SaveContext());
        Assert.Equal(referenceBus.Accesses, bus.Accesses);
    }

    [Fact]
    public void SharedNativePagesAreReleasedOnlyAfterTheirLastUser()
    {
        using var first = new Arm26NativeCompiler.Lease();
        using var second = new Arm26NativeCompiler.Lease();
        const uint instruction = 0x028001adu;
        var address = Arm26NativeCompiler.GetOrCompile(instruction, first);
        Assert.NotEqual(0, address);
        Assert.Equal(address, Arm26NativeCompiler.GetOrCompile(instruction, second));
        var memory = CompiledMemory(instruction);
        first.Dispose();
        Assert.False(memory.IsClosed);
        Assert.Equal(address, Arm26NativeCompiler.GetOrCompile(instruction, second));
        second.Dispose();
        Assert.True(memory.IsClosed);
        // A released instruction can be compiled again in a later session.
        using var later = new Arm26NativeCompiler.Lease();
        Assert.NotEqual(0, Arm26NativeCompiler.GetOrCompile(instruction, later));
        Assert.NotSame(memory, CompiledMemory(instruction));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CpuReleasesItsFragmentsWhenDisabledOrDisposed(bool dispose)
    {
        const uint instruction = 0x028002bdu;
        var (cpu, _) = Machine(instruction | 0xe0000000u, 0xeafffffdu);
        using var lifetime = cpu;
        cpu.UseDynarec = true;
        Run(cpu, 100);
        Assert.True(cpu.NativeInstructions > 0);
        var memory = CompiledMemory(instruction);
        if (dispose) cpu.Dispose();
        else cpu.UseDynarec = false;
        Assert.True(memory.IsClosed);
        if (!dispose)
        {
            cpu.UseDynarec = true;
            Run(cpu, 100);
            Assert.NotSame(memory, CompiledMemory(instruction));
        }
    }

    [Fact]
    public void DisposedLeaseCannotAcquireOrRetainNativeFragments()
    {
        using var owner = new Arm26NativeCompiler.Lease();
        using var disposed = new Arm26NativeCompiler.Lease();
        const uint shared = 0x028001adu;
        const uint fresh = 0x028004efu;
        Assert.NotEqual(0, Arm26NativeCompiler.GetOrCompile(shared, owner));
        var memory = CompiledMemory(shared);
        disposed.Dispose();
        Assert.Throws<ObjectDisposedException>(() => Arm26NativeCompiler.GetOrCompile(shared, disposed));
        Assert.Throws<ObjectDisposedException>(() => Arm26NativeCompiler.GetOrCompile(fresh, disposed));
        owner.Dispose();
        Assert.True(memory.IsClosed);
    }

    private static Native.ExecutableMemory CompiledMemory(uint instruction)
    {
        var code = (IDictionary)typeof(Arm26NativeCompiler)
            .GetField("Code", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        var fragment = code[instruction]!;
        return (Native.ExecutableMemory)fragment.GetType()
            .GetField("Memory", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(fragment)!;
    }

    [Theory]
    [InlineData(Arm26Model.Arm2)]
    [InlineData(Arm26Model.Arm3)]
    [InlineData(Arm26Model.Arm250)]
    public void NativeLeafCallsPreserveResultsDuringConcurrentGarbageCollection(Arm26Model model)
    {
        var (native, busN) = Machine(model, 0xe2800001u, 0xeafffffdu);
        var (reference, busI) = Machine(model, 0xe2800001u, 0xeafffffdu);
        using var nativeLifetime = native;
        using var referenceLifetime = reference;
        using var stop = new CancellationTokenSource();
        using var started = new ManualResetEventSlim();
        native.UseDynarec = true;
        int collections = 0;
        var worker = new Thread(() =>
        {
            started.Set();
            while (!stop.IsCancellationRequested)
            {
                var buffer = new byte[64 * 1024];
                GC.Collect(0, GCCollectionMode.Forced, blocking: true);
                Interlocked.Increment(ref collections);
                GC.KeepAlive(buffer);
            }
        }) { IsBackground = true };
        worker.Start();
        try
        {
            started.Wait();
            Run(native, 20_000);
            Run(reference, 20_000);
            Assert.True(native.NativeInstructions > 0);
            Assert.True(Volatile.Read(ref collections) > 0);
            Assert.Equal(reference.SaveContext(), native.SaveContext());
            Assert.Equal(busI.Accesses, busN.Accesses);
        }
        finally
        {
            stop.Cancel();
            worker.Join();
        }
    }
}
