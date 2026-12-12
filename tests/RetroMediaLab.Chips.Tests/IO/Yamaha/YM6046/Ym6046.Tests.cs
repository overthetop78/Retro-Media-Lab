using RetroMediaLab.Chips.Common.Diagnostics;
using RetroMediaLab.Chips.IO.Yamaha.YM6046;

namespace RetroMediaLab.Chips.Tests.IO.Yamaha.YM6046;

public sealed class Ym6046Tests
{
    [Fact]
    public void ResetUsesTheSuppliedPinsAndExistingSerialDefaults()
    {
        var chip = new Ym6046();
        chip.Reset(0xa1);
        Assert.Equal(0xa1u, chip.Read(0));
        Assert.Equal(0xffu, chip.Read(7));
        Assert.Equal(0xffu, chip.Read(10));
        Assert.Equal(0xfbu, chip.Read(13));
        Assert.Equal(0u, chip.Read(8));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0x40)]
    [InlineData(0x7f)]
    public void ParallelReadCombinesInputPinsAndOutputLatches(byte control)
    {
        var chip = new Ym6046();
        var port = new Port(); chip.BindPort(0, port);
        chip.Write(1, 0xaa); chip.Write(4, control);
        uint mask = (uint)(control | 0x80);
        Assert.Equal((0xaau & mask) | (Port.Pins & ~mask), chip.Read(1));
        Assert.Equal((0xaau, control), port.Last);
    }

    [Fact]
    public void UnchangedControlDoesNotRepeatThePortWrite()
    {
        var chip = new Ym6046(); var port = new Port(); chip.BindPort(0, port);
        chip.Write(1, 0x20); chip.Write(4, 0x40); chip.Write(4, 0x40);
        chip.Write(4, 0x140);
        Assert.Equal(2, port.Writes);
        chip.Write(9, 0xff);
        Assert.Equal(0xf8u, chip.Read(9));
        chip.Write(8, 0xff);
        Assert.Equal(0u, chip.Read(8));
    }

    [Fact]
    public void ContextAndBorrowedRegistersHaveOneActiveCopy()
    {
        byte[] backing = new byte[Ym6046.ContextSize];
        var first = new Ym6046(backing); var second = new Ym6046();
        first.Write(1, 0x65);
        Assert.Equal(0x65, backing[1]);
        byte[] state = new byte[Ym6046.ContextSize]; first.SaveContext(state);
        second.LoadContext(state);
        second.Write(1, 0x31);
        Assert.Equal(0x65, first.Registers.Span[1]);
        Assert.Equal(0x31, second.Registers.Span[1]);
    }

    [Fact]
    public void InvalidContextDoesNotMutateRegisters()
    {
        var chip = new Ym6046(); chip.Reset(0xa1);
        Assert.Equal(ChipError.InvalidContext, Assert.Throws<ChipException>(() => chip.LoadContext(new byte[1])).Error);
        Assert.Equal(0xa1u, chip.Read(0));
    }

    private sealed class Port : IYm6046Port
    {
        internal const uint Pins = 0x55;
        internal int Writes;
        internal (uint Data, byte Mask) Last;
        public Func<byte> Read => () => (byte)Pins;
        public Action<byte, byte> Write => (data, mask) => { Last = (data, mask); Writes++; };
    }
}
