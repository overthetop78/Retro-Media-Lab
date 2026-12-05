using System.IO;
using System.Reflection;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Dreamcast.Holly;

namespace RetroMediaLab.Chips.Tests.SegaEmu;

[CollectionDefinition("AICA hardware", DisableParallelization = true)]
public sealed class AicaHardwareCollection;

[Collection("AICA hardware")]
public sealed unsafe class AicaStateTests
{
    private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    private static object Channel => ((Array)typeof(AicaSoundGenerator).GetField("Channels", Fields)!.GetValue(null)!).GetValue(0)!;
    private static object Get(object owner, string name) => owner.GetType().GetField(name, Fields)!.GetValue(owner)!;
    private static void Set(object owner, string name, object value) => owner.GetType().GetField(name, Fields)!.SetValue(owner, value);
    private static void SetEnvelope(object channel, string name, params (string Field, object Value)[] values)
    {
        object envelope = Get(channel, name);
        foreach (var value in values) Set(envelope, value.Field, value.Value);
        Set(channel, name, envelope);
    }
    private static void Write(uint address, ushort value)
    {
        *(ushort*)(AicaMemory.Registers + address) = value;
        AicaSoundGenerator.WriteChannelReg(0, address, 2);
    }
    private static byte[] Save()
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true)) AicaSoundGenerator.Serialize(writer);
        return stream.ToArray();
    }
    private static void Load(byte[] state)
    {
        using var stream = new MemoryStream(state);
        using var reader = new BinaryReader(stream);
        AicaSoundGenerator.Deserialize(reader, 851);
        Assert.Equal(stream.Length, stream.Position);
    }
    private static short[] Render()
    {
        var pcm = new List<short>();
        try
        {
            AicaMachine.SampleOutput = (left, right) => { pcm.Add(left); pcm.Add(right); };
            for (int i = 0; i < 4096; i++) AicaSoundGenerator.Sample();
            return pcm.ToArray();
        }
        finally { AicaMachine.SampleOutput = null; }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void PitchRespectsPcmAndAdpcmOctaveRangesWithoutChangingTheRegister(int format)
    {
        using var context = new AicaTestContext();
        foreach (int octave in new[] { -1, 0, 1, 2, 7 })
        foreach (uint fraction in new[] { 0u, 1023u })
        {
            Write(0, (ushort)(format << 7));
            ushort pitch = (ushort)(((octave & 15) << 11) | fraction);
            Write(0x18, pitch);
            uint expected = 1024u | fraction;
            expected = octave < 0 ? expected >> -octave : expected << (format >= 2 ? Math.Min(octave, 1) : octave);
            Assert.Equal(expected, (uint)Get(Channel, "UpdateRate"));
            Assert.Equal(pitch, *(ushort*)(AicaMemory.Registers + 0x18));
        }
    }

    [Fact]
    public void FormatAndNoiseWritesRefreshPitchWithoutRewritingOctave()
    {
        using var context = new AicaTestContext();
        ushort pitch = (ushort)((7 << 11) | 777);
        uint full = (1024u | 777u) << 7, limited = (1024u | 777u) << 1;
        Write(0x18, pitch);
        Assert.Equal(full, (uint)Get(Channel, "UpdateRate"));
        Write(0, 0x100); // PCM16 -> ADPCM, word write at offset 0.
        Assert.Equal(limited, (uint)Get(Channel, "UpdateRate"));
        AicaMemory.WriteRegisterInternal(0u, (byte)0x80); // ADPCM stream, low byte.
        Assert.Equal(limited, (uint)Get(Channel, "UpdateRate"));
        AicaMemory.WriteRegisterInternal(1u, (byte)0); // PCM8, high byte.
        Assert.Equal(full, (uint)Get(Channel, "UpdateRate"));
        AicaMemory.WriteRegisterInternal(1u, (byte)1); // ADPCM stream.
        Assert.Equal(limited, (uint)Get(Channel, "UpdateRate"));
        AicaMemory.WriteRegisterInternal(1u, (byte)5); // SSCTL noise overrides ADPCM.
        Assert.Equal(full, (uint)Get(Channel, "UpdateRate"));
        AicaMemory.WriteRegisterInternal(1u, (byte)1);
        Assert.Equal(limited, (uint)Get(Channel, "UpdateRate"));
        Assert.Equal(pitch, *(ushort*)(AicaMemory.Registers + 0x18));
    }

    [Fact]
    public void AttackFilterRestoresItsLevelHistoryFractionAndFollowingPcm()
    {
        using var context = new AicaTestContext();
        Write(0x0c, 32768);
        Write(0x24, 0x0f00);
        for (uint offset = 0x2c; offset <= 0x3c; offset += 4) Write(offset, 0x1800);
        Write(0, 0xc200); // PCM16, loop, KYONB and KYONEX.
        object channel = Channel;
        var aegState = Get(Get(channel, "Aeg"), "State").GetType();
        channel.GetType().GetMethod("SetAegState", Fields)!.Invoke(channel, [Enum.ToObject(aegState, 1), true]);
        SetEnvelope(channel, "Aeg", ("Value", 0));
        SetEnvelope(channel, "Feg", ("Value", 0x1234u << 16), ("Previous1", 12345), ("Previous2", -6789), ("Fraction", -123456));
        byte[] registers = AicaMemory.RegisterBytes.ToArray(), state = Save();
        short[] expected = Render();
        Assert.Contains(expected, sample => sample != 0);
        byte[] final = Save();
        registers.CopyTo(AicaMemory.RegisterBytes);
        Load(state);
        Assert.Equal(state, Save());
        Assert.Equal(expected, Render());
        Assert.Equal(final, Save());
    }

    [Fact]
    public void ReleaseRestoreDoesNotConsumeAnUncommittedKeyOnBit()
    {
        using var context = new AicaTestContext();
        Write(0, 0x4000); // KYONB pending, KYONEX not written yet.
        Assert.False((bool)Get(Channel, "Enabled"));
        byte[] state = Save();
        Load(state);
        Assert.Equal(0x4000, *(ushort*)AicaMemory.Registers & 0x4000);
        Assert.Equal(state, Save());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LfoRestorePreservesPhaseAndCounter(bool random)
    {
        using var context = new AicaTestContext();
        Write(0x1c, random ? (ushort)0x0318 : (ushort)0);
        object lfo = Get(Channel, "Lfo");
        Set(lfo, "State", (byte)53);
        Set(lfo, "Counter", random ? 1u : 23u);
        byte[] state = Save();
        Load(state);
        Assert.Equal((byte)53, Get(lfo, "State"));
        Assert.Equal(random ? 1u : 23u, Get(lfo, "Counter"));
        Assert.Equal(state, Save());
    }

    [Fact]
    public void MonitorsSelectFegAndKeepLoopAcknowledgementAndLegacyAegEncoding()
    {
        using var context = new AicaTestContext();
        object channel = Channel;
        Type stateType = Get(Get(channel, "Feg"), "State").GetType();
        SetEnvelope(channel, "Feg", ("Value", 0x0abcu << 16), ("State", Enum.ToObject(stateType, 2)));
        SetEnvelope(channel, "Aeg", ("Value", 0x123 << 16), ("State", Enum.ToObject(stateType, 1)));
        object loop = Get(channel, "Loop");
        Set(loop, "Looped", (byte)1); Set(channel, "Loop", loop);
        AicaMemory.CommonData->AFSEL = 1;
        AicaSoundGenerator.ReadCommonReg(0x2810, true);
        Assert.Equal(0xabcu, AicaMemory.CommonData->EG);
        Assert.Equal(2u, AicaMemory.CommonData->SGC);
        Assert.Equal(1u, AicaMemory.CommonData->LP);
        Assert.Equal((byte)1, Get(Get(channel, "Loop"), "Looped"));
        AicaSoundGenerator.ReadCommonReg(0x2811, true);
        Assert.Equal((byte)0, Get(Get(channel, "Loop"), "Looped"));
        AicaMemory.CommonData->AFSEL = 0;
        AicaSoundGenerator.ReadCommonReg(0x2810, false);
        Assert.Equal(0x123u, AicaMemory.CommonData->EG);
        Assert.Equal(1u, AicaMemory.CommonData->SGC);
        SetEnvelope(channel, "Aeg", ("Value", 0x3c0 << 16));
        AicaSoundGenerator.ReadCommonReg(0x2810, false);
        Assert.Equal(0x1fffu, AicaMemory.CommonData->EG);
    }

    [Fact]
    public void MidiFullReportsOccupancyBeforeReadingWithoutConsumingTheStatusByte()
    {
        using var context = new AicaTestContext();
        Aica.MidiSend(0x11);
        Assert.Single(Aica.MidiSendBuffer);
        Assert.Equal(0u, AicaMemory.CommonData->MIEMP);
        AicaSoundGenerator.ReadCommonReg(0x2809, true);
        Assert.Equal(0u, AicaMemory.CommonData->MIFUL);
        Assert.Single(Aica.MidiSendBuffer);
        Aica.MidiSend(0x22); Aica.MidiSend(0x33); Aica.MidiSend(0x44);
        Assert.Equal(1u, AicaMemory.CommonData->MIFUL);
        uint armPending = AicaMemory.SCIPD->Full, mainPending = AicaMemory.MCIPD->Full;
        Aica.MidiSend(0x55);
        Assert.Equal(4, Aica.MidiSendBuffer.Count);
        Assert.Equal(1u, AicaMemory.CommonData->MIOVF);
        Assert.Equal(armPending, AicaMemory.SCIPD->Full);
        Assert.Equal(mainPending, AicaMemory.MCIPD->Full);
        AicaSoundGenerator.ReadCommonReg(0x2809, true);
        Assert.Equal(1u, AicaMemory.CommonData->MIFUL);
        Assert.Equal(4, Aica.MidiSendBuffer.Count);
        AicaSoundGenerator.ReadCommonReg(0x2808, false);
        Assert.Equal(1u, AicaMemory.CommonData->MIFUL);
        Assert.Equal(0x11u, AicaMemory.CommonData->MIBUF);
        Assert.Equal(3, Aica.MidiSendBuffer.Count);
        AicaSoundGenerator.ReadCommonReg(0x2809, true);
        Assert.Equal(0u, AicaMemory.CommonData->MIFUL);
        Assert.Equal(3, Aica.MidiSendBuffer.Count);
        foreach (uint value in new uint[] { 0x22, 0x33, 0x44 })
        {
            AicaSoundGenerator.ReadCommonReg(0x2808, true);
            Assert.Equal(value, AicaMemory.CommonData->MIBUF);
            Assert.Equal(0u, AicaMemory.CommonData->MIEMP); // Occupancy before the last dequeue.
        }
        Assert.Empty(Aica.MidiSendBuffer);
        AicaSoundGenerator.ReadCommonReg(0x2809, true);
        Assert.Equal(1u, AicaMemory.CommonData->MIEMP);
        Assert.Equal(1u, AicaMemory.CommonData->MIOVF);
        Aica.MidiSend(0x66);
        Assert.Equal(new byte[] { 0x66 }, Aica.MidiSendBuffer.ToArray());
        Assert.Equal(0u, AicaMemory.CommonData->MIEMP);
        Assert.Equal(1u, AicaMemory.CommonData->MIOVF);

        byte[] registers = AicaMemory.RegisterBytes.ToArray(), state = Save();
        int tailBytes = sizeof(uint) + Aica.MidiSendBuffer.Count;
        Aica.MidiSendBuffer.Clear();
        AicaMemory.CommonData->MIOVF = 0;
        registers.CopyTo(AicaMemory.RegisterBytes); // Register image is restored by AicaInterface before this component.
        Load(state);
        Assert.Equal(new byte[] { 0x66 }, Aica.MidiSendBuffer.ToArray());
        Assert.Equal(registers, AicaMemory.RegisterBytes.ToArray());
        Assert.Equal(state, Save());

        using var legacy = new MemoryStream();
        using (var writer = new BinaryWriter(legacy, System.Text.Encoding.UTF8, true))
        {
            writer.Write(state.AsSpan(0, state.Length - tailBytes));
            writer.Write(6u);
            writer.Write(new byte[] { 0xa1, 0xa2, 0xa3, 0xa4, 0xa5, 0xa6 });
            writer.Write(0x13572468u);
        }
        AicaMemory.CommonData->MIOVF = 0;
        legacy.Position = 0;
        using (var reader = new BinaryReader(legacy, System.Text.Encoding.UTF8, true))
        {
            AicaSoundGenerator.Deserialize(reader, 851);
            Assert.Equal(0x13572468u, reader.ReadUInt32());
            Assert.Equal(legacy.Length, legacy.Position);
        }
        Assert.Equal(new byte[] { 0xa1, 0xa2, 0xa3, 0xa4 }, Aica.MidiSendBuffer.ToArray());
        Assert.Equal(1u, AicaMemory.CommonData->MIOVF);
    }

    [Fact]
    public void MemoryResetClearsMidiFifoAndRamButKeepsItsExternalReceiverUntilTermination()
    {
        using var context = new AicaTestContext();
        int received = 0;
        AicaMemory.SetMidiReceiver(_ => received++);
        foreach (byte value in new byte[] { 0x11, 0x22, 0x33, 0x44, 0x55 }) Aica.MidiSend(value);
        Assert.Equal(1u, AicaMemory.CommonData->MIOVF);
        AicaMemory.InitMem();
        Assert.Empty(Aica.MidiSendBuffer);
        Assert.Equal(0u, AicaMemory.CommonData->MIOVF);
        Assert.Equal(0, AicaInterface.Ram[AicaInterface.RamSize - 1]);
        AicaMemory.WriteRegisterInternal(0x280cu, (byte)0x55);
        Assert.Equal(1, received);
        AicaMemory.TermMem();
        AicaMemory.WriteRegisterInternal(0x280cu, (byte)0x55);
        Assert.Equal(1, received);
    }

    [Theory]
    [InlineData(1u)]
    [InlineData(1178u)]
    public void CddaRestoreRejectsOddOrOutOfRangeSampleIndices(uint index)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        RetroMediaLab.Chips.Controllers.Sega.GdRom.GdRomMedia.SerializeAudioSamples(writer);
        byte[] previous = stream.ToArray();
        byte[] invalid = previous.ToArray();
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(invalid.AsSpan(invalid.Length - 4), index);
        try
        {
            using var reader = new BinaryReader(new MemoryStream(invalid));
            Assert.Throws<InvalidDataException>(() => RetroMediaLab.Chips.Controllers.Sega.GdRom.GdRomMedia.DeserializeAudioSamples(reader));
        }
        finally
        {
            using var reader = new BinaryReader(new MemoryStream(previous));
            RetroMediaLab.Chips.Controllers.Sega.GdRom.GdRomMedia.DeserializeAudioSamples(reader);
        }
    }

    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)]
    [InlineData(4)] [InlineData(5)] [InlineData(6)] [InlineData(7)]
    public void TimersPreserveZeroAdvanceAtTheirSelectedDivider(int mode)
    {
        using var context = new AicaTestContext();
        for (uint id = 0; id < 3; id++)
        {
            AicaMemory.SCIPD->Full = AicaMemory.MCIPD->Full = 0;
            *(ushort*)(AicaMemory.Registers + 0x2890 + id * 4) = (ushort)((mode << 8) | 254);
            var timer = new AicaTimer(); timer.Init(AicaMemory.Registers, id);
            int phase = timer.CStep;
            timer.StepTimer(0);
            Assert.Equal(phase, timer.CStep);
            Assert.Equal(254, AicaMemory.Registers[0x2890 + id * 4]);
            Assert.Equal(0u, AicaMemory.SCIPD->Full);
            Assert.Equal(0u, AicaMemory.MCIPD->Full);
        }
    }

    [Fact]
    public void MainInterruptRemainsALevelAndResynchronizesAfterHostStateRestore()
    {
        using var context = new AicaTestContext();
        const uint irqMask = 1u << ((int)HollyInterruptId.SpuIrq & 31);
        bool previous = (HollySystemBus.SB_ISTEXT & irqMask) != 0;
        var cpuContext = Sh4DreamcastRuntime.Context;
        nuint previousContextAddress = cpuContext.NativeAddress;
        Sh4ContextData interruptContext = default;
        var interrupts = Sh4DreamcastRuntime.AddressSpace.Interrupts;
        FieldInfo pending = interrupts.GetType().GetField("_pending", Fields)!;
        object previousPending = pending.GetValue(interrupts)!;
        cpuContext.BindNativeAddress((nuint)(&interruptContext));
        var host = typeof(HollySystemBus).GetMethod("AicaMainInterruptChanged", Fields)!.CreateDelegate<Action<bool>>();
        var levels = new List<bool>();
        try
        {
            Aica.MainInterruptChanged = asserted => { levels.Add(asserted); host(asserted); };
            AicaMemory.MCIPD->Full = 0;
            AicaMemory.MCIEB->MIDI_IN = 1;
            Aica.ResynchronizeMainInterrupt();
            levels.Clear();
            Aica.MidiSend(0x11);
            Aica.MidiSend(0x22);
            Assert.Equal(new[] { true }, levels);
            Assert.NotEqual(0u, HollySystemBus.SB_ISTEXT & irqMask);
            typeof(HollyInterruptController).GetMethod("WriteSbIstext", Fields)!.Invoke(null, [0u, irqMask]);
            Assert.NotEqual(0u, HollySystemBus.SB_ISTEXT & irqMask); // CPU cannot acknowledge this external level.
            HollyInterruptController.CancelInterrupt(HollyInterruptId.SpuIrq); // Host restore/reset lost its view.
            Aica.ResynchronizeMainInterrupt();
            Assert.NotEqual(0u, HollySystemBus.SB_ISTEXT & irqMask);
            Aica.WriteTimerAndInterruptRegister(Aica.MCIRE_addr, AicaMemory.MCIPD->Full);
            Assert.Equal(0u, HollySystemBus.SB_ISTEXT & irqMask);
            Assert.Equal(new[] { true, true, false }, levels);
        }
        finally
        {
            try
            {
                if (previous) HollyInterruptController.RaiseInterrupt(HollyInterruptId.SpuIrq);
                else HollyInterruptController.CancelInterrupt(HollyInterruptId.SpuIrq);
            }
            finally
            {
                pending.SetValue(interrupts, previousPending);
                cpuContext.BindNativeAddress(previousContextAddress);
            }
        }
    }

    [Fact]
    public void RtcAdvancesOneSecondAndRestoresItsWriteEnableAndBinaryLayout()
    {
        using var original = new MemoryStream();
        using (var writer = new BinaryWriter(original, System.Text.Encoding.UTF8, true)) AicaRtc.Serialize(writer);
        try
        {
            AicaRtc.WriteRegister(8, 1u);
            AicaRtc.WriteRegister(4, 0xffffu);
            AicaRtc.WriteRegister(0, 0x1234u);
            AicaRtc.AdvanceSecond();
            Assert.Equal(0x1235u, AicaRtc.ReadRegister<uint>(0));
            Assert.Equal(0u, AicaRtc.ReadRegister<uint>(4));
            AicaRtc.WriteRegister(4, 0x9999u); // High word write closed the enable latch.
            Assert.Equal(0u, AicaRtc.ReadRegister<uint>(4));
            AicaRtc.WriteRegister(8, 1u);
            using var state = new MemoryStream();
            using (var writer = new BinaryWriter(state, System.Text.Encoding.UTF8, true)) AicaRtc.Serialize(writer);
            Assert.Equal(8, state.Length);
            Assert.Equal(new byte[] { 1, 0, 0, 0, 0, 0, 0x35, 0x12 }, state.ToArray());
            AicaRtc.WriteRegister(0, 0u);
            state.Position = 0;
            using (var reader = new BinaryReader(state, System.Text.Encoding.UTF8, true)) AicaRtc.Deserialize(reader);
            AicaRtc.WriteRegister(4, 0x5678u); // Restored enable latch must allow this write.
            Assert.Equal(0x5678u, AicaRtc.ReadRegister<uint>(4));
        }
        finally
        {
            original.Position = 0;
            using var reader = new BinaryReader(original);
            AicaRtc.Deserialize(reader);
        }
    }

}
