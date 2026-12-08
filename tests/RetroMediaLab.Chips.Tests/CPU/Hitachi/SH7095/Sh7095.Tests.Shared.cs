using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Chips.Tests.CPU.Hitachi.SH7095;

public sealed partial class Sh7095Tests
{
    [Fact]
    public void MemoryAreaBoundariesMatchHardwareWithoutChangingUndefinedRouting()
    {
        var type = typeof(global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095);
        var decode = type.GetMethod("DecodeArea", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        var compatible = type.GetMethod("DecodeCompatibleRegion", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .CreateDelegate<Func<uint, uint>>();
        (uint First, uint Last, string Area)[] regions =
        [
            (0, 0x07ffffff, "Cached"), (0x08000000, 0x1fffffff, "Reserved"),
            (0x20000000, 0x27ffffff, "CacheThrough"), (0x28000000, 0x3fffffff, "Reserved"),
            (0x40000000, 0x47ffffff, "AssociativePurge"), (0x48000000, 0x5fffffff, "Reserved"),
            (0x60000000, 0x7fffffff, "AddressArray"), (0x80000000, 0xbfffffff, "Reserved"),
            (0xc0000000, 0xc0000fff, "DataArray"), (0xc0001000, 0xffff7fff, "Reserved"),
            (0xffff8000, 0xffffbfff, "SdramMode"), (0xffffc000, 0xfffffdff, "Reserved"),
            (0xfffffe00, uint.MaxValue, "InternalRegisters")
        ];
        foreach (var region in regions)
        foreach (uint address in new[] { region.First, region.Last })
        {
            Assert.Equal(region.Area, decode.Invoke(null, [address])!.ToString());
            Assert.Equal(address >> 29, compatible(address));
        }
    }

    [Theory]
    [InlineData(0xffffffe0u, 0x03f0u, 0x1ff7u)]
    [InlineData(0xffffffe4u, 0x00fcu, 0x00fcu)]
    [InlineData(0xffffffe8u, 0xaaffu, 0xffffu)]
    [InlineData(0xffffffecu, 0u, 0xfefcu)]
    [InlineData(0xfffffff0u, 0u, 0x78u)]
    [InlineData(0xfffffff4u, 0u, 0xffu)]
    [InlineData(0xfffffff8u, 0u, 0xffu)]
    public void BscWidthsKeyAndReservedBits(uint address, uint initial, uint expected)
    {
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            Assert.Equal(initial, chip.Read32(address));
            chip.Write32(address, 0xffffffff); Assert.Equal(initial, chip.Read32(address));
            chip.Write16(address, 0xffff); chip.Write16(address + 2, 0xffff);
            chip.Write8(address + 2, 0xff); chip.Write8(address + 3, 0xff);
            Assert.Equal(initial, chip.Read32(address));
            chip.Write32(address, 0xa55affff);
            Assert.Equal(expected, chip.Read32(address)); Assert.Equal((ushort)expected, chip.Read16(address + 2));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void BscRefreshAcknowledgeSurvivesContextAndMasterIsReadOnly()
    {
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus(), true);
        try
        {
            chip.Write32(0xffffffe0, 0xa55a0000); Assert.Equal(0x8000u, chip.Read32(0xffffffe0));
            chip.Write32(0xffffffec, 0xa55affff); Assert.Equal(0xfef4u, chip.Read32(0xffffffec));
            byte[] state = new byte[global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095.ContextSize];
            chip.SaveContext(state); state[140 + 0x1f3] = 0x80; chip.LoadContext(state);
            chip.Write32(0xfffffff0, 0xa55a0000);
            chip.SaveContext(state); Assert.Equal(0x80, state[140 + 0x1f3]);
            Assert.Equal(0x80, chip.Read16(0xfffffff2));
            chip.SaveContext(state); chip.Reset(); chip.LoadContext(state);
            chip.Write32(0xfffffff0, 0xa55a0000); Assert.Equal(0u, chip.Read32(0xfffffff0));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void WatchdogOverflowNeedsAReadAndPreservesAcknowledgeAcrossState()
    {
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            Assert.Equal(0x18, chip.Read8(0xfffffe80));
            chip.Write16(0xfffffe80, 0xa580); Assert.Equal(0x18, chip.Read8(0xfffffe80));
            chip.Write16(0xfffffe80, 0xa520); chip.AdvanceCycles(512);
            byte[] state = new byte[global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095.ContextSize];
            chip.SaveContext(state); Assert.NotEqual(0, state[140 + 0x80] & 0x80);
            chip.Write16(0xfffffe80, 0xa500); chip.SaveContext(state);
            Assert.NotEqual(0, state[140 + 0x80] & 0x80);
            Assert.Equal(0x98, chip.Read8(0xfffffe80));
            chip.Write16(0xfffffe80, 0xa580); chip.SaveContext(state); // Writing one cannot clear OVF.
            chip.Reset(); chip.LoadContext(state);
            chip.Write16(0xfffffe80, 0xa500); Assert.Equal(0x18, chip.Read8(0xfffffe80));
            chip.Write16(0xfffffe80, 0x5a75); Assert.Equal(0x75, chip.Read8(0xfffffe81));
            chip.Write16(0xfffffe80, 0x007f); Assert.Equal(0x18, chip.Read8(0xfffffe80));
            chip.Reset(); Assert.Equal(0x18, chip.Read8(0xfffffe80));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory, InlineData(6145), InlineData(6146)]
    public void ContextRejectsReservedRegisterFlagBits(int offset)
    {
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            byte[] state = new byte[global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095.ContextSize];
            chip.SaveContext(state); state[offset] = 4;
            Assert.False(global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095.CanLoadContext(state));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0x00, 10)] [InlineData(0x20, 11)] [InlineData(0x30, 11)]
    [InlineData(0x40, 9)] [InlineData(0x48, 10)] [InlineData(0x04, 11)] [InlineData(0x64, 10)]
    [InlineData(0x01, 10)] [InlineData(0x02, 10)] [InlineData(0x03, 10)]
    public void SerialAsyncPinsRoundTripFormatsAndClockSelections(byte mode, int length)
    {
        var a = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        var b = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            int period = 128 * 2 * (1 << ((mode & 3) * 2));
            foreach (var chip in new[] { a, b }) { chip.Write8(0xfffffe00, mode); chip.Write8(0xfffffe01, 1); }
            a.Write8(0xfffffe02, 0x20); b.Write8(0xfffffe02, 0x10);
            a.SerialTransmitChanged = level => { b.AdvanceCycles((int)(a.Ticks - b.Ticks)); b.SetSerialReceiveInput(level); };
            a.Read8(0xfffffe04); a.Write8(0xfffffe03, 0xa5); a.Write8(0xfffffe04, 1);
            Assert.False(a.SerialTransmitOutput);
            a.AdvanceCycles(period * length); b.AdvanceCycles((int)(a.Ticks - b.Ticks));
            Assert.Equal((mode & 0x40) == 0 ? 0xa5 : 0x25, b.Read8(0xfffffe05));
            Assert.Equal(0x40, b.Read8(0xfffffe04) & 0x78);
            Assert.Equal(0x84, a.Read8(0xfffffe04) & 0x84); Assert.True(a.SerialTransmitOutput);
        }
        finally { a.SerialTransmitChanged = null; try { a.Cpu.ClearCodeCache(); } finally { b.Cpu.ClearCodeCache(); } }
    }

    [Theory, InlineData(false), InlineData(true)]
    public void SerialSynchronousPinsShiftOnFallingAndReceiveOnRising(bool internalClock)
    {
        var a = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        var b = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            foreach (var chip in new[] { a, b }) { chip.Write8(0xfffffe00, 0x80); chip.Write8(0xfffffe01, 1); }
            a.Write8(0xfffffe02, internalClock ? (byte)0x20 : (byte)0x22); b.Write8(0xfffffe02, 0x12);
            var clocks = new List<bool>();
            a.SerialTransmitChanged = level => { b.AdvanceCycles((int)(a.Ticks - b.Ticks)); b.SetSerialReceiveInput(level); };
            if (internalClock) a.SerialClockChanged = level => { clocks.Add(level); b.AdvanceCycles((int)(a.Ticks - b.Ticks)); b.SetSerialClockInput(level); };
            a.Read8(0xfffffe04); a.Write8(0xfffffe03, 0x96); a.Write8(0xfffffe04, 0);
            if (internalClock) a.AdvanceCycles(256);
            else for (int bit = 0; bit < 8; bit++)
            {
                a.AdvanceCycles(16); b.AdvanceCycles((int)(a.Ticks - b.Ticks));
                a.SetSerialClockInput(false); b.SetSerialClockInput(false);
                Assert.Equal(((0x96 >> bit) & 1) != 0, a.SerialTransmitOutput);
                Assert.Equal(0, b.Read8(0xfffffe04) & 0x40);
                a.AdvanceCycles(16); b.AdvanceCycles((int)(a.Ticks - b.Ticks));
                a.SetSerialClockInput(true); b.SetSerialClockInput(true);
            }
            Assert.Equal(0x96, b.Read8(0xfffffe05)); Assert.Equal(0x40, b.Read8(0xfffffe04) & 0x78);
            Assert.True(a.SerialTransmitOutput); // MSB is retained in synchronous mode.
            if (internalClock) { Assert.Equal(16, clocks.Count); Assert.True(a.SerialClockOutput); }
        }
        finally { a.SerialTransmitChanged = null; a.SerialClockChanged = null; try { a.Cpu.ClearCodeCache(); } finally { b.Cpu.ClearCodeCache(); } }
    }

    [Fact]
    public void SerialTdrTsrBufferingProtectsStatusAndPreservesThreeBytes()
    {
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            var sent = new List<byte>(); chip.SerialTransmitted = sent.Add;
            chip.Write8(0xfffffe01, 0); chip.Write8(0xfffffe02, 0xa4);
            chip.Write8(0xfffffe03, 0x12); chip.Write8(0xfffffe04, 0); chip.AdvanceCycles(1280);
            Assert.Empty(sent); // TDRE was not read, so its clear is rejected.
            chip.Read8(0xfffffe04); chip.Write8(0xfffffe04, 0);
            Assert.Equal(0x80, chip.Read8(0xfffffe04) & 0x84);
            chip.Write8(0xfffffe03, 0x34); chip.Write8(0xfffffe04, 0);
            Assert.Equal(0, chip.Read8(0xfffffe04) & 0x84);
            chip.AdvanceCycles(1151); Assert.Equal(0, chip.Read8(0xfffffe04) & 0x80);
            chip.AdvanceCycles(1); Assert.Equal(0x80, chip.Read8(0xfffffe04) & 0x84);
            chip.Write8(0xfffffe03, 0x56); chip.Write8(0xfffffe04, 0);
            chip.AdvanceCycles(128); Assert.Equal(new byte[] { 0x12 }, sent);
            chip.AdvanceCycles(2560); Assert.Equal(new byte[] { 0x12, 0x34, 0x56 }, sent);
            Assert.True(chip.SerialTransmitOutput);
            Assert.Equal(0x84, chip.Read8(0xfffffe04) & 0x84);
            chip.ReceiveSerial(0xff); chip.Write8(0xfffffe05, 0xff); Assert.Equal(0, chip.Read8(0xfffffe05));
        }
        finally { chip.SerialTransmitted = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory, InlineData(false), InlineData(true)]
    public void SerialPinsRestoreMidFrameWithoutSyntheticEdges(bool sync)
    {
        var a = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        var b = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            foreach (var chip in new[] { a, b }) { chip.Write8(0xfffffe00, sync ? (byte)0x80 : (byte)0x20); chip.Write8(0xfffffe01, 0); }
            a.Write8(0xfffffe02, 0x20); b.Write8(0xfffffe02, sync ? (byte)0x12 : (byte)0x10);
            var edges = new List<(ulong, bool)>();
            a.SerialTransmitChanged = level => { edges.Add((a.Ticks, level)); b.AdvanceCycles((int)(a.Ticks - b.Ticks)); b.SetSerialReceiveInput(level); };
            if (sync) a.SerialClockChanged = level => { b.AdvanceCycles((int)(a.Ticks - b.Ticks)); b.SetSerialClockInput(level); };
            a.Read8(0xfffffe04); a.Write8(0xfffffe03, 0x5a); a.Write8(0xfffffe04, 0);
            int period = sync ? 16 : 128;
            a.AdvanceCycles(period * 5 + period / 4); b.AdvanceCycles((int)(a.Ticks - b.Ticks));
            byte[] sa = new byte[global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095.ContextSize], sb = new byte[sa.Length];
            a.SaveContext(sa); b.SaveContext(sb); edges.Clear();
            a.AdvanceCycles(period * 8); b.AdvanceCycles((int)(a.Ticks - b.Ticks));
            byte[] ea = new byte[sa.Length], eb = new byte[sa.Length]; a.SaveContext(ea); b.SaveContext(eb); var trace = edges.ToArray();
            a.LoadContext(sa); b.LoadContext(sb); edges.Clear();
            a.AdvanceCycles(period * 8); b.AdvanceCycles((int)(a.Ticks - b.Ticks));
            a.SaveContext(sa); b.SaveContext(sb);
            Assert.Equal(ea, sa); Assert.Equal(eb, sb); Assert.Equal(trace, edges); Assert.Equal(0x5a, b.Read8(0xfffffe05));
        }
        finally { a.SerialTransmitChanged = null; a.SerialClockChanged = null; try { a.Cpu.ClearCodeCache(); } finally { b.Cpu.ClearCodeCache(); } }
    }

    [Theory]
    [InlineData(false, false, 0)] [InlineData(true, false, 8)] [InlineData(false, true, 16)] [InlineData(true, true, 24)]
    public void SerialReceivePinsDetectParityFramingAndProtectErrorClear(bool badParity, bool badStop, int errors)
    {
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            chip.Write8(0xfffffe00, 0x20); chip.Write8(0xfffffe01, 0); chip.Write8(0xfffffe02, 0x10);
            void Bit(bool level) { chip.SetSerialReceiveInput(level); chip.AdvanceCycles(128); }
            Bit(false); for (int bit = 0; bit < 8; bit++) Bit(((0x55 >> bit) & 1) != 0);
            Bit(badParity); Bit(!badStop); chip.SetSerialReceiveInput(true);
            Assert.Equal(0x55, chip.Read8(0xfffffe05));
            chip.Write8(0xfffffe04, 0x84); // No status read: errors/RDRF cannot be cleared yet.
            Assert.Equal(errors, chip.Read8(0xfffffe04) & 0x38);
            Assert.Equal(errors == 0 ? 0x40 : 0, chip.Read8(0xfffffe04) & 0x40);
            chip.Write8(0xfffffe04, 0x84); Assert.Equal(0, chip.Read8(0xfffffe04) & 0x78);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void SerialMultiprocessorFiltersDataUntilAnAddressFrame()
    {
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            chip.Write8(0xfffffe00, 4); chip.Write8(0xfffffe02, 0x18);
            chip.ReceiveSerial(0x12, false); Assert.Equal(0, chip.Read8(0xfffffe04) & 0x40);
            chip.ReceiveSerial(0x34, true); Assert.Equal(0x42, chip.Read8(0xfffffe04) & 0x42);
            Assert.Equal(0, chip.Read8(0xfffffe02) & 8); Assert.Equal(0x34, chip.Read8(0xfffffe05));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void SerialAsynchronousExternalClockDividesBySixteenAndRestoresPartialPulses()
    {
        var a = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        var b = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            a.Write8(0xfffffe02, 0x22); b.Write8(0xfffffe02, 0x12);
            a.SerialTransmitChanged = level => { b.AdvanceCycles((int)(a.Ticks - b.Ticks)); b.SetSerialReceiveInput(level); };
            a.Read8(0xfffffe04); a.Write8(0xfffffe03, 0x69); a.Write8(0xfffffe04, 0);
            void Pulse()
            {
                a.AdvanceCycles(4); b.AdvanceCycles((int)(a.Ticks - b.Ticks));
                a.SetSerialClockInput(false); b.SetSerialClockInput(false);
                a.AdvanceCycles(4); b.AdvanceCycles((int)(a.Ticks - b.Ticks));
                a.SetSerialClockInput(true); b.SetSerialClockInput(true);
            }
            for (int i = 0; i < 70; i++) Pulse();
            byte[] sa = new byte[global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095.ContextSize], sb = new byte[sa.Length];
            a.SaveContext(sa); b.SaveContext(sb);
            void Finish()
            {
                for (int i = 71; i <= 161; i++)
                {
                    Pulse();
                    if (i == 151) Assert.Equal(0, b.Read8(0xfffffe04) & 0x40);
                    if (i == 152) Assert.Equal(0x40, b.Read8(0xfffffe04) & 0x40);
                }
            }
            Finish(); byte[] ea = new byte[sa.Length], eb = new byte[sa.Length]; a.SaveContext(ea); b.SaveContext(eb);
            a.LoadContext(sa); b.LoadContext(sb); Finish(); a.SaveContext(sa); b.SaveContext(sb);
            Assert.Equal(ea, sa); Assert.Equal(eb, sb); Assert.Equal(0x69, b.Read8(0xfffffe05));
        }
        finally { a.SerialTransmitChanged = null; try { a.Cpu.ClearCodeCache(); } finally { b.Cpu.ClearCodeCache(); } }
    }

    [Fact]
    public void SerialAsynchronousClockOutputRunsIndependentlyAtTheBaudRate()
    {
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            var edges = new List<(ulong, bool)>();
            chip.SerialClockChanged = level => edges.Add((chip.Ticks, level));
            chip.Write8(0xfffffe01, 0); chip.Write8(0xfffffe02, 1); chip.AdvanceCycles(256);
            Assert.Equal(new[] { (64UL, false), (128UL, true), (192UL, false), (256UL, true) }, edges);
            Assert.True(chip.SerialClockIsOutput); Assert.True(chip.SerialClockOutput);
        }
        finally { chip.SerialClockChanged = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory, InlineData(false), InlineData(true)]
    public void SerialFullDuplexKeepsBothShiftRegistersIndependent(bool synchronous)
    {
        var a = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        var b = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            foreach (var chip in new[] { a, b }) { chip.Write8(0xfffffe00, synchronous ? (byte)0x80 : (byte)0); chip.Write8(0xfffffe01, 0); }
            a.Write8(0xfffffe02, 0x30); b.Write8(0xfffffe02, synchronous ? (byte)0x32 : (byte)0x30);
            a.SerialTransmitChanged = level => { b.AdvanceCycles((int)(a.Ticks - b.Ticks)); b.SetSerialReceiveInput(level); };
            b.SerialTransmitChanged = a.SetSerialReceiveInput;
            if (synchronous) a.SerialClockChanged = level => { b.AdvanceCycles((int)(a.Ticks - b.Ticks)); b.SetSerialClockInput(level); };
            foreach (var pair in new[] { (a, (byte)0x3c), (b, (byte)0xa5) })
            { pair.Item1.Read8(0xfffffe04); pair.Item1.Write8(0xfffffe03, pair.Item2); pair.Item1.Write8(0xfffffe04, 0); }
            if (synchronous) a.AdvanceCycles(128);
            else for (int step = 0; step < 20; step++)
            {
                a.AdvanceCycles(64); b.AdvanceCycles((int)(a.Ticks - b.Ticks));
            }
            Assert.Equal(0xa5, a.Read8(0xfffffe05)); Assert.Equal(0x3c, b.Read8(0xfffffe05));
            Assert.Equal(0x40, a.Read8(0xfffffe04) & 0x78); Assert.Equal(0x40, b.Read8(0xfffffe04) & 0x78);
        }
        finally
        {
            a.SerialTransmitChanged = b.SerialTransmitChanged = null; a.SerialClockChanged = null;
            try { a.Cpu.ClearCodeCache(); } finally { b.Cpu.ClearCodeCache(); }
        }
    }

    [Fact]
    public void SerialDmaRequestsNeedEnablesAndAcknowledgeTheInternalDataRegisters()
    {
        var memory = new global::RetroMediaLab.Chips.Tests.CPU.Hitachi.Sh2Tests.MemoryBus();
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(memory);
        try
        {
            chip.Write8(0xfffffe02, 0x10); chip.ReceiveSerial(0x5a); Assert.False(chip.SerialReceiveDmaRequest);
            chip.Write8(0xfffffe02, 0x50); Assert.True(chip.SerialReceiveDmaRequest);
            chip.Write8(0xfffffe72, 0xfd); Assert.Equal(1, chip.Read8(0xfffffe72));
            chip.Write32(0xffffff90, 0xfffffe05); chip.Write32(0xffffff94, 0x300);
            chip.Write32(0xffffff98, 1); chip.Write32(0xffffff9c, 0x4045); chip.Write32(0xffffffb0, 1);
            chip.AdvanceCycles(2);
            Assert.Equal(0x5a, memory.Read8(0x300)); Assert.False(chip.SerialReceiveDmaRequest);
            Assert.Equal(0u, chip.Read32(0xffffff98)); Assert.Equal(2u, chip.Read32(0xffffff9c) & 2);
            chip.Write32(0xffffff94, 0x301); chip.Write32(0xffffff98, 1); chip.Write32(0xffffff9c, 0x4045);
            chip.ReceiveSerial(0x6b); chip.AdvanceCycles(2); Assert.Equal(0x6b, memory.Read8(0x301));
            chip.Reset(); memory.Write8(0x300, 0x12); memory.Write8(0x301, 0x34);
            chip.Write8(0xfffffe01, 0); chip.Write8(0xfffffe02, 0x20); Assert.False(chip.SerialTransmitDmaRequest);
            chip.Write8(0xfffffe02, 0xa0); Assert.True(chip.SerialTransmitDmaRequest);
            var sent = new List<byte>(); chip.SerialTransmitted = sent.Add;
            chip.Write8(0xfffffe71, 2); chip.Write32(0xffffff80, 0x300); chip.Write32(0xffffff84, 0xfffffe03);
            chip.Write32(0xffffff88, 2); chip.Write32(0xffffff8c, 0x1045); chip.Write32(0xffffffb0, 1);
            chip.AdvanceCycles(4); Assert.Equal(0u, chip.Read32(0xffffff88));
            Assert.False(chip.SerialTransmitDmaRequest); // TSR busy and second byte waiting in TDR.
            chip.AdvanceCycles(2560); Assert.Equal(new byte[] { 0x12, 0x34 }, sent);
            Assert.True(chip.SerialTransmitDmaRequest);
        }
        finally { chip.SerialTransmitted = null; chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void SerialReceiveDmaDoesNotConsumeCyclesBeforeTheRequestExists()
    {
        var memory = new global::RetroMediaLab.Chips.Tests.CPU.Hitachi.Sh2Tests.MemoryBus();
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(memory);
        try
        {
            chip.Write8(0xfffffe01, 0); chip.Write8(0xfffffe02, 0x50); chip.Write8(0xfffffe72, 1);
            chip.Write32(0xffffff90, 0xfffffe05); chip.Write32(0xffffff94, 0x300);
            chip.Write32(0xffffff98, 1); chip.Write32(0xffffff9c, 0x4045); chip.Write32(0xffffffb0, 1);
            chip.SetSerialReceiveInput(false); chip.AdvanceCycles(128);
            for (int bit = 0; bit < 8; bit++) { chip.SetSerialReceiveInput(((0x5a >> bit) & 1) != 0); chip.AdvanceCycles(128); }
            chip.SetSerialReceiveInput(true); chip.AdvanceCycles(63);
            Assert.False(chip.SerialReceiveDmaRequest); Assert.Equal(0, memory.Read8(0x300));
            chip.AdvanceCycles(1); Assert.True(chip.SerialReceiveDmaRequest); Assert.Equal(0, memory.Read8(0x300));
            chip.AdvanceCycles(1); Assert.Equal(0, memory.Read8(0x300));
            chip.AdvanceCycles(1); Assert.Equal(0x5a, memory.Read8(0x300)); Assert.False(chip.SerialReceiveDmaRequest);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void SerialSynchronousOverrunKeepsTheBufferedTsrUntilErrorsAreCleared()
    {
        var a = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        var b = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            foreach (var chip in new[] { a, b }) { chip.Write8(0xfffffe00, 0x80); chip.Write8(0xfffffe01, 0); }
            a.Write8(0xfffffe02, 0x20); b.Write8(0xfffffe02, 0x32);
            var sent = new List<byte>(); b.SerialTransmitted = sent.Add;
            a.SerialTransmitChanged = level => { b.AdvanceCycles((int)(a.Ticks - b.Ticks)); b.SetSerialReceiveInput(level); };
            a.SerialClockChanged = level => { b.AdvanceCycles((int)(a.Ticks - b.Ticks)); b.SetSerialClockInput(level); };
            void Send(global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095 chip, byte data, byte flags = 0x40)
            { chip.Read8(0xfffffe04); chip.Write8(0xfffffe03, data); chip.Write8(0xfffffe04, flags); }
            Send(b, 0xaa); Send(a, 0x11); a.AdvanceCycles(128);
            Send(b, 0xbb); Send(a, 0x22); a.AdvanceCycles(16); Send(b, 0xcc); a.AdvanceCycles(112);
            Assert.Equal(0x60, b.Read8(0xfffffe04) & 0x60); Assert.Equal(0x11, b.Read8(0xfffffe05));
            Assert.Equal(new byte[] { 0xaa, 0xbb }, sent);
            byte[] state = new byte[global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095.ContextSize]; b.SaveContext(state);
            b.Reset(); b.LoadContext(state); b.Read8(0xfffffe04); b.Write8(0xfffffe04, 0x84);
            Send(a, 0x33); a.AdvanceCycles(128);
            Assert.Equal(new byte[] { 0xaa, 0xbb, 0xcc }, sent); Assert.Equal(0x33, b.Read8(0xfffffe05));
        }
        finally
        {
            a.SerialTransmitChanged = null; a.SerialClockChanged = null; b.SerialTransmitted = null;
            try { a.Cpu.ClearCodeCache(); } finally { b.Cpu.ClearCodeCache(); }
        }
    }

    [Fact]
    public void SerialTendInterruptPrecedesTheEndOfTheStopBit()
    {
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            chip.Write8(0xfffffe01, 0); chip.Write8(0xfffffe60, 0x30); chip.Write8(0xfffffe65, 0x63);
            chip.Write8(0xfffffe02, 0x24); chip.Cpu.StatusRegister = 0;
            var sent = new List<byte>(); chip.SerialTransmitted = sent.Add;
            chip.Read8(0xfffffe04); chip.Write8(0xfffffe03, 0x5a); chip.Write8(0xfffffe04, 0);
            Assert.False(chip.Cpu.InterruptReady); chip.AdvanceCycles(1151); Assert.False(chip.Cpu.InterruptReady);
            chip.AdvanceCycles(1); Assert.True(chip.Cpu.InterruptReady); Assert.Empty(sent);
            chip.AdvanceCycles(128); Assert.Equal(new byte[] { 0x5a }, sent);
        }
        finally { chip.SerialTransmitted = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(6149, 13)] [InlineData(6150, 200)] [InlineData(6153, 2)]
    [InlineData(6154, 12)] [InlineData(6160, 16)] [InlineData(6161, 16)]
    public void ContextRejectsInvalidSerialCounters(int offset, byte value)
    {
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            byte[] state = new byte[global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095.ContextSize]; chip.SaveContext(state);
            state[offset] = value; Assert.False(global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095.CanLoadContext(state));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void SerialResetDrivesTheTransmitLineBackToMark()
    {
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            var levels = new List<bool>(); chip.SerialTransmitChanged = levels.Add;
            chip.Write8(0xfffffe01, 0); chip.Write8(0xfffffe02, 0x20);
            chip.Read8(0xfffffe04); chip.Write8(0xfffffe03, 0); chip.Write8(0xfffffe04, 0);
            Assert.False(chip.SerialTransmitOutput); chip.Reset(); Assert.True(chip.SerialTransmitOutput);
            Assert.Equal(new[] { false, true }, levels); Assert.Equal(0x84, chip.Read8(0xfffffe04));
        }
        finally { chip.SerialTransmitChanged = null; chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void DisabledSerialHasNoDeadlineAndEmitsNoClockOrDataEdges()
    {
        var chip = new global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services.Sh7095(new Bus());
        try
        {
            int edges = 0; chip.SerialTransmitChanged = _ => edges++; chip.SerialClockChanged = _ => edges++;
            var next = chip.GetType().GetMethod("NextSerialEvent", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .CreateDelegate<Func<ulong, ulong>>(chip);
            Assert.Equal(ulong.MaxValue, next(ulong.MaxValue));
            chip.AdvanceCycles(1000000);
            Assert.Equal(0, edges); Assert.Equal(ulong.MaxValue, next(ulong.MaxValue));
            Assert.True(chip.SerialTransmitOutput); Assert.False(chip.SerialClockIsOutput);
        }
        finally { chip.SerialTransmitChanged = null; chip.SerialClockChanged = null; chip.Cpu.ClearCodeCache(); }
    }


    [Theory]
    [InlineData(false, false)] [InlineData(false, true)]
    [InlineData(true, false)] [InlineData(true, true)]
    public void TypedResetPreservesOnlyManualBscState(bool manual, bool slave)
    {
        var chip = new Sh7095(new Bus(), slave);
        try
        {
            chip.Write32(0xffffffe0, 0xa55a0123);
            chip.Write32(0xffffffe4, 0xa55a0054);
            chip.Write32(0xffffffe8, 0xa55a1234);
            chip.Write32(0xffffffec, 0xa55a0100);
            chip.Write32(0xfffffff0, 0xa55a0048);
            chip.Write32(0xfffffff4, 0xa55a0012);
            chip.Write32(0xfffffff8, 0xa55a0034);
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var io = (byte[])typeof(Sh7095).GetField("_io", flags)!.GetValue(chip)!;
            io[0x1f3] |= 0x80;
            chip.Read32(0xfffffff0); // Preserve the read-before-clear latch as well.
            chip.AdvanceCycles(37);
            uint[] before = Enumerable.Range(0, 7).Select(n => chip.Read32(0xffffffe0u + (uint)n * 4)).ToArray();
            chip.Write8(0xfffffe02, 0x30);
            chip.Write16(0xfffffe12, 0x1234);
            chip.Write32(0xffffff80, 0x06000300);
            chip.Reset(manual ? Sh7095ResetType.Manual : Sh7095ResetType.PowerOn);
            uint[] expected = manual ? before : new uint[] { slave ? 0x83f0u : 0x03f0u, 0xfc, 0xaaff, 0, 0, 0, 0 };
            Assert.Equal(expected, Enumerable.Range(0, 7).Select(n => chip.Read32(0xffffffe0u + (uint)n * 4)).ToArray());
            Assert.Equal(manual ? 37ul : 0ul, chip.Ticks);
            Assert.Equal(0, chip.Read8(0xfffffe02));
            Assert.Equal(0x84, chip.Read8(0xfffffe04));
            Assert.Equal(0x18, chip.Read8(0xfffffe80));
            Assert.Equal(0, chip.Read16(0xfffffe12));
            Assert.Equal(0u, chip.Read32(0xffffff80));
            Assert.True(chip.SerialTransmitOutput);
            Assert.Equal(manual, (bool)typeof(Sh7095).GetField("_refreshCompareRead", flags)!.GetValue(chip)!);
            if (manual)
            {
                chip.Write32(0xfffffff0, 0xa55a0048);
                Assert.Equal(0u, chip.Read32(0xfffffff0) & 0x80);
            }
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(2)] [InlineData(255)]
    public void InvalidResetTypeIsRejectedWithoutMutation(byte type)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.AdvanceCycles(37);
            byte[] before = new byte[Sh7095.ContextSize], after = new byte[Sh7095.ContextSize];
            chip.SaveContext(before);
            Assert.Throws<ArgumentOutOfRangeException>(() => chip.Reset((Sh7095ResetType)type));
            chip.SaveContext(after);
            Assert.Equal(before, after);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void ManualResetFromWatchdogCallbackStopsTheOldSlice()
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write32(0xffffffe8, 0xa55a1234);
            chip.WatchdogOverflowChanged = active => { if (active) chip.Reset(Sh7095ResetType.Manual); };
            chip.Write16(0xfffffe80, 0xa560); chip.Write16(0xfffffe80, 0x5aff);
            chip.AdvanceCycles(1000);
            Assert.Equal(2ul, chip.Ticks);
            Assert.Equal(0x1234u, chip.Read32(0xffffffe8));
            Assert.Equal(0x18, chip.Read8(0xfffffe80));
            Assert.False(chip.WatchdogOverflowActive);
        }
        finally { chip.WatchdogOverflowChanged = null; chip.Cpu.ClearCodeCache(); }
    }


    [Theory]
    [InlineData(false, false)] [InlineData(false, true)]
    [InlineData(true, false)] [InlineData(true, true)]
    public void ResetTypeAndLegacyWarmSelectMatchingVectors(bool manual, bool legacy)
    {
        var chip = new Sh7095(new ResetVectorBus());
        try
        {
            chip.Write32(0xffffffe8, 0xa55a1234);
            chip.AdvanceCycles(13);
            if (legacy) chip.Reset(manual);
            else chip.Reset(manual ? Sh7095ResetType.Manual : Sh7095ResetType.PowerOn);
            Assert.Equal(manual ? 0x300u : 0x100u, chip.Cpu.ProgramCounter);
            Assert.Equal(manual ? 0x4000u : 0x2000u, chip.Cpu.R[15]);
            Assert.Equal(manual ? 13ul : 0ul, chip.Ticks);
            Assert.Equal(manual ? 0x1234u : 0xaaffu, chip.Read32(0xffffffe8));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }


    [Theory]
    [InlineData(0, 0)] [InlineData(1, 4)] [InlineData(2, 16)] [InlineData(3, 64)]
    [InlineData(4, 256)] [InlineData(5, 1024)] [InlineData(6, 2048)] [InlineData(7, 4096)]
    public void RefreshCounterUsesDocumentedDivisorsAndCompare(int select, int divisor)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write32(0xfffffff8, 0xa55a0003);
            chip.Write32(0xfffffff0, 0xa55a0000u | (uint)(select << 3));
            if (divisor == 0)
            {
                chip.AdvanceCycles(100000);
                Assert.Equal(0u, chip.Read32(0xfffffff4));
                Assert.Equal(0u, chip.Read32(0xfffffff0));
                return;
            }
            chip.AdvanceCycles(divisor * 3 - 1);
            Assert.Equal(2u, chip.Read32(0xfffffff4));
            Assert.Equal(0u, chip.Read32(0xfffffff0) & 0x80);
            chip.AdvanceCycles(1);
            Assert.Equal(0u, chip.Read32(0xfffffff4));
            Assert.Equal(0x80u, chip.Read32(0xfffffff0) & 0x80);
            chip.Write32(0xfffffff0, 0xa55a0000u | (uint)(select << 3));
            Assert.Equal(0u, chip.Read32(0xfffffff0) & 0x80);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void RefreshInterruptUsesItsOwnVectorAndEnable(bool enabled)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write8(0xfffffee3, 0x50); chip.Write8(0xfffffee4, 0x31); chip.Write8(0xfffffee5, 0x63);
            chip.Write32(0xfffffff8, 0xa55a0001);
            chip.Write32(0xfffffff0, enabled ? 0xa55a0048u : 0xa55a0008u);
            chip.AdvanceCycles(4);
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            Assert.Equal(enabled ? 0x63 : 0, (int)chip.Cpu.GetType().BaseType!.GetField("_irqVector", flags)!.GetValue(chip.Cpu)!);
            Assert.Equal(0x80u, chip.Read32(0xfffffff0) & 0x80);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void RefreshCounterWrapsAndPreservesPhaseAcrossManualResetAndContext()
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write32(0xfffffff4, 0xa55a00ff);
            chip.Write32(0xfffffff8, 0xa55a0000);
            chip.Write32(0xfffffff0, 0xa55a0008);
            chip.AdvanceCycles(3);
            chip.Reset(Sh7095ResetType.Manual); // Phase must be materialized before the other peripherals reset.
            Assert.Equal(3ul, chip.Ticks);
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            Assert.True(Sh7095.CanLoadContext(state));
            chip.AdvanceCycles(1);
            Assert.Equal(0u, chip.Read32(0xfffffff4));
            Assert.Equal(0x80u, chip.Read32(0xfffffff0) & 0x80);
            byte[] expected = new byte[state.Length]; chip.SaveContext(expected);
            chip.LoadContext(state); chip.AdvanceCycles(1);
            Assert.Equal(0u, chip.Read32(0xfffffff4));
            Assert.Equal(0x80u, chip.Read32(0xfffffff0) & 0x80);
            byte[] actual = new byte[state.Length]; chip.SaveContext(actual);
            Assert.Equal(expected, actual);
            chip.Reset();
            chip.Write32(0xfffffff8, 0xa55a0002); chip.Write32(0xfffffff0, 0xa55a0008);
            chip.AdvanceCycles(3); Assert.Equal(0u, chip.Read32(0xfffffff4));
            chip.AdvanceCycles(1); Assert.Equal(1u, chip.Read32(0xfffffff4));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void InvalidRefreshPhaseIsRejectedWithoutMutation(bool active)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write32(0xfffffff0, active ? 0xa55a0008u : 0xa55a0000u); chip.AdvanceCycles(3);
            byte[] before = new byte[Sh7095.ContextSize]; chip.SaveContext(before);
            byte[] invalid = (byte[])before.Clone(); invalid[6204] = active ? (byte)4 : (byte)1;
            Assert.False(Sh7095.CanLoadContext(invalid));
            Assert.Throws<ArgumentException>(() => chip.LoadContext(invalid));
            byte[] after = new byte[before.Length]; chip.SaveContext(after); Assert.Equal(before, after);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }


    [Theory]
    [InlineData(7, 1, 100, true)] [InlineData(1, 7, 3, true)]
    [InlineData(0, 1, 100, true)] [InlineData(1, 0, 3, true)]
    [InlineData(1, 1, 3, false)] [InlineData(1, 9, 3, false)]
    public void RefreshClockChangesResetOnlyTheDividerPhase(int previous, int next, int cycles, bool reset)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write32(0xfffffff8, 0xa55a00ff);
            chip.Write32(0xfffffff0, 0xa55a0000u | (uint)(previous << 3));
            chip.AdvanceCycles(cycles);
            uint counter = chip.Read32(0xfffffff4);
            chip.Write32(0xfffffff0, 0xa55a0000u | (uint)(next << 3));
            Assert.Equal(counter, chip.Read32(0xfffffff4));
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            Assert.Equal(reset ? 0 : cycles, System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(state.AsSpan(6204)));
            Assert.True(Sh7095.CanLoadContext(state));
            chip.LoadContext(state);
            byte[] actual = new byte[state.Length]; chip.SaveContext(actual); Assert.Equal(state, actual);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void ClearingRefreshCompareFlagKeepsTheDividerPhase()
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write32(0xfffffff8, 0xa55a0001); chip.Write32(0xfffffff0, 0xa55a0008);
            chip.AdvanceCycles(7); Assert.Equal(0x80u, chip.Read32(0xfffffff0) & 0x80);
            chip.Write32(0xfffffff0, 0xa55a0008);
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            Assert.Equal(3, state[6204]);
            Assert.Equal(0u, chip.Read32(0xfffffff0) & 0x80);
            chip.AdvanceCycles(1); Assert.Equal(0x80u, chip.Read32(0xfffffff0) & 0x80);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }


    [Theory]
    [InlineData(false, 0x08, true)] [InlineData(false, 0x00, false)]
    [InlineData(false, 0x0c, false)] [InlineData(true, 0x08, false)]
    public void RefreshRequestIsSeparateFromCompareAndSurvivesManualReset(bool slave, uint mode, bool expected)
    {
        var chip = new Sh7095(new Bus(), slave);
        try
        {
            chip.Write32(0xffffffec, 0xa55a0000u | mode);
            chip.Write32(0xfffffff8, 0xa55a0001);
            chip.Write32(0xfffffff0, 0xa55a0008);
            chip.AdvanceCycles(4);
            Assert.Equal(expected, chip.RefreshPending);
            Assert.Equal(0x80u, chip.Read32(0xfffffff0) & 0x80);
            chip.Write32(0xfffffff0, 0xa55a0008);
            Assert.Equal(0u, chip.Read32(0xfffffff0) & 0x80);
            Assert.Equal(expected, chip.RefreshPending);
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            Assert.True(Sh7095.CanLoadContext(state));
            chip.Reset(Sh7095ResetType.Manual); Assert.Equal(expected, chip.RefreshPending);
            chip.Reset(); Assert.False(chip.RefreshPending);
            chip.LoadContext(state); Assert.Equal(expected, chip.RefreshPending);
            byte[] actual = new byte[state.Length]; chip.SaveContext(actual); Assert.Equal(state, actual);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }


    [Theory]
    [InlineData(false, 8)] [InlineData(true, 2)]
    public void ReentrantManualResetKeepsRefreshCyclesBeforePeripheralCallbacks(bool watchdog, int phase)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write32(0xffffffec, 0xa55a0008);
            chip.Write32(0xfffffff8, 0xa55a0001);
            chip.Write32(0xfffffff0, 0xa55a0010);
            chip.AdvanceCycles(16);
            Assert.True(chip.RefreshPending);
            chip.Write32(0xfffffff8, 0xa55a00ff);
            chip.Write32(0xfffffff4, 0xa55a0007);
            chip.Write32(0xfffffff0, 0xa55a0010);
            var binding = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var next = typeof(Sh7095).GetMethod("NextRefreshEvent", binding)!.CreateDelegate<Func<ulong, ulong>>(chip);
            ulong deadline = next(ulong.MaxValue);
            if (watchdog)
            {
                chip.WatchdogOverflowChanged = active => { if (active) chip.Reset(Sh7095ResetType.Manual); };
                chip.Write16(0xfffffe80, 0xa560); chip.Write16(0xfffffe80, 0x5aff);
            }
            else
            {
                chip.TimerOutputAChanged = active => { if (active) chip.Reset(Sh7095ResetType.Manual); };
                chip.Write16(0xfffffe12, 0);
                chip.Write8(0xfffffe17, 0xe2); chip.Write16(0xfffffe14, 1);
            }
            chip.AdvanceCycles(100);
            Assert.Equal(16ul + (ulong)phase, chip.Ticks);
            Assert.Equal(7u, chip.Read32(0xfffffff4));
            Assert.Equal(deadline, next(ulong.MaxValue));
            Assert.True(chip.RefreshPending);
            Assert.Equal(0x80u, chip.Read32(0xfffffff0) & 0x80);
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            Assert.Equal(phase, System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(state.AsSpan(6204)));
            chip.AdvanceCycles(16 - phase);
            Assert.Equal(8u, chip.Read32(0xfffffff4));
            Assert.Equal(deadline, next(ulong.MaxValue));
        }
        finally { chip.WatchdogOverflowChanged = null; chip.TimerOutputAChanged = null; chip.Cpu.ClearCodeCache(); }
    }


    [Fact]
    public void NegativeCyclesAreRejectedBeforeAnyStateOrExternalClockChanges()
    {
        var bus = new WatchdogExecutionBus(); var chip = new Sh7095(bus);
        try
        {
            chip.AdvanceCycles(12);
            byte[] before = new byte[Sh7095.ContextSize]; chip.SaveContext(before);
            int calls = bus.AdvanceCalls;
            Assert.Throws<ArgumentOutOfRangeException>(() => chip.AdvanceCycles(-1));
            Assert.Equal(calls, bus.AdvanceCalls);
            byte[] after = new byte[before.Length]; chip.SaveContext(after); Assert.Equal(before, after);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void ACurrentWatchdogOutputDeadlineIsConsumedWithoutLooping()
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write16(0xfffffe80, 0xa560); chip.Write16(0xfffffe80, 0x5aff); chip.AdvanceCycles(2);
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(Sh7095).GetField("_watchdogReleaseAt", flags)!.SetValue(chip, chip.Ticks);
            typeof(Sh7095).GetField("_nextPeripheralEvent", flags)!.SetValue(chip, chip.Ticks);
            chip.AdvanceCycles(0);
            Assert.False(chip.WatchdogOverflowActive);
            Assert.True(new Sh7095.CpuBus(chip).NextEventCycle > chip.Ticks);
            chip.AdvanceCycles(0);
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state); Assert.True(Sh7095.CanLoadContext(state));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(6136)] [InlineData(6170)] [InlineData(6186)] [InlineData(6194)] [InlineData(6208)]
    public void ExpiredActiveDeadlinesAreRejectedBeforeMutation(int offset)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            if (offset == 6136)
            {
                chip.Write8(0xfffffe01, 0); chip.Write8(0xfffffe02, 0x20);
                chip.Read8(0xfffffe04); chip.Write8(0xfffffe03, 0x55); chip.Write8(0xfffffe04, 0x04);
            }
            else if (offset == 6170)
            {
                chip.Write8(0xfffffe01, 0); chip.Write8(0xfffffe02, 0x10); chip.SetSerialReceiveInput(false);
            }
            else if (offset == 6186)
            {
                chip.SerialClockChanged = _ => { }; chip.Write8(0xfffffe01, 0); chip.Write8(0xfffffe02, 1);
            }
            else
            {
                if (offset == 6208) chip.Write16(0xfffffe82, 0x5a40);
                chip.Write16(0xfffffe80, 0xa560); chip.Write16(0xfffffe80, 0x5aff); chip.AdvanceCycles(2);
            }
            chip.AdvanceCycles(2);
            byte[] before = new byte[Sh7095.ContextSize]; chip.SaveContext(before);
            Assert.True(Sh7095.CanLoadContext(before));
            Assert.True(System.Buffers.Binary.BinaryPrimitives.ReadUInt64LittleEndian(before.AsSpan(offset)) > chip.Ticks);
            foreach (ulong invalidTime in new[] { chip.Ticks - 1, chip.Ticks })
            {
                byte[] invalid = (byte[])before.Clone();
                System.Buffers.Binary.BinaryPrimitives.WriteUInt64LittleEndian(invalid.AsSpan(offset), invalidTime);
                Assert.False(Sh7095.CanLoadContext(invalid)); Assert.Throws<ArgumentException>(() => chip.LoadContext(invalid));
                byte[] after = new byte[before.Length]; chip.SaveContext(after); Assert.Equal(before, after);
            }
        }
        finally { chip.SerialClockChanged = null; chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(6100, -1)] [InlineData(6100, 8)] [InlineData(6104, -1)] [InlineData(6104, 2)]
    public void InvalidTimerRemaindersAreRejectedWithoutMutation(int offset, int value)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            byte[] before = new byte[Sh7095.ContextSize]; chip.SaveContext(before);
            byte[] invalid = (byte[])before.Clone();
            System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(invalid.AsSpan(offset), value);
            Assert.False(Sh7095.CanLoadContext(invalid)); Assert.Throws<ArgumentException>(() => chip.LoadContext(invalid));
            byte[] actual = new byte[before.Length]; chip.SaveContext(actual); Assert.Equal(before, actual);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }


    [Theory]
    [InlineData(0x1000u, 0x1003u, 0u, 4, true)]
    [InlineData(0x1000u, 0x1003u, 0u, 2, false)]
    [InlineData(0x1002u, 0x1003u, 0u, 2, true)]
    [InlineData(0x1000u, 0x1003u, 0u, 1, false)]
    [InlineData(0x10a5u, 0x1000u, 0xffu, 1, true)]
    public void UbcAddressComparisonHonorsOperandSizeAndMask(uint address, uint expected, uint mask, int size, bool match)
    {
        var method = typeof(Sh7095).GetMethod("MatchBreakAddress", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        Assert.Equal(match, method.Invoke(null, new object[] { address, expected, mask, size }));
    }

    [Theory]
    [InlineData(0x1234a5u, 0xffffa5a5u, 0u, 1, true)]
    [InlineData(0x1234a5a5u, 0xffffa5a5u, 0u, 2, true)]
    [InlineData(0x12345678u, 0x12345670u, 15u, 4, true)]
    [InlineData(0x12345678u, 0x12345670u, 0u, 4, false)]
    public void UbcDataComparisonHonorsWidthAndMask(uint data, uint expected, uint mask, int size, bool match)
    {
        var method = typeof(Sh7095).GetMethod("MatchBreakData", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        Assert.Equal(match, method.Invoke(null, new object[] { data, expected, mask, size }));
    }

    [Theory]
    [InlineData(0x56, false, true, false, 2, true)] [InlineData(0x56, false, false, false, 2, false)]
    [InlineData(0x6a, false, false, true, 2, true)] [InlineData(0x6a, true, false, true, 2, false)]
    [InlineData(0xa5, true, false, false, 1, true)] [InlineData(0xa5, true, false, false, 4, false)]
    [InlineData(0, false, true, false, 2, false)] [InlineData(0xfc, true, true, true, 4, true)]
    public void UbcCycleComparisonRequiresEveryConfiguredGroup(ushort control, bool peripheral, bool instruction, bool write, int size, bool match)
    {
        var method = typeof(Sh7095).GetMethod("MatchBreakCycle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        Assert.Equal(match, method.Invoke(null, new object[] { control, peripheral, instruction, write, size }));
    }

    [Fact]
    public void UbcDefinedWordAndLongwordAccessesIgnoreProhibitedByteWrites()
    {
        var chip = new Sh7095(new Bus());
        try
        {
            foreach (uint address in new uint[] { 0xffffff40, 0xffffff44, 0xffffff60, 0xffffff64, 0xffffff70, 0xffffff74 })
            {
                chip.Write32(address, 0x12345678); Assert.Equal(0x12345678u, chip.Read32(address));
                Assert.Equal(0x1234, chip.Read16(address)); Assert.Equal(0x5678, chip.Read16(address + 2));
                chip.Write8(address, 0xff); Assert.Equal(0x12345678u, chip.Read32(address));
            }
            foreach (uint address in new uint[] { 0xffffff48, 0xffffff68, 0xffffff78 })
            {
                chip.Write16(address, 0x0056); Assert.Equal(0x56, chip.Read16(address));
                chip.Write8(address + 1, 0xff); Assert.Equal(0x56, chip.Read16(address));
            }
            chip.Reset(true); Assert.Equal(0x12345678u, chip.Read32(0xffffff40));
            chip.Reset(); Assert.Equal(0u, chip.Read32(0xffffff40)); Assert.Equal(0, chip.Read16(0xffffff48));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }


    [Theory]
    [InlineData(0xe2, 0xff)] [InlineData(0x60, 0xff)] [InlineData(0xe3, 0xf0)]
    [InlineData(0x61, 0)] [InlineData(0x69, 0)]
    [InlineData(0x62, 0x7f)] [InlineData(0x63, 0x7f)] [InlineData(0x64, 0x7f)]
    [InlineData(0x65, 0x7f)] [InlineData(0x66, 0x7f)] [InlineData(0x67, 0x7f)]
    [InlineData(0x68, 0x7f)] [InlineData(0xe4, 0x7f)] [InlineData(0xe5, 0x7f)]
    public void InterruptRegistersMaskReservedBitsAndKeepRepeatedEffectiveWritesStable(int offset, int expected)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            uint address = 0xfffffe00u + (uint)offset;
            chip.Write8(address, 0xff); Assert.Equal(expected, chip.Read8(address));
            byte[] before = new byte[Sh7095.ContextSize]; chip.SaveContext(before);
            chip.Write8(address, 0xff);
            byte[] after = new byte[before.Length]; chip.SaveContext(after); Assert.Equal(before, after);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }


    [Theory]
    [InlineData(-1)] [InlineData(1)]
    public void InvalidSaveBufferDoesNotMaterializeOrMutateTheChip(int difference)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write32(0xfffffff8, 0xa55a00ff); chip.Write32(0xfffffff0, 0xa55a0008);
            chip.AdvanceCycles(3);
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var io = (byte[])typeof(Sh7095).GetField("_io", flags)!.GetValue(chip)!;
            byte[] before = (byte[])io.Clone();
            ulong peripheralTicks = (ulong)typeof(Sh7095).GetField("_peripheralTicks", flags)!.GetValue(chip)!;
            int remainder = (int)typeof(Sh7095).GetField("_refreshRemainder", flags)!.GetValue(chip)!;
            byte[] invalid = Enumerable.Repeat((byte)0xa5, Sh7095.ContextSize + difference).ToArray();
            Assert.Throws<ArgumentException>(() => chip.SaveContext(invalid));
            Assert.Equal(before, io);
            Assert.Equal(peripheralTicks, (ulong)typeof(Sh7095).GetField("_peripheralTicks", flags)!.GetValue(chip)!);
            Assert.Equal(remainder, (int)typeof(Sh7095).GetField("_refreshRemainder", flags)!.GetValue(chip)!);
            Assert.All(invalid, value => Assert.Equal(0xa5, value));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    private sealed class ResetVectorBus : ISh2Bus
    {
        public byte Read8(uint address) => 0;
        public ushort Read16(uint address) => 0;
        public uint Read32(uint address) => address switch { 0 => 0x100, 4 => 0x2000, 8 => 0x300, 12 => 0x4000, _ => 0 };
        public void Write8(uint address, byte value) { }
        public void Write16(uint address, ushort value) { }
        public void Write32(uint address, uint value) { }
    }

    private sealed class DmaBus : ISh2Bus
    {
        public int CpuReads, DmaReads, Writes, Width;
        public Action? AfterDmaRead, AfterDmaWrite;
        public List<uint> ReadAddresses = [], WriteAddresses = [];
        public byte Read8(uint address) { CpuReads++; return 0; }
        public ushort Read16(uint address) { CpuReads++; return 0; }
        public uint Read32(uint address) { CpuReads++; return 0; }
        public byte ReadDma8(uint address) { DmaReads++; Width = 1; AfterDmaRead?.Invoke(); return 0x12; }
        public ushort ReadDma16(uint address) { DmaReads++; Width = 2; AfterDmaRead?.Invoke(); return 0x1234; }
        public uint ReadDma32(uint address) { DmaReads++; Width = 4; ReadAddresses.Add(address); AfterDmaRead?.Invoke(); return 0x12345678; }
        public void Write8(uint address, byte value) { Assert.Equal((byte)0x12, value); Writes++; AfterDmaWrite?.Invoke(); }
        public void Write16(uint address, ushort value) { Assert.Equal((ushort)0x1234, value); Writes++; AfterDmaWrite?.Invoke(); }
        public void Write32(uint address, uint value) { Assert.Equal(0x12345678u, value); WriteAddresses.Add(address); Writes++; AfterDmaWrite?.Invoke(); }
    }

    private sealed class Bus : ISh2Bus
    {
        public byte Read8(uint address) => 0; public ushort Read16(uint address) => 0; public uint Read32(uint address) => 0;
        public void Write8(uint address, byte value) { } public void Write16(uint address, ushort value) { } public void Write32(uint address, uint value) { }
    }
    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void NmiEdgesStatusContextAndCpuAcknowledgement(bool native)
    {
        var chip = new Sh7095(new WatchdogExecutionBus());
        try
        {
            chip.Cpu.UseCompiledBlocks = native; chip.Cpu.UseFullX64Blocks = native;
            chip.Cpu.UseMultiInstructionX64Blocks = native;
            chip.Write32(0xffffffb0, 1);
            chip.Write16(0xfffffee0, 0xffff);
            Assert.Equal(0x8101, chip.Read16(0xfffffee0));
            chip.SetNmiInput(false); Assert.False(chip.Cpu.InterruptReady); // Rising selected.
            chip.Write16(0xfffffee0, 0); // Selection change creates no physical edge.
            Assert.False(chip.Cpu.InterruptReady);
            chip.SetNmiInput(true); Assert.False(chip.Cpu.InterruptReady);
            chip.SetNmiInput(false); Assert.True(chip.Cpu.InterruptReady);
            Assert.Equal(0, chip.Read16(0xfffffee0));
            byte[] saved = new byte[Sh7095.ContextSize]; chip.SaveContext(saved);
            chip.Reset(); chip.LoadContext(saved);
            Assert.True(chip.Cpu.InterruptReady); Assert.Equal(0, chip.Read16(0xfffffee0));
            chip.Cpu.StatusRegister = 0xf0;
            chip.Execute(8);
            Assert.False(chip.Cpu.InterruptReady);
            Assert.Equal(0xf0u, chip.Cpu.StatusRegister & 0xf0u);
            Assert.Equal(3u, chip.Read32(0xffffffb0)); // CPU acknowledgement does not clear NMIF.
            chip.SetNmiInput(false); Assert.False(chip.Cpu.InterruptReady);
            chip.Write16(0xfffffee0, 0x0100); chip.SetNmiInput(true);
            Assert.True(chip.Cpu.InterruptReady);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(6216, 2)] [InlineData(6217, 2)] [InlineData(6218, 1)] [InlineData(6218, 8)]
    public void InvalidNmiContextIsRejectedWithoutMutation(int offset, byte value)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            byte[] before = new byte[Sh7095.ContextSize]; chip.SaveContext(before);
            byte[] invalid = (byte[])before.Clone(); invalid[offset] = value;
            Assert.False(Sh7095.CanLoadContext(invalid));
            Assert.Throws<ArgumentException>(() => chip.LoadContext(invalid));
            byte[] after = new byte[before.Length]; chip.SaveContext(after); Assert.Equal(before, after);
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Theory]
    [InlineData(0u, false)] [InlineData(8u, true)] [InlineData(12u, true)]
    public void RefreshCoalescesOnlyWithoutPhysicalRequestsAndRearmsOnFlagClear(uint refreshMode, bool periodic)
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write32(0xffffffec, 0xa55a0000 | refreshMode);
            chip.Write32(0xfffffff8, 0xa55a0003); chip.Write32(0xfffffff0, 0xa55a0008);
            chip.AdvanceCycles(12);
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var next = typeof(Sh7095).GetMethod("NextRefreshEvent", flags)!.CreateDelegate<Func<ulong, ulong>>(chip);
            Assert.Equal(chip.Ticks + (periodic ? 12UL : int.MaxValue), next(ulong.MaxValue));
            chip.AdvanceCycles(101);
            Assert.Equal(1u, chip.Read32(0xfffffff4)); // 113 / 4 modulo 3.
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            Assert.Equal(1, System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(state.AsSpan(global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants.RefreshRemainderOffset)));
            chip.Read32(0xfffffff0); chip.Write32(0xfffffff0, 0xa55a0008);
            Assert.Equal(chip.Ticks + 7, next(ulong.MaxValue));
            chip.AdvanceCycles(7); Assert.Equal(0x88u, chip.Read32(0xfffffff0));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

    [Fact]
    public void CoalescedRefreshKeepsItsCounterAndPhaseAcrossLargeIntervals()
    {
        var chip = new Sh7095(new Bus());
        try
        {
            chip.Write8(0xfffffe16, 3); // External FRT clock removes its periodic checkpoints.
            chip.Write32(0xfffffff8, 0xa55a0003); chip.Write32(0xfffffff0, 0xa55a0008);
            chip.AdvanceCycles(12);
            chip.AdvanceCycles(int.MaxValue); chip.AdvanceCycles(int.MaxValue);
            ulong elapsed = 12UL + 2UL * int.MaxValue;
            Assert.Equal((uint)(elapsed / 4 % 3), chip.Read32(0xfffffff4));
            byte[] state = new byte[Sh7095.ContextSize]; chip.SaveContext(state);
            Assert.Equal((ushort)(elapsed % 4), System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(state.AsSpan(global::RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants.RefreshRemainderOffset)));
        }
        finally { chip.Cpu.ClearCodeCache(); }
    }

}
