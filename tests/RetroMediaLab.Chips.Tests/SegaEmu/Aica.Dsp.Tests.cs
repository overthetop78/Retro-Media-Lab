using RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Xunit.Abstractions;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Tests.SegaEmu;

[Collection("AICA hardware")]
public sealed unsafe class AicaDspTests(ITestOutputHelper output) : IDisposable
{
    private readonly AicaTestContext _context = new();
    public void Dispose() => _context.Dispose();
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void MemoryReadsRespectLinearFlagWithoutChangingCompressedMode(bool native, bool linear)
    {
        var context = _context;
        output.WriteLine($"Process architecture={RuntimeInformation.ProcessArchitecture}; pointer bytes={IntPtr.Size}; native={native}; NOFL={linear}");
        bool previous = _context.Core.Dsp.UseDynarec;
        try
        {
            _context.Core.Dsp.UseDynarec = native;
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
            uint* read = _context.Core.Memory.DspData->MPRO + 4; // Step 1, odd RAM request.
            read[2] = 0xa000; // TABLE | MRD.
            read[3] = linear ? 0x8000u : 0u;
            _context.Core.Memory.DspData->MPRO[3 * 4 + 1] = 0x40; // IWT at step 3, IWA 0.
            foreach (ushort raw in words)
            {
                *(ushort*)_context.Core.Port.Ram = raw;
                _context.Core.Dsp.Step();
                int expected = linear ? unchecked((short)raw) << 8 : AicaDsp.Unpack(raw);
                Assert.Equal(expected, ((AicaDsp.DspState*)_context.Core.Dsp.StateAddress)->MEMS[0]);
            }
        }
        finally { _context.Core.Dsp.UseDynarec = previous; }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void MemoryWritesRespectLinearFlagWithoutChangingCompressedMode(bool native, bool linear)
    {
        var context = _context;
        output.WriteLine($"Process architecture={RuntimeInformation.ProcessArchitecture}; pointer bytes={IntPtr.Size}; native={native}; NOFL={linear}");
        bool previous = _context.Core.Dsp.UseDynarec;
        try
        {
            _context.Core.Dsp.UseDynarec = native;
            var values = new ushort[] { 0, 1, 0x7fff, 0x8000, 0xffff }
                .Select(raw => (unchecked((short)raw) << 8) | 0x55)
                .Concat(new[] { -8388608, -1, 0, 1, 8388607 })
                .Concat(Enumerable.Range(0, 23).SelectMany(bit =>
                    new[] { 1 << bit, (1 << bit) - 1, -(1 << bit), -(1 << bit) + 1 })).Distinct();
            foreach (int value in values)
            {
                ResetProgram();
                for (int i = 0; i < 128; i++) ((AicaDsp.DspState*)_context.Core.Dsp.StateAddress)->TEMP[i] = value;
                _context.Core.Memory.DspData->MPRO[1] = 0x2000; // Zero coefficient, accumulator receives TEMP.
                uint* write = _context.Core.Memory.DspData->MPRO + 4;
                write[2] = 0xc030; // TABLE | MWT | SHIFT=3.
                write[3] = linear ? 0x8000u : 0u;
                *(ushort*)_context.Core.Port.Ram = 0x1234;
                _context.Core.Dsp.Step();
                ushort expectedWord = linear ? unchecked((ushort)(value >> 8)) : AicaDsp.Pack(value);
                Assert.Equal(expectedWord, *(ushort*)_context.Core.Port.Ram);
            }
        }
        finally { _context.Core.Dsp.UseDynarec = previous; }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RestoreRebuildsCodeForRestoredProgramAndRing(bool rollback)
    {
        var context = _context;
        bool previous = _context.Core.Dsp.UseDynarec;
        try
        {
            _context.Core.Dsp.UseDynarec = true;
            ResetProgram();
            uint* program = _context.Core.Memory.DspData->MPRO;
            program[4 + 2] = 0xa000;
            program[4 + 3] = 0x8000;
            program[12 + 1] = 0x40;
            *(ushort*)_context.Core.Port.Ram = 0x1111;
            byte[] registers = _context.Core.Memory.RegisterBytes.ToArray();
            using var state = new MemoryStream();
            using (var writer = new BinaryWriter(state, System.Text.Encoding.UTF8, true)) _context.Core.Dsp.State.Serialize(writer);
            _context.Core.Dsp.Step();
            Assert.Equal(0x111100, ((AicaDsp.DspState*)_context.Core.Dsp.StateAddress)->MEMS[0]);

            ResetProgram();
            _context.Core.Dsp.State.RBP = 0x1000;
            _context.Core.Dsp.State.RBL = 0x3fff;
            program[4 + 2] = 0xa000;
            program[4 + 3] = 0x8000;
            program[12 + 1] = 0x42; // Different IWA and ring parameters.
            *(ushort*)(_context.Core.Port.Ram + 0x1000) = 0x2222;
            _context.Core.Dsp.Step();
            Assert.Equal(0x222200, ((AicaDsp.DspState*)_context.Core.Dsp.StateAddress)->MEMS[1]);

            registers.CopyTo(_context.Core.Memory.RegisterBytes);
            state.Position = 0;
            using (var reader = new BinaryReader(state, System.Text.Encoding.UTF8, true)) _context.Core.Dsp.State.Deserialize(reader);
            Assert.True(_context.Core.Dsp.State.Dirty);
            _context.Core.Dsp.Step();
            Assert.Equal(0x111100, ((AicaDsp.DspState*)_context.Core.Dsp.StateAddress)->MEMS[0]);
            Assert.Equal(0, ((AicaDsp.DspState*)_context.Core.Dsp.StateAddress)->MEMS[1]);
        }
        finally { _context.Core.Dsp.UseDynarec = previous; }
    }

    [Fact]
    public void DspInvalidatesOnlyForChangedProgramWords()
    {
        var context = _context;
        ResetProgram();
        _context.Core.Memory.WriteRegisterInternal(0x2804u, (ushort)0);
        _context.Core.Dsp.State.Dirty = false;
        _context.Core.Memory.WriteRegisterInternal(0x2804u, (ushort)0);
        Assert.False(_context.Core.Dsp.State.Dirty);
        _context.Core.Memory.WriteRegisterInternal(0x2804u, (byte)0);
        Assert.False(_context.Core.Dsp.State.Dirty);
        _context.Core.Memory.WriteRegisterInternal(0x2804u, (ushort)0x101);
        Assert.False(_context.Core.Dsp.State.Dirty);
        Assert.Equal((8192u << (int)_context.Core.Memory.CommonData->RBL) - 1, _context.Core.Dsp.State.RBL);
        Assert.Equal((_context.Core.Memory.CommonData->RBP * 2048u) & _context.Core.Port.RamMask, _context.Core.Dsp.State.RBP);
        _context.Core.Dsp.State.Dirty = false;
        _context.Core.Memory.WriteRegisterInternal(0x3400u, (byte)0);
        Assert.False(_context.Core.Dsp.State.Dirty);
        _context.Core.Memory.WriteRegisterInternal(0x3400u, (byte)1); // Still participates in whole-program stopped/zero detection.
        Assert.True(_context.Core.Dsp.State.Dirty);
        _context.Core.Dsp.State.Dirty = false;
        _context.Core.Memory.WriteRegisterInternal(0x3400u, (byte)1);
        Assert.False(_context.Core.Dsp.State.Dirty);
        _context.Core.Memory.WriteRegisterInternal(0x3404u, (ushort)0x8040);
        Assert.True(_context.Core.Dsp.State.Dirty);
        _context.Core.Dsp.State.Dirty = false;
        _context.Core.Memory.WriteRegisterInternal(0x3404u, (ushort)0x8040);
        Assert.False(_context.Core.Dsp.State.Dirty);
    }

    [Fact]
    public void NativeCodeCacheFitsAFullProgramWithMemoryAndAllSideEffects()
    {
        var context = _context;
        output.WriteLine($"Process architecture={RuntimeInformation.ProcessArchitecture}; pointer bytes={IntPtr.Size}");
        bool previous = _context.Core.Dsp.UseDynarec;
        try
        {
            ResetProgram();
            uint* program = _context.Core.Memory.DspData->MPRO;
            for (int step = 0; step < 128; step++)
            {
                program[step * 4] = 0xfffe; // TEMP read/write.
                program[step * 4 + 1] = 0x77fe; // MIXS input, IWT, YSEL3, independent TEMP for X.
                program[step * 4 + 2] = 0xffcc; // MRD/MWT, clamp, FRCL/YRL/ADRL/EWT, negated TEMP B.
                program[step * 4 + 3] = 0x7f80; // Compressed memory, MADRS63 plus address register and one.
            }
            _context.Core.Dsp.UseDynarec = true;
            _context.Core.Dsp.Step();
            Assert.False(_context.Core.Dsp.State.Dirty);
            Assert.False(_context.Core.Dsp.State.Stopped);
        }
        finally { _context.Core.Dsp.UseDynarec = previous; }
    }

    private void ResetProgram()
    {
        _context.Core.Dsp.State = default;
        _context.Core.Dsp.State.RBL = 0x7fff;
        _context.Core.Dsp.State.MDEC_CT = 1;
        _context.Core.Dsp.State.Dirty = true;
        new Span<byte>(_context.Core.Memory.DspData, sizeof(AicaDspData)).Clear();
    }

    private static object? Frontend(AicaDsp dsp)
        => typeof(AicaDsp).GetField("_portable", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(dsp);

    [Fact]
    public void BackendMatchesTheProcessArchitecture()
    {
        if (RuntimeInformation.ProcessArchitecture == Architecture.Arm)
        {
            var error = Record.Exception(() => { _context.Core.Dsp.UseDynarec = true; });
            Assert.IsAssignableFrom<RetroMediaLab.Chips.Common.Dynarec.IDynarecDiagnostic>(error);
            return;
        }
        var backend = Dynarec.CreateBackend();
        Assert.Equal(RuntimeInformation.ProcessArchitecture.ToString(), backend.Target.Architecture.ToString());
    }

    [Fact]
    public void EmptyProgramDoesNotEnterNativeCode()
    {
        ResetProgram();
        var dsp = _context.Core.Dsp;
        dsp.UseDynarec = true;
        dsp.Step();
        Assert.True(dsp.State.Stopped);
        Assert.Null(Frontend(dsp));
    }

    [Fact]
    public void NativeRingUpdatesTakeEffectWithoutReplacingTheProgram()
    {
        var core = _context.Core;
        var dsp = core.Dsp;
        dsp.UseDynarec = true;
        ResetProgram();
        core.Memory.WriteRegisterInternal(0x2804u, (ushort)0);
        var data = core.Memory.DspData;
        data->MADRS[0] = 8192;
        data->MPRO[6] = 0x2000; // Read at (MADRS[0] + MDEC_CT) & RBL.
        data->MPRO[7] = 0x8000; // Linear samples.
        data->MPRO[13] = 0x40; // Write the sample to MEMS[0].
        *(ushort*)(core.Port.Ram + 2) = 0x1111;
        *(ushort*)(core.Port.Ram + 2048 + 8193 * 2) = 0x2222;
        dsp.Step();
        Assert.Equal(0x111100, dsp.State.MEMS[0]);

        var frontend = Frontend(dsp)!;
        var generation = frontend.GetType().GetField("_programGeneration", BindingFlags.NonPublic | BindingFlags.Instance)!;
        object before = generation.GetValue(frontend)!;
        foreach (bool expanded in new[] { true, false })
        {
            core.Memory.WriteRegisterInternal(0x2804u, expanded ? (ushort)0x2001 : (ushort)0);
            dsp.State.MDEC_CT = 1;
            dsp.Step();
            Assert.Equal(expanded ? 0x222200 : 0x111100, dsp.State.MEMS[0]);
        }
        Assert.Same(frontend, Frontend(dsp));
        Assert.Equal(before, generation.GetValue(frontend));

        core.Memory.WriteRegisterInternal(0x3434u, (ushort)0x42); // Target MEMS[1] instead.
        dsp.State.MDEC_CT = 1;
        dsp.Step();
        Assert.Equal(0x111100, dsp.State.MEMS[1]);
        Assert.NotEqual(before, generation.GetValue(frontend));
    }

#if SH4_NO_RWX_PAGES
    [Fact]
    public void NativeMappingHasSeparateReadWriteAndExecuteViews()
    {
        var context = _context;
        string prefix = RuntimeInformation.ProcessArchitecture == Architecture.X86 ? "_x86" : "_x64";
        nint offset = (nint)typeof(AicaDsp).GetField(prefix + "ExecutableOffset", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        Assert.NotEqual((nint)0, offset);
        output.WriteLine($"Separate RW/RX mapping: architecture={RuntimeInformation.ProcessArchitecture}, offset={offset}");
    }
#endif
}
