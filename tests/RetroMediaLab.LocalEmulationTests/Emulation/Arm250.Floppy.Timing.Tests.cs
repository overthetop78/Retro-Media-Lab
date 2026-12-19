using RetroMediaLab.Chips.CPU.ARM.ARM250.Modules.VLSI.IOC.VL86C410.Services;
using RetroMediaLab.Chips.CPU.ARM.ARM250.Modules.VLSI.IOC.Common.Services;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3010.Board.Hardware.Arm250.Services;

namespace RetroMediaLab.Tests.Emulation;

public sealed class Arm250FloppyTimingTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(12345)]
    public void DeferredEventTimesSurviveContextRestoration(int ticks)
    {
        var drive = new Arm250FloppyDrive(_ => null, new Vl86C410());
        var controller = new Upc82C711(drive.Status, drive.Step, driveTypeHigh: true, alternatePrecompensation: false);
        drive.Connect(controller);
        drive.Advance(ticks);
        byte[] expected = drive.SaveContext();
        drive.Advance(71);
        drive.LoadContext(expected);
        Assert.Equal(expected, drive.SaveContext());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(12345)]
    public void WriteCaptureRetainsCrystalPhaseAndDuration(int ticks)
    {
        using var disk = new Intel8271.MemoryTrackDisk();
        var drive = new Arm250FloppyDrive(unit => unit == 0 ? disk : null, new Vl86C410());
        var controller = new Upc82C711(drive.Status, drive.Step, driveTypeHigh: true, alternatePrecompensation: false);
        drive.Connect(controller);
        try
        {
            controller.Write(0x3f2, 0x1c);
            Assert.True(drive.Motor(0));
            drive.Advance(ticks);
            drive.PrepareEvent();
            ulong clock = controller.Floppy.WriteSignalHalfClocks;
            ulong crystalHalfTicks = controller.CrystalTicks * 2;
            ulong Nanoseconds(ulong halfTicks) => halfTicks / 6 * 125 + halfTicks % 6 * 125 / 6;
            ulong start = Nanoseconds(crystalHalfTicks + 8ul * (uint)controller.FloppyClockDivider);
            ulong end = Nanoseconds(crystalHalfTicks + 16ul * (uint)controller.FloppyClockDivider);
            uint phase = (uint)((ulong)ticks * 1_000_000_000 / 24_000_000
                + start - Nanoseconds(crystalHalfTicks));

            controller.Floppy.WriteEnableChanged!(clock + 8, true);
            controller.Floppy.WriteEnableChanged!(clock + 16, false);

            Assert.Equal(1, disk.WindowWrites);
            Assert.Equal(phase, disk.LastWriteStart);
            Assert.Equal((uint)(end - start), disk.LastWriteDuration);
        }
        finally
        {
            drive.BeforeReset();
            controller.Reset();
        }
    }
}
