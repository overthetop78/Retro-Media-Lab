using System.IO;
using RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

namespace RetroMediaLab.Chips.Tests.Controllers.Hitachi.SMPC;

public sealed class SmpcPeripheralTests
{
    [Theory]
    [InlineData(31)]
    [InlineData(32)]
    [InlineData(33)]
    [InlineData(70)]
    [InlineData(64)]
    [InlineData(96)]
    public void ContinuationsUseCorrectOffsetsAndStopAtExactBoundary(int size)
    {
        var bus = new SmpcTestBus();
        bus.Port1.Size = size;
        for (int i = 0; i < size; i++) bus.Port1.Data[i] = (byte)i;
        var chip = bus.Create();
        chip.WriteByte(1, 0);
        chip.WriteByte(3, 0xD8);
        chip.WriteByte(0x1F, (byte)SmpcCommand.Intback);
        for (int block = 0; block < (size + 31) / 32; block++)
        {
            if (block != 0) chip.WriteByte(1, (byte)((block & 1) != 0 ? 0x80 : 0));
            if (block == 0) chip.NotifyVBlankOut();
            chip.Execute(300);
            for (int i = 0; i < Math.Min(32, size - block * 32); i++)
                Assert.Equal((byte)(block * 32 + i), SmpcTestBus.Output(chip, i));
        }
        Assert.Single(bus.Signals, signal => signal == "latched");
    }

    [Fact]
    public void SecondPortFillsRemainingOutputAfterFirst()
    {
        var bus = new SmpcTestBus();
        bus.Port1.Size = 15;
        bus.Port2.Size = 64;
        Array.Fill(bus.Port1.Data, (byte)0xAA);
        for (int i = 0; i < 64; i++) bus.Port2.Data[i] = (byte)i;
        var chip = bus.Create();
        chip.WriteByte(3, 0x58);
        chip.WriteByte(0x1F, (byte)SmpcCommand.Intback);
        chip.NotifyVBlankOut(); chip.Execute(300);
        Assert.Equal(0xAA, SmpcTestBus.Output(chip, 14));
        Assert.Equal(0, SmpcTestBus.Output(chip, 15));
        chip.WriteByte(1, 0x80); chip.NotifyVBlankOut(); chip.Execute(300);
        Assert.Equal(17, SmpcTestBus.Output(chip, 0));
        Assert.Equal(48, SmpcTestBus.Output(chip, 31));
    }
    [Fact]
    public void RemainingAndFirstPacketFlagsFollowActualData()
    {
        var bus = new SmpcTestBus(); bus.Port1.Size = 70;
        var chip = bus.Create(); chip.WriteByte(3, 0x58);
        chip.WriteByte(0x1F, (byte)SmpcCommand.Intback);
        chip.NotifyVBlankOut(); chip.Execute(300);
        Assert.Equal(0xE5, chip.ReadByte(0x61)); Assert.Equal(1, chip.ReadByte(0x63));
        chip.WriteByte(1, 0x80); chip.Execute(300);
        Assert.Equal(0xA5, chip.ReadByte(0x61)); Assert.Equal(1, chip.ReadByte(0x63));
        chip.WriteByte(1, 0); chip.Execute(300);
        Assert.Equal(0x85, chip.ReadByte(0x61)); Assert.Equal(0, chip.ReadByte(0x63));
        Assert.Single(bus.Signals, x => x == "latched");
    }

    [Fact]
    public void ContinueHasPriorityOverBreakOnlyAfterStatus()
    {
        var bus = new SmpcTestBus(); bus.Port1.Size = 70;
        var chip = bus.Create(); chip.WriteByte(1, 1); chip.WriteByte(3, 0x58);
        SmpcTestBus.Issue(chip, SmpcCommand.Intback, 300);
        chip.WriteByte(1, 0xC1); chip.NotifyVBlankOut(); chip.Execute(300);
        Assert.Equal(0xE5, chip.ReadByte(0x61));
        int interrupts = bus.Signals.Count;
        chip.WriteByte(1, 0x81); chip.Execute(300);
        Assert.Equal(interrupts, bus.Signals.Count);
        chip.WriteByte(1, 0x41); chip.Execute(300);
        Assert.Equal(0, chip.ReadByte(0x63));
        Assert.Equal(interrupts, bus.Signals.Count);
    }

    [Fact]
    public void DisabledFirstPortDoesNotInsertAnIdentificationByte()
    {
        var bus = new SmpcTestBus(); bus.Port1.Size = 5; bus.Port2.Size = 1;
        bus.Port1.Data[0] = 0xAA; bus.Port2.Data[0] = 0xBB;
        var chip = bus.Create(); chip.WriteByte(3, 0x78);
        chip.WriteByte(0x1F, (byte)SmpcCommand.Intback); chip.NotifyVBlankOut(); chip.Execute(300);
        Assert.Equal(0xBB, SmpcTestBus.Output(chip, 0));
        Assert.Equal(0, chip.ReadByte(0x63));
    }
    [Fact]
    public void ContinueFromInterruptCallbackSurvivesPublication()
    {
        var bus = new SmpcTestBus(); bus.Port1.Size = 1; bus.Port1.Data[0] = 0xAA;
        var chip = bus.Create(); bool continued = false;
        bus.Interrupt = () => { if (!continued) { continued = true; chip.WriteByte(1,0x81); } };
        chip.WriteByte(1,1); chip.WriteByte(3,0xD8);
        SmpcTestBus.Issue(chip,SmpcCommand.Intback,300);
        chip.NotifyVBlankOut(); chip.Execute(300);
        Assert.Equal(0xAA,SmpcTestBus.Output(chip,0)); Assert.Equal(0,chip.ReadByte(0x63));
    }
    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 1)]
    [InlineData(0, 2)]
    [InlineData(0, 3)]
    [InlineData(1, 0)]
    [InlineData(1, 1)]
    [InlineData(1, 2)]
    [InlineData(1, 3)]
    [InlineData(2, 0)]
    [InlineData(2, 1)]
    [InlineData(2, 2)]
    [InlineData(2, 3)]
    [InlineData(3, 0)]
    [InlineData(3, 1)]
    [InlineData(3, 2)]
    [InlineData(3, 3)]
    public void CollectionHonorsBothPortLimitsAndCompletesOnce(int firstMode, int secondMode)
    {
        var bus = new SmpcTestBus();
        bus.Port1.Size = bus.Port2.Size = 256;
        Array.Fill(bus.Port1.Data, (byte)0xAA);
        Array.Fill(bus.Port2.Data, (byte)0xBB);
        var chip = bus.Create();
        chip.WriteByte(3, (byte)(8 | (firstMode << 4) | (secondMode << 6)));
        chip.WriteByte(0x1F, (byte)SmpcCommand.Intback);
        chip.NotifyVBlankOut(); chip.Execute(300);
        int firstLength = firstMode == 0 ? 15 : firstMode == 1 ? 255 : 0;
        int secondLength = secondMode == 0 ? 15 : secondMode == 1 ? 255 : 0;
        var expectedReads = new List<(int, int)>();
        if (firstLength != 0) expectedReads.Add((0, firstLength));
        if (secondLength != 0) expectedReads.Add((1, secondLength));
        Assert.Equal(expectedReads, bus.Reads);
        Assert.Equal(expectedReads.Count == 0 ? 0 : 1, bus.Signals.Count(s => s == "latched"));
        int total = firstLength + secondLength;
        for (int block = 0; block < (total + 31) / 32; block++)
        {
            if (block != 0)
            {
                chip.WriteByte(1, (byte)((block & 1) != 0 ? 0x80 : 0));
                chip.Execute(300);
            }
            for (int i = 0; i < Math.Min(32, total - block * 32); i++)
                Assert.Equal(block * 32 + i < firstLength ? (byte)0xAA : (byte)0xBB, SmpcTestBus.Output(chip, i));
        }
        Assert.Equal(0, chip.ReadByte(0x63));
        Assert.Equal(expectedReads, bus.Reads);
        Assert.Equal(expectedReads.Count == 0 ? 0 : 1, bus.Signals.Count(s => s == "latched"));
    }
}
