using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip65C12.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;
using M = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Mos6502ExecutionConstants;
using IntelExecution = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Intel80186ExecutionConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

internal sealed partial class BbcMicroMachine : IDisposable
{
    private bool TryConfigure80186Execution(string key, string value)
    {
        if (key != IntelExecution.Option) return false;
        if (_master512 is null) throw new ArgumentOutOfRangeException(nameof(key));
        _master512.UseDynarec = Mos6502ExecutionFunctions.ReadValue(value);
        return true;
    }

    private bool TryConfigure6502Execution(string key, string value)
    {
        if (key != M.Option) return false;
        bool enabled = Mos6502ExecutionFunctions.ReadValue(value);
        Cpu.UseDynarec = enabled;
        if (_turbo is { } turbo) turbo.UseDynarec = enabled;
        return true;
    }

    public void Dispose()
    {
        try
        {
            if (Cpu is Cpu65C12 cmos) cmos.ClockOutputChanged = null;
            else Cpu.PhaseOutputsChanged = null;
            if (_tube is not null) _tube.ResetParasite = null;
        }
        finally
        {
            try { _master512?.Dispose(); }
            finally
            {
                try { _turbo?.Dispose(); }
                finally { Cpu.Dispose(); }
            }
        }
    }
}
