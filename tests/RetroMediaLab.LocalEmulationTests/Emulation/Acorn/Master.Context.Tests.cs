using System.Reflection;
using RetroMediaLab.Emulation.Acorn.Common.Machines.Common.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Compact;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Master512;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Master512.Coprocessor.Services;
namespace RetroMediaLab.Tests.Emulation;
public sealed class MasterContextTests
{
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    [InlineData(true, true, true)]
    public void RmlRestoresMasterAndItsCoprocessor(bool master512, bool native, bool worker)
    {
        byte[] mos = new byte[16384], bios = new byte[16384];
        mos[0] = 0x4c; mos[1] = 0; mos[2] = 0xc0;
        mos[^4] = 0; mos[^3] = 0xc0; bios[0x3ff0] = 0xf4;
        IAcornMachine board = master512
            ? new BbcMaster512Board(mos, new byte[16384], coprocessorRom: bios)
            : new BbcMasterCompactBoard(mos, new byte[16384]);
        EmulatorCore? core = null;
        try
        {
            var cpu = board.GetType().GetProperty("Cpu", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(board)!;
            cpu.GetType().GetProperty("UseDynarec")!.SetValue(cpu, native);
            if (master512)
            {
                var copro = (Master512Board)board.GetType().GetField("_master512", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(board)!;
                copro.UseDynarec = native;
                if (worker) board.SetOption("acornemu.coprocessor-threading", "enabled");
            }
            core = new EmulatorCore(MachineModel.BbcMaster128);
            typeof(EmulatorCore).GetField("_machine", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(core, board);
            Assert.True(core.SupportsSaveStates);
            core.RunFrame(); byte[] snapshot = core.SaveState();
            core.RunFrame(); byte[] expected = core.SaveState();
            core.RunFrame(); core.LoadState(snapshot);
            Assert.Equal(snapshot, core.SaveState());
            core.RunFrame(); Assert.Equal(expected, core.SaveState());
        }
        finally { if (core is not null) core.Dispose(); else ((IDisposable)board).Dispose(); }
    }
}
