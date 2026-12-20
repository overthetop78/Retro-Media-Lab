using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;
using Mos6502ExecutionConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Mos6502ExecutionConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Compact;

internal sealed partial class BbcMasterCompactBoard : IDisposable
{
    private bool TryConfigure6502Execution(string key, string value)
    {
        if (key != Mos6502ExecutionConstants.Option) return false;
        Cpu.UseDynarec = Mos6502ExecutionFunctions.ReadValue(value);
        return true;
    }

    public void Dispose()
    {
        try { Cpu.ClockOutputChanged = null; }
        finally { Cpu.Dispose(); }
    }
}
