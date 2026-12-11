using System.Buffers.Binary;
using RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
using RetroMediaLab.Chips.Common.Diagnostics;

namespace RetroMediaLab.Chips.Tests.Controllers.Sanyo;

public sealed class Lc8951HostSerialTests
{
    [Fact]
    public void ProfilesCommandFifoAndStatusTriggerFollowDocumentedLimits()
    {
        foreach (var profile in new[] { Lc8951Profile.Lc8951, Lc8951Profile.Lc89515 })
        {
            var bus = new Bus(); var chip = new Lc8951(bus, profile);
            chip.Reset(); chip.WriteRegister(1, 0x91);
            for (byte i = 0; i < 8; i++) Assert.True(chip.WriteHostCommand(i));
            Assert.False(chip.WriteHostCommand(99));
            Assert.Equal(8, chip.CommandCount);
            Assert.False(chip.IntPin);
            Assert.Equal(1, bus.Interrupts);
            for (byte i = 0; i < 8; i++) Assert.Equal(i, chip.ReadRegister(0));
            Assert.Equal(0xff, chip.ReadRegister(0));
            Assert.True(chip.IntPin);
            chip.WriteRegister(14, 3);
            int capacity = profile == Lc8951Profile.Lc89515 ? 12 : 1;
            Assert.Equal(capacity, chip.StatusCapacity);
            for (byte i = 0; i < capacity; i++) Assert.True(chip.TryWriteStatus((byte)(i + 10)));
            Assert.False(chip.TryWriteStatus(99));
            Assert.Equal(profile == Lc8951Profile.Lc89515, chip.StenPin);
            chip.WriteRegister(14, 2);
            Assert.False(chip.StenPin);
            byte[] state = new byte[Lc8951.ContextSize]; chip.SaveContext(state);
            for (byte i = 0; i < capacity; i++)
            {
                Assert.True(chip.TryReadHostStatus(out byte data));
                Assert.Equal(i + 10, data);
            }
            Assert.True(chip.StenPin);
            chip.LoadContext(state);
            Assert.Equal(capacity, chip.StatusCount);
            Assert.True(chip.TryReadHostStatus(out byte restored));
            Assert.Equal(10, restored);
        }
    }

    [Fact]
    public void ReadEdgesAndContextPreserveLastByteAndInterruptExactlyOnce()
    {
        var bus = new Bus(); var chip = new Lc8951(bus, Lc8951Profile.Lc89515);
        chip.Reset(); chip.Ram.Span[0] = 0xab;
        chip.WriteRegister(1, 0x52); chip.WriteRegister(2, 0); chip.WriteRegister(3, 0); chip.WriteRegister(6, 0);
        chip.SetHostEnable(false);
        chip.SetHostRead(false, true);
        Assert.Equal(0xab, chip.HostData);
        Assert.False(chip.EopPin);
        Assert.True(chip.DtenPin);
        Assert.Equal(0, chip.ReadRegister(1) & 2);
        Assert.Equal(0, chip.DataAddress.Word);
        byte[] state = new byte[Lc8951.ContextSize]; chip.SaveContext(state);
        chip.SetHostRead(true, true);
        Assert.Equal(1, chip.DataAddress.Word);
        Assert.True(chip.EopPin);
        Assert.Equal(1, bus.Completed);
        Assert.Equal(1, bus.Interrupts);
        chip.LoadContext(state);
        Assert.False(chip.EopPin);
        chip.SetHostRead(true, true);
        Assert.Equal(1, chip.DataAddress.Word);
        Assert.Equal(2, bus.Completed);
        byte[] expected = new byte[Lc8951.ContextSize]; chip.SaveContext(expected);
        byte[] invalid = (byte[])state.Clone(); invalid[Lc8951.LegacyContextSize + 6] = 0;
        Assert.False(chip.CanLoadContext(invalid));
        Assert.Equal(ChipError.InvalidContext, Assert.Throws<ChipException>(() => chip.LoadContext(invalid)).Error);
        byte[] actual = new byte[Lc8951.ContextSize]; chip.SaveContext(actual);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void StatusReadReleasesItsSlotBeforeTheNextStatusWrite()
    {
        var chip = new Lc8951(new Bus()); chip.Reset(); chip.WriteRegister(1, 0x11);
        Assert.True(chip.TryWriteStatus(0x12));
        chip.SetHostEnable(false); chip.SetHostRead(false, false);
        Assert.Equal(0x12, chip.HostData);
        Assert.True(chip.StenPin);
        Assert.True(chip.StatusWriteReady);
        Assert.True(chip.TryWriteStatus(0x34));
        byte[] checkpoint = new byte[Lc8951.ContextSize]; chip.SaveContext(checkpoint);
        chip.SetHostRead(true, false);
        Assert.False(chip.StenPin);
        Assert.True(chip.TryReadHostStatus(out byte next));
        Assert.Equal(0x34, next);
        chip.LoadContext(checkpoint);
        Assert.Equal(0x12, chip.HostData);
        chip.SetHostRead(true, false);
        Assert.True(chip.TryReadHostStatus(out next));
        Assert.Equal(0x34, next);
    }

    [Fact]
    public void ThreeSerialFormatsAndInvertedClockResumeMidWord()
    {
        foreach (var mode in new[] { (false, false, false), (false, true, false), (true, false, false), (false, false, true) })
        {
            var chip = new Lc8951(new Bus(), Lc8951Profile.Lc89515); chip.Reset();
            chip.ConfigureSerial(mode.Item1, mode.Item2);
            if (mode.Item3) chip.WriteRegister(14, 0x10);
            var received = new List<ushort>(); chip.SerialWordReceived += (word, _, _, _) => received.Add(word);
            var lines = WordLines(0x1234, true, mode.Item1, mode.Item2, mode.Item3).ToArray();
            int split = 15;
            foreach (var line in lines[..split]) Apply(chip, line);
            byte[] checkpoint = new byte[Lc8951.ContextSize]; chip.SaveContext(checkpoint);
            foreach (var line in lines[split..]) Apply(chip, line);
            Assert.Equal(new ushort[] { 0x1234 }, received);
            byte[] expected = new byte[Lc8951.ContextSize]; chip.SaveContext(expected);
            received.Clear(); chip.LoadContext(checkpoint);
            foreach (var line in lines[split..]) Apply(chip, line);
            byte[] actual = new byte[Lc8951.ContextSize]; chip.SaveContext(actual);
            Assert.Equal(new ushort[] { 0x1234 }, received);
            Assert.Equal(expected, actual);
        }
    }

    [Fact]
    public void SerialSectorDescramblingAndDeferredStopPreserveTheCurrentBlock()
    {
        var bus = new Bus(); var chip = new Lc8951(bus, Lc8951Profile.Lc89515);
        chip.Reset(); chip.ConfigureSerial(false, false);
        chip.WriteRegister(1, 0x20); chip.WriteRegister(10, 0x84); chip.WriteRegister(11, 0x20);
        byte[] sector = Enumerable.Range(0, 2352).Select(i => (byte)(i * 13 + (i >> 8))).ToArray();
        sector.AsSpan(0, 12).Fill(0xff); sector[0] = sector[11] = 0;
        sector[12] = 0; sector[13] = 2; sector[14] = 0; sector[15] = 1;
        byte[] wire = (byte[])sector.Clone(); ScrambleOracle(wire);
        bool left = true;
        byte[]? checkpoint = null;
        for (int i = 0; i < wire.Length; i += 2)
        {
            if (i == 1000) { chip.WriteRegister(14, 8); chip.WriteRegister(10, 0x80); Assert.True(chip.BufferStopPending); }
            if (i == 1000) { checkpoint = new byte[Lc8951.ContextSize]; chip.SaveContext(checkpoint); }
            foreach (var line in WordLines((ushort)((wire[i] << 8) | wire[i + 1]), left, false, false, false)) Apply(chip, line);
            left = !left;
        }
        Assert.Equal(1u, chip.SerialSectorCount);
        Assert.Equal(sector.AsSpan(12, 4).ToArray(), chip.Ram.Span.Slice(2352, 4).ToArray());
        Assert.Equal(sector.AsSpan(16, 2048).ToArray(), chip.Ram.Span.Slice(2356, 2048).ToArray());
        Assert.True(chip.BufferStopPending);
        byte[] expected = new byte[Lc8951.ContextSize]; chip.SaveContext(expected);
        chip.LoadContext(checkpoint!);
        left = true; // 500 words precede the checkpoint.
        for (int i = 1000; i < wire.Length; i += 2)
        {
            foreach (var line in WordLines((ushort)((wire[i] << 8) | wire[i + 1]), left, false, false, false)) Apply(chip, line);
            left = !left;
        }
        byte[] restored = new byte[Lc8951.ContextSize]; chip.SaveContext(restored);
        Assert.Equal(expected, restored);
        for (int i = 0; i < wire.Length; i += 2)
        {
            foreach (var line in WordLines((ushort)((wire[i] << 8) | wire[i + 1]), left, false, false, false)) Apply(chip, line);
            left = !left;
            if (i == 10) Assert.False(chip.BufferStopPending);
        }
        Assert.Equal(2u, chip.SerialSectorCount);
        Assert.Equal(2352, chip.ReadRegister(8) | (chip.ReadRegister(9) << 8));
        Assert.Equal(0, bus.SectorReads);
        Assert.Equal(2, bus.Interrupts); // One assertion on each replay from the checkpoint.
        bus.Cycle = bus.DecoderInterruptDelay + 1;
        Assert.NotEqual(0, chip.ReadRegister(1) & 0x20);
        Assert.True(chip.IntPin);
        chip.UpdateDecoder(0x01000200);
        Assert.Equal(3, bus.Interrupts);
        Assert.False(chip.IntPin);
    }

    [Fact]
    public void DisabledDecoderDoesNotReadMediaAndStillCompletesDeferredStop()
    {
        var bus = new Bus(); var chip = new Lc8951(bus, Lc8951Profile.Lc89515);
        chip.Reset(); chip.WriteRegister(14, 8); chip.WriteRegister(10, 0x84); chip.WriteRegister(10, 0);
        Assert.True(chip.BufferStopPending);
        chip.UpdateDecoder(0x01000200);
        Assert.False(chip.BufferStopPending);
        Assert.Equal(0, bus.SectorReads);
        Assert.Equal(0, bus.Interrupts);
    }

    [Fact]
    public void SerialC2SamplesIdentifyEachByteInAllFormats()
    {
        foreach (var mode in new[] { (false, false), (false, true), (true, false) })
        foreach (bool highError in new[] { false, true })
        {
            var chip = new Lc8951(new Bus()); chip.Reset(); chip.ConfigureSerial(mode.Item1, mode.Item2);
            var received = new List<(ushort word, bool high, bool low)>();
            chip.SerialWordReceived += (word, _, high, low) => received.Add((word, high, low));
            bool rising = mode.Item1;
            chip.SetSerialLines(!rising, true, false);
            for (int bit = 0; bit < 16; bit++)
            {
                bool data = (0x1234 & (1 << (mode.Item2 ? bit : 15 - bit))) != 0;
                bool firstIsHigh = !mode.Item1 && !mode.Item2;
                bool c2 = bit == (highError == firstIsHigh ? 4 : 12);
                chip.SetSerialLines(!rising, true, data, c2);
                chip.SetSerialLines(rising, true, data, c2);
            }
            chip.SetSerialLines(rising, false, false);
            Assert.Equal(new[] { ((ushort)0x1234, highError, !highError) }, received);
        }
    }

    private static void ScrambleOracle(Span<byte> bytes)
    {
        bool[] stages = new bool[15]; stages[0] = true;
        for (int index = 12; index < bytes.Length; index++)
        for (int bit = 0; bit < 8; bit++)
        {
            if (stages[0]) bytes[index] ^= (byte)(1 << bit);
            bool feedback = stages[0] ^ stages[1];
            for (int cell = 0; cell < 14; cell++) stages[cell] = stages[cell + 1];
            stages[14] = feedback;
        }
    }

    private static IEnumerable<(bool bck, bool lrck, bool data)> WordLines(ushort word, bool left, bool csel, bool lmsel, bool invert)
    {
        bool rising = csel ^ invert;
        yield return (!rising, left, false);
        for (int bit = 0; bit < 16; bit++)
        {
            bool data = (word & (1 << (lmsel ? bit : 15 - bit))) != 0;
            yield return (!rising, left, data);
            yield return (rising, left, data);
        }
        yield return (rising, !left, false);
    }
    private static void Apply(Lc8951 chip, (bool bck, bool lrck, bool data) line) => chip.SetSerialLines(line.bck, line.lrck, line.data);

    private sealed class Bus : ILc8951Bus
    {
        public int Cycle, Interrupts, Completed, SectorReads;
        public int CurrentCycle => Cycle;
        public int DecoderInterruptDelay => 267000;
        public void RequestInterrupt() => Interrupts++;
        public void ResetHostInterface() { }
        public void StartTransfer(bool restarted) { }
        public void CompleteTransfer(int cycle, bool dma) => Completed++;
        public void ReadSector(Span<byte> destination, Span<byte> subheader) { SectorReads++; throw new InvalidOperationException("Serial data must use the received sector."); }
        public byte CaptureTransfer(Action<uint>? active, Action<uint>? suspended) => 0;
        public void RestoreTransfer(byte index, out Action<uint>? active, out Action<uint>? suspended) => active = suspended = null;
    }
}
