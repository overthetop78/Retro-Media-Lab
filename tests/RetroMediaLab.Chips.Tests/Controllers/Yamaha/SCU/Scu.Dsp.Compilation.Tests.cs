using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;
using System.IO;
using System.Reflection;
using RetroMediaLab.Chips.Controllers.Yamaha.SCU;

namespace RetroMediaLab.Chips.Tests.Controllers.Yamaha.SCU;
public sealed class ScuDspCompilationTests
{
    [Fact]
    public void WideSignedX86MultiplyUsesImplicitEdxEaxEncoding()
    {
        var type = typeof(Scu).Assembly.GetType("RetroMediaLab.Chips.Common.Dynarec.X86+Emitter")!;
        var method = type.GetMethod("MultiplySignedWide")!;
        for (byte register = 0; register < 8; register++)
        {
            object emitter = Activator.CreateInstance(type, true)!;
            method.Invoke(emitter, [Enum.ToObject(method.GetParameters()[0].ParameterType, register)]);
            Assert.Equal(new byte[]{0xf7, (byte)(0xe8 | register)}, (byte[])type.GetMethod("ToArray")!.Invoke(emitter, null)!);
        }
    }

    [Fact]
    public void SharedHardwareLayoutHasFixedOffsetsAndNoManagedFields()
    {
        var type = typeof(Scu).GetNestedType("DspHardwareState", BindingFlags.NonPublic)!;
        Assert.Equal(72, System.Runtime.InteropServices.Marshal.SizeOf(type));
        string[] fields = ["AC", "P", "ALU", "Multiply", "RX", "RY", "RA0", "WA0", "PC", "TOP", "LOP", "ProgControlPort", "JumpAddress", "JumpDelayed", "CT0", "CT1", "CT2", "CT3", "DataRamPage", "DataRamReadAddress"];
        int[] offsets = [0, 8, 16, 24, 32, 36, 40, 44, 48, 49, 50, 52, 56, 60, 61, 62, 63, 64, 65, 66];
        for (int i = 0; i < fields.Length; i++)
            Assert.Equal(offsets[i], (int)System.Runtime.InteropServices.Marshal.OffsetOf(type, fields[i]));
        var containsReferences = typeof(System.Runtime.CompilerServices.RuntimeHelpers)
            .GetMethod(nameof(System.Runtime.CompilerServices.RuntimeHelpers.IsReferenceOrContainsReferences))!
            .MakeGenericMethod(type);
        Assert.False((bool)containsReferences.Invoke(null, null)!);
    }

    private static byte[] Capture(Scu scu)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        scu.CaptureContext(writer);
        return stream.ToArray();
    }

    private static void Restore(Scu scu, byte[] context)
    {
        using var stream = new MemoryStream(context);
        using var reader = new BinaryReader(stream);
        scu.RestoreContext(reader);
    }

    private static void Compare(uint[] program, int seed, params uint[] budgets)
    {
        var aBus = new ScuTestBus();
        var bBus = new ScuTestBus();
        using var a = new Scu(aBus, true);
        using var b = new Scu(bBus, true) { DspExecutionMode = ScuDspExecutionMode.X64 };
        a.Reset();
        b.Reset();
        var random = new Random(seed);
        ScuDspTestState.Program(a, program);
        var owner = ScuDspTestState.Owner(a);
        var md = (uint[,])owner.GetType().GetField("MD")!.GetValue(owner)!;
        for (int bank = 0; bank < 4; bank++)
            for (int index = 0; index < 64; index++)
                md[bank, index] = (uint)random.NextInt64(0, 1L << 32);
        ScuDspTestState.SetValue(a, "AC", random.NextInt64(0, 1L << 48));
        ScuDspTestState.SetValue(a, "P", random.NextInt64(0, 1L << 48));
        Restore(b, Capture(a));
        J.ExecutionEngine engine = PortableEngine(b);
        foreach (uint cycles in budgets)
        {
            object state = ScuDspTestState.Registers(b);
            byte pc = (byte)state.GetType().GetField("PC")!.GetValue(state)!;
            foreach (int length in new[] { 1, 4, 32 }) CompilePortable(b, pc, length);
            a.Execute(cycles);
            b.Execute(cycles);
            Assert.Equal(Capture(a), Capture(b));
            Assert.Equal(aBus.Memory, bBus.Memory);
            Assert.Equal(aBus.Interrupts, bBus.Interrupts);
        }
        Assert.True(engine.GetDiagnostics().Entries > 0);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    [InlineData(11)]
    [InlineData(15)]
    public void CompiledAluAndParallelTransfersMatchInterpreter(int operation)
    {
        uint[] program = new uint[64];
        var random = new Random(operation);
        for (int i = 0; i < program.Length - 1; i++)
            program[i] = ((uint)operation << 26) | ((uint)random.Next(8) << 23) | ((uint)random.Next(8) << 20) | ((uint)random.Next(8) << 17) | ((uint)random.Next(8) << 14) | (3u << 12) | ((uint)random.Next(16) << 8) | (uint)random.Next(16);
        program[^1] = 0xf8000000;
        Compare(program, operation, 1, 2, 3, 8, 17, 100, 19);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(8)]
    [InlineData(33)]
    [InlineData(34)]
    [InlineData(35)]
    [InlineData(36)]
    [InlineData(40)]
    public void ImmediateConditionsDelayedBranchesAndEndMatchInterpreter(int condition)
    {
        Compare([0xa8000003, // MVI 3, LOP
 0x90000007, // MVI 7, RX
 0x94000005, // MVI 5, PL
 0x10040000, // ADD, MOV ALU, AC
 0x82000000 | ((uint)condition << 19) | 0x123, 0xd0000009 | ((uint)(condition == 0 ? 0 : condition | 64) << 19), 0x0000107f, // delay slot
 0xe8000000, // LPS
 0x00000000, 0xf8000000], condition, 2, 3, 1, 4, 17, 64);
    }

    [Fact]
    public void GroupedBudgetsAndInternalTargetsPreserveEveryInstructionBoundary()
    {
        foreach (int target in new[]{1, 3, 7, 31})
        {
            uint[] program = new uint[64];
            program[0] = 0xd0000000u | (uint)target;
            program[1] = (4u << 23) | (4u << 17);
            program[target] |= 2u << 23;
            program[^1] = 0xf8000000;
            Compare(program, target, Enumerable.Range(1, 65).Select(value => (uint)value).ToArray());
        }
    }

    [Fact]
    public void ProgramWritesInvalidateOnlyCoveringBlocksIncludingWrappedBlocks()
    {
        using var scu = new Scu(new ScuTestBus(), false)
        {
            DspExecutionMode = ScuDspExecutionMode.X64
        };
        scu.Reset();
        MethodInfo write = typeof(Scu).GetMethod("WriteDspProgramWord",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        var originals = new Dictionary<(byte Address, int Length), J.BlockBinding>();
        foreach (byte address in new byte[] { 0, 32, 224, 255 })
        {
            foreach (int length in new[] { 32, 1 })
            {
                J.BlockBinding original = CompilePortable(scu, address, length);
                originals.Add((address, length), original);
                write.Invoke(scu, [address, 0u]);
                Assert.Same(original, FindPortable(scu, address, length));
            }
        }
        write.Invoke(scu, [(byte)0, 0x90000007u]);
        Assert.Null(FindPortable(scu, 0, 32));
        Assert.Null(FindPortable(scu, 255, 32));
        Assert.Same(originals[(32, 32)], FindPortable(scu, 32, 32));
        Assert.Same(originals[(224, 32)], FindPortable(scu, 224, 32));
        Assert.Null(FindPortable(scu, 0, 1));
        Assert.Same(originals[(255, 1)], FindPortable(scu, 255, 1));
        Assert.True(originals[(0, 32)].IsRetired);
        Assert.True(originals[(255, 32)].IsRetired);
        Assert.True(originals[(0, 1)].IsRetired);
        Assert.False(originals[(255, 1)].IsRetired);
    }

    [Fact]
    public void ProgramWritesAndContextRestoreInvalidateCompiledBlocks()
    {
        using var scu = new Scu(new ScuTestBus(), false)
        {
            DspExecutionMode = ScuDspExecutionMode.X64
        };
        scu.Reset();
        ScuDspTestState.Program(scu, 0x90000007, 0xf0000000);
        byte[] original = Capture(scu);
        scu.Execute(4);
        Assert.Equal(7, ScuDspTestState.Registers(scu).GetType().GetField("RX")!.GetValue(ScuDspTestState.Registers(scu)));
        ScuDspTestState.Program(scu, 0x90000009, 0xf0000000);
        scu.Execute(4);
        Assert.Equal(9, ScuDspTestState.Registers(scu).GetType().GetField("RX")!.GetValue(ScuDspTestState.Registers(scu)));
        Restore(scu, original);
        scu.Execute(4);
        Assert.Equal(7, ScuDspTestState.Registers(scu).GetType().GetField("RX")!.GetValue(ScuDspTestState.Registers(scu)));
    }

    [Fact]
    public void AcknowledgingOneSourcePreservesOthersAndAllowsNewRequest()
    {
        var bus = new ScuTestBus();
        using var scu = new Scu(bus, false);
        scu.Reset();
        scu.SendDrawEnd();
        scu.SendVBlankIn();
        uint status = scu.ReadLong(0xa4);
        scu.WriteLong(0xa4, status & ~1u);
        scu.WriteLong(0xa0, 0);
        Assert.Equal((0x4d, 2), Assert.Single(bus.Interrupts));
        scu.SendVBlankIn();
        Assert.Equal((0x40, 15), bus.Interrupts[^1]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(8)]
    [InlineData(12)]
    [InlineData(16)]
    [InlineData(20)]
    [InlineData(24)]
    [InlineData(28)]
    public void DmaInstructionsPreserveTransfersAndCycleBudgets(int operation)
    {
        foreach (bool timed in new[]
        {
            false,
            true
        }

        )
        {
            var aBus = new ScuTestBus();
            var bBus = new ScuTestBus();
            for (uint address = 0; address < 128; address += 4)
                aBus.WriteLong(0x1000 + address, 0xabc00000 + address);
            aBus.Memory.CopyTo(bBus.Memory, 0);
            using var a = new Scu(aBus, timed);
            using var b = new Scu(bBus, timed)
            {
                DspExecutionMode = ScuDspExecutionMode.X64
            };
            a.Reset();
            b.Reset();
            ScuDspTestState.Program(a, 0x98000400, 0x9c000800, 0xc0010003 | ((uint)operation << 10), 0, 0, 0xf8000000);
            object state = ScuDspTestState.Registers(a);
            var owner = ScuDspTestState.Owner(a);
        var md = (uint[, ])owner.GetType().GetField("MD")!.GetValue(owner)!;
            md[0, 0] = 3;
            md[0, 1] = 0x12345678;
            md[0, 2] = 0xabcdef01;
            md[3, 0] = 3;
            Restore(b, Capture(a));
            foreach (uint cycles in new uint[]
            {
                1,
                2,
                3,
                5,
                11,
                256
            }

            )
            {
                a.Execute(cycles);
                b.Execute(cycles);
                Assert.Equal(Capture(a), Capture(b));
                Assert.Equal(aBus.Memory, bBus.Memory);
                Assert.Equal(aBus.Interrupts, bBus.Interrupts);
            }
        }
    }

    [Fact]
    public void CompiledWarmBlocksAllocateNothingAndRemainInstanceLocal()
    {
        using var a = new Scu(new ScuTestBus(), false)
        {
            DspExecutionMode = ScuDspExecutionMode.X64
        };
        a.Reset();
        using var b = new Scu(new ScuTestBus(), false)
        {
            DspExecutionMode = ScuDspExecutionMode.X64
        };
        b.Reset();
        ScuDspTestState.Program(a, new uint[256]);
        ScuDspTestState.Program(b, 0x90000007, 0xf0000000);
        a.Execute(4096);
        long before = GC.GetAllocatedBytesForCurrentThread();
        a.Execute(4096);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(0, allocated);
        b.Execute(4);
        Assert.Equal(7, ScuDspTestState.Registers(b).GetType().GetField("RX")!.GetValue(ScuDspTestState.Registers(b)));
        Assert.NotEqual(Capture(a), Capture(b));
    }

    [Fact]
    public void ProgramDmaInvalidatesCodeAndPreservesTheAlreadyFetchedInstruction()
    {
        var aBus = new ScuTestBus();
        var bBus = new ScuTestBus();
        using var a = new Scu(aBus, true);
        using var b = new Scu(bBus, true)
        {
            DspExecutionMode = ScuDspExecutionMode.X64
        };
        a.Reset();
        b.Reset();
        foreach (var scu in new[]
        {
            a,
            b
        }

        )
        {
            ScuDspTestState.Program(scu, 0x90000007, 0xf0000000);
            scu.Execute(4);
            scu.WriteLong(0x80, 0x8000);
            scu.WriteLong(0x80, 0x10000);
            var queue = (Array)typeof(Scu).GetField("_dmaQueue", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scu)!;
            object item = queue.GetValue(0)!;
            void Set(string name, object value) => item.GetType().GetField(name)!.SetValue(item, value);
            Set("Status", 3);
            Set("IsDsp", 1);
            Set("DspDmaType", 3);
            Set("DspBank", 4);
            Set("Count", 1u);
            Set("DspOrigCount", 1u);
            Set("DspAddress", 0x1000u);
            Set("DspAdd", 2);
            Set("ProgramRamCounter", (byte)0);
            Set("Level", 3);
            queue.SetValue(item, 0);
        }

        aBus.WriteLong(0x1000, 0x90000009);
        bBus.WriteLong(0x1000, 0x90000009);
        a.Execute(2);
        b.Execute(2);
        Assert.Equal(Capture(a), Capture(b));
        Assert.Equal(7, ScuDspTestState.Registers(b).GetType().GetField("RX")!.GetValue(ScuDspTestState.Registers(b)));
        foreach (var scu in new[]
        {
            a,
            b
        }

        )
        {
            scu.WriteLong(0x80, 0x8000);
            scu.WriteLong(0x80, 0x10000);
            scu.Execute(2);
        }

        Assert.Equal(Capture(a), Capture(b));
        Assert.Equal(9, ScuDspTestState.Registers(b).GetType().GetField("RX")!.GetValue(ScuDspTestState.Registers(b)));
    }

    [Fact]
    public void EndInterruptCallbackObservesTheSameStateAndCanResetTheNativeCache()
    {
        var aBus = new ScuTestBus();
        var bBus = new ScuTestBus();
        using var a = new Scu(aBus, false);
        using var b = new Scu(bBus, false)
        {
            DspExecutionMode = ScuDspExecutionMode.X64
        };
        a.Reset();
        b.Reset();
        a.WriteLong(0xa0, 0);
        b.WriteLong(0xa0, 0);
        ScuDspTestState.Program(a, 0x90000007, 0xf8000000);
        ScuDspTestState.Program(b, 0x90000007, 0xf8000000);
        byte[]? first = null, second = null;
        aBus.InterruptCallback = (_, _) =>
        {
            first = Capture(a);
            a.Reset();
        };
        bBus.InterruptCallback = (_, _) =>
        {
            second = Capture(b);
            b.Reset();
        };
        a.Execute(64);
        b.Execute(64);
        Assert.NotNull(first);
        Assert.Equal(first, second);
        Assert.Equal(Capture(a), Capture(b));
    }
    private static T PrivateField<T>(object owner, string name)
        => (T)owner.GetType().GetField(name,
            BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(owner)!;

    private static J.ExecutionEngine PortableEngine(Scu scu)
    {
        object? frontend = typeof(Scu).GetField("_dspPortable",
            BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scu);
        if (frontend is null)
        {
            typeof(Scu).GetMethod("ExecuteDspCompiled",
                BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(scu, [0u, 0]);
            frontend = typeof(Scu).GetField("_dspPortable",
                BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scu);
        }
        Assert.NotNull(frontend);
        return PrivateField<J.ExecutionEngine>(frontend!, "_engine");
    }

    private static J.Key PortableKey(byte address, int length)
    {
        int shift = (int)typeof(Scu).GetField("DspPortableLengthShift",
            BindingFlags.Static | BindingFlags.NonPublic)!.GetRawConstantValue()!;
        return new(address, (ulong)length << shift, 0);
    }

    private static J.BlockBinding CompilePortable(Scu scu, byte address, int length)
    {
        J.ExecutionEngine engine = PortableEngine(scu);
        J.BindingRegistry bindings = PrivateField<J.BindingRegistry>(engine, "_bindings");
        J.Key key = PortableKey(address, length);
        if (bindings.TryGet(key, out J.BlockBinding? existing)) return existing!;
        J.IFrontend frontend = PrivateField<J.IFrontend>(engine, "_frontend");
        J.CaptureResult capture = frontend.Capture(key);
        Assert.Equal(J.CaptureStatus.Ready, capture.Status);
        Assert.NotNull(capture.Block);
        J.NativeMemoryKernel memory = PrivateField<J.NativeMemoryKernel>(engine, "_memory");
        var identity = new J.CodeIdentity(frontend.Contract,
            PrivateField<Native.Target>(engine, "_target"),
            PrivateField<J.CodeOptions>(engine, "_options"), memory.Layouts, capture.Block!);
        Native.SharedCodeCache<J.CodeIdentity> cache =
            PrivateField<Native.SharedCodeCache<J.CodeIdentity>>(engine, "_code");
        // Install consomme la lease, y compris si l’installation échoue.
        var lease = cache.Acquire(identity);
        Assert.True(bindings.Install(PrivateField<ulong>(engine, "_generation"),
            identity, lease, out J.BlockBinding? installed));
        Assert.NotNull(installed);
        return installed!;
    }

    private static J.BlockBinding? FindPortable(Scu scu, byte address, int length)
    {
        var bindings = PrivateField<J.BindingRegistry>(PortableEngine(scu), "_bindings");
        return bindings.TryGet(PortableKey(address, length), out var binding) ? binding : null;
    }

}
