using System.Text.Json;
using RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using IntelDisk = RetroMediaLab.Tests.Emulation.Intel8271.MemoryTrackDisk;

namespace RetroMediaLab.LocalEmulationTests.Emulation;

public sealed class AcornEmuBbcDiskClockTests
{
    [Fact]
    public void ReadInterruptsAndRestoredRotationMatchIndividualClocks()
    {
        using var expectedDisk = new IntelDisk();
        using var actualDisk = new IntelDisk();
        var controller = new Intel8271(2_000_000, 2_000_000);
        IntelDisk? inserted = null;
        var reference = new Intel8271Drive(controller, i => i == 0 ? inserted : null,
            2_000_000, 2_000_000, static output => (output & 0x20) == 0 ? 0 : 1);
        var disks = new Disks(true);
        var expectedEdges = new List<(int Tick, bool Level)>();
        var actualEdges = new List<(int Tick, bool Level)>();
        int tick = 0;
        controller.NmiChanged = level => expectedEdges.Add((tick, level));
        disks.NmiChanged = level => actualEdges.Add((tick, level));

        void Advance(int clocks)
        {
            for (int i = 0; i < clocks; i++)
            {
                tick++;
                reference.Tick();
                disks.Tick();
            }
        }

        void Compare()
        {
            Assert.Equal(controller.Nmi, disks.Nmi);
            Assert.Equal(expectedEdges, actualEdges);
            Assert.Equal(JsonSerializer.SerializeToUtf8Bytes(reference.CaptureState()),
                JsonSerializer.SerializeToUtf8Bytes(disks.CaptureState().IntelDrive));
        }

        void Write(ushort register, byte value)
        {
            reference.SynchronizeClock();
            controller.Write(register, value);
            reference.Synchronize();
            disks.Write(register, value);
        }

        void Command(byte code, params byte[] parameters)
        {
            Write(0, code);
            foreach (byte value in parameters) Write(1, value);
        }

        byte Read(ushort register)
        {
            reference.SynchronizeClock();
            byte expected = controller.Read(register);
            Assert.Equal(expected, disks.Read(register));
            return expected;
        }

        Advance(191);
        inserted = expectedDisk;
        reference.MediaChanged(0);
        disks.Attach(0, actualDisk);
        Advance(65_537);
        Compare();
        Command(0x6c);
        Read(1);
        Command(0x35, 0x0d, 0, 0, 0x10);
        Command(0x3a, 0x17, 0xc1);
        Command(0x52, 0, 1);
        int received = 0;
        for (int remaining = 2_000_000; remaining > 0 && controller.Active; remaining--)
        {
            Advance(1);
            if (!controller.Nmi || (Read(0) & 4) == 0) continue;
            Assert.Equal((byte)received, Read(4));
            if (++received != 17) continue;
            Compare();
            var snapshot = disks.CaptureState();
            var restored = new Intel8271Drive(new Intel8271(2_000_000, 2_000_000),
                i => i == 0 ? actualDisk : null, 2_000_000, 2_000_000);
            var grouping = new List<bool>();
            restored.ClockGroupingChanged += grouping.Add;
            restored.RestoreState(snapshot.IntelDrive!);
            Assert.Equal(new[] { false }, grouping);
            restored.MediaChanged(0);
            Assert.Equal(new[] { false, true }, grouping);

            disks = new Disks(true);
            disks.Attach(0, actualDisk);
            disks.RestoreState(snapshot);
            disks.NmiChanged = level => actualEdges.Add((tick, level));
        }
        Assert.Equal(128, received);
        Assert.NotEmpty(expectedEdges);
        Compare();
        Advance(201);
        controller.Reset();
        reference.Reset();
        disks.Reset();
        Advance(37_001);
        inserted = null;
        reference.MediaChanged(0);
        disks.Attach(0, null);
        Advance(1_003);
        Compare();
    }
}
