using System.IO;
using RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

namespace RetroMediaLab.Chips.Tests.Controllers.Hitachi.SMPC;

public sealed class SmpcTimingTests
{
    [Theory]
    [InlineData(16667)]
    [InlineData(20000)]
    public void PeripheralCollectionWaitsForVideoEvent(int frameTime)
    {
        var bus = new SmpcTestBus();
        var chip = bus.Create();
        chip.WriteByte(3, 8);
        chip.WriteByte(0x1F, (byte)SmpcCommand.Intback);
        chip.Execute(frameTime);
        Assert.Empty(bus.Signals);
        chip.NotifyVBlankOut(); chip.Execute(300);
        Assert.Contains("intback", bus.Signals);
    }

    [Fact]
    public void ResetButtonDebouncesThreeVideoFrames()
    {
        var bus = new SmpcTestBus();
        var chip = bus.Create();
        SmpcTestBus.Issue(chip, SmpcCommand.ResetEnable, 30);
        chip.ResetButton(); chip.NotifyVBlankIn(); chip.NotifyVBlankIn();
        Assert.DoesNotContain("nmi", bus.Signals);
        chip.NotifyVBlankIn();
        Assert.Single(bus.Signals, s => s == "nmi");
    }
    [Fact]
    public void StatusThenContinuationSurvivesVBlankInBeforeCollection()
    {
        var bus = new SmpcTestBus();
        bus.Port1.Size = 4;
        bus.Port1.Data[0] = 0xF1;
        bus.Port1.Data[1] = 0x02;
        var chip = bus.Create();
        chip.WriteByte(1, 1);
        chip.WriteByte(3, 0xD8);
        SmpcTestBus.Issue(chip, SmpcCommand.Intback, 300);
        chip.WriteByte(1, 0x81);
        chip.NotifyVBlankIn();
        chip.NotifyVBlankOut(); chip.Execute(300);
        Assert.Equal(0xF1, SmpcTestBus.Output(chip, 0));
        Assert.Equal(0x02, SmpcTestBus.Output(chip, 1));
    }
    [Fact]
    public void PortsAreCapturedAtVideoEdgeBeforeNextHostFrameInput()
    {
        var bus = new SmpcTestBus(); bus.Port1.Size = 1; bus.Port1.Data[0] = 0xAA;
        var chip = bus.Create(); chip.WriteByte(3, 0xD8);
        chip.WriteByte(0x1F, (byte)SmpcCommand.Intback);
        chip.NotifyVBlankOut(); bus.Port1.Data[0] = 0xBB; chip.Execute(300);
        Assert.Equal(0xAA, SmpcTestBus.Output(chip,0));
    }
    [Theory]
    [InlineData(16667)]
    [InlineData(20000)]
    public void OptimizedCollectionPrecedesNextVBlankInAfterLearning(int period)
    {
        var bus = new SmpcTestBus(); bus.Port1.Size = 1;
        var chip = bus.Create(); chip.Execute(period); chip.NotifyVBlankIn();
        chip.Execute(period); chip.NotifyVBlankIn();
        chip.WriteByte(3,0xD8); chip.WriteByte(0x1F,(byte)SmpcCommand.Intback);
        chip.NotifyVBlankOut(); chip.Execute(300);
        int count=bus.Signals.Count;
        chip.WriteByte(0x1F,(byte)SmpcCommand.Intback);
        chip.NotifyVBlankOut(); Assert.Equal(count,bus.Signals.Count);
        chip.Execute(period-1601); Assert.Equal(count,bus.Signals.Count);
        chip.Execute(1); chip.Execute(300);
        Assert.Equal(count+2,bus.Signals.Count);
        Assert.Equal(0,chip.ReadByte(0x63));
    }
    [Fact]
    public void DisabledResetStillReportsButtonAndDoesNotMaskNmiRequest()
    {
        var bus=new SmpcTestBus(); var chip=bus.Create(); chip.Reset();
        chip.SetResetButton(true); chip.NotifyVBlankIn(); chip.NotifyVBlankIn(); chip.NotifyVBlankIn();
        Assert.DoesNotContain("nmi",bus.Signals);
        SmpcTestBus.Status(chip); Assert.Equal(0x10,chip.ReadByte(0x61)&0x10);
        SmpcTestBus.Issue(chip,SmpcCommand.NmiRequest,30);
        Assert.Single(bus.Signals,s=>s=="nmi");
    }
}
