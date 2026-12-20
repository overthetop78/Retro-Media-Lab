using Intel80186ExecutionConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Intel80186ExecutionConstants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;
using Mos6502ExecutionConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Mos6502ExecutionConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Master512;

internal sealed partial class BbcMaster512Board : IDisposable
{
    private bool TryConfigure80186Execution(string key, string value)
    {
        if (key != Intel80186ExecutionConstants.Option) return false;
        CloseCoprocessorWorker();
        _master512.UseDynarec = Mos6502ExecutionFunctions.ReadValue(value);
        return true;
    }

    private bool TryConfigure6502Execution(string key, string value)
    {
        if (key != Mos6502ExecutionConstants.Option) return false;
        bool enabled = Mos6502ExecutionFunctions.ReadValue(value);
        Cpu.UseDynarec = enabled;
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
            try { _master512.Dispose(); }
            finally { Cpu.Dispose(); }
        }
    }
}
