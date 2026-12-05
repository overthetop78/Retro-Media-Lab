using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Controllers.Sega.CD;
using System.Reflection;
using RetroMediaLab.Chips.Audio.Yamaha.SCSP;

namespace RetroMediaLab.Chips.Tests.SegaEmu;

public sealed class ScspHardwareTests
{
    private static object PipelineSlot(Scsp chip) =>
        ((Array)typeof(Scsp).GetField("_slots", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(chip)!).GetValue(0)!;

    private static void SlotValue(object slot, string part, string name, object value)
    {
        FieldInfo owner = slot.GetType().GetField(part)!;
        object data = owner.GetValue(slot)!;
        data.GetType().GetField(name)!.SetValue(data, value);
        owner.SetValue(slot, data);
    }

    private static T SlotValue<T>(object slot, string part, string name)
    {
        object data = slot.GetType().GetField(part)!.GetValue(slot)!;
        return (T)data.GetType().GetField(name)!.GetValue(data)!;
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void ZeroLfoDepthIsNeutralAndDoesNotStopItsPhase(int shape)
    {
        Scsp chip = new(new Scsp.RegisterConnections(() => { }, () => 255), true);
        Scsp? control = null;
        try
        {
            control = new(new Scsp.RegisterConnections(() => { }, () => 255), true);
            object slot = PipelineSlot(chip), other = PipelineSlot(control);
            string[] pitchNames = ["_plfoSawTable", "_plfoSquareTable", "_plfoTriTable", "_plfoNoiseTable"];
            string[] amplitudeNames = ["_alfoSawTable", "_alfoSquareTable", "_alfoTriTable", "_alfoNoiseTable"];
            var pitch = (sbyte[])typeof(Scsp).GetField(pitchNames[shape], BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(chip)!;
            var amplitude = (byte[])typeof(Scsp).GetField(amplitudeNames[shape], BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(chip)!;
            var op1 = typeof(Scsp).GetMethod("Op1", BindingFlags.NonPublic | BindingFlags.Instance)!;
            var op5 = typeof(Scsp).GetMethod("Op5", BindingFlags.NonPublic | BindingFlags.Instance)!;
            var op7 = typeof(Scsp).GetMethod("Op7", BindingFlags.NonPublic | BindingFlags.Instance)!;
            var volume = typeof(Scsp).GetMethod("ApplyVolume", BindingFlags.NonPublic | BindingFlags.Instance)!;
            SlotValue(slot, "State", "Attenuation", (ushort)0);
            for (int depth = 0; depth < 8; depth++)
            {
                chip.WriteWord(18, (ushort)((shape << 8) | (depth << 5) | (shape << 3) | depth));
                for (uint phase = 0; phase < 256; phase++)
                {
                    SlotValue(slot, "State", "LfoCounter", 1u);
                    SlotValue(slot, "State", "LfoPos", phase);
                    SlotValue(slot, "State", "WaveformPhaseValue", 0);
                    op1.Invoke(chip, new[] { slot });
                    int modulation = depth == 0 ? 0 : (pitch[phase] << depth) >> 2;
                    Assert.Equal(unchecked((int)(0x40000u + (uint)modulation)), SlotValue<int>(slot, "State", "WaveformPhaseValue"));
                    int attenuation = depth == 0 ? 0 : ((amplitude[phase] + 1) >> (7 - depth)) << 1;
                    short expected = (short)volume.Invoke(chip, new object[] { (ushort)0, (ushort)attenuation, (short)32767 })!;
                    SlotValue(slot, "State", "Output", (short)32767);
                    op5.Invoke(chip, new[] { slot });
                    Assert.Equal(expected, SlotValue<short>(slot, "State", "Output"));
                }
            }
            chip.WriteWord(18, (ushort)((shape << 8) | (shape << 3)));
            control.WriteWord(18, (ushort)((shape << 8) | (1 << 5) | (shape << 3) | 1));
            foreach (object value in new[] { slot, other })
            {
                SlotValue(value, "State", "Attenuation", (ushort)0);
                SlotValue(value, "State", "LfoCounter", 0u);
                SlotValue(value, "State", "LfoPos", 0u);
            }
            for (int i = 0; i < 1024; i++)
            {
                op1.Invoke(chip, new[] { slot }); op1.Invoke(control, new[] { other });
                op7.Invoke(chip, new[] { slot }); op7.Invoke(control, new[] { other });
                Assert.Equal(SlotValue<uint>(other, "State", "LfoCounter"), SlotValue<uint>(slot, "State", "LfoCounter"));
                Assert.Equal(SlotValue<uint>(other, "State", "LfoPos"), SlotValue<uint>(slot, "State", "LfoPos"));
            }
            Assert.NotEqual(0u, SlotValue<uint>(slot, "State", "LfoPos"));
        }
        finally
        {
            try { control?.Dispose(); }
            finally { chip.Dispose(); }
        }
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(256, 127)]
    public void AttackSaturatesAtZeroAndPreservesOrdinarySteps(int initial, int expected)
    {
        Scsp chip = Create(scsp2: false);
        try
        {
            object slot = PipelineSlot(chip);
            chip.WriteWord(8, 31);
            chip.WriteWord(10, 15 << 10);
            SlotValue(slot, "State", "Attenuation", (ushort)initial);
            SlotValue(slot, "State", "SampleCounter", 2u);
            object attack = Enum.ToObject(slot.GetType().GetField("State")!.FieldType.GetField("Envelope")!.FieldType, 0);
            SlotValue(slot, "State", "Envelope", attack);
            typeof(Scsp).GetMethod("Op4", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(chip, new[] { slot });
            Assert.Equal((ushort)expected, SlotValue<ushort>(slot, "State", "Attenuation"));
            Assert.Equal(expected == 0 ? 1 : 0, Convert.ToInt32(SlotValue<object>(slot, "State", "Envelope")));
        }
        finally { chip.Dispose(); }
    }

    [Fact]
    public void MednafenSendsRetainLowBitsAndReachTheDspOnTheNextSample()
    {
        byte[] ram = new byte[0x80000];
        Scsp.Dsp dsp = new(ram);
        Scsp.Accurate generator = new(ram, dsp);
        generator.SetMasterVolume(15);
        generator.WriteSlotWord(0, 0x300); // zero source XOR 0x7FFF
        generator.WriteSlotWord(12, 0x100); // direct sound bypasses attenuation
        generator.WriteSlotWord(20, 1); // MIXS0, send level 1
        generator.WriteSlotWord(22, 7 << 5); // EFREG0 -> both outputs
        dsp.SetCoefficient(0xFFF, 0);
        dsp.SetMpro((0x20ul << 38) | (1ul << 47) | (1ul << 45), 126);
        dsp.SetMpro(1ul << 28, 127);
        generator.RunSample(0, 0, 0, 0, 0, out short left, out short right);
        Assert.Equal((0, 0), ((int)left, (int)right));
        uint send = (32767u << 4) >> 6;
        Assert.Equal((int)send, DspField<int[]>(dsp, "Mixs")[0]);
        Assert.Equal(0u, dsp.GetEffectOut(0));
        generator.RunSample(0, 0, 0, 0, 0, out left, out right);
        int expected = (int)(((long)(send << 4) * 0xFFF) >> 12) >> 8;
        Assert.Equal((expected, expected), ((int)left, (int)right));
        Assert.Equal((int)send, DspField<int[]>(dsp, "Mixs")[0]);
    }

    [Fact]
    public void MednafenStackUsesBothHalvesAndHonorsWriteInhibit()
    {
        byte[] ram = new byte[0x80000];
        Scsp.Dsp dsp = new(ram);
        Scsp.Accurate generator = new(ram, dsp);
        generator.WriteSlotWord(0, 0x700); // zero source XOR 0xFFFF
        generator.WriteSlotWord(12, 0x100);
        var stack = (ushort[])typeof(Scsp.Accurate).GetField("_soundStack", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(generator)!;
        generator.RunSample(0, 0, 0, 0, 0, out _, out _);
        Assert.Equal(0xFFFF, stack[0]);
        Assert.Equal(0, stack[32]);
        generator.WriteSlotWord(0, 0x100);
        generator.RunSample(0, 0, 0, 0, 0, out _, out _);
        Assert.Equal(0xFFFF, stack[0]);
        Assert.Equal(0, stack[32]);
        generator.RunSample(0, 0, 0, 0, 0, out _, out _);
        Assert.Equal(0, stack[0]);
        stack[32] = 0x1234;
        generator.WriteSlotWord(0, 0x700);
        generator.WriteSlotWord(12, 0x300); // STWINH plus direct sound
        generator.RunSample(0, 0, 0, 0, 0, out _, out _);
        Assert.Equal(0x1234, stack[32]);
    }

    [Fact]
    public void DspMix20RetainsFractionalSendsWithoutChangingTheOldInputContract()
    {
        Scsp.Dsp dsp = new(new byte[0x80000]);
        dsp.AccumulateMix20(0, 7);
        Assert.Equal(7, DspField<int[]>(dsp, "Mixs")[0]);
        dsp.SetMix(0, 1);
        Assert.Equal(23, DspField<int[]>(dsp, "Mixs")[0]);
        dsp.AccumulateMix20(0, 0xFFFFF);
        Assert.Equal(22, DspField<int[]>(dsp, "Mixs")[0]);
    }

    private static object DspStateOf(Scsp.Dsp dsp) =>
        typeof(Scsp.Dsp).GetField("_dsp", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(dsp)!;

    private static T DspField<T>(Scsp.Dsp dsp, string name)
    {
        object state = DspStateOf(dsp);
        return (T)state.GetType().GetField(name)!.GetValue(state)!;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DspPendingMemoryTransferSurvivesAZeroProgramAtTheNextSample(bool write)
    {
        byte[] ram = new byte[0x80000];
        ram[0] = 0x34; ram[1] = 0x12;
        Scsp.Dsp dsp = new(ram);
        ulong instruction = (1ul << 31) | (1ul << 8) | (1ul << (write ? 30 : 29));
        dsp.SetMpro(instruction, 127);
        dsp.Execute();
        Assert.Equal(write ? 1 : 0, DspField<int>(dsp, "NeedWrite"));
        Assert.Equal(write ? 0 : 2, DspField<int>(dsp, "NeedRead"));
        Assert.Equal(0x1234, BitConverter.ToUInt16(ram, 0));
        dsp.SetMpro(0, 127);
        dsp.Execute();
        Assert.Equal(0, DspField<int>(dsp, "NeedRead"));
        Assert.Equal(0, DspField<int>(dsp, "NeedWrite"));
        if (write) Assert.Equal(0, BitConverter.ToUInt16(ram, 0));
        else Assert.Equal(0x123400u, DspField<uint>(dsp, "MrdValue"));
    }

    [Fact]
    public void DspResetRemovesPendingTransfersAndTheOldProgram()
    {
        byte[] ram = new byte[0x80000];
        ram[0] = 0x34; ram[1] = 0x12;
        Scsp.Dsp dsp = new(ram);
        dsp.SetMpro((1ul << 31) | (1ul << 8) | (1ul << 30), 127);
        dsp.Execute();
        Assert.Equal(1, DspField<int>(dsp, "NeedWrite"));
        dsp.Reset();
        dsp.Execute();
        Assert.Equal(0, DspField<int>(dsp, "NeedWrite"));
        Assert.Equal(0, DspField<int>(dsp, "NeedRead"));
        Assert.All(DspField<ulong[]>(dsp, "Mpro"), word => Assert.Equal(0ul, word));
        Assert.Equal(0x1234, BitConverter.ToUInt16(ram, 0));
    }

    private delegate void ExternalMixer(Span<int> left, Span<int> right);

    [Theory]
    [InlineData(352796)]
    [InlineData(352805)]
    [InlineData(705609)]
    public void MpegCircularInputPreservesTheLatestBytesAndWrapsStereoFrames(int length)
    {
        const int capacity = 2 * 75 * 2352;
        byte[] source = new byte[length];
        for (int i = 0; i < source.Length; i++) source[i] = unchecked((byte)(i * 13 + 19));
        SaturnCdAudio audio = new(false, _ => { }, _ => { });
        // Split the write so both ordinary boundary crossing and oversized writes run.
        int prefix = Math.Min(capacity - 4, length);
        audio.ReceiveMpeg(source.AsSpan(0, prefix));
        audio.ReceiveMpeg(source.AsSpan(prefix));
        Scsp chip = new(new Scsp.RegisterConnections(() => { }, () => 12345)
            { ReadExternalBlock = audio.ReadBlock, ReleaseExternalBlock = audio.CompleteRead }, false);
        try
        {
            int retained = Math.Min(length, capacity);
            int start = length - retained;
            int[] left = new int[retained / 4], right = new int[retained / 4];
            var mix = typeof(Scsp).GetMethod("MixExternalBlock", BindingFlags.NonPublic | BindingFlags.Instance)!
                .CreateDelegate<ExternalMixer>(chip);
            mix(left, right);
            for (int i = 0; i < left.Length; i++)
            {
                int p = start + i * 4;
                Assert.Equal(unchecked((short)(source[p] | source[p + 1] << 8)), left[i]);
                Assert.Equal(unchecked((short)(source[p + 2] | source[p + 3] << 8)), right[i]);
            }
            audio.ReadBlock(1, out var first, out var second);
            Assert.True(first.IsEmpty && second.IsEmpty);
            audio.CompleteRead();
            audio.Clear();
            audio.ReceiveMpeg(new byte[] { 1, 2, 3 });
            audio.ReadSample(out short l, out short r);
            Assert.Equal((0, 0), ((int)l, (int)r));
            audio.ReceiveMpeg(new byte[] { 4 });
            audio.ReadSample(out l, out r);
            Assert.Equal((0x0201, 0x0403), ((int)l, (int)r));
        }
        finally { chip.Dispose(); }
    }

    [Fact]
    public void SectorAudioRetainsDelayAndCommitsOnlyAfterBorrowedDataIsMixed()
    {
        SaturnCdAudio audio = new(true, _ => throw new InvalidOperationException(), _ => throw new InvalidOperationException());
        byte[] sector = new byte[2352];
        for (int i = 0; i < sector.Length; i++) sector[i] = unchecked((byte)i);
        audio.ReceiveCdda(sector);
        audio.ReadBlock(588, out var first, out var second);
        Assert.Equal(488 * 4, first.Length + second.Length);
        Assert.True(first.SequenceEqual(sector.AsSpan(0, 488 * 4)));
        var cursor = typeof(SaturnCdAudio).GetField("_scsp2CddaNextOut", BindingFlags.NonPublic | BindingFlags.Instance)!;
        Assert.Equal(0, cursor.GetValue(audio));
        audio.CompleteRead();
        Assert.Equal(488 * 4, cursor.GetValue(audio));
        audio.ReadBlock(588, out first, out second);
        Assert.Equal(100 * 4, first.Length + second.Length);
        Assert.True(first.SequenceEqual(sector.AsSpan(488 * 4)));
        audio.CompleteRead();
        audio.Clear();
        audio.ReadBlock(588, out first, out second);
        Assert.True(first.IsEmpty && second.IsEmpty);
        audio.CompleteRead();
        audio.ReceiveCdda(sector);
        audio.ReadBlock(100, out first, out second);
        Assert.True(first.IsEmpty && second.IsEmpty);
        audio.CompleteRead();
        audio.ReadBlock(588, out first, out second);
        Assert.Equal(2352, first.Length + second.Length);
        audio.CompleteRead();
    }

    [Theory]
    [InlineData("Legacy", 1)]
    [InlineData("Legacy", 2)]
    [InlineData("Legacy", 4)]
    [InlineData("Pipeline", 1)]
    [InlineData("Pipeline", 2)]
    [InlineData("Pipeline", 4)]
    [InlineData("Scsp2", 1)]
    [InlineData("Scsp2", 2)]
    [InlineData("Scsp2", 4)]
    public void DspRegisterAccessWidthsReachTheSameRegisters(string engine, int width)
    {
        Scsp chip = Create(scsp2: engine == "Scsp2", pipeline: engine != "Legacy");
        try
        {
            void Write(uint address, uint value)
            {
                if (width == 4) chip.WriteLong(address, value);
                else if (width == 2)
                {
                    chip.WriteWord(address, (ushort)(value >> 16));
                    chip.WriteWord(address + 2, unchecked((ushort)value));
                }
                else
                    for (int i = 0; i < 4; i++)
                        chip.WriteByte(address + (uint)i, unchecked((byte)(value >> (24 - i * 8))));
            }
            void Check(uint address, uint expected)
            {
                Assert.Equal(expected, chip.ReadLong(address));
                Assert.Equal((ushort)(expected >> 16), chip.ReadWord(address));
                Assert.Equal(unchecked((ushort)expected), chip.ReadWord(address + 2));
                for (int i = 0; i < 4; i++)
                    Assert.Equal(unchecked((byte)(expected >> (24 - i * 8))), chip.ReadByte(address + (uint)i));
            }
            Write(0x700, 0xA5FF123F);
            Check(0x700, 0xA5F81238);
            for (uint i = 0; i < 16; i++)
                Write(0x780 + i * 4, 0xAB001200u + i * 0x00010001u);
            for (uint i = 0; i < 16; i++)
                Check(0x780 + i * 4, 0xAB001200u + i * 0x00010001u);
            Write(0x800, 0x12345678);
            Write(0x804, 0x9ABCDEF0);
            Check(0x800, 0x12345678);
            Check(0x804, 0x9ABCDEF0);
            Write(0xBFC, 0x56789ABC);
            Check(0xBFC, 0x56789ABC);
        }
        finally { chip.Dispose(); }
    }

    private static uint TimerCounter(Scsp chip, int index)
    {
        var timers = (Array)typeof(Scsp).GetField("_timers", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(chip)!;
        object timer = timers.GetValue(index)!;
        return Convert.ToUInt32(timer.GetType().GetField("Counter")!.GetValue(timer));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    public void TimersReloadOnTheirDividerEdgeAndSeparateFfFromWrap(int control)
    {
        for (int timer = 0; timer < 3; timer++)
        {
            Scsp chip = Create();
            try
            {
                uint address = (uint)(0x418 + timer * 2);
                int interrupt = 0x40 << timer;
                uint period = 1u << control;
                chip.WriteWord(address, (ushort)((control << 8) | 0xFE));
                Assert.Equal(0u, TimerCounter(chip, timer));
                chip.UpdateTimers(0);
                Assert.Equal(0, chip.ReadWord(0x420) & interrupt);
                chip.UpdateTimers(1);
                Assert.Equal(0xFEu, TimerCounter(chip, timer));
                chip.UpdateTimers(period - 1);
                Assert.Equal(0, chip.ReadWord(0x420) & interrupt);
                chip.UpdateTimers(1);
                Assert.Equal(0xFFu, TimerCounter(chip, timer));
                Assert.Equal(interrupt, chip.ReadWord(0x420) & interrupt);
                Assert.Equal(interrupt, chip.ReadWord(0x42C) & interrupt);
                chip.UpdateTimers(period);
                Assert.Equal(0u, TimerCounter(chip, timer));
                Assert.Equal(interrupt, chip.ReadWord(0x420) & interrupt);
                chip.WriteWord(0x422, (ushort)interrupt);
                chip.WriteWord(0x42E, (ushort)interrupt);
                chip.UpdateTimers(period);
                Assert.Equal(1u, TimerCounter(chip, timer));
                Assert.Equal(0, chip.ReadWord(0x420) & interrupt);
            }
            finally { chip.Dispose(); }
        }
    }

    [Theory]
    [InlineData("Legacy")]
    [InlineData("Pipeline")]
    [InlineData("Scsp2")]
    public void TimerByteWritesKeepDividerPhaseAndControlDoesNotReload(string engine)
    {
        Scsp chip = Create(scsp2: engine == "Scsp2", pipeline: engine != "Legacy");
        try
        {
            chip.WriteWord(0x418, 0x0320);
            chip.UpdateTimers(1);
            chip.UpdateTimers(3);
            chip.WriteByte(0x419, 0xFE);
            chip.UpdateTimers(4);
            Assert.Equal(0x20u, TimerCounter(chip, 0));
            chip.UpdateTimers(1);
            Assert.Equal(0xFEu, TimerCounter(chip, 0));
            chip.WriteByte(0x418, 0);
            chip.UpdateTimers(1);
            Assert.Equal(0xFFu, TimerCounter(chip, 0));
            chip.Reset();
            Assert.Equal(0u, TimerCounter(chip, 0));
            chip.WriteWord(0x418, 0x07AA);
            chip.UpdateTimers(1);
            Assert.Equal(0xAAu, TimerCounter(chip, 0));
        }
        finally { chip.Dispose(); }
    }

    [Fact]
    public void TimerStateDoesNotDependOnUpdateChunkSize()
    {
        Scsp large = Create();
        Scsp? small = null;
        try
        {
            small = Create();
            foreach (Scsp chip in new[] { large, small })
            {
                chip.WriteWord(0x418, 0x00FD);
                chip.WriteWord(0x41A, 0x03FE);
                chip.WriteWord(0x41C, 0x07FF);
            }
            large.UpdateTimers(1000);
            for (int i = 0; i < 1000; i++) small.UpdateTimers(1);
            for (int timer = 0; timer < 3; timer++) Assert.Equal(TimerCounter(small, timer), TimerCounter(large, timer));
            Assert.Equal(small.ReadWord(0x420), large.ReadWord(0x420));
            Assert.Equal(small.ReadWord(0x42C), large.ReadWord(0x42C));
        }
        finally { try { small?.Dispose(); } finally { large.Dispose(); } }
    }

    [Fact]
    public void Scsp2TimerDoesNotRaiseAnInterruptBeforeTheFirstSampleBoundary()
    {
        Scsp chip = Create();
        try
        {
            var run = typeof(Scsp).GetMethod("ExecuteScspCycles", BindingFlags.Public | BindingFlags.Instance)!.CreateDelegate<Func<uint, uint>>(chip);
            chip.WriteWord(0x41E, 0x40);
            run(1);
            Assert.Equal(0, chip.ReadWord(0x420) & 0x40);
            chip.WriteWord(0x418, 0x00FF);
            run(254);
            Assert.Equal(0, chip.ReadWord(0x420) & 0x40);
            run(1);
            Assert.Equal(0x40, chip.ReadWord(0x420) & 0x40);
        }
        finally { chip.Dispose(); }
    }

    [Fact]
    public void SoundCpuSeesTimerIrqOnlyAfterItsSampleBoundary()
    {
        Scsp chip = Create();
        try
        {
            chip.SoundRamWriteWord(0, 2);
            chip.SoundRamWriteWord(2, 0);
            chip.SoundRamWriteWord(4, 0);
            chip.SoundRamWriteWord(6, 0x100);
            chip.SoundRamWriteWord(0x68, 0);
            chip.SoundRamWriteWord(0x6A, 0x200);
            ushort[] wait = [0x4E72, 0x2000, 0x60FE];
            ushort[] handler = [0x13FC, 0x005A, 0, 0x1000, 0x4E73];
            for (int i = 0; i < wait.Length; i++) chip.SoundRamWriteWord((uint)(0x100 + i * 2), wait[i]);
            for (int i = 0; i < handler.Length; i++) chip.SoundRamWriteWord((uint)(0x200 + i * 2), handler[i]);
            chip.WriteWord(0x426, 0x40);
            chip.WriteWord(0x418, 0x00FE);
            chip.WriteWord(0x41E, 0x40);
            chip.StartSoundCpu();
            var run = typeof(Scsp).GetMethod("ExecuteScspCycles", BindingFlags.Public | BindingFlags.Instance)!.CreateDelegate<Func<uint, uint>>(chip);
            run(511);
            Assert.Equal(0, chip.SoundRamReadByte(0x1000));
            Assert.Equal(0, chip.ReadWord(0x420) & 0x40);
            run(1);
            Assert.Equal(0x40, chip.ReadWord(0x420) & 0x40);
            Assert.Equal(0, chip.SoundRamReadByte(0x1000));
            run(256);
            Assert.Equal(0x5A, chip.SoundRamReadByte(0x1000));
        }
        finally { chip.Dispose(); }
    }

    private static int SoundIrqLevel(Scsp chip)
    {
        var cpu = typeof(Scsp).GetField("_soundCpu", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(chip)!;
        var core = cpu.GetType().GetField("_core", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(cpu)!;
        return (int)core.GetType().GetField("_irqLine", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(core)!;
    }

    [Theory]
    [InlineData("Legacy", false)]
    [InlineData("Pipeline", false)]
    [InlineData("Scsp2", false)]
    [InlineData("Legacy", true)]
    [InlineData("Pipeline", true)]
    [InlineData("Scsp2", true)]
    public void MidiInputReleasesOnlyItsInterruptWhenTheLastByteIsRead(string engine, bool otherPending)
    {
        int mainInterrupts = 0;
        Scsp chip = Create(scsp2: engine == "Scsp2", mainInterrupt: () => mainInterrupts++, pipeline: engine != "Legacy");
        try
        {
            chip.WriteWord(0x424, 0x08);
            chip.WriteWord(0x426, 0x20);
            chip.WriteWord(0x428, 0x08);
            chip.WriteWord(0x41E, (ushort)(otherPending ? 0x28 : 0x08));
            chip.WriteWord(0x42A, 0x08);
            if (otherPending) { chip.WriteWord(0x420, 0x20); chip.WriteWord(0x42C, 0x20); }
            chip.SendMidiInput(0x51);
            chip.SendMidiInput(0x52);
            Assert.Equal(5, SoundIrqLevel(chip));
            Assert.Equal(0x51, chip.ReadWord(0x404) & 0xFF);
            Assert.Equal(8, chip.ReadWord(0x420) & 8);
            int beforeLastRead = mainInterrupts;
            Assert.Equal(0x52, chip.ReadWord(0x404) & 0xFF);
            Assert.Equal(otherPending ? 0x20 : 0, chip.ReadWord(0x420));
            Assert.Equal(otherPending ? 0x20 : 0, chip.ReadWord(0x42C));
            Assert.Equal(otherPending ? 2 : 0, SoundIrqLevel(chip));
            Assert.Equal(beforeLastRead, mainInterrupts);
        }
        finally { chip.Dispose(); }
    }

    [Theory]
    [InlineData("Legacy")]
    [InlineData("Pipeline")]
    [InlineData("Scsp2")]
    public void MidiOutputAcceptanceReleasesItsInterruptAndKeepsTheFourByteFifo(string engine)
    {
        int mainInterrupts = 0;
        Scsp chip = Create(scsp2: engine == "Scsp2", mainInterrupt: () => mainInterrupts++, pipeline: engine != "Legacy");
        try
        {
            chip.WriteWord(0x428, 0x80);
            chip.WriteWord(0x41E, 0x200);
            chip.WriteWord(0x42A, 0x200);
            chip.WriteWord(0x406, 0x41);
            Assert.Equal(0x41, chip.ReadMidiOutput());
            Assert.Equal(4, SoundIrqLevel(chip));
            int beforeAcceptance = mainInterrupts;
            chip.WriteWord(0x406, 0x42);
            Assert.Equal(0, chip.ReadWord(0x420) & 0x200);
            Assert.Equal(0, chip.ReadWord(0x42C) & 0x200);
            Assert.Equal(0, SoundIrqLevel(chip));
            Assert.Equal(beforeAcceptance, mainInterrupts);
            for (ushort value = 0x43; value <= 0x46; value++) chip.WriteWord(0x406, value);
            for (int expected = 0x42; expected <= 0x45; expected++) Assert.Equal(expected, chip.ReadMidiOutput());
            Assert.Equal(0xFF, chip.ReadMidiOutput());
            for (byte value = 1; value <= 5; value++) chip.SendMidiInput(value);
            for (int expected = 1; expected <= 4; expected++) Assert.Equal(expected, chip.ReadWord(0x404) & 0xFF);
            Assert.Equal(0xFF, chip.ReadWord(0x404) & 0xFF);
            chip.Reset();
            Assert.Equal(0, chip.ReadWord(0x420));
            Assert.Equal(0, chip.ReadWord(0x42C));
            Assert.Equal(0, SoundIrqLevel(chip));
        }
        finally { chip.Dispose(); }
    }
    private delegate void GainCalculator(int level, int pan, out int left, out int right);

    private static (int Left, int Right) MednafenPan(int sample, int level, int pan)
    {
        ReadOnlySpan<int> gains = [16384, 12288, 8192, 6144, 4096, 3072, 2048, 1536,
            1024, 768, 512, 384, 256, 192, 128, 0];
        int direct = level == 0 ? 0 : (sample * (16384 >> (7 - level))) >> 14;
        int attenuated = level == 0 ? 0 : (sample * (gains[pan & 15] >> (7 - level))) >> 14;
        return (pan & 16) != 0 ? (direct, attenuated) : (attenuated, direct);
    }

    [Fact]
    public void All32PanSettingsMatchMednafenCoefficientsAndRounding()
    {
        var calculate = typeof(Scsp).GetMethod("CalculatePanGains", BindingFlags.NonPublic | BindingFlags.Static)!
            .CreateDelegate<GainCalculator>();
        for (int level = 0; level < 8; level++)
        for (int pan = 0; pan < 32; pan++)
        {
            calculate(level, pan, out int leftGain, out int rightGain);
            Assert.Equal(MednafenPan(16384, level, pan), (leftGain, rightGain));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(31)]
    public void PanGainsFollowByteWordWritesAndReset(int slotNumber)
    {
        Scsp chip = Create(scsp2: false);
        try
        {
            void Check(int directLevel, int directPan, int effectLevel, int effectPan)
            {
                var gains = (Array)typeof(Scsp).GetField("_panGains", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(chip)!;
                object cached = gains.GetValue(slotNumber)!;
                int Get(string name) => (int)cached.GetType().GetField(name)!.GetValue(cached)!;
                var direct = MednafenPan(16384, directLevel, directPan);
                var effect = MednafenPan(16384, effectLevel, effectPan);
                Assert.Equal(direct, (Get("DirectGainLeft"), Get("DirectGainRight")));
                Assert.Equal(effect, (Get("EffectGainLeft"), Get("EffectGainRight")));
            }
            uint address = (uint)(slotNumber * 32 + 22);
            chip.WriteWord(address, (4 << 13) | (5 << 8) | (6 << 5) | 21);
            Check(4, 5, 6, 21);
            chip.WriteByte(address, (2 << 5) | 13);
            Check(2, 13, 6, 21);
            chip.WriteByte(address + 1, (7 << 5) | 31);
            Check(2, 13, 7, 31);
            Assert.Equal((2 << 13) | (13 << 8) | (7 << 5) | 31, chip.ReadWord(address));
            chip.Reset();
            Check(0, 0, 0, 0);
        }
        finally { chip.Dispose(); }
    }

    [Fact]
    public void BothExternalEffectRoutesUseAll32MednafenPanSettings()
    {
        Scsp chip = Create(scsp2: false);
        try
        {
            foreach (int slot in new[] { 16, 17 })
            foreach (short sample in new short[] { short.MinValue, -32767, -1, 0, 1, 32766, short.MaxValue })
            for (int level = 0; level < 8; level++)
            for (int pan = 0; pan < 32; pan++)
            {
                chip.WriteWord((uint)(slot * 32 + 22), (ushort)((level << 5) | pan));
                short left = 0, right = 0;
                chip.GenerateSample(0, 0, ref left, ref right, 15,
                    slot == 16 ? sample : (short)0, slot == 17 ? sample : (short)0);
                var expected = MednafenPan(sample, level, pan);
                Assert.Equal((expected.Left, expected.Right), ((int)left, (int)right));
            }
        }
        finally { chip.Dispose(); }
    }

    [Theory]
    [InlineData(short.MinValue)]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(short.MaxValue)]
    public void SendLevelsMuteExactlyAndPreserveNonzeroLevels(int sample)
    {
        var apply = typeof(Scsp).GetMethod("ApplySendLevel", BindingFlags.NonPublic | BindingFlags.Static)!
            .CreateDelegate<Func<int, int, int>>();
        Assert.Equal(0, apply(sample, 0));
        for (int level = 1; level <= 7; level++)
            Assert.Equal(sample >> (7 - level), apply(sample, level));
    }
    [Fact]
    public void MutedExternalInputsProduceExactSilenceForNegativeSamples()
    {
        Scsp chip = Create(scsp2: false);
        try
        {
            short left = 0, right = 0;
            chip.GenerateSample(0, 0, ref left, ref right, 15, short.MinValue, -1);
            Assert.Equal(0, left);
            Assert.Equal(0, right);
        }
        finally { chip.Dispose(); }
    }
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Scsp2DmaRespectsDirectionGateAndCompletion(bool registersToRam, bool gate)
    {
        int mainInterrupts = 0;
        Scsp chip = Create(mainInterrupt: () => mainInterrupts++);
        try
        {
            chip.SoundRamWriteWord(0x1000, 0x1234);
            chip.WriteWord(2, 0x5678);
            chip.WriteWord(0x41E, 0x10);
            chip.WriteWord(0x42A, 0x10);
            chip.WriteWord(0x412, 0x1000);
            chip.WriteWord(0x414, 2);
            chip.WriteWord(0x416, (ushort)(0x1002 | (registersToRam ? 0x2000 : 0) | (gate ? 0x4000 : 0)));
            Assert.Equal(registersToRam ? (gate ? 0 : 0x5678) : 0x1234, chip.SoundRamReadWord(0x1000));
            Assert.Equal(registersToRam ? 0x5678 : (gate ? 0 : 0x1234), chip.ReadWord(2));
            Assert.Equal(0, chip.ReadWord(0x416) & 0x1000);
            Assert.Equal(0x10, chip.ReadWord(0x420) & 0x10);
            Assert.Equal(0x10, chip.ReadWord(0x42C) & 0x10);
            Assert.Equal(1, mainInterrupts);
        }
        finally { chip.Dispose(); }
    }
    private static Scsp Create(bool scsp2 = true, Action? mainInterrupt = null, bool pipeline = true) =>
        new(new Scsp.RegisterConnections(mainInterrupt ?? (() => { }), () => 12345),
            useNewScsp: !scsp2 && pipeline, useScsp2: scsp2);

    [Theory]
    [InlineData(false, 0x40)]
    [InlineData(false, 0x20)]
    [InlineData(true, 0x40)]
    [InlineData(true, 0x20)]
    public void InterruptEnableOnlyChecksTheCorrespondingPendingSource(bool main, ushort enable)
    {
        int mainInterrupts = 0;
        Scsp chip = Create(mainInterrupt: () => mainInterrupts++);
        try
        {
            uint pending = main ? 0x42Cu : 0x420u;
            uint enabled = main ? 0x42Au : 0x41Eu;
            chip.WriteWord(pending, 0x20);
            chip.WriteWord(enabled, enable);
            Assert.Equal(0x20, chip.ReadWord(pending));
            if (main) Assert.Equal(enable == 0x20 ? 1 : 0, mainInterrupts);
        }
        finally { chip.Dispose(); }
    }


    // Golden vectors generated by the unmodified Mednafen scsp.inc (source hash in Scsp-audit.md).
    private static void AccurateHash(ref ulong h, ulong v)
    {
        unchecked { for(int i=0;i<8;i++){h^=(byte)v;h*=1099511628211UL;v>>=8;} }
    }
    private static ulong AccurateValue(object o, string name, ulong mask=ulong.MaxValue)
    {
        object v=o.GetType().GetField(name, BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(o)!;
        return unchecked(v switch { int x=>(ulong)x, short x=>(ulong)x, _=>Convert.ToUInt64(v) }) & mask;
    }
    [Fact]
    public void AccurateMatchesOriginalMednafen() => CompareAccurateAgainstMednafen(false);

    [Fact]
    public void AccurateNativeMatchesOriginalMednafen() => CompareAccurateAgainstMednafen(true);

    private void CompareAccurateAgainstMednafen(bool native)
    {
        var lines=("""
0 0 afeb0d87c24d63d6 322c875f309fa0f6 d4b82a82eb9f2a23 7ae7434a4e5b5125
0 1 69a8c7e9c10c1e96 02ed0c4244b91e72 c4d108f728a8a50f 7ae7434a4e5b5125
0 7 ad1d9f504da7784a 29b00cbfcf216745 d53a97a10a1a6513 7ae7434a4e5b5125
0 31 291ebafc687c04d4 3c420eb2012daf6a 3f94bb40dd9e07be 7ae7434a4e5b5125
0 255 6e5272c4dae18ec8 4fb4b4815bee49fe 55b9e9e30b1f45ba 7ae7434a4e5b5125
0 1023 6b94862acf5ee723 53763a5b0f06c469 1a1e0c12e4a36bd2 7ae7434a4e5b5125
0 4095 6e436de481d477f4 f72b7d9ec8e150fd c0b0ad62e826e82a 7ae7434a4e5b5125
1 0 afeb0d87c24d63d6 30b44b00633f6242 d4b82a82eb9f2a23 7ae7434a4e5b5125
1 1 69a8c7e9c10c1e96 b27636d5e911a98e c4d108f728a8a50f 7ae7434a4e5b5125
1 7 e6cfb293b531ff76 0f7bfeddbd5cdd4a fc135662e17f92a0 7ae7434a4e5b5125
1 31 885b9a5ead3831e0 068b9b6a2ab99b5b 3700fea2ee0d4c39 7ae7434a4e5b5125
1 255 3a64e78d43ce1dad 6bedff9aa61607f8 011b3c48b13175aa 7ae7434a4e5b5125
1 1023 59da6c53a8eb8f67 cf587d7e4ea7090e 1976f46c1d72237e 7ae7434a4e5b5125
1 4095 5cfffa71b947c823 fff63c61bbad6850 8a1c1f0e3747f892 7ae7434a4e5b5125
2 0 afeb0d87c24d63d6 295597393e393c9a d4b82a82eb9f2a23 7ae7434a4e5b5125
2 1 764a6eb4eec88601 63fcd390d9293821 31872ed534203f82 7ae7434a4e5b5125
2 7 8a6c7bfeff47b5e8 de2dc5014d4ff2d5 e4f3d96fd00de351 7ae7434a4e5b5125
2 31 111ee32f393ba282 46d090bf395773b2 036341d28f610e9e 7ae7434a4e5b5125
2 255 7c28be0ba8f8c9b9 ddc4a65d77dd5eee 572d696f121c5b1c 7ae7434a4e5b5125
2 1023 25beec31e9ec6235 82ff26c253ee8847 3bf497243fbc37a3 7ae7434a4e5b5125
2 4095 4f86f29f69108337 4ff562017d5f4167 fc18c20e422f459d 7ae7434a4e5b5125
3 0 afeb0d87c24d63d6 202af6e9198de916 d4b82a82eb9f2a23 7ae7434a4e5b5125
3 1 69a8c7e9c10c1e96 40eb8b3b04c15672 c4d108f728a8a50f 7ae7434a4e5b5125
3 7 ba09600e21aa97d6 8c3ede0b05281621 8d4005dd82a74e58 7ae7434a4e5b5125
3 31 f3f4292927468871 89681f49a4902139 ca7b7479fcf6f701 7ae7434a4e5b5125
3 255 8503b221533817b9 2beecb50fef636f5 7c0962e36d02d5e1 7ae7434a4e5b5125
3 1023 411720b62939964a fe1dc1a58a254c1d 18d4b9f332a1293a 7ae7434a4e5b5125
3 4095 37534e90500d22b3 e41b57ddeb0baf67 c4207a9f30c32b29 7ae7434a4e5b5125
4 0 4a5534384d409c34 7dc55153adb5b0a9 3e30594dd4eca74c 7ae7434a4e5b5125
4 1 c6b8371b4d003e19 94da6d47f479035e 72c9c0bd50a23aba 7ae7434a4e5b5125
4 7 c6720080ecae9cc2 6cba04bed4a383d2 d53a97a10a1a6513 7ae7434a4e5b5125
4 31 4a917a0f97c16dcc 5c83f80b759d1092 3f94bb40dd9e07be 7ae7434a4e5b5125
4 255 07b5cffab180e260 20cdaa3202c73dda 55b9e9e30b1f45ba 7ae7434a4e5b5125
4 1023 87d144534f59890b 23490b4e35810c35 1a1e0c12e4a36bd2 7ae7434a4e5b5125
4 4095 49cf89c8bd846cfc 15919e887d5fab41 c0b0ad62e826e82a 7ae7434a4e5b5125
5 0 4a5534384d409c34 165a70e4d0e0e8b5 3e30594dd4eca74c 7ae7434a4e5b5125
5 1 c6b8371b4d003e19 f4b2ed83f7fabe02 72c9c0bd50a23aba 7ae7434a4e5b5125
5 7 78cc54a0632ef40d 58df04d8af0cc168 fa0dbf6992cda10c 7ae7434a4e5b5125
5 31 191ecd4f157f29f1 b66902c3f2eb20dd 0723112e4b4f55d6 7ae7434a4e5b5125
5 255 bf3aa2c8fb0033d7 64efed29d13a8579 abc343444941009a 7ae7434a4e5b5125
5 1023 60fa87d118203943 a622cc0c9aaa7174 627faf72e114dd84 7ae7434a4e5b5125
5 4095 550455092d42dd14 66b447a2e96c56d2 dd0d37a0b8ecad4f 7ae7434a4e5b5125
6 0 4a5534384d409c34 2941201d39809e35 3e30594dd4eca74c 7ae7434a4e5b5125
6 1 57ec43ce10c518d3 038887cc7cb469f7 2b113a1abc4a41f5 7ae7434a4e5b5125
6 7 4fc8a4f14f4c613d 5585796a6fb9b717 18494340cbda0c18 7ae7434a4e5b5125
6 31 29836149022a53e0 e1cdeee6002db846 6ea8e18a1a8ebddc 7ae7434a4e5b5125
6 255 443ecc63c41db2fe b0f5a75e3d7de7ad b104f3e5743aff8b 7ae7434a4e5b5125
6 1023 8f9a0e8bb9cea5aa 1d271b164bf98626 a2a50d516ff69a27 7ae7434a4e5b5125
6 4095 8bbf858d1ec5ac14 4c5becef82c96aba a23fb9c5f2fb15db 7ae7434a4e5b5125
7 0 4a5534384d409c34 91fc904dda404fa1 3e30594dd4eca74c 7ae7434a4e5b5125
7 1 c6b8371b4d003e19 ecadb5b790691f46 72c9c0bd50a23aba 7ae7434a4e5b5125
7 7 66e35afeafd749a1 2c5f9d3a339f937e 5626e52b3f9abbec 7ae7434a4e5b5125
7 31 18cfe86ee728d5d2 10f3bd4f0aa998a8 6380e8d1d6be9975 7ae7434a4e5b5125
7 255 82c8b31f8204186a a344231f2aaf56dc d45cda9215c387bf 7ae7434a4e5b5125
7 1023 f88e6932c159d78d e39edde9a151e493 9ff5dc40926634be 7ae7434a4e5b5125
7 4095 2cbdb1db97f651ff 08878552dbb83e2d 67c17e8b92ddc4db 7ae7434a4e5b5125
8 0 732442e6e1c94b66 773e69dc9cdb2586 a767d803d6adf83c 7ae7434a4e5b5125
8 1 d210365ed4e40761 b7d76338e3592936 63814a99983ffd7f 7ae7434a4e5b5125
8 7 f491510f1ded4424 c9feb4cbb62c994e a93b62c17f677f75 7ae7434a4e5b5125
8 31 476a8ae60e1cb34d 36e53d2884bb428a 08b1cde6c1b13857 7ae7434a4e5b5125
8 255 0055239d49321603 225f42eb11a14d96 476e8d129f45ce1a 7ae7434a4e5b5125
8 1023 8b4e87cb5d5528f0 401f1f555cea827d 5a6da23e69340239 7ae7434a4e5b5125
8 4095 2eb50b89e3a7ceba 0608d6e53671d6bd 888a340f0b5d0564 7ae7434a4e5b5125
9 0 732442e6e1c94b66 2cba0039a9ee44c6 a767d803d6adf83c 7ae7434a4e5b5125
9 1 530c717d553ac49e 4c8f5299a8781761 3a901b41c5df2451 7ae7434a4e5b5125
9 7 cc28295d1c27fad7 aa8fbd010f9621c6 6f9b149bfea8b283 7ae7434a4e5b5125
9 31 fd3537c33d8bec66 54cb6a227568e89e ef8a9f2189bec861 7ae7434a4e5b5125
9 255 4e451fafd9de8cce 065098fc31d6f8e3 6618fc121b7e0131 7ae7434a4e5b5125
9 1023 41ce87913f04d001 972a5691cb915b29 e94defdebbca0c57 7ae7434a4e5b5125
9 4095 52d005420a3a26a6 e6d77ca41630c7ea 8a44d716cff0302d 7ae7434a4e5b5125
10 0 67e30d2e0cd63cb1 de6ba2051c1f80c7 fe593d4b0c49e2cd 7ae7434a4e5b5125
10 1 c29a393a254bf7d3 63c621b4c19ab7f2 5e9674183772ad97 7ae7434a4e5b5125
10 7 4e26895923ff0486 67a9b59ce4334242 a93b62c17f677f75 7ae7434a4e5b5125
10 31 e792861b3638edfb 502be7a738c56e63 08b1cde6c1b13857 7ae7434a4e5b5125
10 255 b3f1c34695f818f9 8b37a89965d44df1 476e8d129f45ce1a 7ae7434a4e5b5125
10 1023 2786c6753403ce12 cb5a33fa4a7cee6d 5a6da23e69340239 7ae7434a4e5b5125
10 4095 da3940d9105940ea 13f83f48ceb64a2c 6c2b8692a412c35c 7ae7434a4e5b5125
11 0 732442e6e1c94b66 42284265f136bbde df4ee00bbc7a25a2 7ae7434a4e5b5125
11 1 d210365ed4e40761 747d189eed44945e b99d8b1413874cfd 7ae7434a4e5b5125
11 7 05cfcee1c2f8bbdc fb37b1c0041c7005 6b50e90b4087de25 7ae7434a4e5b5125
11 31 217c94bc0c12f918 b9854d51c55f8de8 ce266260f7c6e7b8 7ae7434a4e5b5125
11 255 429820da69c482ff 34dbb3c00eba44ff e451d412465c4a22 7ae7434a4e5b5125
11 1023 7202d8a71173b621 fafeccbd9eb18a38 c4e3cf0d713e0a4e 7ae7434a4e5b5125
11 4095 bc952ac9b833345f 6680420979df9647 a17c83c223dbd338 7ae7434a4e5b5125
""").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        int line=0;
        for(int scene=0;scene<12;scene++)
        {
            byte[] ram=new byte[0x80000];
            var words=MemoryMarshal.Cast<byte,ushort>(ram.AsSpan());
            for(int i=0;i<words.Length;i++)words[i]=unchecked((ushort)(i*109+(i>>3)));
            using Scsp.Dsp dsp=new(ram) { UseDynarec=native }; Scsp.Accurate g=new(ram,dsp);g.SetMasterVolume(15);
            for(int i=0;i<32;i++)
            {
                ushort[] v=new ushort[12];
                v[0]=(ushort)(0x800|((scene&3)<<5)|((scene&4)!=0?16:0));
                if(scene>=8)v[0]|=(ushort)((i%4)<<7);
                if(scene==10)v[0]|=7;
                v[1]=unchecked((ushort)(scene==10?0xFFF0+i:i*517));v[2]=(ushort)(3+i%5);v[3]=(ushort)(11+i%17);
                v[4]=(ushort)((i%3==0?31:12)|(i%2<<5)|((i%32)<<6)|((31-i)<<11));
                v[5]=(ushort)((i%32)|((i%32)<<5)|((i%16)<<10)|((i%2)<<14)|((i%3==0?1:0)<<15));
                v[6]=(ushort)((i*7)&255);if(i%7==0)v[6]|=0x100;if(i%9==0)v[6]|=0x200;
                v[7]=scene==9?(ushort)((8+i%8)<<12|((i*3)&63)<<6|((i*7)&63)):(ushort)0;
                v[8]=(ushort)(((i%8)<<11)|((i*89)&1023));if(scene==9)v[8]|=0x8000;
                v[9]=(ushort)((i%32)<<10|(i%4)<<8|(i%8)<<5|(i%4)<<3|((i+1)%8));
                v[10]=(ushort)((i%16)<<3|i%8);v[11]=(ushort)((i%8)<<13|(i%32)<<8|((i+3)%8)<<5|((i+9)%32));
                for(int j=0;j<12;j++)g.WriteSlotWord((uint)(i*32+j*2),v[j]);
            }
            g.WriteSlotWord(0,(ushort)(g.ReadSlotWord(0)|0x1000));
            if(scene==11){dsp.SetCoefficient(0xFFF,0);dsp.SetMpro((0x20UL<<38)|(1UL<<47)|(1UL<<45),126);dsp.SetMpro(1UL<<28,127);}
            ulong pcm=14695981039346656037UL;
            for(int step=0;step<4096;step++)
            {
                if(step==128||step==256){ushort k=g.ReadSlotWord(0);k=(ushort)(step==128?k&~0x800:k|0x800);g.WriteSlotWord(0,(ushort)(k|0x1000));}
                g.RunSample(1,1,unchecked((short)(step*73)),unchecked((short)~(step*41)),13,out short l,out short r);
                AccurateHash(ref pcm,(ushort)l);AccurateHash(ref pcm,(ushort)r);
                if(step is not(0 or 1 or 7 or 31 or 255 or 1023 or 4095))continue;
                ulong gen=14695981039346656037UL;
                foreach(string n in new[]{"_slotRegisters","_soundStack","_soundStackDelayer"})
                    foreach(object v in (Array)g.GetType().GetField(n,BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(g)!)AccurateHash(ref gen,Convert.ToUInt64(v));
                foreach(string n in new[]{"_keyExecute","_lfsr","_globalCounter","_masterVolume","_mvol","_monitorData"})AccurateHash(ref gen,AccurateValue(g,n));
                AccurateHash(ref gen,g.Dac18Bit?1UL:0);
                foreach(object slot in (Array)g.GetType().GetField("_slots",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(g)!)
                {
                    foreach(string n in "StartAddr LoopStart LoopEnd KeyBit WF8Bit LoopMode SourceControl SBXOR AttackHold AttackLoopLink DecayLevel KRS TotalLevel EGBypass SoundDirect StackWriteInhibit ModLevel ModInputX ModInputY Octave FreqNum ALFOModLevel ALFOWaveform PLFOModLevel PLFOWaveform LFOFreq LFOReset ShortWaveMask ShortWave CurrentAddr PhaseWhacker InLoop LoopSub WFAllowAccess EnvPhase EnvLevel ToDSPSelect ToDSPLevel LFOCounter LFOTimeCounter".Split(' '))AccurateHash(ref gen,AccurateValue(slot,n));
                    foreach(string n in new[]{"EnvRates","DirectVolume","EffectVolume"})
                        foreach(object v in (Array)slot.GetType().GetField(n)!.GetValue(slot)!)AccurateHash(ref gen,unchecked(v is short sh?(ushort)sh:Convert.ToUInt64(v)));
                }
                object ds=DspStateOf(dsp);ulong dh=14695981039346656037UL;
                foreach(var (n,mask) in new (string,ulong)[]{("Mpro",ulong.MaxValue),("Coef",65535),("Madrs",65535),("Temp",0xFFFFFF),("Mems",0xFFFFFF),("Mixs",0xFFFFF),("Efreg",65535),("Exts",65535)})
                    foreach(object v in (Array)ds.GetType().GetField(n)!.GetValue(ds)!)AccurateHash(ref dh,unchecked(v switch{int x=>(ulong)x,short x=>(ulong)x,_=>Convert.ToUInt64(v)})&mask);
                foreach(var (n,mask) in new (string,ulong)[]{("Inputs",0xFFFFFF),("Shifted",0x3FFFFFF),("YReg",0xFFFFFF),("FrcReg",0x1FFF),("AdrsReg",0xFFF),("MdecCt",65535),("IoAddr",0x7FFFF),("NeedRead",255),("NeedWrite",1),("MrdValue",0xFFFFFF),("WriteData",65535)})AccurateHash(ref dh,AccurateValue(ds,n,mask));
                ulong rh=14695981039346656037UL;foreach(ushort v in words)AccurateHash(ref rh,v);
                string actual=$"{scene} {step} {pcm:x16} {gen:x16} {dh:x16} {rh:x16}";
                Assert.Equal(lines[line++],actual);
            }
        }
        Assert.Equal(lines.Length,line);
    }
    

    [Fact]
    public void AccurateRoutesRegistersStackResetAndSampleClock()
    {
        Scsp chip=new(new Scsp.RegisterConnections(()=>{},()=>12345),ScspEngine.Accurate);
        try
        {
            Assert.Equal(ScspEngine.Accurate,chip.Engine);
            chip.WriteWord(0,0x1300);chip.WriteWord(12,0x100);chip.WriteWord(22,0xE000);
            Assert.Equal(0x300,chip.ReadWord(0));
            chip.WriteLong(0x600,0x1234ABCD);Assert.Equal(0x1234ABCDu,chip.ReadLong(0x600));
            chip.WriteByte(0x601,0xEF);Assert.Equal(0x12EF,chip.ReadWord(0x600));
            chip.WriteWord(0x680,0xFFFF);Assert.Equal(0,chip.ReadWord(0x680));
            chip.WriteWord(0x400,15);
            Assert.True(chip.ExecuteNewScspMixer(512,out int l,out int r));
            Assert.Equal((32767,32767),(l,r));
            Assert.Equal(1u,typeof(Scsp).GetField("_timerSampleCounter",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(chip));
            chip.WriteWord(0x400,0x10F);chip.Reset();
            Assert.Equal(0,chip.ReadWord(0));Assert.Equal(0u,chip.ReadLong(0x600));
            Assert.True(chip.ExecuteNewScspMixer(512,out l,out r));Assert.Equal((0,0),(l,r));
        }
        finally { chip.Dispose(); }
    }



    [Theory]
    [InlineData(10000)]
    [InlineData(20000)]
    [InlineData(32767)]
    [InlineData(-10000)]
    [InlineData(-20000)]
    [InlineData(-32768)]
    public void AccurateDac18NormalizesToThePcm16OutputWithoutWrapping(short sample)
    {
        Scsp.Dsp dsp = new(new byte[0x80000]);
        Scsp.Accurate generator = new(new byte[0x80000], dsp);
        generator.SetMasterVolume(15);
        generator.WriteSlotWord(16 * 32 + 22, 7 << 5);
        generator.RunSample(0, 0, sample, 0, 0, out short left, out short right);
        Assert.Equal((sample, sample), (left, right));
        generator.Dac18Bit = true;
        generator.RunSample(0, 0, sample, 0, 0, out left, out right);
        Assert.Equal((sample, sample), (left, right));
    }

    [Theory]
    [InlineData(ScspEngine.Legacy)]
    [InlineData(ScspEngine.Pipeline)]
    [InlineData(ScspEngine.Scsp2)]
    [InlineData(ScspEngine.Accurate)]
    public void SoundIrqKeepsTheHighestPendingLevelAndRecalculatesAfterWrites(ScspEngine engine)
    {
        Scsp chip = new(new Scsp.RegisterConnections(() => { }, () => 12345), engine);
        try
        {
            chip.WriteWord(0x424, 0x08);
            chip.WriteWord(0x426, 0x20);
            chip.WriteWord(0x428, 0x08);
            chip.WriteWord(0x41E, 0x28);
            chip.SendMidiInput(0x51);
            Assert.Equal(5, SoundIrqLevel(chip));
            chip.WriteWord(0x420, 0x20);
            Assert.Equal(5, SoundIrqLevel(chip));
            chip.WriteWord(0x41E, 0x20);
            Assert.Equal(2, SoundIrqLevel(chip));
            chip.WriteByte(0x41F, 0x28);
            Assert.Equal(5, SoundIrqLevel(chip));
            chip.WriteWord(0x422, 0x08);
            Assert.Equal(2, SoundIrqLevel(chip));
            chip.WriteWord(0x424, 0x20);
            chip.WriteByte(0x429, 0x20);
            Assert.Equal(7, SoundIrqLevel(chip));
            chip.WriteByte(0x423, 0x20);
            Assert.Equal(0, SoundIrqLevel(chip));
            chip.WriteWord(0x424, 0);
            chip.WriteWord(0x426, 0);
            chip.WriteWord(0x428, 0x80);
            typeof(Scsp).GetMethod("SoundInterrupt", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(chip, [0x100]);
            Assert.Equal(0, SoundIrqLevel(chip));
            chip.WriteByte(0x41E, 1);
            Assert.Equal(4, SoundIrqLevel(chip));
            chip.WriteByte(0x422, 1);
            Assert.Equal(0, SoundIrqLevel(chip));
        }
        finally { chip.Dispose(); }
    }

    [Fact]
    public void AccurateExposesAll32MadrsAtEveryAccessWidthAndDecodesMasa31()
    {
        Scsp chip = new(new Scsp.RegisterConnections(() => { }, () => 12345), ScspEngine.Accurate);
        try
        {
            for (uint i = 0; i < 32; i++)
            {
                uint address = 0x780 + 2 * i;
                chip.WriteWord(address, (ushort)(0x1200 + i));
                Assert.Equal(0x1200 + i, (uint)chip.ReadWord(address));
                chip.WriteByte(address, (byte)(0xA0 + i));
                chip.WriteByte(address + 1, (byte)(0x30 + i));
                Assert.Equal(0xA0 + i, (uint)chip.ReadByte(address));
                Assert.Equal(0x30 + i, (uint)chip.ReadByte(address + 1));
                Assert.Equal(((0xA0 + i) << 8) | (0x30 + i), (uint)chip.ReadWord(address));
            }
            for (uint i = 0; i < 32; i += 2)
            {
                uint value = ((0x2000 + i) << 16) | (0x2001 + i);
                chip.WriteLong(0x780 + 2 * i, value);
                Assert.Equal(value, chip.ReadLong(0x780 + 2 * i));
            }
            chip.WriteWord(0x7BE, 0x1234);
            chip.SoundRamWriteWord(0x2468, 0xBEEF);
            ulong instruction = (31UL << 2) | (1UL << 8) | (1UL << 29) | (1UL << 31);
            chip.WriteLong(0xBF8, (uint)(instruction >> 32));
            chip.WriteLong(0xBFC, (uint)instruction);
            var dsp = (Scsp.Dsp)typeof(Scsp).GetField("_dsp", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(chip)!;
            dsp.Execute();
            Assert.Equal(0x1234u, DspField<uint>(dsp, "IoAddr"));
            Assert.Equal(2, DspField<int>(dsp, "NeedRead"));
            dsp.Execute();
            Assert.Equal(0xBEEF00u, DspField<uint>(dsp, "MrdValue"));
        }
        finally { chip.Dispose(); }
    }



    [Fact]
    public void DspNativeMatchesInterpreterAcrossProgramsMemoryAndReset()
    {
        byte[] referenceRam = new byte[0x80000], nativeRam = new byte[0x80000];
        for(int i=0;i<referenceRam.Length;i++)referenceRam[i]=nativeRam[i]=unchecked((byte)(i*19+3));
        Scsp.Dsp reference = new(referenceRam), native = new(nativeRam) { UseDynarec = true };
        try
        {
            uint seed=0x789AB123;
            uint Next() { seed=unchecked(seed*1664525+1013904223);return seed; }
            for(int sample=0;sample<64;sample++)
            {
                if(sample==0 || sample==16 || sample==32)
                {
                    if(sample==32){reference.Reset();native.Reset();}
                    for(uint i=0;i<128;i++)
                    {
                        ulong op=((ulong)Next()<<32)|Next();
                        reference.SetMpro(op,i);native.SetMpro(op,i);
                    }
                }
                if (sample == 48 || sample == 50)
                {
                    for (uint i = 0; i < 128; i++)
                    {
                        ulong op = sample == 48 ? (1UL << 29) | (1UL << 30) | (1UL << 8) : 0;
                        reference.SetMpro(op, i); native.SetMpro(op, i);
                    }
                }
                for(uint i=0;i<64;i++){uint value=Next()&0x1FFF;reference.SetCoefficient(value,i);native.SetCoefficient(value,i);}
                for(uint i=0;i<32;i++){uint value=Next()&0xFFFF;reference.SetMemoryAddress(value,i);native.SetMemoryAddress(value,i);}
                for(uint i=0;i<16;i++){uint value=Next()&0xFFFFF;reference.AccumulateMix20(i,value);native.AccumulateMix20(i,value);}
                uint left=Next(),right=Next();reference.SetExternalInputs(left,right);native.SetExternalInputs(left,right);
                reference.SetRblRbp((uint)sample%4,(uint)sample%128);native.SetRblRbp((uint)sample%4,(uint)sample%128);
                reference.Execute();native.Execute();
                object a=DspStateOf(reference),b=DspStateOf(native);
                foreach(var field in a.GetType().GetFields(BindingFlags.Instance|BindingFlags.Public))
                {
                    object av=field.GetValue(a)!,bv=field.GetValue(b)!;
                    if(av is Array aa && bv is Array ba)
                        Assert.True(aa.Cast<object>().SequenceEqual(ba.Cast<object>()),$"sample={sample} field={field.Name}");
                    else Assert.True(av.Equals(bv),$"sample={sample} field={field.Name}: {av} != {bv}");
                }
                Assert.Equal(referenceRam,nativeRam);
                var block = Assert.IsAssignableFrom<SafeHandle>(typeof(Scsp.Dsp).GetField(Environment.Is64BitProcess?"_native64":"_native86",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(native));
                Assert.NotEqual((nuint)0, QueryDspMemory(block.DangerousGetHandle(), out var protection, (nuint)Marshal.SizeOf<DspMemoryInfo>()));
                Assert.Equal(0x20u, protection.Protect & 0xFF);
            }
        }
        finally {try {native.Dispose();} finally {reference.Dispose();}}
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DspMemoryInfo
    {
        public nint BaseAddress, AllocationBase;
        public uint AllocationProtect;
        public nuint RegionSize;
        public uint State, Protect, Type;
    }
    [DllImport("kernel32.dll", EntryPoint="VirtualQuery", SetLastError=true)]
    private static extern nuint QueryDspMemory(nint address, out DspMemoryInfo info, nuint length);
}
