using System.IO;
using RetroMediaLab.Chips.Common.Diagnostics;
using RetroMediaLab.Chips.Network.Rockwell.R6785;

namespace RetroMediaLab.Chips.Tests.Network.Rockwell;
public sealed class R6785Tests
{
    private static R6785 CreateNormal(R6785TestBus bus)
    {
        var chip = new R6785(bus, R6785Revision.R6785_18);
        chip.SetReset(true);
        chip.SetReset(false);
        chip.Advance();
        chip.Advance();
        Assert.Equal(R6785OperatingState.Normal, chip.OperatingState);
        return chip;
    }

    [Fact]
    public void ThirtyTwoRegistersAndSelfTestSignaturesRemainUnchanged()
    {
        var bus = new R6785TestBus();
        var chip = new R6785(bus, R6785Revision.R6785_18);
        chip.SetReset(true);
        Assert.Equal(R6785OperatingState.Reset, chip.OperatingState);
        chip.SetReset(false);
        Assert.Equal(R6785OperatingState.DspTest, chip.OperatingState);
        Assert.Equal(0x3c, chip.ReadRegister(0x1c));
        Assert.Equal(0xea, chip.ReadRegister(0x1d));
        Assert.Equal(10_000_000, bus.RequestedTicks);
        chip.Advance();
        Assert.Equal(R6785OperatingState.EndDsp, chip.OperatingState);
        Assert.Equal(0x83, chip.ReadRegister(0x1a));
        Assert.Equal(0xf0, chip.ReadRegister(0x1b));
        Assert.Equal(10_000_000, bus.RequestedTicks);
        chip.Advance();
        Assert.Equal(R6785OperatingState.Normal, chip.OperatingState);
        Assert.Equal(0x76, chip.ReadRegister(0x12));
        Assert.Equal(32, R6785.RegisterCount);
        Assert.Throws<ArgumentOutOfRangeException>(() => chip.ReadRegister(32));
        Assert.Throws<ArgumentOutOfRangeException>(() => chip.WriteRegister(32, 0));
    }

    private static void WriteDspWord(R6785 chip, int address, ushort value)
    {
        chip.WriteRegister(0x1d, 0x20);
        chip.WriteRegister(0x18, (byte)value);
        chip.WriteRegister(0x19, (byte)(value >> 8));
        chip.WriteRegister(0x1c, (byte)address);
        chip.WriteRegister(0x1d, (byte)(0xa0 | ((address >> 8 & 15) | ((address & 0x1000) >> 6))));
    }

    private static ushort ReadDspWord(R6785 chip, int address)
    {
        chip.WriteRegister(0x1c, (byte)address);
        chip.WriteRegister(0x1d, (byte)(0x80 | ((address >> 8 & 15) | ((address & 0x1000) >> 6))));
        return (ushort)(chip.ReadRegister(0x18) | chip.ReadRegister(0x19) << 8);
    }

    [Fact]
    public void DocumentedDspMethodsKeepParametersAndInstancesIndependent()
    {
        var bus = new R6785TestBus();
        var first = CreateNormal(bus);
        var second = CreateNormal(new R6785TestBus());
        WriteDspWord(first, 0xb46, 0x1357);
        WriteDspWord(first, 0xb57, 0x2468);
        Assert.Equal(0x1357, ReadDspWord(first, 0xb46));
        Assert.Equal(0x2468, ReadDspWord(first, 0xb57));
        Assert.NotEqual(0x1357, ReadDspWord(second, 0xb46));
        WriteDspWord(first, 0x2e4, 0xab12);
        WriteDspWord(first, 0x2e5, 0xcd34);
        Assert.Equal(0x12, ReadDspWord(first, 0x2e4) & 0xff);
        Assert.Equal(0x34, ReadDspWord(first, 0x2e5) & 0xff);
        WriteDspWord(first, 0x202, 0x56);
        WriteDspWord(first, 0x203, 0x78);
        Assert.Equal(0x7856, ReadDspWord(first, 0x202));
        ushort diagnostic = ReadDspWord(first, 0x239);
        WriteDspWord(first, 0x239, 0xbeef);
        Assert.Equal(diagnostic, ReadDspWord(first, 0x239));
        Assert.Equal(0x1357, ReadDspWord(first, 0x1b46));
        ushort latched = ReadDspWord(first, 0xb46);
        Assert.Equal(latched, ReadDspWord(first, 0xfff));
        WriteDspWord(first, 0xfff, 0x1357);
        Assert.Equal(0x2468, ReadDspWord(first, 0xb57));
        Restore(second, Capture(first));
        Assert.Equal(0x1357, ReadDspWord(second, 0xb46));
        Assert.Equal(0x2468, ReadDspWord(second, 0xb57));
        Assert.Equal(new[] { (0xfff, 2), (0xfff, 1) }, bus.UnsupportedAccesses);
    }

    [Fact]
    public void DspCompletionRaisesAndAcknowledgesNewsInterrupt()
    {
        var bus = new R6785TestBus();
        var chip = CreateNormal(bus);
        WriteDspWord(chip, 0x089, 0);
        chip.WriteRegister(0x1f, 0x10);
        ReadDspWord(chip, 0x2e4);
        Assert.Equal(0x98, chip.ReadRegister(0x1f) & 0x98);
        Assert.True(bus.Interrupt);
        chip.WriteRegister(0x1f, 0x10);
        Assert.False(bus.Interrupt);
        Assert.Equal(0, chip.ReadRegister(0x1f) & 0x88);
        WriteDspWord(chip, 0x089, 0x40);
        chip.WriteRegister(0x1f, 0x10);
        ReadDspWord(chip, 0x2e4);
        Assert.False(bus.Interrupt);
        Assert.Equal(8, chip.ReadRegister(0x1f) & 0x88);
    }

    [Theory]
    [InlineData(R6785Revision.R6785_17, 33600)]
    [InlineData(R6785Revision.R6785_18, 33600)]
    [InlineData(R6785Revision.R6785_19, 56000)]
    public void RevisionDefinesCapabilitiesAndIsPartOfContext(R6785Revision revision, int maximum)
    {
        var chip = new R6785(new R6785TestBus(), revision);
        Assert.Equal(maximum, chip.MaximumReceiveBitsPerSecond);
        var restored = new R6785(new R6785TestBus(), revision);
        Restore(restored, Capture(chip));
        Assert.Equal(Capture(chip), Capture(restored));
        var otherRevision = revision == R6785Revision.R6785_19 ? R6785Revision.R6785_17 : R6785Revision.R6785_19;
        Assert.Throws<ChipException>(() => Restore(new R6785(new R6785TestBus(), otherRevision), Capture(chip)));
    }

    [Fact]
    public void SoftwareResetStillRunsBothSelfTestStages()
    {
        var bus = new R6785TestBus();
        var chip = CreateNormal(bus);
        chip.WriteRegister(0x1a, 0x80);
        chip.WriteRegister(0x1f, 1);
        Assert.Equal(R6785OperatingState.DspTest, chip.OperatingState);
        Assert.Equal(1, bus.ExternalResetClears);
        chip.Advance();
        chip.Advance();
        Assert.Equal(R6785OperatingState.Normal, chip.OperatingState);
    }

    private static byte[] Capture(R6785 chip)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        chip.CaptureContext(writer);
        return stream.ToArray();
    }

    private static void Restore(R6785 chip, byte[] context)
    {
        using var stream = new MemoryStream(context);
        using var reader = new BinaryReader(stream);
        chip.RestoreContext(reader);
    }

    [Fact]
    public void DownloadChecksumAndSelfTestDeadlineStateSurviveContext()
    {
        var bus = new R6785TestBus();
        var chip = CreateNormal(bus);
        chip.WriteRegister(0x14, 0x4f);
        chip.WriteRegister(0x10, 0x12);
        chip.WriteRegister(0x10, 0x34);
        byte[] context = Capture(chip);
        var restored = new R6785(new R6785TestBus(), R6785Revision.R6785_18);
        Restore(restored, context);
        Assert.Equal(context, Capture(restored));
        foreach (var target in new[]
        {
            chip,
            restored
        }

        )
        {
            target.WriteRegister(0x10, 0x56);
            target.WriteRegister(0x14, 0);
        }

        Assert.Equal(6, chip.ReadRegister(0x16));
        Assert.Equal(chip.ReadRegister(0x16), restored.ReadRegister(0x16));
        Assert.Equal(Capture(chip), Capture(restored));
        chip.SetReset(true);
        chip.SetReset(false);
        context = Capture(chip);
        Restore(restored, context);
        chip.Advance();
        restored.Advance();
        Assert.Equal(Capture(chip), Capture(restored));
    }

    [Theory]
    [InlineData(R6785Revision.R6785_17, false)]
    [InlineData(R6785Revision.R6785_18, false)]
    [InlineData(R6785Revision.R6785_19, true)]
    public void Rp336Rejects56KModulationEvenBelow33600BitsPerSecond(R6785Revision revision, bool connected)
    {
        var bus = new R6785TestBus();
        var chip = new R6785(bus, revision);
        chip.SetReset(true);
        chip.SetReset(false);
        chip.Advance();
        chip.Advance();
        chip.WriteRegister(0x12, 0xe1);
        chip.WriteRegister(0x10, 1);
        chip.Advance();
        bus.NowTicks += (ulong)bus.ClockFrequency;
        chip.Advance();
        chip.WriteRegister(0x09, 5);
        chip.Advance();
        chip.Advance();
        Assert.Equal(connected, bus.Connected);
        Assert.Equal(connected ? R6785ConnectionState.Connected : R6785ConnectionState.Disconnected, chip.ConnectionState);
    }

    private static void Connect(R6785 chip, R6785TestBus bus)
    {
        chip.WriteRegister(0x12, 0xce);
        chip.WriteRegister(0x10, 1);
        chip.Advance();
        bus.NowTicks += (ulong)bus.ClockFrequency;
        chip.Advance();
        chip.WriteRegister(0x09, 5);
        chip.Advance();
        chip.Advance();
        Assert.Equal(R6785ConnectionState.Connected, chip.ConnectionState);
        Assert.True(bus.Connected);
    }

    [Fact]
    public void ReceiveFifoTransmitOccupancyAndInterruptsSurviveContext()
    {
        var bus = new R6785TestBus();
        var chip = CreateNormal(bus);
        Connect(chip, bus);
        WriteDspWord(chip, 0x32c, (ushort)(ReadDspWord(chip, 0x32c) & 0xff3f));
        chip.WriteRegister(0x1e, 4);
        foreach (byte value in new byte[]
        {
            0x11,
            0x22,
            0x33
        }

        )
            bus.Incoming.Enqueue(value);
        for (int i = 0; i < 3; i++)
            chip.Advance();
        Assert.True(bus.Interrupt);
        chip.WriteRegister(0x08, 0x81);
        chip.WriteRegister(0x10, 0x55);
        Assert.Equal(new byte[] { 0x55 }, bus.Outgoing);
        byte[] context = Capture(chip);
        var otherBus = new R6785TestBus
        {
            NowTicks = bus.NowTicks
        };
        var other = new R6785(otherBus, R6785Revision.R6785_18);
        Restore(other, context);
        Assert.Equal(context, Capture(other));
        Assert.True(otherBus.Interrupt);
        foreach (byte value in new byte[]
        {
            0x11,
            0x22,
            0x33
        }

        )
        {
            Assert.Equal(value, chip.ReadRegister(0));
            Assert.Equal(value, other.ReadRegister(0));
        }

        chip.Advance();
        other.Advance();
        Assert.Equal(Capture(chip), Capture(other));
        Assert.Equal(bus.Interrupt, otherBus.Interrupt);
        Assert.False(bus.Interrupt);
    }

    [Fact]
    public void DeferredStatusKeepsReadAndInterruptPublicationTiming()
    {
        var bus = new R6785TestBus();
        var chip = CreateNormal(bus);
        Assert.Equal(0xe0, chip.ReadRegister(0x0b) & 0xe0);
        Connect(chip, bus);
        Assert.Equal(0, chip.ReadRegister(0x0b) & 0xe0);
        WriteDspWord(chip, 0x241, 0x20);
        chip.WriteRegister(0x1f, 0x10);
        chip.WriteRegister(0x08, 0x81);
        Assert.False(bus.Interrupt);
        Assert.Equal(0x20, chip.ReadRegister(0x0f) & 0x20);
        Assert.Equal(0x80, chip.ReadRegister(0x1f) & 0x80);
        Assert.False(bus.Interrupt);
        chip.Advance();
        Assert.True(bus.Interrupt);
        chip.WriteRegister(0x1f, 0x10);
        Assert.False(bus.Interrupt);
        for (int i = 0; i < 10; i++)
            Assert.Equal(0x20, chip.ReadRegister(0x0f) & 0x20);
        Assert.Equal(0, chip.ReadRegister(0x1f) & 0x80);
        chip.WriteRegister(0x08, 0x80);
        byte[] pending = Capture(chip);
        var other = new R6785(new R6785TestBus(), R6785Revision.R6785_18);
        Restore(other, pending);
        Assert.Equal(0, chip.ReadRegister(0x0f) & 0x20);
        Assert.Equal(chip.ReadRegister(0x0f), other.ReadRegister(0x0f));
        Assert.Equal(chip.ReadRegister(0x1f), other.ReadRegister(0x1f));
    }

    [Fact]
    public void FifoStatusTracksThresholdsModeChangesAndDrain()
    {
        var bus = new R6785TestBus();
        var chip = CreateNormal(bus);
        Connect(chip, bus);
        chip.WriteRegister(0x08, 0x81);
        chip.WriteRegister(0x04, 0x10);
        for (int i = 0; i < 8; i++) chip.WriteRegister(0x10, 0x55);
        Assert.Equal(4, chip.ReadRegister(0x01) & 4);
        Assert.Equal(2, chip.ReadRegister(0x0d) & 2);
        for (int i = 0; i < 8; i++) chip.WriteRegister(0x10, 0x55);
        Assert.Equal(0, chip.ReadRegister(0x0d) & 2);
        chip.Advance();
        Assert.Equal(2, chip.ReadRegister(0x0d) & 2);
        chip.WriteRegister(0x04, 0);
        Assert.Equal(0, chip.ReadRegister(0x0d) & 2);
        for (int i = 0; i < 15; i++) chip.Advance();
        Assert.Equal(2, chip.ReadRegister(0x0d) & 2);
        Assert.Equal(0, chip.ReadRegister(0x01) & 4);
    }

    [Fact]
    public void DisabledDiagnosticsAllocateNoStringsDuringRegisterWrites()
    {
        var chip = CreateNormal(new R6785TestBus());
        chip.DiagnosticsEnabled = false;
        for (int i = 0; i < 100; i++) chip.WriteRegister(0x13, 9);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++) chip.WriteRegister(0x13, 9);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        chip.DiagnosticsEnabled = true;
        before = GC.GetAllocatedBytesForCurrentThread();
        chip.WriteRegister(0x13, 9);
#if DEBUG
        Assert.True(GC.GetAllocatedBytesForCurrentThread() > before);
#else
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
#endif
        Assert.Equal(9, chip.ReadRegister(0x13));
    }

    [Fact]
    public void OldContextsAreRejected()
    {
        var chip = new R6785(new R6785TestBus(), R6785Revision.R6785_18);
        Assert.Throws<ChipException>(() => Restore(chip, new byte[4]));
    }
}
