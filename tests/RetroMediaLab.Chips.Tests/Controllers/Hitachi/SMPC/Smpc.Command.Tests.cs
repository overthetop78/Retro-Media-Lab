using System.IO;
using RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

namespace RetroMediaLab.Chips.Tests.Controllers.Hitachi.SMPC;

public sealed class SmpcCommandTests
{
    [Theory]
    [InlineData(SmpcCommand.MshOn, 30, "master-on")]
    [InlineData(SmpcCommand.CdOn, 40, "cd-on")]
    [InlineData(SmpcCommand.CdOff, 40, "cd-off")]
    [InlineData(SmpcCommand.SystemReset, 100000, "system-reset")]
    [InlineData(SmpcCommand.NmiRequest, 30, "nmi")]
    public void CommandsPublishBeforeCompletion(SmpcCommand command, int duration, string signal)
    {
        var bus = new SmpcTestBus();
        var chip = bus.Create();
        SmpcTestBus.Issue(chip, command, 23);
        Assert.Equal((byte)command, SmpcTestBus.Output(chip, 31));
        Assert.Empty(bus.Signals);
        chip.Execute(duration - 24);
        Assert.Empty(bus.Signals);
        chip.Execute(1);
        Assert.Contains(signal, bus.Signals);
        Assert.Equal(0, chip.ReadByte(0x63));
    }

    [Fact]
    public void BusyCommandUsesOnePendingLatch()
    {
        var bus = new SmpcTestBus();
        var chip = bus.Create();
        chip.WriteByte(0x1F, (byte)SmpcCommand.SshOn);
        chip.WriteByte(0x1F, (byte)SmpcCommand.SshOff);
        chip.Execute(60);
        Assert.Equal(new[] { "slave-on", "slave-off" }, bus.Signals);
    }

    [Fact]
    public void ResetInInterruptDiscardsPendingWork()
    {
        var bus = new SmpcTestBus();
        var chip = bus.Create();
        bus.Interrupt = chip.Reset;
        chip.WriteByte(1, 1);
        chip.WriteByte(0x1F, (byte)SmpcCommand.Intback);
        chip.WriteByte(0x1F, (byte)SmpcCommand.SshOn);
        chip.Execute(1000);
        Assert.DoesNotContain("slave-on", bus.Signals);
        Assert.Equal(0, chip.ReadByte(0x63));
    }
}
