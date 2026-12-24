using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Contracts;
using RetroMediaLab.Chips.Tests.CPU.Hitachi;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using RetroMediaLab.Chips.Video.Sega.VDP32X;
using RetroMediaLab.Chips.Controllers.Sega.Chip3155818;
using RetroMediaLab.Chips.Audio.Common.Resampling;

namespace RetroMediaLab.Chips.Tests.SegaEmu;

public sealed class Mega32XChipTests
{
    [Fact]
    public void PwmResetDuringInterruptLeavesTheResetContextIntact()
    {
        var chip = new Sega3155818(new BandLimitedBuffer(4096));
        var reset = new Sega3155818(new BandLimitedBuffer(4096));
        chip.Write(2, 101, 0);
        chip.Write(0, 0x105, 0);
        chip.InterruptChanged = () => { if (chip.InterruptPending) chip.Reset(); };
        chip.UpdateAtMasterClockThirds(1000000);
        byte[] expected = new byte[Sega3155818.ContextSize], actual = new byte[expected.Length];
        reset.SaveContext(expected); chip.SaveContext(actual);
        Assert.Equal(expected, actual);
    }

    [Theory, InlineData(0), InlineData(1), InlineData(2)]
    public void CacheLookupTracksPurgeTagWritesAndWaySelection(int change)
    {
        var memory = new Sh2Tests.MemoryBus(); memory.Program(9);
        memory.Write16(0x300, 0x1234); memory.ReadWaitStates = 3;
        var soc = new Sh7095(memory); soc.Write8(0xfffffe92, 1);
        // Install way 0 explicitly: two-way mode excludes it; reset replacement now correctly starts at way 3.
        soc.Write32(0x60000304, 0); soc.Write16(0xc0000300, 0x1234);
        Assert.Equal(0x1234, soc.Read16(0x300));
        Assert.Equal(0, soc.WaitStates(0x300, false));
        byte[] saved = new byte[Sh7095.ContextSize]; soc.SaveContext(saved);
        memory.Write16(0x300, 0xabcd);
        Assert.Equal(0x1234, soc.Read16(0x300));
        if (change == 0) soc.Write8(0x40000300, 0);
        else if (change == 1) soc.Write8(0x60000300, 0);
        else soc.Write8(0xfffffe92, 9);
        Assert.Equal(0, soc.WaitStates(0x300, false)); // The four fill accesses pay the delay themselves.
        ulong beforeFill = soc.Ticks;
        Assert.Equal(0xabcd, soc.Read16(0x300));
        Assert.Equal(16ul, soc.Ticks - beforeFill); // Four logical accesses, each 1 + 3 waits.
        soc.LoadContext(saved);
        Assert.Equal(0x1234, soc.Read16(0x300));
    }

    [Theory, InlineData(false), InlineData(true)]
    public void TimerReadsBeforeDeadlineKeepCompareIrqAndFractionAcrossState(bool clearOnCompare)
    {
        var memory = new Sh2Tests.MemoryBus(); memory.Program(9);
        var soc = new Sh7095(memory);
        soc.Write16(0xfffffe14, 16);
        soc.Write8(0xfffffe60, 6);
        soc.Write8(0xfffffe10, 8);
        soc.Write8(0xfffffe11, clearOnCompare ? (byte)1 : (byte)0);
        soc.Cpu.StatusRegister = 0;
        var bus = new Sh7095.CpuBus(soc);
        Assert.Equal(128UL, bus.NextEventCycle);
        soc.AdvanceCycles(63);
        Assert.Equal(7, soc.Read16(0xfffffe12));
        Assert.Equal(128UL, bus.NextEventCycle);
        soc.AdvanceCycles(64);
        Assert.Equal(15, soc.Read16(0xfffffe12));
        Assert.Equal(0, soc.Read8(0xfffffe11) & 8);
        Assert.False(soc.Cpu.InterruptReady);
        byte[] saved = new byte[Sh7095.ContextSize]; soc.SaveContext(saved);
        soc.AdvanceCycles(1);
        Assert.Equal(clearOnCompare ? 0 : 16, soc.Read16(0xfffffe12));
        Assert.Equal(8, soc.Read8(0xfffffe11) & 8);
        Assert.True(soc.Cpu.InterruptReady);
        byte[] expected = new byte[Sh7095.ContextSize]; soc.SaveContext(expected);
        soc.LoadContext(saved); soc.AdvanceCycles(1);
        byte[] actual = new byte[Sh7095.ContextSize]; soc.SaveContext(actual);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void DirectMemoryKeepsP1WaitsCacheRamAndOriginalCacheModel()
    {
        var memory = new Sh2Tests.MemoryBus(); memory.Program(9); memory.ReadWaitStates = 5;
        memory.Write16(0x300, 0x1234);
        var soc = new Sh7095(memory); Assert.Equal(Sh7095MemoryMode.Cached, soc.MemoryMode);
        soc.Write8(0xfffffe92, 1); Assert.Equal(0x1234, soc.Read16(0x300));
        memory.Write16(0x300, 0xabcd);
        Assert.Equal(0x1234, soc.Read16(0x300));
        soc.MemoryMode = Sh7095MemoryMode.DirectMapped;
        Assert.Equal(0xabcd, soc.Read16(0x300)); Assert.Equal(0, soc.WaitStates(0x300, false));
        Assert.Equal(5, soc.WaitStates(0x20000300, false));
        Assert.Equal(0xabcd, soc.Fetch16(0x300, out int cachedWait)); Assert.Equal(0, cachedWait);
        Assert.Equal(0xabcd, soc.Fetch16(0x20000300, out int uncachedWait)); Assert.Equal(5, uncachedWait);
        soc.Write32(0x20000400, 0x12345678); Assert.Equal(0x12345678u, memory.Read32(0x400));
        soc.Write32(0xc0000800, 0xabcdef01); Assert.Equal(0xabcdef01u, soc.Read32(0xc0000800));
        soc.MemoryMode = Sh7095MemoryMode.Cached; Assert.Equal(0x1234, soc.Read16(0x300));
    }
    [Fact]
    public void CompiledCodeFollowsCacheByteWritesAndRefills()
    {
        var memory = new Sh2Tests.MemoryBus(); memory.Program(9);
        memory.Write16(0x300, 0xe001); memory.Write16(0x302, 0xaffe); memory.Write16(0x304, 9);
        var soc = new Sh7095(memory); soc.Write8(0xfffffe92, 1); soc.Cpu.UseCompiledBlocks = true;
        void ExecuteFirst(uint expected)
        {
            soc.Cpu.ProgramCounter = 0x300; soc.Execute(1); Assert.Equal(expected, soc.Cpu.R[0]);
        }
        ExecuteFirst(1);
        soc.Write8(0x301, 2); ExecuteFirst(2);
        memory.Write16(0x300, 0xe003); ExecuteFirst(2);
        foreach (uint address in new uint[] { 0x700, 0xb00, 0xf00, 0x1300 }) soc.Read16(address);
        ExecuteFirst(3);
        soc.Write8(0xfffffe92, 0x11); ExecuteFirst(3);
    }
    [Fact]
    public void SoCCacheReadsWordsAndLongsAcrossLinesAndHonorsCodeDataDisable()
    {
        var memory = new Sh2Tests.MemoryBus();
        for (uint i = 0x300; i < 0x330; i++) memory.Write8(i, (byte)i);
        var soc = new Sh7095(memory); soc.Write8(0xfffffe92, 1);
        Assert.Equal(0x0e0f1011u, soc.Read32(0x30e));
        Assert.Equal(0x0f10, soc.Read16(0x30f));
        memory.Write16(0x300, 0xabcd);
        Assert.Equal(0x0001, soc.Fetch16(0x300));
        soc.Write8(0xfffffe92, 3); // ID inhibits replacement, not resident instruction hits (8.4.5).
        Assert.Equal(0x0001, soc.Fetch16(0x300)); Assert.Equal(0x0001, soc.Read16(0x300));
        memory.Write16(0x320, 0xabcd); Assert.Equal(0xabcd, soc.Fetch16(0x320));
        memory.Write16(0x320, 0xabce); Assert.Equal(0xabce, soc.Fetch16(0x320)); // Miss was not installed.
        soc.Write8(0xfffffe92, 5); // OD likewise retains existing data hits.
        Assert.Equal(0x0001, soc.Fetch16(0x300)); Assert.Equal(0x0001, soc.Read16(0x300));
        memory.Write16(0x330, 0x1212); Assert.Equal(0x1212, soc.Read16(0x330));
        memory.Write16(0x330, 0x3434); Assert.Equal(0x3434, soc.Read16(0x330));
        soc.Write8(0xfffffe92, 0x11);
        Assert.Equal(0xabcd, soc.Fetch16(0x300));
        soc.Write16(0xfffffe14, 0x1234); soc.Write8(0xfffffe17, 0x10);
        soc.Write16(0xfffffe14, 0x5678);
        Assert.Equal(0x5678, soc.Read16(0xfffffe14));
        soc.Write8(0xfffffe17, 0); Assert.Equal(0x1234, soc.Read16(0xfffffe14));
    }

    [Fact]
    public void SoCNativeRuntimeMatchesReferenceWithInterruptAndStateRestore()
    {
        var a = new Sh2Tests.MemoryBus(); var b = new Sh2Tests.MemoryBus();
        a.Program(0xe005, 0x4010, 0x8bfd, 0x0009, 0xaffe, 0x0009);
        a.Bytes.CopyTo(b.Bytes, 0);
        var native = new Sh7095(a); var reference = new Sh7095(b);
        var original = new RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Sh2<Sh7095.CpuBus>(new Sh7095.CpuBus(reference));
        original.Reset();
        byte[] actual = new byte[RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Sh2<Sh7095.CpuBus>.ContextSize];
        byte[] expected = new byte[actual.Length];
        foreach (int budget in new[] { 1, 7, 31, 2, 84, 13 })
        {
            native.Cpu.Execute(budget); original.Execute(budget);
            native.Cpu.SaveContext(actual); original.SaveContext(expected); Assert.Equal(expected, actual);
        }
        native.Cpu.LoadContext(actual); original.LoadContext(expected);
        a.Write32(0x50 * 4, 0x200); b.Write32(0x50 * 4, 0x200);
        a.Write16(0x200, 0xe02a); b.Write16(0x200, 0xe02a);
        native.Cpu.StatusRegister = original.StatusRegister = 0;
        native.Cpu.SetInterrupt(6, 0x50); original.SetInterrupt(6, 0x50);
        native.Cpu.Execute(1); original.Execute(1);
        native.Cpu.SaveContext(actual); original.SaveContext(expected); Assert.Equal(expected, actual);
        Assert.Equal(42u, native.Cpu.R[0]);
    }
    [Theory, InlineData(3, 7), InlineData(7, 3), InlineData(65535, 0)]
    public void SoCPeripheralDeadlinesMatchSingleClockStepping(int compareA, int compareB)
    {
        var fine = new Sh7095(new Sh2Tests.MemoryBus()); var batch = new Sh7095(new Sh2Tests.MemoryBus());
        foreach (var soc in new[] { fine, batch })
        {
            soc.Write16(0xfffffe14, (ushort)compareA); soc.Write8(0xfffffe17, 0x10);
            soc.Write16(0xfffffe14, (ushort)compareB); soc.Write8(0xfffffe11, 1);
            soc.Write8(0xfffffe10, 0x0e);
        }
        for (int i = 0; i < 100003; i++) fine.AdvanceCycles(1);
        batch.AdvanceCycles(100003);
        byte[] expected = new byte[Sh7095.ContextSize], actual = new byte[Sh7095.ContextSize];
        fine.SaveContext(expected); batch.SaveContext(actual); Assert.Equal(expected, actual);
        batch.LoadContext(expected); batch.AdvanceCycles(71); fine.AdvanceCycles(71);
        fine.SaveContext(expected); batch.SaveContext(actual); Assert.Equal(expected, actual);
    }
    [Fact]
    public void SoCDivisionTimerCacheAndDmaAreIndependentOfSega()
    {
        var memory = new Sh2Tests.MemoryBus(); memory.Program(9);
        var soc = new Sh7095(memory);
        try
        {
            soc.Write32(0xffffff00, 3); soc.Write32(0xffffff04, unchecked((uint)-10));
            Assert.Equal(unchecked((uint)-3), soc.Read32(0xffffff04)); Assert.Equal(uint.MaxValue, soc.Read32(0xffffff10));
            soc.Write16(0xfffffe12, 0); // Start this independent timer scenario after the newly modeled DIVU wait.
            soc.Write16(0xfffffe14, 3); soc.Write8(0xfffffe10, 8); soc.AdvanceCycles(24);
            Assert.Equal(8, soc.Read8(0xfffffe11) & 8);
            memory.Write32(0x300, 0x12345678); soc.Write8(0xfffffe92, 1);
            Assert.Equal(0x12345678u, soc.Read32(0x300)); memory.Write32(0x300, 0xaabbccdd);
            Assert.Equal(0x12345678u, soc.Read32(0x300)); Assert.Equal(0xaabbccddu, soc.Read32(0x20000300));
            soc.Write8(0xfffffe92, 0x11); Assert.Equal(0xaabbccddu, soc.Read32(0x300));
            soc.Write32(0xffffff80, 0x300); soc.Write32(0xffffff84, 0x400); soc.Write32(0xffffff88, 2);
            soc.Write32(0xffffff8c, 0x5605); soc.Write32(0xffffffb0, 1); soc.AdvanceCycles(4);
            Assert.Equal(0xaabbccddu, memory.Read32(0x400)); Assert.Equal(0u, soc.Read32(0xffffff88)); Assert.Equal(2u, soc.Read32(0xffffff8c) & 2);
            byte[] saved = new byte[Sh7095.ContextSize]; soc.SaveContext(saved); soc.Write8(0xfffffe92, 0); soc.LoadContext(saved);
            byte[] replay = new byte[saved.Length]; soc.SaveContext(replay); Assert.Equal(saved, replay);
        }
        finally { soc.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void SoCSerialConnectsToABorrowedReceiver()
    {
        var a = new Sh7095(new Sh2Tests.MemoryBus()); var b = new Sh7095(new Sh2Tests.MemoryBus());
        try
        {
            a.SerialTransmitted = b.ReceiveSerial; a.Write8(0xfffffe02, 0x20); b.Write8(0xfffffe02, 0x10);
            a.Read8(0xfffffe04); a.Write8(0xfffffe03, 0x5a); a.Write8(0xfffffe04, 0x04);
            a.AdvanceCycles(400000);
            Assert.Equal(0x5a, b.Read8(0xfffffe05)); Assert.Equal(0x40, b.Read8(0xfffffe04) & 0x40);
        }
        finally { a.SerialTransmitted = null; try { a.Cpu.ClearCodeCache(); } finally { b.Cpu.ClearCodeCache(); } }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void VdpDecodesEachModeAndDeferredBankSwitch(int mode)
    {
        var vdp = new Vdp32X(); vdp.WriteRegister(0, (ushort)mode);
        vdp.WritePalette(2, 0x001f); vdp.WritePalette(4, 0x03e0); vdp.WriteFrame16(0, 0x100);
        vdp.WriteFrame16(0x200, mode == 1 ? (ushort)0x0102 : mode == 2 ? (ushort)0x001f : (ushort)0x0301);
        vdp.WriteFrame16(0x202, mode == 2 ? (ushort)0x03e0 : (ushort)0x0002);
        vdp.SetBlank(false, false); vdp.WriteRegister(10, 1); Assert.Equal(0, vdp.ReadRegister(10) & 1);
        vdp.SetBlank(false, true); Assert.Equal(1, vdp.ReadRegister(10) & 1);
        ushort[] pixels = new ushort[320]; Assert.True(vdp.RenderLine(0, pixels));
        Assert.Equal(0x001f, pixels[0]); Assert.Equal(0x03e0, pixels[mode == 3 ? 4 : 1]);
        Assert.Equal(0xffff0000u, Vdp32X.ToXrgb8888(pixels[0]));
        Assert.False(vdp.OverridesMegaDrive(0x1f, false)); Assert.True(vdp.OverridesMegaDrive(0x801f, false));
        byte[] saved = new byte[Vdp32X.ContextSize]; vdp.SaveContext(saved); vdp.Reset(); vdp.LoadContext(saved);
        Assert.True(vdp.RenderLine(0, pixels)); Assert.Equal(0x001f, pixels[0]);
    }

    [Fact]
    public void VdpOverwriteAndAutofillRespectByteMasksAndLowAddressWrap()
    {
        var vdp = new Vdp32X(); vdp.WriteFrame16(0, 0x1234); vdp.WriteFrame16(0x20000, 0x0056); Assert.Equal(0x1256, vdp.ReadFrame16(0));
        vdp.WriteFrame8(0, 0); Assert.Equal(0x1256, vdp.ReadFrame16(0));
        vdp.WriteRegister(4, 1); vdp.WriteRegister(6, 255); vdp.WriteRegister(8, 0xabcd);
        Assert.Equal(0xabcd, vdp.ReadFrame16(510)); Assert.Equal(0xabcd, vdp.ReadFrame16(0)); Assert.True(vdp.Busy);
        vdp.Advance(13); Assert.False(vdp.Busy);
    }

    [Fact]
    public void PwmFifoDrainsProducesAudioAndRestoresItsDeadline()
    {
        var output = new BandLimitedBuffer(4096); output.SetRates(53693175, 44100); var pwm = new Sega3155818(output);
        pwm.Write(0, 0x185, 0); pwm.Write(2, 1001, 0); pwm.Write(8, 250, 0); pwm.Write(8, 750, 0); pwm.Write(8, 500, 0);
        Assert.Equal(0x8000, pwm.Read(8, 0) & 0x8000); pwm.Update(10000); Assert.True(pwm.InterruptPending); Assert.True(pwm.DmaRequest);
        Assert.Equal(0x4000, pwm.Read(8, 10000) & 0x4000); pwm.Acknowledge(); Assert.True(pwm.DmaRequest);
        pwm.Write(0, 0x105, 10000); Assert.False(pwm.DmaRequest);
        byte[] saved = new byte[Sega3155818.ContextSize]; pwm.SaveContext(saved); pwm.Update(50000); pwm.LoadContext(saved);
        byte[] replay = new byte[saved.Length]; pwm.SaveContext(replay); Assert.Equal(saved, replay);
        pwm.EndFrame(100000); output.EndFrame(100000); short[] audio = new short[2048]; int samples = output.ReadSamples(audio, Math.Min(output.SamplesAvailable, 1024));
        Assert.True(samples > 0); Assert.Contains(audio, value => value != 0);
    }
    [Fact]
    public void PwmEncodingOverflowAndDisabledOutputFollowRegisterWrites()
    {
        var output = new BandLimitedBuffer(4096);
        output.SetRates(53693175, 44100);
        var pwm = new Sega3155818(output);
        pwm.Write(0, 5, 0);
        pwm.Write(2, 1001, 0);
        foreach (ushort value in new ushort[] { 50, 1, 4095, 0 }) pwm.Write(8, value, 0);
        byte[] state = new byte[Sega3155818.ContextSize];
        pwm.Update(2334); pwm.SaveContext(state);
        Assert.Equal(0, System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(state.AsSpan(28)));
        pwm.Update(4667); pwm.SaveContext(state);
        Assert.Equal(4094, System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(state.AsSpan(28)));
        pwm.Update(7000); pwm.SaveContext(state);
        Assert.Equal(4095, System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(state.AsSpan(28)));
        pwm.Update(9334); pwm.SaveContext(state);
        Assert.Equal(4095, System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(state.AsSpan(28)));
        pwm.Write(0, 0, 9334); pwm.SaveContext(state);
        Assert.Equal(0, System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(state.AsSpan(40)));
        Assert.Equal(0, System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(state.AsSpan(44)));
        Assert.Equal(long.MaxValue, pwm.NextEventTime);
    }

    [Fact]
    public void PwmCallbackCanRefillWithoutRecursingOrDuplicatingTheEdge()
    {
        var output = new BandLimitedBuffer(4096);
        output.SetRates(53693175, 44100);
        var pwm = new Sega3155818(output);
        pwm.Write(0, 0x185, 0); pwm.Write(2, 1001, 0);
        int events = 0;
        pwm.InterruptChanged = () => { events++; pwm.Write(8, 500, 2334); };
        pwm.Update(2334);
        Assert.Equal(1, events);
        Assert.True(pwm.DmaRequest);
        byte[] state = new byte[Sega3155818.ContextSize]; pwm.SaveContext(state);
        Assert.Equal(1, System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(state.AsSpan(20)));
        pwm.InterruptChanged = null;
        pwm.Acknowledge(); pwm.SaveContext(state);
        Assert.False(pwm.InterruptPending);
        Assert.True(pwm.DmaRequest);
        pwm.Reset(); pwm.LoadContext(state);
        Assert.False(pwm.InterruptPending);
        Assert.True(pwm.DmaRequest);
    }

    [Theory]
    [InlineData(4, 0x10000)]
    [InlineData(8, 4096)]
    [InlineData(12, 3)]
    [InlineData(20, 4)]
    [InlineData(28, 4096)]
    [InlineData(36, 16)]
    [InlineData(40, 32768)]
    [InlineData(48, 2)]
    [InlineData(52, 4096)]
    [InlineData(76, 2)]
    public void PwmInvalidContextIsRejectedWithoutMutation(int offset, int value)
    {
        var pwm = new Sega3155818(new BandLimitedBuffer(4096));
        byte[] before = new byte[Sega3155818.ContextSize]; pwm.SaveContext(before);
        byte[] invalid = (byte[])before.Clone();
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(invalid.AsSpan(offset), value);
        Assert.False(Sega3155818.CanLoadContext(invalid));
        Assert.Throws<ArgumentException>(() => pwm.LoadContext(invalid));
        byte[] after = new byte[before.Length]; pwm.SaveContext(after);
        Assert.Equal(before, after);
    }

    [Fact]
    public void PwmPreservesFractionalClockDeadlineAndLegacyDreqState()
    {
        var output = new BandLimitedBuffer(4096);
        output.SetRates(53693175, 44100);
        var pwm = new Sega3155818(output);
        pwm.Write(0, 0x105, 0);
        pwm.Write(2, 101, 0);
        pwm.UpdateAtMasterClockThirds(699);
        Assert.False(pwm.InterruptPending);
        pwm.UpdateAtMasterClockThirds(700);
        Assert.True(pwm.InterruptPending);
        Assert.False(pwm.DmaRequest);
        pwm.Write(0, 0x185, 234);
        byte[] state = new byte[Sega3155818.ContextSize]; pwm.SaveContext(state);
        pwm.Reset(); pwm.LoadContext(state);
        Assert.False(pwm.DmaRequest); // enabling RTP does not manufacture an old request
        state[76] = 0; // original 96-byte contexts had zeroed reserved bytes
        Assert.True(Sega3155818.CanLoadContext(state));
        pwm.LoadContext(state);
        Assert.True(pwm.DmaRequest); // preserve the historical derivation when absent
    }

    [Fact]
    public void PwmPartialWritesLatchUntilLowByteAndKeepExactTimeAcrossState()
    {
        var pwm = new Sega3155818(new BandLimitedBuffer(4096));
        pwm.WriteAtMasterClockThirds(0, 0x105, 0, 0xffff);
        pwm.WriteAtMasterClockThirds(2, 101, 7, 0xffff);
        Assert.Equal(707, pwm.NextEventTime);
        pwm.WriteAtMasterClockThirds(4, 0x0a00, 7, 0xff00);
        Assert.Equal(0x4000, pwm.ReadAtMasterClockThirds(4, 7));
        byte[] state = new byte[Sega3155818.ContextSize]; pwm.SaveContext(state);
        Assert.True(Sega3155818.CanLoadContext(state));
        pwm.Reset(); pwm.LoadContext(state);
        pwm.WriteAtMasterClockThirds(4, 0x00bc, 7, 0x00ff);
        Assert.Equal(0, pwm.ReadAtMasterClockThirds(4, 7));
        pwm.UpdateAtMasterClockThirds(706); Assert.False(pwm.InterruptPending);
        pwm.UpdateAtMasterClockThirds(707); Assert.True(pwm.InterruptPending);
        pwm.SaveContext(state);
        Assert.Equal(0xabb, System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(state.AsSpan(28)));
    }

    [Fact]
    public void PwmTimerReloadRequiresAnUpperByteControlWrite()
    {
        var pwm = new Sega3155818(new BandLimitedBuffer(4096));
        pwm.Write(0, 0x205, 0); pwm.Write(2, 101, 0);
        pwm.UpdateAtMasterClockThirds(700);
        pwm.WriteAtMasterClockThirds(0, 5, 701, 0xff);
        pwm.UpdateAtMasterClockThirds(1400); Assert.True(pwm.InterruptPending);
        pwm.Acknowledge();
        pwm.UpdateAtMasterClockThirds(2100);
        pwm.WriteAtMasterClockThirds(0, 0x200, 2101, 0xff00);
        pwm.UpdateAtMasterClockThirds(2800); Assert.False(pwm.InterruptPending);
        pwm.UpdateAtMasterClockThirds(3500); Assert.True(pwm.InterruptPending);
    }

    [Fact]
    public void PwmUpdateGranularityKeepsPcmIrqDmaDatesAndReentrantWritesIdentical()
    {
        (byte[] Hardware, byte[] Audio, short[] Pcm, long[] Events) Run(bool grouped)
        {
            var output = new BandLimitedBuffer(4096); output.SetRates(53693175, 44100);
            var pwm = new Sega3155818(output);
            var events = new List<long>(); var pcm = new List<short>();
            int callbacks = 0;
            pwm.Write(0, 0x585, 0); pwm.Write(2, 71, 0); pwm.Write(8, 40, 0);
            pwm.InterruptChanged = () =>
            {
                if (!pwm.InterruptPending) return;
                byte[] snapshot = new byte[Sega3155818.ContextSize]; pwm.SaveContext(snapshot);
                int period = (pwm.Read(2, 0) - 1) & 4095;
                long edge = System.Buffers.Binary.BinaryPrimitives.ReadInt64LittleEndian(snapshot.AsSpan(64)) - period * 7L;
                events.Add(edge); events.Add(pwm.DmaRequest ? 1 : 0);
                if (++callbacks % 11 == 0) pwm.WriteAtMasterClockThirds(8, (ushort)(callbacks % 67 + 1), edge, 0xffff);
                if (callbacks % 23 == 0) pwm.WriteAtMasterClockThirds(2, (ushort)(period == 70 ? 83 : 71), edge, 0xffff);
            };
            short[] samples = new short[4096];
            for (int frame = 0; frame < 4; frame++)
            {
                long previous = 0;
                void Advance(long target)
                {
                    if (grouped) pwm.UpdateAtMasterClockThirds(target);
                    else
                    {
                        for (long time = previous + 7; time < target; time += 7) pwm.UpdateAtMasterClockThirds(time);
                        pwm.UpdateAtMasterClockThirds(target);
                    }
                    previous = target;
                }
                Advance(21001); pwm.WriteAtMasterClockThirds(8, 33, 21001, 0xffff);
                Advance(90002); pwm.WriteAtMasterClockThirds(0, 0x385, 90002, 0xffff);
                Advance(300000);
                pwm.EndFrame(100000); output.EndFrame(100000);
                int count = output.ReadSamples(samples, output.SamplesAvailable);
                pcm.AddRange(samples.AsSpan(0, count * 2).ToArray());
            }
            byte[] hardware = new byte[Sega3155818.ContextSize]; pwm.SaveContext(hardware);
            byte[] audio = new byte[output.ContextSize]; output.SaveContext(audio);
            return (hardware, audio, pcm.ToArray(), events.ToArray());
        }
        var fine = Run(false); var grouped = Run(true);
        Assert.Equal(fine.Hardware, grouped.Hardware);
        Assert.Equal(fine.Audio, grouped.Audio);
        Assert.Equal(fine.Pcm, grouped.Pcm);
        Assert.Equal(fine.Events, grouped.Events);
        Assert.Contains(grouped.Pcm, value => value != 0);
    }


    [Theory]
    [InlineData(false, -1, 0xffffffffu, 0x80000000u, 0x80000000u, 0u)]
    [InlineData(true, -1, 0xffffffffu, 0x80000000u, 0x80000000u, 0u)]
    [InlineData(true, -1, 0u, 0x80000001u, 0x80000000u, 1u)]
    [InlineData(true, 0, 0xffffffffu, 0u, 0x80000000u, 1u)]
    [InlineData(true, 0, 0u, 1u, 0x7fffffffu, 1u)]
    public void SoCDivisionMatchesHardwareAndReferenceExceptionalResults(bool wide, int divisor, uint high, uint low, uint expected, uint overflow)
    {
        var chip = new Sh7095(new Sh2Tests.MemoryBus());
        try
        {
            chip.Write32(0xffffff00, unchecked((uint)divisor));
            if (wide) { chip.Write32(0xffffff10, high); chip.Write32(0xffffff14, low); }
            else chip.Write32(0xffffff04, low);
            Assert.Equal(expected, chip.Read32(0xffffff14));
            Assert.Equal(overflow, chip.Read32(0xffffff08) & 1);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void SoCBscResetValuesPreserveTheSelectedBusRole(bool slave)
    {
        var chip = new Sh7095(new Sh2Tests.MemoryBus(), slave);
        try
        {
            Assert.Equal(slave ? 0x83f0u : 0x03f0u, chip.Read32(0xffffffe0));
            Assert.Equal(0x00fcu, chip.Read32(0xffffffe4));
            Assert.Equal(0xaaffu, chip.Read32(0xffffffe8));
            for (uint address = 0xffffffec; address <= 0xfffffff8; address += 4) Assert.Equal(0u, chip.Read32(address));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void SoCSerialOverrunPreservesTheOldByteUntilErrorsAreCleared()
    {
        var chip = new Sh7095(new Sh2Tests.MemoryBus());
        try
        {
            chip.Write8(0xfffffe02, 0x10);
            chip.ReceiveSerial(0x12); chip.ReceiveSerial(0x34); chip.ReceiveSerial(0x56);
            Assert.Equal(0x12, chip.Read8(0xfffffe05));
            Assert.Equal(0x60, chip.Read8(0xfffffe04) & 0x60);
            chip.Write8(0xfffffe04, 0x84);
            chip.ReceiveSerial(0x78);
            Assert.Equal(0x78, chip.Read8(0xfffffe05));
            Assert.Equal(0x40, chip.Read8(0xfffffe04) & 0x78);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0x38, 0x40, 0x60)] [InlineData(0x40, 0x40, 0x61)]
    [InlineData(0x80, 0x80, 0x62)] [InlineData(0x04, 0x04, 0x63)]
    [InlineData(0xfc, 0xc4, 0x60)]
    public void SoCSerialInterruptsHaveTheirSeparateEnablesAndVectors(byte status, byte control, int expected)
    {
        var chip = new Sh7095(new Sh2Tests.MemoryBus());
        try
        {
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var io = (byte[])typeof(Sh7095).GetField("_io", flags)!.GetValue(chip)!;
            io[4] = status;
            for (int i = 0; i < 4; i++) chip.Write8(0xfffffe62u + (uint)i, (byte)(0x60 + i));
            chip.Write8(0xfffffe60, 0x30);
            chip.Write8(0xfffffe02, control);
            Assert.Equal(expected, (int)chip.Cpu.GetType().BaseType!.GetField("_irqVector", flags)!.GetValue(chip.Cpu)!);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void SoCEqualPriorityInterruptsFollowTheHardwareRanking()
    {
        var chip = new Sh7095(new Sh2Tests.MemoryBus());
        try
        {
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var io = (byte[])typeof(Sh7095).GetField("_io", flags)!.GetValue(chip)!;
            void Set(int offset, uint value) => System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(io.AsSpan(offset, 4), value);
            Set(0x10c, 0x50); Set(0x1a0, 0x51);
            io[0xe4] = 0x52; io[0x62] = 0x53; io[0x67] = 0x54;
            io[0xe2] = 0x33; io[0xe3] = 0x30; io[0x60] = 0x33;
            io[0x10b] = 3; Set(0x18c, 6); io[0x80] = 0x80;
            io[2] = 0x40; io[4] = 0x38; io[0x10] = 8; io[0x11] = 8;
            var update = typeof(Sh7095).GetMethod("UpdateInterrupt", flags)!.CreateDelegate<Action>(chip);
            int[] clear = [0x10b, 0x18f, 0x80, 4];
            for (int i = 0; i < 5; i++)
            {
                update();
                Assert.Equal(0x50 + i, (int)chip.Cpu.GetType().BaseType!.GetField("_irqVector", flags)!.GetValue(chip.Cpu)!);
                if (i < clear.Length) io[clear[i]] = 0;
            }
            chip.SetExternalInterrupt(3, 0x55);
            Assert.Equal(0x55, (int)chip.Cpu.GetType().BaseType!.GetField("_irqVector", flags)!.GetValue(chip.Cpu)!);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(2)] [InlineData(4)]
    public void IdenticalCachedWritesKeepCodeVersionAndEpoch(int size)
    {
        var memory = new Sh2Tests.MemoryBus();
        memory.Write32(0x300, 0x12345678);
        var chip = new Sh7095(memory);
        try
        {
            chip.Write8(0xfffffe92, 1);
            Assert.Equal(0x12345678u, chip.Read32(0x300));
            var bus = new Sh7095.CpuBus(chip);
            bus.MarkCode(0x300, 2);
            long version = bus.CodeVersion(0x300);
            long external = memory.CodeVersion(0x300);
            ulong epoch = bus.CodeEpoch(0x300);
            if (size == 2) chip.Write16(0x300, 0x1234);
            else chip.Write32(0x300, 0x12345678);
            Assert.NotEqual(external, memory.CodeVersion(0x300)); // Write-through still reaches the external bus.
            Assert.Equal(version, bus.CodeVersion(0x300));
            Assert.Equal(epoch, bus.CodeEpoch(0x300));
            Assert.Equal(0x12345678u, chip.Read32(0x300));
            if (size == 2) chip.Write16(0x300, 0x5678);
            else chip.Write32(0x300, 0x56789abc);
            Assert.NotEqual(version, bus.CodeVersion(0x300));
            Assert.NotEqual(epoch, bus.CodeEpoch(0x300));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(2)] [InlineData(4)]
    public void WideCachedWritesInvalidateOnlyChangedCompiledWords(int size)
    {
        var memory = new Sh2Tests.MemoryBus(); memory.Write32(0x300, 0x11112222);
        var chip = new Sh7095(memory);
        try
        {
            chip.Write8(0xfffffe92, 1); chip.Read32(0x300);
            var bus = new Sh7095.CpuBus(chip); bus.MarkCode(0x302, 2);
            ulong epoch = bus.CodeEpoch(0x300);
            if (size == 2) chip.Write16(0x300, 0x3333); else chip.Write32(0x300, 0x33332222);
            Assert.Equal(epoch, bus.CodeEpoch(0x300));
            Assert.Equal(0x33332222u, chip.Read32(0x300));
            if (size == 2) chip.Write16(0x302, 0x4444); else chip.Write32(0x300, 0x33334444);
            Assert.NotEqual(epoch, bus.CodeEpoch(0x300));
            Assert.Equal(0x33334444u, chip.Read32(0x300));
            Assert.Equal(0x33334444u, memory.Read32(0x300));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(2, 15)] [InlineData(4, 13)] [InlineData(4, 14)] [InlineData(4, 15)]
    public void UnalignedCachedWritesPreserveBothLines(int size, uint offset)
    {
        var memory = new Sh2Tests.MemoryBus();
        var chip = new Sh7095(memory);
        try
        {
            chip.Write8(0xfffffe92, 1); chip.Read32(0x300); chip.Read32(0x310);
            var bus = new Sh7095.CpuBus(chip); bus.MarkCode(0x310, 2);
            ulong epoch = bus.CodeEpoch(0x310);
            uint address = 0x300 + offset;
            if (size == 2) { chip.Write16(address, 0x1234); Assert.Equal(0x1234, chip.Read16(address)); }
            else { chip.Write32(address, 0x12345678); Assert.Equal(0x12345678u, chip.Read32(address)); }
            for (uint i = 0; i < 32; i++) Assert.Equal(memory.Read8(0x300 + i), chip.Read8(0x300 + i));
            Assert.NotEqual(epoch, bus.CodeEpoch(0x310));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false, 2)] [InlineData(false, 4)]
    [InlineData(true, 2)] [InlineData(true, 4)]
    public void CompiledCodeFollowsWideSelfModifyingWrites(bool native, int size)
    {
        var memory = new Sh2Tests.MemoryBus();
        memory.Write16(0x300, 0xe001); memory.Write16(0x302, 9);
        memory.Write16(0x304, 0xaffc); memory.Write16(0x306, 9);
        var chip = new Sh7095(memory);
        try
        {
            chip.Write8(0xfffffe92, 1);
            chip.Cpu.UseCompiledBlocks = true;
            chip.Cpu.UseX64RegisterBlocks = native;
            void Run(uint expected)
            {
                chip.Cpu.ProgramCounter = 0x300;
                chip.Execute(40);
                Assert.Equal(expected, chip.Cpu.R[0]);
                Assert.True(chip.Cpu.CompiledBlockBuildCount > 0);
                if (native) Assert.True(chip.Cpu.X64RegisterBlockExecutions > 0);
            }
            Run(1);
            if (size == 2) chip.Write16(0x300, 0xe002);
            else chip.Write32(0x300, 0xe0020009);
            Run(2);
            if (size == 2) chip.Write16(0x300, 0xe001);
            else chip.Write32(0x300, 0xe0010009);
            Run(1);
            memory.Write16(0x300, 0xe003);
            Run(1); // The old instruction remains in the hardware cache until purge.
            chip.Write8(0x40000300, 0);
            Run(3);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }
}
