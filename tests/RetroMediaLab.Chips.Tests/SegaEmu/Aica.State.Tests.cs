using RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Timers;
using RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Rtc;
using RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;
using System.IO;
using System.Reflection;
using RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;
using RetroMediaLab.Chips.Tests.Controllers.NEC.Holly;
using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;

namespace RetroMediaLab.Chips.Tests.SegaEmu;

[CollectionDefinition("AICA hardware", DisableParallelization = true)]
public sealed class AicaHardwareCollection;

[Collection("AICA hardware")]
public sealed unsafe class AicaStateTests : IDisposable
{
    private readonly AicaTestContext _context = new();
    public void Dispose() => _context.Dispose();
    private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    private object Channel => ((Array)typeof(AicaSoundGenerator).GetField("Channels", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(_context.Core.SoundGenerator)!).GetValue(0)!;
    private object Get(object owner, string name) => owner.GetType().GetField(name, Fields)!.GetValue(owner)!;
    private void Set(object owner, string name, object value) => owner.GetType().GetField(name, Fields)!.SetValue(owner, value);
    private void SetEnvelope(object channel, string name, params (string Field, object Value)[] values)
    {
        object envelope = Get(channel, name);
        foreach (var value in values) Set(envelope, value.Field, value.Value);
        Set(channel, name, envelope);
    }
    private void Write(uint address, ushort value)
    {
        *(ushort*)(_context.Core.Memory.Registers + address) = value;
        _context.Core.SoundGenerator.WriteChannelReg(0, address, 2);
    }
    private byte[] Save()
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true))
        {
            _context.Core.SoundGenerator.SerializeChannels(writer);
            _context.Core.SerializeMidiState(writer);
        }
        return stream.ToArray();
    }
    private void Load(byte[] state)
    {
        using var stream = new MemoryStream(state);
        using var reader = new BinaryReader(stream);
        _context.Core.SoundGenerator.DeserializeChannels(reader);
        _context.Core.DeserializeMidiState(reader);
        Assert.Equal(stream.Length, stream.Position);
    }
    private short[] Render()
    {
        var pcm = new List<short>();
        try
        {
            _context.Core.SoundGenerator.SampleOutput = (left, right) => { pcm.Add(left); pcm.Add(right); };
            for (int i = 0; i < 4096; i++) _context.Core.SoundGenerator.Sample();
            return pcm.ToArray();
        }
        finally { _context.Core.SoundGenerator.SampleOutput = null; }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void PitchRespectsPcmAndAdpcmOctaveRangesWithoutChangingTheRegister(int format)
    {
        var context = _context;
        foreach (int octave in new[] { -1, 0, 1, 2, 7 })
        foreach (uint fraction in new[] { 0u, 1023u })
        {
            Write(0, (ushort)(format << 7));
            ushort pitch = (ushort)(((uint)(octave & 15) << 11) | fraction);
            Write(0x18, pitch);
            uint expected = 1024u | fraction;
            expected = octave < 0 ? expected >> -octave : expected << (format >= 2 ? Math.Min(octave, 1) : octave);
            Assert.Equal(expected, (uint)Get(Channel, "UpdateRate"));
            Assert.Equal(pitch, *(ushort*)(_context.Core.Memory.Registers + 0x18));
        }
    }

    [Fact]
    public void FormatAndNoiseWritesRefreshPitchWithoutRewritingOctave()
    {
        var context = _context;
        ushort pitch = (ushort)((7 << 11) | 777);
        uint full = (1024u | 777u) << 7, limited = (1024u | 777u) << 1;
        Write(0x18, pitch);
        Assert.Equal(full, (uint)Get(Channel, "UpdateRate"));
        Write(0, 0x100); // PCM16 -> ADPCM, word write at offset 0.
        Assert.Equal(limited, (uint)Get(Channel, "UpdateRate"));
        _context.Core.Memory.WriteRegisterInternal(0u, (byte)0x80); // ADPCM stream, low byte.
        Assert.Equal(limited, (uint)Get(Channel, "UpdateRate"));
        _context.Core.Memory.WriteRegisterInternal(1u, (byte)0); // PCM8, high byte.
        Assert.Equal(full, (uint)Get(Channel, "UpdateRate"));
        _context.Core.Memory.WriteRegisterInternal(1u, (byte)1); // ADPCM stream.
        Assert.Equal(limited, (uint)Get(Channel, "UpdateRate"));
        _context.Core.Memory.WriteRegisterInternal(1u, (byte)5); // SSCTL noise overrides ADPCM.
        Assert.Equal(full, (uint)Get(Channel, "UpdateRate"));
        _context.Core.Memory.WriteRegisterInternal(1u, (byte)1);
        Assert.Equal(limited, (uint)Get(Channel, "UpdateRate"));
        Assert.Equal(pitch, *(ushort*)(_context.Core.Memory.Registers + 0x18));
    }

    [Fact]
    public void AttackFilterRestoresItsLevelHistoryFractionAndFollowingPcm()
    {
        var context = _context;
        Write(0x0c, 32768);
        Write(0x24, 0x0f00);
        for (uint offset = 0x2c; offset <= 0x3c; offset += 4) Write(offset, 0x1800);
        Write(0, 0xc200); // PCM16, loop, KYONB and KYONEX.
        object channel = Channel;
        var aegState = Get(Get(channel, "Aeg"), "State").GetType();
        channel.GetType().GetMethod("SetAegState", Fields)!.Invoke(channel, [Enum.ToObject(aegState, 1), true]);
        SetEnvelope(channel, "Aeg", ("Value", 0));
        SetEnvelope(channel, "Feg", ("Value", 0x1234u << 16), ("Previous1", 12345), ("Previous2", -6789), ("Fraction", -123456));
        byte[] registers = _context.Core.Memory.RegisterBytes.ToArray(), state = Save();
        short[] expected = Render();
        Assert.Contains(expected, sample => sample != 0);
        byte[] final = Save();
        registers.CopyTo(_context.Core.Memory.RegisterBytes);
        Load(state);
        Assert.Equal(state, Save());
        Assert.Equal(expected, Render());
        Assert.Equal(final, Save());
    }

    [Fact]
    public void ReleaseRestoreDoesNotConsumeAnUncommittedKeyOnBit()
    {
        var context = _context;
        Write(0, 0x4000); // KYONB pending, KYONEX not written yet.
        Assert.False((bool)Get(Channel, "Enabled"));
        byte[] state = Save();
        Load(state);
        Assert.Equal(0x4000, *(ushort*)_context.Core.Memory.Registers & 0x4000);
        Assert.Equal(state, Save());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LfoRestorePreservesPhaseAndCounter(bool random)
    {
        var context = _context;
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
        var context = _context;
        object channel = Channel;
        Type stateType = Get(Get(channel, "Feg"), "State").GetType();
        SetEnvelope(channel, "Feg", ("Value", 0x0abcu << 16), ("State", Enum.ToObject(stateType, 2)));
        SetEnvelope(channel, "Aeg", ("Value", 0x123 << 16), ("State", Enum.ToObject(stateType, 1)));
        object loop = Get(channel, "Loop");
        Set(loop, "Looped", (byte)1); Set(channel, "Loop", loop);
        _context.Core.Memory.CommonData->AFSEL = 1;
        _context.Core.SoundGenerator.ReadChannelMonitor(0x2810, true);
        Assert.Equal(0xabcu, _context.Core.Memory.CommonData->EG);
        Assert.Equal(2u, _context.Core.Memory.CommonData->SGC);
        Assert.Equal(1u, _context.Core.Memory.CommonData->LP);
        Assert.Equal((byte)1, Get(Get(channel, "Loop"), "Looped"));
        _context.Core.SoundGenerator.ReadChannelMonitor(0x2811, true);
        Assert.Equal((byte)0, Get(Get(channel, "Loop"), "Looped"));
        _context.Core.Memory.CommonData->AFSEL = 0;
        _context.Core.SoundGenerator.ReadChannelMonitor(0x2810, false);
        Assert.Equal(0x123u, _context.Core.Memory.CommonData->EG);
        Assert.Equal(1u, _context.Core.Memory.CommonData->SGC);
        SetEnvelope(channel, "Aeg", ("Value", 0x3c0 << 16));
        _context.Core.SoundGenerator.ReadChannelMonitor(0x2810, false);
        Assert.Equal(0x1fffu, _context.Core.Memory.CommonData->EG);
    }

    [Fact]
    public void MidiFullReportsOccupancyBeforeReadingWithoutConsumingTheStatusByte()
    {
        var context = _context;
        _context.Core.MidiSend(0x11);
        Assert.Single(_context.MidiInputFifo);
        Assert.Equal(0u, _context.Core.Memory.CommonData->MIEMP);
        _ = _context.Core.Memory.ReadRegisterInternal<byte>(0x2809);
        Assert.Equal(0u, _context.Core.Memory.CommonData->MIFUL);
        Assert.Single(_context.MidiInputFifo);
        _context.Core.MidiSend(0x22); _context.Core.MidiSend(0x33); _context.Core.MidiSend(0x44);
        Assert.Equal(1u, _context.Core.Memory.CommonData->MIFUL);
        uint armPending = _context.Core.Memory.SCIPD->Full, mainPending = _context.Core.Memory.MCIPD->Full;
        _context.Core.MidiSend(0x55);
        Assert.Equal(4, _context.MidiInputFifo.Count);
        Assert.Equal(1u, _context.Core.Memory.CommonData->MIOVF);
        Assert.Equal(armPending, _context.Core.Memory.SCIPD->Full);
        Assert.Equal(mainPending, _context.Core.Memory.MCIPD->Full);
        _ = _context.Core.Memory.ReadRegisterInternal<byte>(0x2809);
        Assert.Equal(1u, _context.Core.Memory.CommonData->MIFUL);
        Assert.Equal(4, _context.MidiInputFifo.Count);
        _ = _context.Core.Memory.ReadRegisterInternal<ushort>(0x2808);
        Assert.Equal(1u, _context.Core.Memory.CommonData->MIFUL);
        Assert.Equal(0x11u, _context.Core.Memory.CommonData->MIBUF);
        Assert.Equal(3, _context.MidiInputFifo.Count);
        _ = _context.Core.Memory.ReadRegisterInternal<byte>(0x2809);
        Assert.Equal(0u, _context.Core.Memory.CommonData->MIFUL);
        Assert.Equal(3, _context.MidiInputFifo.Count);
        foreach (uint value in new uint[] { 0x22, 0x33, 0x44 })
        {
            _ = _context.Core.Memory.ReadRegisterInternal<byte>(0x2808);
            Assert.Equal(value, _context.Core.Memory.CommonData->MIBUF);
            Assert.Equal(0u, _context.Core.Memory.CommonData->MIEMP); // Occupancy before the last dequeue.
        }
        Assert.Empty(_context.MidiInputFifo);
        _ = _context.Core.Memory.ReadRegisterInternal<byte>(0x2809);
        Assert.Equal(1u, _context.Core.Memory.CommonData->MIEMP);
        Assert.Equal(1u, _context.Core.Memory.CommonData->MIOVF);
        _context.Core.MidiSend(0x66);
        Assert.Equal(new byte[] { 0x66 }, _context.MidiInputFifo.ToArray());
        Assert.Equal(0u, _context.Core.Memory.CommonData->MIEMP);
        Assert.Equal(1u, _context.Core.Memory.CommonData->MIOVF);

        byte[] registers = _context.Core.Memory.RegisterBytes.ToArray(), state = Save();
        int tailBytes = sizeof(uint) + _context.MidiInputFifo.Count;
        _context.MidiInputFifo.Clear();
        _context.Core.Memory.CommonData->MIOVF = 0;
        registers.CopyTo(_context.Core.Memory.RegisterBytes); // Register image is restored by AicaInterface before this component.
        Load(state);
        Assert.Equal(new byte[] { 0x66 }, _context.MidiInputFifo.ToArray());
        Assert.Equal(registers, _context.Core.Memory.RegisterBytes.ToArray());
        Assert.Equal(state, Save());

        using var legacy = new MemoryStream();
        using (var writer = new BinaryWriter(legacy, System.Text.Encoding.UTF8, true))
        {
            writer.Write(state.AsSpan(0, state.Length - tailBytes));
            writer.Write(6u);
            writer.Write(new byte[] { 0xa1, 0xa2, 0xa3, 0xa4, 0xa5, 0xa6 });
            writer.Write(0x13572468u);
        }
        _context.Core.Memory.CommonData->MIOVF = 0;
        legacy.Position = 0;
        using (var reader = new BinaryReader(legacy, System.Text.Encoding.UTF8, true))
        {
            _context.Core.SoundGenerator.DeserializeChannels(reader);
            _context.Core.DeserializeMidiState(reader);
            Assert.Equal(0x13572468u, reader.ReadUInt32());
            Assert.Equal(legacy.Length, legacy.Position);
        }
        Assert.Equal(new byte[] { 0xa1, 0xa2, 0xa3, 0xa4 }, _context.MidiInputFifo.ToArray());
        Assert.Equal(1u, _context.Core.Memory.CommonData->MIOVF);
    }

    [Fact]
    public void AicaMemoryResetClearsMidiFifoAndRamButKeepsItsExternalReceiverUntilTermination()
    {
        var context = _context;
        int received = 0;
        _context.Core.Memory.SetMidiReceiver(_ => received++);
        foreach (byte value in new byte[] { 0x11, 0x22, 0x33, 0x44, 0x55 }) _context.Core.MidiSend(value);
        Assert.Equal(1u, _context.Core.Memory.CommonData->MIOVF);
        _context.Core.ClearMemory();
        Assert.Empty(_context.MidiInputFifo);
        Assert.Equal(0u, _context.Core.Memory.CommonData->MIOVF);
        Assert.Equal(0, _context.Core.Port.Ram[_context.Core.Port.RamSize - 1]);
        _context.Core.Memory.WriteRegisterInternal(0x280cu, (byte)0x55);
        Assert.Equal(1, received);
        _context.Core.Memory.SetMidiReceiver(null);
        _context.Core.Memory.WriteRegisterInternal(0x280cu, (byte)0x55);
        Assert.Equal(1, received);
    }

    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)]
    [InlineData(4)] [InlineData(5)] [InlineData(6)] [InlineData(7)]
    public void TimersTickAtTheirSelectedDividerAndRaiseTheirOwnInterrupt(int mode)
    {
        uint[] interruptBits = [0x40u, 0x80u, 0x100u];
        int divider = 1 << mode;
        for (uint id = 0; id < 3; id++)
        {
            _context.Core.Memory.SCIPD->Full = _context.Core.Memory.MCIPD->Full = 0;
            *(ushort*)(_context.Core.Memory.Registers + 0x2890 + id * 4) = (ushort)((mode << 8) | 254);
            var timer = new AicaTimer();
            timer.Init(_context.Core.Memory.Registers, id);
            for (int sample = 1; sample < divider; sample++)
                timer.StepOneSample();
            Assert.Equal(254, _context.Core.Memory.Registers[0x2890 + id * 4]);
            timer.StepOneSample();
            Assert.Equal(255, _context.Core.Memory.Registers[0x2890 + id * 4]);
            Assert.Equal(0u, _context.Core.Memory.SCIPD->Full);
            Assert.Equal(0u, _context.Core.Memory.MCIPD->Full);
            for (int sample = 0; sample < divider; sample++)
                timer.StepOneSample();
            Assert.Equal(0, _context.Core.Memory.Registers[0x2890 + id * 4]);
            Assert.Equal(interruptBits[id], _context.Core.Memory.SCIPD->Full);
            Assert.Equal(interruptBits[id], _context.Core.Memory.MCIPD->Full);
            Assert.Equal(divider, timer.SamplesUntilTick);
            Assert.Equal((uint)divider, timer.SamplesPerTick);
        }
    }

    [Fact]
    public void MainInterruptRemainsALevelAndResynchronizesAfterHostStateRestore()
    {
        using var hollyFixture = new HollyTestContext();
        var holly = hollyFixture.Chip;
        var context = _context;
        const uint irqMask = 1u << ((int)HollyInterruptId.SpuIrq & 31);
        bool previous = (holly.SB_ISTEXT & irqMask) != 0;
        var cpuContext = context.Cpu.Runtime.Context;
        nuint previousContextAddress = cpuContext.NativeAddress;
        Sh4ContextData interruptContext = default;
        var interrupts = context.Cpu.Runtime.AddressSpace.Interrupts;
        FieldInfo pending = interrupts.GetType().GetField("_pending", Fields)!;
        object previousPending = pending.GetValue(interrupts)!;
        cpuContext.BindNativeAddress((nuint)(&interruptContext));
        var host = typeof(HollyChip).GetMethod("AicaMainInterruptChanged", Fields)!.CreateDelegate<Action<bool>>(holly);
        var levels = new List<bool>();
        try
        {
            _context.Core.MainInterruptChanged = asserted => { levels.Add(asserted); host(asserted); };
            _context.Core.Memory.MCIPD->Full = 0;
            _context.Core.Memory.MCIEB->MIDI_IN = 1;
            _context.Core.ResynchronizeMainInterrupt();
            levels.Clear();
            _context.Core.MidiSend(0x11);
            _context.Core.MidiSend(0x22);
            Assert.Equal(new[] { true }, levels);
            Assert.NotEqual(0u, holly.SB_ISTEXT & irqMask);
            typeof(HollyInterruptController).GetMethod("WriteSbIstext", Fields)!.Invoke(holly.Interrupts, [0u, irqMask]);
            Assert.NotEqual(0u, holly.SB_ISTEXT & irqMask); // CPU cannot acknowledge this external level.
            holly.Interrupts.CancelInterrupt(HollyInterruptId.SpuIrq); // Host restore/reset lost its view.
            _context.Core.ResynchronizeMainInterrupt();
            Assert.NotEqual(0u, holly.SB_ISTEXT & irqMask);
            _context.Core.WriteTimerAndInterruptRegister(Aica.MCIRE_addr, _context.Core.Memory.MCIPD->Full);
            Assert.Equal(0u, holly.SB_ISTEXT & irqMask);
            Assert.Equal(new[] { true, true, false }, levels);
        }
        finally
        {
            try
            {
                if (previous) holly.Interrupts.RaiseInterrupt(HollyInterruptId.SpuIrq);
                else holly.Interrupts.CancelInterrupt(HollyInterruptId.SpuIrq);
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
        var rtc = new AicaRtc(static () => false);
        using var original = new MemoryStream();
        using (var writer = new BinaryWriter(original, System.Text.Encoding.UTF8, true)) rtc.Serialize(writer);
        try
        {
            rtc.WriteRegister(8, 1u);
            rtc.WriteRegister(4, 0xffffu);
            rtc.WriteRegister(0, 0x1234u);
            rtc.AdvanceSecond();
            Assert.Equal(0x1235u, rtc.ReadRegister<uint>(0));
            Assert.Equal(0u, rtc.ReadRegister<uint>(4));
            rtc.WriteRegister(4, 0x9999u); // High word write closed the enable latch.
            Assert.Equal(0u, rtc.ReadRegister<uint>(4));
            rtc.WriteRegister(8, 1u);
            using var state = new MemoryStream();
            using (var writer = new BinaryWriter(state, System.Text.Encoding.UTF8, true)) rtc.Serialize(writer);
            Assert.Equal(8, state.Length);
            Assert.Equal(new byte[] { 1, 0, 0, 0, 0, 0, 0x35, 0x12 }, state.ToArray());
            rtc.WriteRegister(0, 0u);
            state.Position = 0;
            using (var reader = new BinaryReader(state, System.Text.Encoding.UTF8, true)) rtc.Deserialize(reader);
            rtc.WriteRegister(4, 0x5678u); // Restored enable latch must allow this write.
            Assert.Equal(0x5678u, rtc.ReadRegister<uint>(4));
        }
        finally
        {
            original.Position = 0;
            using var reader = new BinaryReader(original);
            rtc.Deserialize(reader);
        }
    }


    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, false)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(true, true, true)]
    public void ArmInstructionExceptionReturnsToTheFollowingInstruction(bool native, bool undefined, bool fromFiq)
    {
        const uint programAddress = 0x100;
        const uint flags = 0xA0000000; // N and C, deliberately different from the reset SPSR.
        uint instructionAddress = programAddress + (fromFiq ? 4u : 0u);
        uint vector = undefined ? 0x04u : 0x08u;
        var cpu = _context.Core.Arm;
        bool previous = cpu.UseDynarec;
        try
        {
            cpu.UseDynarec = native;
            byte* ram = _context.Core.Port.Ram;
            *(uint*)(ram + vector) = 0xE10F2000; // MRS R2, CPSR.
            *(uint*)(ram + vector + 4) = 0xE3B03000; // MOVS R3, #0: change the handler flags.
            *(uint*)(ram + vector + 8) = 0xE1B0F00E; // MOVS PC, LR: restore the saved status.
            if (fromFiq)
                *(uint*)(ram + programAddress) = 0xE321F0D1; // MSR CPSR_c, #0xD1: enter FIQ.
            *(uint*)(ram + instructionAddress) = undefined ? 0xEE000010u : 0xEF000000u;
            *(uint*)(ram + instructionAddress + 4) = 0xE3A00001; // MOV R0, #1.
            *(uint*)(ram + instructionAddress + 8) = 0xEAFFFFFE; // B .
            cpu.Enable(true);
            cpu.Reg[(int)Arm7Register.RN_PSR_FLAGS].I = flags;
            cpu.CPUUpdateCPSR();
            cpu.ArmNextPC = programAddress;
            cpu.Run(1);

            // ARM DDI 0027D, sections 3.4.4/3.4.5: LR is A+4; NZCV/F are preserved on entry.
            Assert.Equal(1u, cpu.Reg[0].I);
            int link = (int)(undefined ? Arm7Register.R14_UND : Arm7Register.R14_SVC);
            Assert.Equal(instructionAddress + 4, cpu.Reg[link].I);
            Assert.Equal(flags | 0xC0u | (undefined ? 0x1Bu : 0x13u), cpu.Reg[2].I);
            Assert.Equal(flags, cpu.Reg[(int)Arm7Register.RN_PSR_FLAGS].I & 0xF0000000u);
            Assert.Equal(fromFiq ? 0x11 : 0x13, cpu.ArmMode);
        }
        finally
        {
            try { cpu.ReleaseExecutionResources(); }
            finally { cpu.UseDynarec = previous; }
        }
    }


    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, false)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(true, true, true)]
    public void ArmWordStoreOfPcUsesTheInstructionAddressPlusTwelve(bool native, bool registerOffset, bool preIndexed)
    {
        const uint programAddress = 0x100;
        const uint dataAddress = 0x300;
        var cpu = _context.Core.Arm;
        bool previous = cpu.UseDynarec;
        try
        {
            cpu.UseDynarec = native;
            byte* ram = _context.Core.Port.Ram;
            // STR PC, [R0], #4 / R1, or STR PC, [R0, #4 / R1]!.
            *(uint*)(ram + programAddress) = 0xE480F000u |
                (preIndexed ? 0x01200000u : 0u) |
                (registerOffset ? 0x02000001u : 4u);
            *(uint*)(ram + programAddress + 4) = 0xEAFFFFFE; // B .
            cpu.Enable(true);
            cpu.Reg[0].I = dataAddress;
            cpu.Reg[1].I = 4;
            cpu.ArmNextPC = programAddress;
            cpu.Run(1);

            uint destination = dataAddress + (preIndexed ? 4u : 0u);
            // ARM DDI 0027D, section 4.7.4: STR PC stores A+12, not the operand PC A+8.
            Assert.Equal(programAddress + 12, *(uint*)(ram + destination));
            Assert.Equal(dataAddress + 4, cpu.Reg[0].I);
        }
        finally
        {
            try { cpu.ReleaseExecutionResources(); }
            finally { cpu.UseDynarec = previous; }
        }
    }

    [Theory]
    [InlineData(false, 1u)]
    [InlineData(false, 2u)]
    [InlineData(false, 3u)]
    [InlineData(true, 1u)]
    [InlineData(true, 2u)]
    [InlineData(true, 3u)]
    public void ArmLoadMultipleIntoPcClearsTheLowAddressBits(bool native, uint lowBits)
    {
        const uint programAddress = 0x100;
        const uint targetAddress = 0x200;
        const uint dataAddress = 0x300;
        var cpu = _context.Core.Arm;
        bool previous = cpu.UseDynarec;
        try
        {
            cpu.UseDynarec = native;
            byte* ram = _context.Core.Port.Ram;
            *(uint*)(ram + programAddress) = 0xE8908000; // LDMIA R0, {PC}, without S.
            *(uint*)(ram + dataAddress) = targetAddress | lowBits;
            *(uint*)(ram + targetAddress) = 0xE3A01001; // MOV R1, #1.
            *(uint*)(ram + targetAddress + 4) = 0xEAFFFFFE; // B .
            cpu.Enable(true);
            cpu.Reg[0].I = dataAddress;
            cpu.ArmNextPC = programAddress;
            cpu.Run(1);

            Assert.Equal(1u, cpu.Reg[1].I);
            Assert.Equal(0u, cpu.ArmNextPC & 3u);
        }
        finally
        {
            try { cpu.ReleaseExecutionResources(); }
            finally { cpu.UseDynarec = previous; }
        }
    }


    [Fact]
    public void ArmResetClearsBothExecutionCycleRemainders()
    {
        var cpu = _context.Core.Arm;
        cpu.Arm7ClockTicks = 17;
        cpu.Reg[(int)Arm7Register.CYCL_CNT].I = unchecked((uint)-17);

        cpu.Reset();

        Assert.Equal(0, cpu.Arm7ClockTicks);
        Assert.Equal(0u, cpu.Reg[(int)Arm7Register.CYCL_CNT].I);
    }

}
