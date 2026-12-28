using System.IO;
using System.Text.Json.Nodes;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Services;
using RetroMediaLab.Tests.Emulation.Wd1770;

namespace RetroMediaLab.Tests.Emulation;

public sealed class A3000ContextTests
{
    private static A3000Machine Machine(bool serial = true, bool hardDisk = false, int clock = 8_000_000, byte revision = 0)
    {
        byte[] rom = new byte[65536];
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(rom, 0xeafffffe);
        rom[100] = revision;
        return new A3000Machine(rom, 1024 * 1024, clock,
            initialTime: new DateTime(1993, 1, 1), st506: hardDisk, serialPort: serial);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, false, true)]
    [InlineData(true, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, false)]
    [InlineData(false, true, true)]
    [InlineData(true, true, false)]
    [InlineData(true, true, true)]
    public void FullContextRestoresTheSameFramesAudioAndHardwareState(bool serial, bool hardDisk, bool native)
    {
        using var machine = Machine(serial, hardDisk);
        using var disk = new MemoryTrackDisk();
        machine.AttachFloppy(0, disk);
        machine.UseDynarec = native;
        machine.RunFrame();
        var snapshot = machine.CaptureNativeContext();
        Assert.True(machine.CanLoadNativeContext(snapshot));
        var frames = new List<byte[]>();
        var audio = new List<short[]>();
        for (int i = 0; i < 3; i++)
        {
            frames.Add((byte[])machine.RunFrame().Clone());
            audio.Add(machine.DrainAudio());
        }
        var final = machine.CaptureNativeContext();
        machine.LoadNativeContext(snapshot);
        Assert.Equal(snapshot, machine.CaptureNativeContext());
        for (int i = 0; i < 3; i++)
        {
            Assert.Equal(frames[i], machine.RunFrame());
            Assert.Equal(audio[i], machine.DrainAudio());
        }
        Assert.Equal(final, machine.CaptureNativeContext());
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void RmlCoreRestoresTheA3000MachineAndOutputQueues(bool arm3, bool native)
    {
        byte[] rom = new byte[65536];
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(rom, 0xeafffffe);
        RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces.IAcornMachine board;
        if (arm3)
            board = new A3000Arm3Machine(rom, 1024 * 1024, initialTime: new DateTime(1993, 1, 1)) { UseDynarec = native };
        else
            board = new A3000Machine(rom, 1024 * 1024, initialTime: new DateTime(1993, 1, 1)) { UseDynarec = native };
        RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services.EmulatorCore? core = null;
        try
        {
            core = new(RetroMediaLab.Emulation.Acorn.Common.Machines.Common.Enums.MachineModel.AcornA3000);
            typeof(RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services.EmulatorCore)
                .GetField("_machine", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.SetValue(core, board);
            Assert.True(core.SupportsSaveStates);
            core.RunFrame();
            byte[] snapshot = core.SaveState();
            core.RunFrame();
            byte[] expected = core.SaveState();
            core.RunFrame();
            core.LoadState(snapshot);
            Assert.Equal(snapshot, core.SaveState());
            core.RunFrame();
            Assert.Equal(expected, core.SaveState());
        }
        finally
        {
            if (core is not null) core.Dispose();
            else ((IDisposable)board).Dispose();
        }
    }

    [Fact]
    public void InvalidContextDoesNotChangeTheMachine()
    {
        using var machine = Machine();
        machine.RunFrame();
        byte[] snapshot = machine.CaptureNativeContext();
        Assert.False(machine.CanLoadNativeContext(snapshot.AsSpan(0, snapshot.Length - 1)));
        var parsed = JsonNode.Parse(snapshot)!.AsObject();
        parsed["Version"] = 999;
        byte[] invalid = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(parsed);
        Assert.False(machine.CanLoadNativeContext(invalid));
        Assert.Throws<InvalidDataException>(() => machine.LoadNativeContext(invalid));
        Assert.Equal(snapshot, machine.CaptureNativeContext());
        parsed["Version"] = 1;
        parsed["Floppy"]!["Chip"]!["Timer"] = -1;
        invalid = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(parsed);
        Assert.False(machine.CanLoadNativeContext(invalid));
        Assert.Throws<InvalidDataException>(() => machine.LoadNativeContext(invalid));
        Assert.Equal(snapshot, machine.CaptureNativeContext());
    }

    [Fact]
    public void AContextRejectsDifferentFirmwareClockDevicesAndMountedMedia()
    {
        using var machine = Machine();
        using var firmware = Machine(revision: 1);
        using var clock = Machine(clock: 16_000_000);
        using var serial = Machine(serial: false);
        using var hardDisk = Machine(hardDisk: true);
        using var disk = new MemoryTrackDisk();
        var context = machine.CaptureNativeContext();
        foreach (var other in new[] { firmware, clock, serial, hardDisk })
            Assert.False(other.CanLoadNativeContext(context));
        machine.AttachFloppy(0, disk);
        Assert.False(machine.CanLoadNativeContext(context));
    }
}
