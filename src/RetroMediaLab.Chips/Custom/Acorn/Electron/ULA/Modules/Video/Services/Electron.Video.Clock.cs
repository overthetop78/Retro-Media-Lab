using ElectronVideoConstants = RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Constants.ElectronVideoConstants;
using ElectronRamConstants = RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Constants.ElectronRamConstants;

namespace RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services;

internal sealed partial class ElectronVideo
{
    private bool TickAlignedClock(int dot)
    {
        TickCpuClock(dot);
        BeginRamClock(dot);
        _ram.LatchRow();
        RenderPoint(dot);

        if (_cpuClockDirty) TickCpuClock(dot + ElectronRamConstants.EvenColumnPhase);
        _ram.SelectEvenColumn();
        RenderPoint(dot + ElectronRamConstants.EvenColumnPhase);

        if (_cpuClockDirty) TickCpuClock(dot + ElectronRamConstants.EvenIdlePhase);
        _ram.AdvanceIdle();
        RenderPoint(dot + ElectronRamConstants.EvenIdlePhase);

        if (_cpuClockDirty) TickCpuClock(dot + ElectronRamConstants.EvenDataPhase);
        _ram.LoadEvenData();
        RenderPoint(dot + ElectronRamConstants.EvenDataPhase);

        // PHI rises before the second column strobe, even without a RAM request.
        TickCpuClock(dot + ElectronRamConstants.OddColumnPhase);
        _ram.SelectOddColumn();
        RenderPoint(dot + ElectronRamConstants.OddColumnPhase);

        if (_cpuClockDirty) TickCpuClock(dot + ElectronRamConstants.OddIdlePhase);
        _ram.AdvanceIdle();
        RenderPoint(dot + ElectronRamConstants.OddIdlePhase);

        if (_cpuClockDirty) TickCpuClock(dot + ElectronRamConstants.OddDataPhase);
        _ram.LoadOddData();
        RenderPoint(dot + ElectronRamConstants.OddDataPhase);

        if (_cpuClockDirty) TickCpuClock(dot + ElectronRamConstants.RecoveryPhase);
        if (_ram.CompleteTransfer()) CompleteRamClock();
        RenderPoint(dot + ElectronRamConstants.RecoveryPhase);

        _timing.TickCpuClock(_modeRasters == ElectronVideoConstants.SpacedRasters);
        return FinishClock(dot);
    }
}
