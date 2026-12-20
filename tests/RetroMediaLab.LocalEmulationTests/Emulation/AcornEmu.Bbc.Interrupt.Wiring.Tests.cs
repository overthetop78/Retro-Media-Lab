using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Scsi.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Scsi.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using ScsiHostAdapterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Scsi.Constants.ScsiHostAdapterConstants;
using System.Reflection;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Services;
using RetroMediaLab.Chips.IO.Motorola.M6800.Chip6850.Services;
using RetroMediaLab.Chips.CPU.Common.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelA;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelB;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelBPlus;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelBPlus128;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Master128;
using Via6522Constants = RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Constants.Via6522Constants;

namespace RetroMediaLab.Tests.Emulation;

public sealed class AcornEmuBbcInterruptWiringTests
{
    [Theory]
    [InlineData(false, 0, false)]
    [InlineData(true, 0, false)]
    [InlineData(true, 65536, false)]
    [InlineData(true, 131072, false)]
    [InlineData(true, 0, true)]
    public void SimultaneousSourcesRetainIrqUntilEveryCauseIsAcknowledged(bool expanded, int plusMemory, bool master)
    {
        IAcornMachine board = master
            ? new BbcMaster128Board(new byte[16384], new byte[16384], memoryBytes: 32768, expandedIo: expanded, winchesterInterface: true)
            : plusMemory == 65536
                ? new BbcMicroModelBPlusBoard(new byte[16384], new byte[16384], memoryBytes: 32768, expandedIo: expanded, winchesterInterface: true)
                : plusMemory == 131072
                    ? new BbcMicroModelBPlus128Board(new byte[16384], new byte[16384], memoryBytes: 32768, expandedIo: expanded, winchesterInterface: true)
                    : expanded
                        ? new BbcMicroModelBBoard(new byte[16384], new byte[16384], memoryBytes: 32768, expandedIo: true, winchesterInterface: true)
                        : new BbcMicroModelABoard(new byte[16384], new byte[16384], memoryBytes: 32768, expandedIo: false, winchesterInterface: true);
        using var owner = (IDisposable)board;
        var bus = (ICpuBus)board;
        var via = Field<Via6522>(board, "_via");
        var acia = Field<Acia6850>(board, "_acia");
        var winchester = Field<Winchester>(board, "_winchester");
        var userVia = expanded ? Field<Via6522>(board, "_userVia") : null;
        Assert.False(bus.Irq);
        via.Write(Via6522Constants.Enable, Via6522Constants.InterruptSummary | Via6522Constants.Ca1Interrupt);
        via.SetCa1(true);
        via.SetCa1(false);
        Assert.True(bus.Irq);
        acia.Write(false, 0x94);
        acia.SetDcd(true);
        acia.ClockReceive(true);
        via.Read(Via6522Constants.PortA);
        Assert.True(bus.Irq);
        if (userVia is not null)
        {
            userVia.Write(Via6522Constants.Enable, Via6522Constants.InterruptSummary | Via6522Constants.Ca1Interrupt);
            userVia.SetCa1(true);
            userVia.SetCa1(false);
        }
        acia.Read(false);
        acia.Read(true);
        Assert.Equal(expanded, bus.Irq);
        userVia?.Read(Via6522Constants.PortA);
        Assert.False(bus.Irq);
        via.SetCa1(true);
        via.SetCa1(false);
        board.Reset(true);
        Assert.False(bus.Irq);
        Assert.False(winchester.Irq);
        var controller = Field<WinchesterController>(winchester, "_controller");
        var host = Field<ScsiHostAdapter>(controller, "host");
        host.Write(ScsiHostAdapterConstants.InterruptEnableRegister, ScsiHostAdapterConstants.InterruptEnableMask);
        host.SetTarget(ScsiBusSignals.Request, 0);
        Assert.True(bus.Irq);
        host.SetTarget(ScsiBusSignals.None, 0);
        Assert.True(bus.Irq);
        host.Write(ScsiHostAdapterConstants.InterruptEnableRegister, 0);
        Assert.False(bus.Irq);
    }

    private static T Field<T>(object owner, string name) =>
        (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(owner)!;
}
