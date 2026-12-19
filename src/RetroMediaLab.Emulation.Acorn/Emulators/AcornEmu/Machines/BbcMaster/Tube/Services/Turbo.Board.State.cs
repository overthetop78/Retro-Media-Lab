using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Tube.Contracts;
using C = RetroMediaLab.Chips.IO.Acorn.Tube.ULA.Constants.TubeConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Tube.Services;

internal sealed partial class TurboBoard
{
    internal TurboBoardState CaptureState() => new()
    {
        Version = C.TurboStateVersion,
        Ram = (byte[])_ram.Clone(),
        Cpu = _cpu.CaptureState(),
        RomMapped = _romMapped,
        ResetHeld = _resetHeld,
        Target = _target
    };

    internal void RestoreState(TurboBoardState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Version != C.TurboStateVersion || state.Ram?.Length != _ram.Length
            || state.Cpu is null || state.ResetHeld != _tube.ResetHeld)
            throw new ArgumentException(nameof(state));
        state.Ram.CopyTo(_ram, 0);
        _romMapped = state.RomMapped;
        _resetHeld = state.ResetHeld;
        _target = state.Target;
        _cpu.RestoreState(state.Cpu);
    }
}
