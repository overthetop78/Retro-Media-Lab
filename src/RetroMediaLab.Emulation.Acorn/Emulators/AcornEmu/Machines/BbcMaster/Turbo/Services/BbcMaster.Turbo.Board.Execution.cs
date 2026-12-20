using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;
using Mos6502ExecutionConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Mos6502ExecutionConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Turbo;

internal sealed partial class BbcMasterTurboBoard : IDisposable
{
    private bool TryConfigure6502Execution(string key, string value)
    {
        if (key != Mos6502ExecutionConstants.Option) return false;
        CloseCoprocessorWorker();
        bool enabled = Mos6502ExecutionFunctions.ReadValue(value);
        Cpu.UseDynarec = enabled;
        _turbo.UseDynarec = enabled;
        return true;
    }

    public void Dispose()
    {
        try { CloseCoprocessorWorker(); }
        finally { DisposeBoardResources(); }
    }
    private void DisposeBoardResources()
    {
        try
        {
            Cpu.ClockOutputChanged = null;
            _tube.ResetParasite = null;
        }
        finally
        {
            try { _turbo.Dispose(); }
            finally { Cpu.Dispose(); }
        }
    }
}
