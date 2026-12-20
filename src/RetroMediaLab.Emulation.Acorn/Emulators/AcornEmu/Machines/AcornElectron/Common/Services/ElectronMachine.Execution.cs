using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;
using Mos6502ExecutionConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Mos6502ExecutionConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Common.Services;

internal sealed partial class ElectronMachine : IDisposable
{
    public void SetOption(string key, string value)
    {
        if (key != Mos6502ExecutionConstants.Option)
            throw new ArgumentOutOfRangeException(nameof(key));
        _cpu.UseDynarec = Mos6502ExecutionFunctions.ReadValue(value);
    }

    public void Dispose()
    {
        try { _cpu.PhaseOutputsChanged = null; }
        finally { _cpu.Dispose(); }
    }
}
