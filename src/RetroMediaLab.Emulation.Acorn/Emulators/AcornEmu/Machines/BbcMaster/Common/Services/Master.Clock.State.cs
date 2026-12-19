using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Contracts;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Constants.MasterConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Services;

internal sealed partial class MasterClock
{
    internal MasterClockState CaptureState()
    {
        Synchronize();
        return new(C.StateVersion, _clock.CaptureState(), _portA, _portB, _latch, _enabled);
    }

    internal void RestoreState(MasterClockState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Version != C.StateVersion || state.Enabled != ((state.PortB & C.CmosEnable) != 0))
            throw new ArgumentException(nameof(state));
        _portA = state.PortA;
        _portB = state.PortB;
        _latch = state.Latch;
        _enabled = state.Enabled;
        // Restore the latched chip bus directly: SetBus or Import would create edges or reseed the calendar.
        _clock.RestoreState(state.Clock);
    }
}
