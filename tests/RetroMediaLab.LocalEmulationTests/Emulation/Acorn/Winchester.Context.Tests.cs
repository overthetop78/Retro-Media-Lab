using System.Reflection;
using RetroMediaLab.Emulation.Acorn.Common.Machines.Common.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelA;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelB;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelBPlus;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelBPlus128;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Master128;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Compact;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Master512;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Turbo;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Et;

namespace RetroMediaLab.Tests.Emulation;
public sealed class WinchesterContextTests
{
    private delegate bool ContextValidator(ReadOnlySpan<byte> context);
    private static void AssertContext(object owner, byte[] context, string path)
    {
        using var json = System.Text.Json.JsonDocument.Parse(context);
        foreach (var field in owner.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
        {
            var name = field.Name.StartsWith("<") ? field.Name[1..field.Name.IndexOf('>')] : field.Name.StartsWith("_") ? char.ToUpperInvariant(field.Name[1]) + field.Name[2..] : field.Name;
            if (!json.RootElement.TryGetProperty(name, out var saved)) continue;
            var child = field.GetValue(owner);
            if (child is null) continue;
            if (child.GetType().GetMethod("CanLoadContext", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) is not null && saved.ValueKind == System.Text.Json.JsonValueKind.String)
                AssertContext(child, saved.GetBytesFromBase64(), path + "." + name);
        }
        var method = owner.GetType().GetMethod("CanLoadContext", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!;
        Assert.True(method.CreateDelegate<ContextValidator>(owner)(context), path);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(0, true)]
    [InlineData(1, false)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    [InlineData(2, true)]
    [InlineData(3, false)]
    [InlineData(3, true)]
    [InlineData(4, false)]
    [InlineData(4, true)]
    [InlineData(5, false)]
    [InlineData(5, true)]
    [InlineData(6, false)]
    [InlineData(6, true)]
    [InlineData(7, false)]
    [InlineData(7, true)]
    [InlineData(8, false)]
    [InlineData(8, true)]
    public void RmlRestoresEveryBbcBoardWithWinchester(int variant, bool native)
    {
        byte[] mos = new byte[16384], basic = new byte[16384], bios = new byte[16384], turbo = new byte[2048];
        mos[0] = 0x4c; mos[1] = 0; mos[2] = 0xc0; mos[^4] = 0; mos[^3] = 0xc0;
        bios[0x3ff0] = 0xf4;
        turbo[0] = 0x4c; turbo[1] = 0; turbo[2] = 0xf8; turbo[^4] = 0; turbo[^3] = 0xf8;
        IAcornMachine board = variant switch
        {
            0 => new BbcMicroModelABoard(mos, basic, winchesterInterface: true),
            1 => new BbcMicroModelBBoard(mos, basic, winchesterInterface: true),
            2 => new BbcMicroModelBPlusBoard(mos, basic, winchesterInterface: true),
            3 => new BbcMicroModelBPlus128Board(mos, basic, winchesterInterface: true),
            4 => new BbcMaster128Board(mos, basic, winchesterInterface: true),
            5 => new BbcMasterCompactBoard(mos, basic, winchesterInterface: true),
            6 => new BbcMaster512Board(mos, basic, winchesterInterface: true, coprocessorRom: bios),
            7 => new BbcMasterTurboBoard(mos, basic, winchesterInterface: true, coprocessorRom: turbo),
            8 => new BbcMasterEtBoard(mos, basic, winchesterInterface: true),
            _ => throw new ArgumentOutOfRangeException(nameof(variant))
        };
        EmulatorCore? core = null;
        try
        {
            var cpu = board.GetType().GetProperty("Cpu", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(board)!;
            cpu.GetType().GetProperty("UseDynarec")!.SetValue(cpu, native);
            core = new EmulatorCore(MachineModel.BbcMicroModelA);
            typeof(EmulatorCore).GetField("_machine", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(core, board);
            Assert.True(core.SupportsSaveStates);
            core.RunFrame(); byte[] snapshot = core.SaveState();
            var winchester = board.GetType().GetField("_winchester", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(board)!;
            var saved = (RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Contracts.BbcMicroState)board.CaptureState();
            AssertContext(winchester, saved.Winchester!, "Winchester");
            core.RunFrame(); byte[] expected = core.SaveState();
            core.RunFrame(); core.LoadState(snapshot);
            Assert.Equal(snapshot, core.SaveState());
            core.RunFrame(); Assert.Equal(expected, core.SaveState());
        }
        finally { if (core is not null) core.Dispose(); else ((IDisposable)board).Dispose(); }
    }
}
