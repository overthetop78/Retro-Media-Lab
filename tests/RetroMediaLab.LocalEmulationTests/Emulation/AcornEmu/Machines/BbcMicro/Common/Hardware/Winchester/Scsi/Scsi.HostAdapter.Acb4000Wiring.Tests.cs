using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Interfaces;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Services;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Scsi.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Scsi.Services;

namespace RetroMediaLab.Tests.Emulation.AcornHardware.Winchester.Scsi;

public sealed class ScsiHostAdapterAcb4000WiringTests
{
    [Fact]
    public void AllFourChannelsBorrowTheSamePhysicalAic250()
    {
        var board = new Acb4000(_ => null, 2_000_000);
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        object Field(object owner, string name) => owner.GetType().GetField(name, flags)!.GetValue(owner)!;
        var chip = Assert.IsType<Aic250>(Field(board, "_aic250"));
        var reader = Field(board, "_readChannel");
        var parameterReader = Field(Field(board, "_parameterChannel"), "reader");
        Assert.Same(chip.ReadSynchronizer, Field(reader, "synchronizer"));
        Assert.Same(chip.ReadSynchronizer, Field(parameterReader, "synchronizer"));
        Assert.Same(chip.ReadPipeline, Field(reader, "readPipeline"));
        Assert.Same(chip.ReadPipeline, Field(parameterReader, "readPipeline"));
        var output = Field(board, "_writeWiring");
        Assert.Same(output, Field(Field(board, "_writeChannel"), "output"));
        Assert.Same(output, Field(Field(board, "_formatChannel"), "output"));
        Assert.Same(chip.WriteEncoder, Field(output, "encoder"));
    }

    [Fact]
    public void AcornHostLatchClosesAllFourHandshakeEdgesInBothDirections()
    {
        var host = new ScsiHostAdapter();
        var bus = new Acb4000Bus(2_000_000);
        host.Write(0, 1);
        host.Write(2, 0);
        Drive(bus, host);
        bus.Tick();
        Publish(bus, host);
        Assert.False(host.Select);
        Drive(bus, host);
        foreach (var phase in new[] { Acb4000BusPhase.Command, Acb4000BusPhase.DataOut, Acb4000BusPhase.DataIn,
            Acb4000BusPhase.Status, Acb4000BusPhase.MessageIn })
        {
            Assert.True(bus.TryBeginTransfer(phase, 0xa5));
            bus.Tick();
            Publish(bus, host);
            Assert.True((host.Read(1) & 0x20) != 0);
            if (bus.InputOutput) Assert.Equal(0xa5, host.Read(0));
            else host.Write(0, 0x3c);
            Assert.True(host.Acknowledge);
            Drive(bus, host);
            Assert.False(bus.Request);
            Assert.False(bus.TransferCompleted);
            Publish(bus, host);
            Assert.False(host.Acknowledge);
            Drive(bus, host);
            Assert.True(bus.TryTakeTransferredByte(out var data));
            Assert.Equal(bus.InputOutput ? (byte)0xa5 : (byte)0x3c, data);
        }
        Assert.True(bus.TryReleaseBus());
        Publish(bus, host);
        Assert.Equal(0, host.Read(1));
    }

    private static void Publish(Acb4000Bus bus, ScsiHostAdapter host)
    {
        var signals = ScsiBusSignals.None;
        if (bus.Busy) signals |= ScsiBusSignals.Busy;
        if (bus.Request) signals |= ScsiBusSignals.Request;
        if (bus.InputOutput) signals |= ScsiBusSignals.InputOutput;
        if (bus.ControlData) signals |= ScsiBusSignals.ControlData;
        if (bus.Message) signals |= ScsiBusSignals.Message;
        host.SetTarget(signals, bus.OutputData);
    }

    private static void Drive(Acb4000Bus bus, ScsiHostAdapter host) =>
        bus.SetInitiator(host.OutputData, host.Select, host.Acknowledge, host.ResetAsserted);

}
