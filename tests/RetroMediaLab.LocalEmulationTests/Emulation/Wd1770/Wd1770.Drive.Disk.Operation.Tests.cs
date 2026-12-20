using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Contracts;
using Controller = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services.Wd1770Drive;
using Disk = RetroMediaLab.Tests.Emulation.Wd1770.MemoryTrackDisk;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using ModelAMachine = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelA.BbcMicroModelABoard;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Factories;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;
using RetroMediaLab.Emulation.Acorn.Common.Machines.Common.Contracts;
using RetroMediaLab.Emulation.Acorn.Common.Machines.Common.Enums;

namespace RetroMediaLab.Tests.Emulation;

/// <summary>Protocole WD1770 exercé avec une image empruntée entièrement en mémoire.</summary>
public sealed class AcornEmuWd1770Tests
{
    [Theory]
    [InlineData(1_000_000, false)]
    [InlineData(2_000_000, false)]
    [InlineData(3_000_001, false)]
    [InlineData(16_000_000, false)]
    [InlineData(1_000_000, true)]
    [InlineData(3_000_001, true)]
    [InlineData(16_000_000, true)]
    public void ClockRateIsPreservedAtRestAndDuringAnActiveCommand(int ownerClock, bool wd1772)
    {
        var model = wd1772 ? RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Contracts.Wd177xModel.Wd1772
            : RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Contracts.Wd177xModel.Wd1770;
        var controller = new Controller(_ => null, ticksPerSecond: ownerClock, model: model);
        const int periods = 10_001;
        for (var period = 0; period < periods; ++period) controller.Tick();
        var frequency = controller.Chip.ClockFrequency;
        Assert.Equal((ulong)((long)periods * frequency / ownerClock), controller.Chip.ClockCount);
        controller.Write(0, 0x88);
        Assert.True(controller.Active);
        for (var period = 0; period < periods; ++period) controller.Tick();
        Assert.Equal((ulong)((long)periods * 2 * frequency / ownerClock), controller.Chip.ClockCount);
        Assert.True(controller.Active);
    }

    [Theory]
    [InlineData(1_000_000)]
    [InlineData(3_000_001)]
    [InlineData(8_000_000)]
    [InlineData(16_000_000)]
    public void ReaderKeepsItsSiliconClockWhenTheOwnerClockIsDifferent(int ownerClock)
    {
        using var disk = new Disk(0x55);
        var controller = new Controller(_ => disk, ticksPerSecond: ownerClock);
        controller.Write(2, 0);
        controller.Write(0, 0x88);
        var bytes = new List<byte>();
        var ticks = 0;
        for (; ticks < ownerClock / 2 && controller.Active; ticks++)
        {
            controller.Tick();
            if (controller.Drq) bytes.Add(controller.Read(3));
        }
        Assert.False(controller.Active);
        Assert.Equal(0, controller.Read(0) & 0x7c);
        Assert.Equal(disk.Bytes(0, 0, 0), bytes);
        Assert.Equal((ulong)((long)ticks * 8_000_000 / ownerClock) * 2, controller.Chip.HalfClocks);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EventAdvanceMatchesIndividualTicksAcrossTransfersLostDataAndIndex(bool wd1772)
    {
        using var diskA = new Disk(25);
        using var diskB = new Disk(25);
        var model = wd1772 ? RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Contracts.Wd177xModel.Wd1772
            : RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Contracts.Wd177xModel.Wd1770;
        var cycle = new Controller(_ => diskA, model: model);
        var events = new Controller(_ => diskB, model: model);
        foreach (byte command in new byte[] { 0x5a, 0x88, 0xa8, 0xd4, 0x08 })
        {
            cycle.Write(2, 0);
            events.Write(2, 0);
            cycle.Write(0, command);
            events.Write(0, command);
            foreach (var ticks in new[] { 0, 1, 63, 64, 95, 1000, 50000, 800003 })
            {
                for (var tick = 0; tick < ticks; tick++) cycle.Tick();
                events.Advance(ticks);
                Assert.Equal(cycle.Irq, events.Irq);
                Assert.Equal(cycle.Drq, events.Drq);
                Assert.Equal(cycle.Active, events.Active);
                Assert.Equal(cycle.Motor, events.Motor);
                Assert.Equal(cycle.Read(0), events.Read(0));
                Assert.Equal(cycle.Read(1), events.Read(1));
                Assert.Equal(cycle.Read(2), events.Read(2));
                Assert.Equal(cycle.Read(3), events.Read(3));
                Assert.Equal(cycle.SeekSteps(0), events.SeekSteps(0));
                Assert.Equal(cycle.ReadBytes(0), events.ReadBytes(0));
                Assert.Equal(cycle.WrittenBytes(0), events.WrittenBytes(0));
            }
        }
    }

    [Theory]
    [InlineData(false, 0, 6)]
    [InlineData(false, 1, 12)]
    [InlineData(false, 2, 20)]
    [InlineData(false, 3, 30)]
    [InlineData(true, 0, 6)]
    [InlineData(true, 1, 12)]
    [InlineData(true, 2, 2)]
    [InlineData(true, 3, 3)]
    public void SteppingCadenceBelongsToTheControllerSilicon(bool wd1772, int rate, int milliseconds)
    {
        var model = wd1772 ? RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Contracts.Wd177xModel.Wd1772
            : RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Contracts.Wd177xModel.Wd1770;
        var controller = new Controller(_ => null, model: model);
        controller.Write(3, 2);
        controller.Write(0, (byte)(0x18 | rate));
        for (var tick = 0; tick < 100 && controller.SeekSteps(0) == 0; tick++) controller.Tick();
        Assert.Equal(1, controller.SeekSteps(0));
        var interval = 0;
        while (controller.SeekSteps(0) == 1 && interval <= milliseconds * 2000)
        {
            controller.Tick();
            interval++;
        }
        Assert.Equal(milliseconds * 2000, interval);
        Assert.Equal(2, controller.SeekSteps(0));
        Assert.Equal(2, controller.Read(1));
        controller.Advance(milliseconds * 2000);
        Assert.False(controller.Active);
    }

    [Fact]
    public void FourDriveBoardKeepsIndependentHeadPositionsAndMedia()
    {
        using var first = new Disk(10);
        using var second = new Disk(20);
        using var third = new Disk(30);
        using var fourth = new Disk(40);
        Disk[] disks = [first, second, third, fourth];
        var controller = new Controller(index => disks[index],
            model: RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Contracts.Wd177xModel.Wd1772, driveCount: 4)
        { MechanicalSpeedPercent = 0 };
        for (var drive = 0; drive < disks.Length; drive++)
        {
            controller.Drive = drive;
            controller.Write(1, 0);
            Seek(controller, (byte)(drive % 3));
            controller.Write(2, 0);
            controller.Write(0, 0x88);
            Assert.Equal(disks[drive].Bytes(drive % 3, 0, 0), Transfer(controller).Data);
        }
        for (var drive = 0; drive < disks.Length; drive++) Assert.Equal(drive % 3, controller.SeekSteps(drive));
        controller.Reset();
        Assert.All(disks, disk => Assert.False(disk.Disposed));
    }

    [Fact]
    public void DfsCanProbeTrackRegisterBeforeReleasingControllerReset()
    {
        var machine = new ModelAMachine(new byte[16384], new byte[16384], diskInterface: true, wd1770: true);
        machine.Write(0xfe85, 0x5a);
        Assert.Equal(0x5a, machine.Read(0xfe85));
        machine.Write(0xfe86, 3);
        Assert.Equal(3, machine.Read(0xfe86));
        machine.Write(0xfe84, 0x88);
        for (var tick = 0; tick < 100; tick++) machine.Tick();
        Assert.False(machine.FloppyMotor(0));
        Assert.False(machine.FloppyReading(0));
        Assert.False(machine.Nmi);
    }

    [Fact]
    public void AcornControlLatchAndRegistersReachTheSelectedSideAndNmi()
    {
        using var disk = new Disk(80);
        var machine = new ModelAMachine(new byte[16384], new byte[16384], diskInterface: true, wd1770: true);
        try
        {
            machine.AttachFloppy(1, disk); machine.ConfigureFloppySpeed(1, 0);
            machine.Write(0xfe80, 0x26); // Reset désactivé, lecteur 1, face 1, double densité.
            machine.Write(0xfe86, 0); machine.Write(0xfe84, 0x88);
            for (var tick = 0; tick < 100_000 && !machine.Nmi; tick++) machine.Tick();
            Assert.True(machine.Nmi); Assert.True(machine.FloppyActive(1)); Assert.False(machine.FloppyActive(0));
            Assert.Equal(disk.Bytes(0, 1, 0)[0], machine.Read(0xfe87)); Assert.False(machine.Nmi);
            machine.Write(0xfe80, 0); Assert.False(machine.Nmi); Assert.False(machine.FloppyActive(1)); Assert.False(disk.Disposed);
        }
        finally { machine.AttachFloppy(1, null); }
    }

    [Fact]
    public void ControllerChoiceBelongsToExtensionsAndFiltersDoubleDensityDriveModels()
    {
        var factory = new AcornEmuMachineFactory();
        var configuration = new MachineConfiguration(MachineModel.BbcMicroModelA, core: Emulator.AcornEmu);
        var storage = factory.DescribeStorage(configuration);
        configuration = factory.ApplyStorage(configuration, storage with { ConfiguredSlots = [EmulationMediaSlot.Floppy0, EmulationMediaSlot.Floppy1] });
        storage = factory.DescribeStorage(configuration);
        var settings = storage.DeviceSettings!.Select(device => device with
        {
            Floppy = device.Floppy! with { Model = StorageConstants.Double80Dd }
        }).ToArray();
        Assert.Throws<ArgumentException>(() => factory.ApplyStorage(configuration, storage with { DeviceSettings = settings }));
        var intelExtensions = factory.DescribeStorage(configuration).AvailableDevices.SelectMany(device => device.AcceptedExtensions).ToArray();
        Assert.DoesNotContain(".adl", intelExtensions);
        configuration = configuration with { Options = new Dictionary<string, string>(configuration.Options)
        {
            [StorageConstants.ControllerOption] = StorageConstants.AcornWd1770
        } };
        factory.ValidateOptions(configuration);
        configuration = factory.ApplyStorage(configuration, factory.DescribeStorage(configuration) with { DeviceSettings = settings });
        Assert.All(factory.DescribeStorage(configuration).DeviceSettings!, device => Assert.Equal(StorageConstants.Double80Dd, device.Floppy!.Model));
        Assert.Contains(".adl", factory.DescribeStorage(configuration).AvailableDevices.SelectMany(device => device.AcceptedExtensions));
        Assert.True(factory.RequiresOptionRestart(configuration, StorageConstants.ControllerOption));
        var field = Assert.Single(factory.DescribeSettings(configuration).SelectMany(block => block.Fields), field => field.Id == StorageConstants.ControllerOption);
        Assert.Equal(EmulationMachineTab.Extensions, field.Tab);
        Assert.True(field.UseRadioButtons);
        Assert.Equal(StorageConstants.AcornWd1770, field.Value);
        Assert.All(factory.DescribeStorage(configuration).AvailableDevices.Where(device => device.MediaType == EmulationMediaType.Floppy),
            device => Assert.DoesNotContain(device.ConfigurationFields!, field => field.Id == StorageConstants.ControllerOption));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(1, 1)]
    public void ReadsAndWritesTheSelectedPhysicalSide(int drive, int side)
    {
        using var first = new Disk(1); using var second = new Disk(70);
        var controller = new Controller(index => index == 0 ? first : second) { Drive = drive, Side = side, MechanicalSpeedPercent = 0 };
        var disk = drive == 0 ? first : second;
        Seek(controller, 2); controller.Write(2, 3); controller.Write(0, 0x88);
        var read = Transfer(controller); Assert.Equal(0, read.Status & 0x7c); Assert.Equal(disk.Bytes(2, side, 3), read.Data);
        var replacement = Enumerable.Range(0, 256).Select(index => (byte)(index ^ 0xa5)).ToArray();
        controller.Write(0, 0xa8); Assert.Equal(0, Transfer(controller, replacement).Status & 0x7c);
        Assert.Equal(replacement, disk.Bytes(2, side, 3)); Assert.NotEqual(replacement, disk.Bytes(2, 1 - side, 3));
        Assert.True(disk.HasChanges);
        controller.Write(0, 0x88);
        var reread = Transfer(controller);
        Assert.Equal(0, reread.Status & 0x7c);
        Assert.Equal(replacement, reread.Data);
    }

    [Fact]
    public void MultiSectorReadStopsAtTheMissingNextIdAndForcedInterruptCanCancelIt()
    {
        using var disk = new Disk(); var controller = new Controller(_ => disk) { MechanicalSpeedPercent = 0 };
        controller.Write(2, 14); controller.Write(0, 0x98);
        var read = Transfer(controller); Assert.Equal(16, read.Status & 16); Assert.Equal(disk.Bytes(0, 0, 14).Concat(disk.Bytes(0, 0, 15)), read.Data);
        controller.Write(2, 0); controller.Write(0, 0x98);
        for (var tick = 0; tick < 400_000 && !controller.Drq && controller.Active; tick++) controller.Tick();
        Assert.True(controller.Drq);
        Assert.True(controller.Nmi); controller.Write(0, 0xd0);
        Assert.False(controller.Nmi); Assert.False(controller.Active);
        controller.Write(0, 0xd8); Assert.True(controller.Irq); controller.Read(0); Assert.True(controller.Irq);
        controller.Write(0, 0xd0); Assert.False(controller.Irq);
    }

    [Fact]
    public void ReadAddressAndTrackContainThePhysicalIdsAndDataAndTrackCanBeRewritten()
    {
        using var disk = new Disk(); var controller = new Controller(_ => disk) { MechanicalSpeedPercent = 0, Side = 1 };
        Seek(controller, 1); controller.Write(0, 0xc8);
        var address = Transfer(controller).Data;
        Assert.Equal(6, address.Length);
        Assert.Equal(new byte[] { 1, 1 }, address.Take(2));
        Assert.InRange(address[2], (byte)0, (byte)15);
        Assert.Equal(1, address[3]);
        controller.Write(0, 0xe8);
        var track = Transfer(controller);
        Assert.InRange(track.Data.Length, 6240, 6250); // La synchronisation sur AM peut modifier l'alignement des gaps (WD 1-13).
        Assert.Equal(0, track.Status & 0x7c);
        var mark = Find(track.Data, [0xa1, 0xa1, 0xa1, 0xfb]);
        Assert.True(mark >= 0);
        Assert.Equal(disk.Bytes(1, 1, 0), track.Data.AsSpan(mark + 4, 256).ToArray());
        var format = new List<byte>();
        format.AddRange(Enumerable.Repeat((byte)0x4e, 80));
        for (byte sector = 0; sector < 16; sector++)
        {
            format.AddRange(new byte[12]);
            format.AddRange(new byte[] { 0xf5, 0xf5, 0xf5, 0xfe, 1, 1, sector, 1, 0xf7 });
            format.AddRange(Enumerable.Repeat((byte)0x4e, 22));
            format.AddRange(new byte[12]);
            format.AddRange(new byte[] { 0xf5, 0xf5, 0xf5, 0xfb });
            format.AddRange(Enumerable.Repeat((byte)0x99, 256));
            format.Add(0xf7);
            format.AddRange(Enumerable.Repeat((byte)0x4e, 24));
        }
        var offset = 0;
        controller.Write(0, 0xf8);
        for (var tick = 0; tick < 800_000 && controller.Active; tick++)
        {
            if (controller.Drq) controller.Write(3, offset < format.Count ? format[offset++] : (byte)0x4e);
            controller.Tick();
        }
        Assert.False(controller.Active);
        Assert.Equal(format.Count, offset);
        Assert.Equal(0, controller.Read(0) & 0x7c);
        for (byte sector = 0; sector < 16; sector++)
        {
            controller.Write(2, sector);
            controller.Write(0, 0x88);
            var read = Transfer(controller);
            Assert.Equal(0, read.Status & 0x7c);
            Assert.Equal(Enumerable.Repeat((byte)0x99, 256), read.Data);
            Assert.NotEqual((byte)0x99, disk.Bytes(1, 0, sector)[0]);
        }
    }

    [Fact]
    public void ProtectionDensityCrcMissingMediaAndUnservicedBytesAreReported()
    {
        using var disk = new Disk { IsReadOnly = true };
        var controller = new Controller(_ => disk) { MechanicalSpeedPercent = 0 };
        controller.Write(0, 0xa8); Assert.Equal(64, Transfer(controller).Status & 64); Assert.False(disk.HasChanges);
        controller.DoubleDensity = false; controller.Write(0, 0x88); Assert.Equal(16, Transfer(controller).Status & 16);
        controller.DoubleDensity = true; disk.Bad = true; controller.MediaChanged(0); controller.Write(2, 0); controller.Write(0, 0x88);
        var crc = Transfer(controller); Assert.Equal(8, crc.Status & 8); Assert.Equal(256, crc.Data.Length);
        disk.Bad = false; controller.MediaChanged(0); controller.Write(0, 0x88);
        for (var tick = 0; tick < 400_000 && controller.Active; tick++) controller.Tick();
        Assert.False(controller.Active); Assert.Equal(4, controller.Read(0) & 4);
        var absent = new Controller(_ => null);
        absent.Write(0, 0x88);
        absent.Advance(400_000);
        Assert.True(absent.Active);
        Assert.False(absent.Drq);
        Assert.False(absent.Irq);
        absent.Write(0, 0xd0);
        Assert.False(absent.Active);
    }

    [Fact]
    public void StepRegisterUpdatesAndResetRespectTheMechanicalPositionAndBorrowedImage()
    {
        using var disk = new Disk(); var controller = new Controller(_ => disk) { MechanicalSpeedPercent = 0 };
        controller.Write(0, 0x48); Transfer(controller); Assert.Equal(0, controller.Read(1));
        controller.Write(0, 0x58); Transfer(controller); Assert.Equal(1, controller.Read(1));
        controller.Write(0, 0x08); Transfer(controller); Assert.Equal(0, controller.Read(1)); Assert.Equal(4, controller.Read(0) & 4);
        controller.Reset(); Assert.False(controller.Nmi); Assert.False(controller.Motor); Assert.False(disk.Disposed);
    }

    [Fact]
    public void RealSpeedWaitsForMotorSpinupBeforeRequestingBytes()
    {
        using var disk = new Disk(); var controller = new Controller(_ => disk);
        controller.Write(2, 0); controller.Write(0, 0x80);
        for (var tick = 0; tick < 400_000; tick++) controller.Tick();
        Assert.True(controller.Active); Assert.False(controller.Drq);
        Assert.Equal(256, Transfer(controller).Data.Length);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RepeatedReadsAndPhysicalChangesUseTheCorrectMediaData(bool wd1772)
    {
        using var first = new Disk(10);
        using var replacement = new Disk(40);
        Disk mounted = first;
        var model = wd1772 ? RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Contracts.Wd177xModel.Wd1772
            : RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Contracts.Wd177xModel.Wd1770;
        var controller = new Controller(_ => mounted, model: model);
        byte[] ReadSector()
        {
            controller.Write(2, 0);
            controller.Write(0, 0x88);
            var result = Transfer(controller);
            Assert.Equal(0, result.Status & 0x7c);
            return result.Data;
        }
        try
        {
            Assert.Equal(first.Bytes(0, 0, 0), ReadSector());
            Assert.Equal(first.Bytes(0, 0, 0), ReadSector());
            controller.Side = 1;
            Assert.Equal(first.Bytes(0, 1, 0), ReadSector());
            Seek(controller, 1);
            Assert.Equal(first.Bytes(1, 1, 0), ReadSector());
            mounted = replacement;
            controller.MediaChanged(0);
            Assert.Equal(replacement.Bytes(1, 1, 0), ReadSector());
            var written = Enumerable.Repeat((byte)0x5a, 256).ToArray();
            controller.Write(2, 0);
            controller.Write(0, 0xa8);
            Assert.Equal(0, Transfer(controller, written).Status & 0x7c);
            Assert.Equal(written, ReadSector());
            Assert.False(first.Disposed);
            Assert.False(replacement.Disposed);
        }
        finally
        {
            controller.Reset();
        }
    }

    private static void Seek(Controller controller, byte track) { controller.Write(3, track); controller.Write(0, 0x18); Transfer(controller); }
    private static (byte Status, byte[] Data) Transfer(Controller controller, byte[]? write = null)
    {
        var bytes = new List<byte>(); var offset = 0;
        for (var tick = 0; tick < 4_000_000; tick++)
        {
            controller.Tick();
            if (controller.Drq)
            {
                Assert.True(controller.Nmi);
                if (write is null) bytes.Add(controller.Read(3)); else { Assert.True(offset < write.Length); controller.Write(3, write[offset++]); }
                Assert.False(controller.Drq);
            }
            if (!controller.Active)
            {
                Assert.True(controller.Irq); var status = controller.Read(0); Assert.False(controller.Irq);
                if (write is not null) Assert.Equal(write.Length, offset);
                return (status, bytes.ToArray());
            }
        }
        Assert.Fail("WD1770 command timed out."); return default;
    }
    private static int Find(byte[] bytes, byte[] pattern)
    {
        for (var index = 0; index <= bytes.Length - pattern.Length; index++) if (bytes.AsSpan(index, pattern.Length).SequenceEqual(pattern)) return index;
        return -1;
    }


    [Fact]
    public void PhysicalRevolutionsAlternateAtTheirRecordedPeriodsWithoutReloading()
    {
        using var disk = new Disk();
        disk.SetPhysicalTrack(0, 0, new([new(198_000_000, [1_000u, 197_999_000u]), new(202_000_000, [2_000u, 201_998_000u])]));
        var drive = new Controller(_ => disk, ticksPerSecond: 8_000_000) { MotorOverride = true };
        try
        {
            drive.Tick();
            var first = drive.CaptureState();
            Assert.Equal(198_000_000u, first.RevolutionPeriods![0]);
            Assert.Equal(new uint[] { 1_000, 198_000_000 }, first.Pulses);
            drive.Advance((int)((198_000_000 - first.Rotation[0]) / 125));
            var second = drive.CaptureState();
            Assert.Equal(1ul, second.RevolutionNumbers![0]);
            Assert.Equal(0u, second.Rotation[0]);
            Assert.Equal(202_000_000u, second.RevolutionPeriods![0]);
            Assert.Equal(new uint[] { 2_000, 202_000_000 }, second.Pulses);
            Assert.True(second.CarryPulse);
            drive.Tick();
            Assert.True(drive.CaptureState().ReadDataPin);
            var saved = drive.CaptureState();
            drive.Advance(10_000);
            var continued = System.Text.Json.JsonSerializer.Serialize(drive.CaptureState());
            drive.RestoreState(saved);
            drive.Advance(10_000);
            Assert.Equal(continued, System.Text.Json.JsonSerializer.Serialize(drive.CaptureState()));
            var now = drive.CaptureState();
            drive.Advance((int)((202_000_000 - now.Rotation[0]) / 125));
            Assert.Equal(2ul, drive.CaptureState().RevolutionNumbers![0]);
            Assert.Equal(198_000_000u, drive.CaptureState().RevolutionPeriods![0]);
            Assert.Equal(1, disk.ReadTrackCalls);
        }
        finally { drive.Reset(); }
    }

    [Fact]
    public void SideAndDriveChangesPreserveAnglesAndIndependentRotation()
    {
        using var first = new Disk();
        using var second = new Disk();
        first.SetPhysicalTrack(0, 0, new([new(198_000_000, [1000u])]));
        first.SetPhysicalTrack(0, 1, new([new(202_000_000, [2000u])]));
        second.SetPhysicalTrack(0, 0, new([new(200_000_000, [3000u])]));
        var drive = new Controller(number => number == 0 ? first : second, ticksPerSecond: 8_000_000) { MotorOverride = true };
        try
        {
            drive.Advance(100_000);
            var before = drive.CaptureState();
            drive.Side = 1;
            drive.Synchronize();
            drive.Tick();
            var after = drive.CaptureState();
            Assert.Equal((uint)((ulong)before.Rotation[0] * 202_000_000 / 198_000_000) + 125, after.Rotation[0]);
            uint position = after.Rotation[0];
            int calls = first.ReadTrackCalls;
            drive.MediaChanged(1);
            drive.Tick();
            Assert.Equal(calls, first.ReadTrackCalls);
            drive.Side = 0;
            drive.Drive = 1;
            drive.Tick();
            Assert.Equal(125u, drive.CaptureState().Rotation[1]);
            drive.Advance(100);
            Assert.Equal(position + 125, drive.CaptureState().Rotation[0]);
            drive.Drive = 0;
            drive.Side = 1;
            drive.Tick();
            Assert.Equal(position + 250, drive.CaptureState().Rotation[0]);
        }
        finally { drive.Reset(); }
    }

    [Fact]
    public void DrqAndIrqDoNotReloadAnUnchangedTrack()
    {
        using var disk = new Disk(71);
        var drive = new Controller(_ => disk);
        try
        {
            drive.Write(2, 0); drive.Write(0, 0x88);
            Assert.Equal(256, Transfer(drive).Data.Length);
            int calls = disk.ReadTrackCalls;
            drive.Write(2, 0); drive.Write(0, 0x88);
            Assert.Equal(256, Transfer(drive).Data.Length);
            Assert.Equal(calls, disk.ReadTrackCalls);
        }
        finally { drive.Reset(); }
    }

    [Fact]
    public void LegacyRotationStateKeepsItsPositionAndCanBeCapturedBeforeTheNextIndex()
    {
        using var disk = new Disk();
        disk.SetPhysicalTrack(0, 0, new([new(198_000_000, [1000u]), new(202_000_000, [2000u])]));
        var drive = new Controller(_ => disk, ticksPerSecond: 8_000_000) { MotorOverride = true };
        try
        {
            drive.Advance(1000);
            var legacy = drive.CaptureState() with
            {
                RevolutionNumbers = null,
                RevolutionPeriods = null,
                CachedDrive = -1,
                CachedRevolutionPeriods = null,
                CachedRevolutionPulses = null,
                WritePeriod = 0
            };
            drive.RestoreState(legacy);
            var captured = drive.CaptureState();
            Assert.Equal(legacy.Rotation, captured.Rotation);
            Assert.Equal(200_000_000u, captured.RevolutionPeriods![0]);
            drive.RestoreState(captured);
            Assert.Equal(System.Text.Json.JsonSerializer.Serialize(captured), System.Text.Json.JsonSerializer.Serialize(drive.CaptureState()));
            drive.Advance((int)((200_000_000 - captured.Rotation[0]) / 125));
            Assert.Equal(202_000_000u, drive.CaptureState().RevolutionPeriods![0]);
        }
        finally { drive.Reset(); }
    }

    [Fact]
    public void ArchimedesMediaReplacementClosesTheOldWriteWindowAndLeavesTheNewDiskUntouched()
    {
        using var oldDisk = new Disk(0x31);
        using var newDisk = new Disk(0x72);
        var board = new RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Services.ArchimedesMachine(new byte[256], 4 << 20);
        try
        {
            board.AttachFloppy(0, oldDisk);
            var drive = (Controller)typeof(RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Board.Services.ArchimedesBoard)
                .GetField("_floppy", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(board)!;
            Assert.True(board.TryWriteWord(0x03250018, 8, false, false));
            Assert.True(board.TryWriteWord(0x03250040, 0xde, false, false));
            var newPulses = newDisk.ReadTrack(0, 0, "iso.mfm", 2000, 200_000_000).Revolutions[0].FluxIntervalsNanoseconds.ToArray();
            drive.Write(2, 0);
            drive.Write(0, 0xa8);
            for (int tick = 0; tick < 4_000_000 && drive.Chip.DataBytesWritten < 16; tick++)
            {
                drive.Tick();
                if (drive.Drq) drive.Write(3, 0xa5);
            }
            Assert.True(drive.Active);
            Assert.True(drive.Chip.WriteGate);
            Assert.Equal(16, drive.Chip.DataBytesWritten);
            Assert.False(oldDisk.HasChanges);

            board.AttachFloppy(0, newDisk);

            Assert.False(drive.Active);
            Assert.False(drive.Chip.WriteGate);
            Assert.Null(drive.CaptureState().WritingImageDrive);
            Assert.True(oldDisk.HasChanges);
            drive.Advance(100_000);
            Assert.False(newDisk.HasChanges);
            Assert.Equal(newPulses, newDisk.ReadTrack(0, 0, "iso.mfm", 2000, 200_000_000).Revolutions[0].FluxIntervalsNanoseconds);
            Assert.All(newDisk.Bytes(0, 0, 0), value => Assert.Equal(0x72, value));
        }
        finally
        {
            try { board.AttachFloppy(0, null); }
            finally { board.Reset(false); }
        }
    }
}
