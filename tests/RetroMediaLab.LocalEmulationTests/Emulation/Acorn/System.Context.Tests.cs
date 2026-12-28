using System.Reflection;
using RetroMediaLab.Emulation.Acorn.Common.Machines.Common.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System1;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System2;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System3;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System3.M6809;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System4;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5;

namespace RetroMediaLab.Tests.Emulation;
public sealed class SystemContextTests
{
    [Theory]
    [InlineData(0, false, false)]
    [InlineData(0, false, true)]
    [InlineData(0, true, false)]
    [InlineData(0, true, true)]
    [InlineData(1, false, false)]
    [InlineData(1, false, true)]
    [InlineData(1, true, false)]
    [InlineData(1, true, true)]
    [InlineData(2, false, false)]
    [InlineData(2, false, true)]
    [InlineData(2, true, false)]
    [InlineData(2, true, true)]
    [InlineData(3, false, false)]
    [InlineData(3, false, true)]
    [InlineData(3, true, false)]
    [InlineData(3, true, true)]
    [InlineData(4, false, false)]
    [InlineData(4, false, true)]
    [InlineData(4, true, false)]
    [InlineData(4, true, true)]
    [InlineData(5, false, false)]
    [InlineData(5, false, true)]
    [InlineData(5, true, false)]
    [InlineData(5, true, true)]
    public void RmlRestoresSystemWithItsDiskOption(int variant, bool native, bool disk)
    {
        byte[] rom = new byte[variant == 0 ? 512 : 4096];
        var start = variant == 0 ? 0xf800 : 0xf000;
        if (variant == 3)
        {
            rom[0] = 0x20; rom[1] = 0xfe;
            rom[^2] = (byte)(start >> 8); rom[^1] = (byte)start;
        }
        else
        {
            rom[0] = 0x4c; rom[1] = (byte)start; rom[2] = (byte)(start >> 8);
            rom[^4] = (byte)start; rom[^3] = (byte)(start >> 8);
        }
        IAcornMachine board = variant switch
        {
            0 => new AcornSystem1Board(rom, [], [], disk),
            1 => new AcornSystem2Board(rom, [], [], disk),
            2 => new AcornSystem3Board(rom, [], [], disk),
            3 => new AcornSystem3M6809Board(rom, [], [], disk),
            4 => new AcornSystem4Board(rom, [], [], disk),
            5 => new AcornSystem5Board(rom, new byte[2048], [], disk),
            _ => throw new ArgumentOutOfRangeException(nameof(variant))
        };
        EmulatorCore? core = null;
        try
        {
            var cpu = board.GetType().GetField(variant == 3 ? "_cpu6809" : "_cpu6502", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(board)!;
            cpu.GetType().GetProperty("UseDynarec")!.SetValue(cpu, native);
            core = new EmulatorCore(MachineModel.AcornSystem1);
            typeof(EmulatorCore).GetField("_machine", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(core, board);
            Assert.True(core.SupportsSaveStates);
            core.RunFrame();
            byte[] snapshot = core.SaveState();
            core.RunFrame(); byte[] expected = core.SaveState();
            core.RunFrame(); core.LoadState(snapshot);
            Assert.Equal(snapshot, core.SaveState());
            core.RunFrame(); Assert.Equal(expected, core.SaveState());
        }
        finally { if (core is not null) core.Dispose(); else ((IDisposable)board).Dispose(); }
    }
}
