using System.Buffers.Binary;
using System.Reflection;
using RetroMediaLab.Chips.CPU.ARM.ARM250.Services;
using RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces;
using Arm250IoExtensionRegister = RetroMediaLab.Chips.CPU.ARM.ARM250.Contracts.Arm250IoExtensionRegister;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3010.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;

namespace RetroMediaLab.Tests.Emulation;

public sealed class Arm250IntegrationTests
{
    [Theory]
    [InlineData("A3010")]
    [InlineData("A3020")]
    [InlineData("A4000")]
    public void IntegratedMachineRestoresItsInternalBlocksAndResumesIdentically(string model)
    {
        byte[] rom = new byte[256];
        for (int offset = 0; offset < rom.Length; offset += sizeof(uint))
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(offset), 0xeafffffe);
        IAcornMachine? machine = null;
        try
        {
            machine = model switch
            {
                "A3010" => new A3010Machine(rom, 1 << 20),
                "A3020" => new A3020Machine(rom, 1 << 20),
                "A4000" => new A4000Machine(rom, 1 << 20),
                _ => throw new ArgumentOutOfRangeException(nameof(model))
            };
            var step = machine.GetType().BaseType!.GetMethod("Step", BindingFlags.Instance | BindingFlags.NonPublic)!.CreateDelegate<Action>(machine);
            byte[] snapshot = Assert.IsType<byte[]>(machine.CaptureState());
            for (int instruction = 0; instruction < 50; instruction++) step();
            byte[] expected = Assert.IsType<byte[]>(machine.CaptureState());
            machine.RestoreState(snapshot);
            for (int instruction = 0; instruction < 50; instruction++) step();
            Assert.Equal(expected, Assert.IsType<byte[]>(machine.CaptureState()));
        }
        finally
        {
            (machine as IDisposable)?.Dispose();
        }
    }

    [Theory]
    [InlineData("A3010")]
    [InlineData("A3020")]
    [InlineData("A4000")]
    public void IntegratedBlocksAndTheirSignalsBelongToTheArm250(string model)
    {
        byte[] rom = new byte[256];
        for (int offset = 0; offset < rom.Length; offset += sizeof(uint))
            BinaryPrimitives.WriteUInt32LittleEndian(rom.AsSpan(offset), 0xeafffffe);
        IAcornMachine? machine = null;
        try
        {
            machine = model switch
            {
                "A3010" => new A3010Machine(rom, 1 << 20),
                "A3020" => new A3020Machine(rom, 1 << 20),
                "A4000" => new A4000Machine(rom, 1 << 20),
                _ => throw new ArgumentOutOfRangeException(nameof(model))
            };
            object? Field(string name) => machine.GetType().BaseType!
                .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(machine);
            var integrated = Assert.IsType<Arm250>(Field("_integrated"));
            Assert.Same(integrated, Field("_cpu"));
            Assert.Same(integrated, Field("_memc"));
            Assert.Same(integrated, Field("_ioc"));
            Assert.Same(integrated, Field("_vidc"));
            foreach (string field in new[] { "_memory", "_ioc", "_video" })
            {
                object block = typeof(Arm250).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(integrated)!;
                Assert.Equal(typeof(Arm250), block.GetType().DeclaringType);
                Assert.Equal(typeof(object), block.GetType().BaseType);
            }
            Assert.DoesNotContain(typeof(Arm250).GetProperties(BindingFlags.Instance | BindingFlags.Public),
                property => property.Name is "Cpu" or "Memory" or "Ioc" or "Video");
            IArm250Memory memory = integrated;
            IArm250Io io = integrated;
            IArm250Video video = integrated;
            Assert.Same(integrated, memory.SoundInterruptChanged!.Target);
            foreach (Delegate signal in new Delegate[] { video.FlybackChanged!, video.VideoFrameStarted!, video.CursorFrameStarted! })
                Assert.Equal(typeof(Arm250), signal.Target!.GetType().DeclaringType);
            Assert.Equal(5, integrated.ReadIoExtension(Arm250IoExtensionRegister.DeviceId));
            Assert.Equal(0x0f, integrated.ReadIoExtension(Arm250IoExtensionRegister.MonitorId));
            Assert.Equal(0xef, integrated.ReadIoExtension(Arm250IoExtensionRegister.Joystick1, 0xef));
            Assert.Equal(0xf7, integrated.ReadIoExtension(Arm250IoExtensionRegister.Joystick2, 0xf7));
            io.SetIrqA(0x41, true);
            Assert.Equal(0, integrated.ReadIoExtension(Arm250IoExtensionRegister.PrinterClear));
            Assert.Equal(0x40, io.StatusA & 0x41);
            io.SetIrqA(0x01, true);
            integrated.WriteIoExtension(Arm250IoExtensionRegister.PrinterClear, 0);
            Assert.Equal(0x40, io.StatusA & 0x41);
            integrated.WriteIoExtension(Arm250IoExtensionRegister.VideoControl, 4);
            Assert.Equal(25_175_000, integrated.VideoClockHz);
        }
        finally
        {
            (machine as IDisposable)?.Dispose();
        }
    }
}
