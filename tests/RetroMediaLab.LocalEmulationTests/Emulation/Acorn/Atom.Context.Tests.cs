using System.Reflection;
using System.Text.Json;
using RetroMediaLab.Emulation.Acorn.Common.Machines.Common.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Services;

namespace RetroMediaLab.Tests.Emulation;
public sealed class AtomContextTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void RmlRestoresAtomWithItsDiskOption(bool native, bool disk)
    {
        byte[] rom = new byte[8192];
        rom[0x1ffc] = 0; rom[0x1ffd] = 0xf0;
        rom[0x1000] = 0x4c; rom[0x1001] = 0; rom[0x1002] = 0xf0;
        var board = new AtomMachine(rom, new byte[280], 5120, 6144, dos: disk ? new byte[4096] : []);
        EmulatorCore? core = null;
        try
        {
            var cpu = (RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502)typeof(AtomMachine).GetField("_cpu", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(board)!;
            cpu.UseDynarec = native;
            core = new EmulatorCore(MachineModel.AcornAtom);
            typeof(EmulatorCore).GetField("_machine", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(core, board);
            Assert.True(core.SupportsSaveStates);
            core.RunFrame();
            byte[] snapshot = core.SaveState();
            core.RunFrame();
            byte[] expected = core.SaveState();
            core.RunFrame(); core.LoadState(snapshot);
            Assert.Equal(snapshot, core.SaveState());
            core.RunFrame(); Assert.Equal(expected, core.SaveState());
        }
        finally { if (core is not null) core.Dispose(); else ((IDisposable)board).Dispose(); }
    }
}
