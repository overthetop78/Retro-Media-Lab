using System.Reflection;
using RetroMediaLab.Emulation.Acorn.Common.Machines.Common.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Services;
namespace RetroMediaLab.Tests.Emulation;
public sealed class ElectronContextTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RmlRestoresElectronBusPhasesAndOutputs(bool native)
    {
        byte[] mos = new byte[16384];
        mos[0] = 0x4c; mos[1] = 0; mos[2] = 0xc0; mos[0x3ffc] = 0; mos[0x3ffd] = 0xc0;
        var board = new ElectronMachine(mos, new byte[16384]);
        EmulatorCore? core = null;
        try
        {
            var cpu = (RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services.Cpu6502)typeof(ElectronMachine).GetField("_cpu", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(board)!;
            cpu.UseDynarec = native;
            core = new EmulatorCore(MachineModel.AcornElectron);
            typeof(EmulatorCore).GetField("_machine", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(core, board);
            Assert.True(core.SupportsSaveStates);
            core.RunFrame(); byte[] snapshot = core.SaveState();
            core.RunFrame(); byte[] expected = core.SaveState();
            core.RunFrame(); core.LoadState(snapshot); Assert.Equal(snapshot, core.SaveState());
            core.RunFrame(); Assert.Equal(expected, core.SaveState());
        }
        finally { if (core is not null) core.Dispose(); else ((IDisposable)board).Dispose(); }
    }
}
