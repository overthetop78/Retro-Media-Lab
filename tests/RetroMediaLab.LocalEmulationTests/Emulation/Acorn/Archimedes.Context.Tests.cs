using System.Reflection;
using RetroMediaLab.Emulation.Acorn.Common.Machines.Common.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Services;

namespace RetroMediaLab.Tests.Emulation;

public sealed class ArchimedesContextTests
{
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, false)]
    [InlineData(false, false, true)]
    [InlineData(false, true, true)]
    [InlineData(true, false, true)]
    [InlineData(true, true, true)]
    public void RmlRestoresArchimedesAndItsOutputs(bool arm3, bool native, bool hardDisk)
    {
        byte[] rom = new byte[65536];
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(rom, 0xeafffffe);
        IAcornMachine board = arm3
            ? new ArchimedesArm3Machine(rom, 1024 * 1024, initialTime: new DateTime(1993, 1, 1), st506: hardDisk) { UseDynarec = native }
            : new ArchimedesMachine(rom, 1024 * 1024, initialTime: new DateTime(1993, 1, 1), st506: hardDisk) { UseDynarec = native };
        EmulatorCore? core = null;
        try
        {
            core = new EmulatorCore(MachineModel.AcornArchimedes);
            typeof(EmulatorCore).GetField("_machine", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(core, board);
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
}
