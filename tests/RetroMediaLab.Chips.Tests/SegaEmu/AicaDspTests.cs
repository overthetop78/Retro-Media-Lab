using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Xunit.Abstractions;

namespace RetroMediaLab.Chips.Tests.SegaEmu;

[Collection("AICA hardware")]
public sealed unsafe class AicaDspTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void MemoryReadsRespectLinearFlagWithoutChangingCompressedMode(bool native, bool linear)
    {
        using var context = new AicaTestContext();
        output.WriteLine($"Process architecture={RuntimeInformation.ProcessArchitecture}; pointer bytes={IntPtr.Size}; native={native}; NOFL={linear}");
        bool previous = AicaDsp.UseDynarec;
        try
        {
            AicaDsp.UseDynarec = native;
            IEnumerable<ushort> words = Enumerable.Range(0, 2).SelectMany(sign =>
                Enumerable.Range(0, 16).SelectMany(exponent => new ushort[]
                {
                    (ushort)((sign << 15) | (exponent << 11)),
                    (ushort)((sign << 15) | (exponent << 11) | 1),
                    (ushort)((sign << 15) | (exponent << 11) | 0x7fe),
                    (ushort)((sign << 15) | (exponent << 11) | 0x7ff)
                }));
            if (!linear) words = Enumerable.Range(0, 65536).Select(value => (ushort)value);
            ResetProgram();
            uint* read = AicaMemory.DspData->MPRO + 4; // Step 1, odd RAM request.
            read[2] = 0xa000; // TABLE | MRD.
            read[3] = linear ? 0x8000u : 0u;
            AicaMemory.DspData->MPRO[3 * 4 + 1] = 0x40; // IWT at step 3, IWA 0.
            foreach (ushort raw in words)
            {
                *(ushort*)AicaInterface.Ram = raw;
                AicaDsp.Step();
                int expected = linear ? unchecked((short)raw) << 8 : AicaDsp.Unpack(raw);
                Assert.Equal(expected, ((AicaDsp.DspState*)AicaDsp.StateAddress)->MEMS[0]);
            }
        }
        finally { AicaDsp.UseDynarec = previous; }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void MemoryWritesRespectLinearFlagWithoutChangingCompressedMode(bool native, bool linear)
    {
        using var context = new AicaTestContext();
        output.WriteLine($"Process architecture={RuntimeInformation.ProcessArchitecture}; pointer bytes={IntPtr.Size}; native={native}; NOFL={linear}");
        bool previous = AicaDsp.UseDynarec;
        try
        {
            AicaDsp.UseDynarec = native;
            var values = new ushort[] { 0, 1, 0x7fff, 0x8000, 0xffff }
                .Select(raw => (unchecked((short)raw) << 8) | 0x55)
                .Concat(new[] { -8388608, -1, 0, 1, 8388607 })
                .Concat(Enumerable.Range(0, 23).SelectMany(bit =>
                    new[] { 1 << bit, (1 << bit) - 1, -(1 << bit), -(1 << bit) + 1 })).Distinct();
            foreach (int value in values)
            {
                ResetProgram();
                for (int i = 0; i < 128; i++) ((AicaDsp.DspState*)AicaDsp.StateAddress)->TEMP[i] = value;
                AicaMemory.DspData->MPRO[1] = 0x2000; // Zero coefficient, accumulator receives TEMP.
                uint* write = AicaMemory.DspData->MPRO + 4;
                write[2] = 0xc030; // TABLE | MWT | SHIFT=3.
                write[3] = linear ? 0x8000u : 0u;
                *(ushort*)AicaInterface.Ram = 0x1234;
                AicaDsp.Step();
                ushort expectedWord = linear ? unchecked((ushort)(value >> 8)) : AicaDsp.Pack(value);
                Assert.Equal(expectedWord, *(ushort*)AicaInterface.Ram);
            }
        }
        finally { AicaDsp.UseDynarec = previous; }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RestoreRebuildsCodeForRestoredProgramAndRing(bool rollback)
    {
        using var context = new AicaTestContext();
        bool previous = AicaDsp.UseDynarec;
        try
        {
            AicaDsp.UseDynarec = true;
            ResetProgram();
            uint* program = AicaMemory.DspData->MPRO;
            program[4 + 2] = 0xa000;
            program[4 + 3] = 0x8000;
            program[12 + 1] = 0x40;
            *(ushort*)AicaInterface.Ram = 0x1111;
            byte[] registers = AicaMemory.RegisterBytes.ToArray();
            using var state = new MemoryStream();
            using (var writer = new BinaryWriter(state, System.Text.Encoding.UTF8, true)) AicaDsp.State.Serialize(writer);
            AicaDsp.Step();
            Assert.Equal(0x111100, ((AicaDsp.DspState*)AicaDsp.StateAddress)->MEMS[0]);

            ResetProgram();
            AicaDsp.State.RBP = 0x1000;
            AicaDsp.State.RBL = 0x3fff;
            program[4 + 2] = 0xa000;
            program[4 + 3] = 0x8000;
            program[12 + 1] = 0x42; // Different IWA and different compiled ring parameters.
            *(ushort*)(AicaInterface.Ram + 0x1000) = 0x2222;
            AicaDsp.Step();
            Assert.Equal(0x222200, ((AicaDsp.DspState*)AicaDsp.StateAddress)->MEMS[1]);

            registers.CopyTo(AicaMemory.RegisterBytes);
            state.Position = 0;
            using (var reader = new BinaryReader(state, System.Text.Encoding.UTF8, true)) AicaDsp.State.Deserialize(reader, 851, rollback);
            Assert.True(AicaDsp.State.Dirty);
            AicaDsp.Step();
            Assert.Equal(0x111100, ((AicaDsp.DspState*)AicaDsp.StateAddress)->MEMS[0]);
            Assert.Equal(0, ((AicaDsp.DspState*)AicaDsp.StateAddress)->MEMS[1]);
        }
        finally { AicaDsp.UseDynarec = previous; }
    }

    [Fact]
    public void DspInvalidatesOnlyForChangedRingOrProgramWords()
    {
        using var context = new AicaTestContext();
        ResetProgram();
        AicaMemory.WriteRegisterInternal(0x2804u, (ushort)0);
        AicaDsp.State.Dirty = false;
        AicaMemory.WriteRegisterInternal(0x2804u, (ushort)0);
        Assert.False(AicaDsp.State.Dirty);
        AicaMemory.WriteRegisterInternal(0x2804u, (byte)0);
        Assert.False(AicaDsp.State.Dirty);
        AicaMemory.WriteRegisterInternal(0x2804u, (ushort)0x101);
        Assert.True(AicaDsp.State.Dirty);
        Assert.Equal((8192u << (int)AicaMemory.CommonData->RBL) - 1, AicaDsp.State.RBL);
        Assert.Equal((AicaMemory.CommonData->RBP * 2048u) & AicaInterface.RamMask, AicaDsp.State.RBP);
        AicaDsp.State.Dirty = false;
        AicaMemory.WriteRegisterInternal(0x3400u, (byte)0);
        Assert.False(AicaDsp.State.Dirty);
        AicaMemory.WriteRegisterInternal(0x3400u, (byte)1); // Still participates in whole-program stopped/zero detection.
        Assert.True(AicaDsp.State.Dirty);
        AicaDsp.State.Dirty = false;
        AicaMemory.WriteRegisterInternal(0x3400u, (byte)1);
        Assert.False(AicaDsp.State.Dirty);
        AicaMemory.WriteRegisterInternal(0x3404u, (ushort)0x8040);
        Assert.True(AicaDsp.State.Dirty);
        AicaDsp.State.Dirty = false;
        AicaMemory.WriteRegisterInternal(0x3404u, (ushort)0x8040);
        Assert.False(AicaDsp.State.Dirty);
    }

    [Fact]
    public void NativeCodeCacheFitsAFullProgramWithMemoryAndAllSideEffects()
    {
        using var context = new AicaTestContext();
        output.WriteLine($"Process architecture={RuntimeInformation.ProcessArchitecture}; pointer bytes={IntPtr.Size}");
        bool previous = AicaDsp.UseDynarec;
        try
        {
            ResetProgram();
            uint* program = AicaMemory.DspData->MPRO;
            for (int step = 0; step < 128; step++)
            {
                program[step * 4] = 0xfffe; // TEMP read/write.
                program[step * 4 + 1] = 0x77fe; // MIXS input, IWT, YSEL3, independent TEMP for X.
                program[step * 4 + 2] = 0xffcc; // MRD/MWT, clamp, FRCL/YRL/ADRL/EWT, negated TEMP B.
                program[step * 4 + 3] = 0x7f80; // Compressed memory, MADRS63 plus address register and one.
            }
            AicaDsp.UseDynarec = true;
            AicaDsp.Step();
            Assert.False(AicaDsp.State.Dirty);
            Assert.False(AicaDsp.State.Stopped);
        }
        finally { AicaDsp.UseDynarec = previous; }
    }

    private static void ResetProgram()
    {
        AicaDsp.State = default;
        AicaDsp.State.RBL = 0x7fff;
        AicaDsp.State.MDEC_CT = 1;
        AicaDsp.State.Dirty = true;
        new Span<byte>(AicaMemory.DspData, sizeof(AicaDspData)).Clear();
    }

    [Theory]
    [InlineData(Architecture.X86, "X86")]
    [InlineData(Architecture.X64, "X64")]
    [InlineData(Architecture.Arm, "Interpreter")]
    [InlineData(Architecture.Arm64, "Interpreter")]
    public void BackendSelectionNeverTreatsArmAsX64(Architecture architecture, string expected)
    {
        var select = typeof(AicaDsp).GetMethod("SelectBackend", BindingFlags.NonPublic | BindingFlags.Static)!;
        Assert.Equal(expected, select.Invoke(null, [architecture])!.ToString());
    }

    [Fact]
    public void NativeEntryRejectsAnUncompiledProgram()
    {
        using var context = new AicaTestContext();
        if (RuntimeInformation.ProcessArchitecture == Architecture.X86)
            Assert.Throws<InvalidOperationException>(AicaDsp.RunStepX86);
        else
            Assert.Throws<InvalidOperationException>(AicaDsp.RunStepX64);
    }

#if SH4_NO_RWX_PAGES
    [Fact]
    public void NativeMappingHasSeparateReadWriteAndExecuteViews()
    {
        using var context = new AicaTestContext();
        string prefix = RuntimeInformation.ProcessArchitecture == Architecture.X86 ? "_x86" : "_x64";
        nint offset = (nint)typeof(AicaDsp).GetField(prefix + "ExecutableOffset", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        Assert.NotEqual((nint)0, offset);
        output.WriteLine($"Separate RW/RX mapping: architecture={RuntimeInformation.ProcessArchitecture}, offset={offset}");
    }
#endif
}
