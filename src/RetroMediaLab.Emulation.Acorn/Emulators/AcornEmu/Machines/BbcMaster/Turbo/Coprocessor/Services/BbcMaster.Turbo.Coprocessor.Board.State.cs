using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Turbo.Coprocessor.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Turbo.Coprocessor.Contracts;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Turbo.Coprocessor.Services;

internal sealed partial class TurboBoard
{
    internal TurboBoardState CaptureState()
    {
        ApplyPendingSignals();
        return new()
        {
        Version = TurboBoardConstants.StateVersion,
        Ram = (byte[])_ram.Clone(),
        Cpu = _cpu.CaptureState(),
        RomMapped = _romMapped,
        ResetHeld = _resetHeld,
        Target = _target
        };
    }

    internal void RestoreState(TurboBoardState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Version != TurboBoardConstants.StateVersion || state.Ram?.Length != _ram.Length
            || state.Cpu is null || state.ResetHeld != _tube.ResetHeld)
            throw new ArgumentException(nameof(state));
        state.Ram.CopyTo(_ram, 0);
        _romMapped = state.RomMapped;
        _resetHeld = state.ResetHeld;
        _target = state.Target;
        _cpu.RestoreState(state.Cpu);
        _pendingSignals?.Clear();
        _irqLevel = _tube.ParasiteIrq;
        _nmiLevel = _tube.ParasiteNmi;
    }
}
