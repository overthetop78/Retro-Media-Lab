using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Contracts;
using MasterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Constants.MasterConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Services;

internal sealed partial class MasterMemory
{
    internal MasterMemoryState CaptureState() => new(MasterConstants.StateVersion, (byte[])_shadow.Clone(),
        (byte[])_andy.Clone(), (byte[])_hazel.Clone(), RomSelect, AccessControl);

    internal void RestoreState(MasterMemoryState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Version != MasterConstants.StateVersion || state.Shadow?.Length != _shadow.Length
            || state.Andy?.Length != _andy.Length || state.Hazel?.Length != _hazel.Length
            || (state.RomSelect & ~MasterConstants.RomSelectMask) != 0)
            throw new ArgumentException(nameof(state));
        bool previous = Irq;
        state.Shadow.CopyTo(_shadow, 0);
        state.Andy.CopyTo(_andy, 0);
        state.Hazel.CopyTo(_hazel, 0);
        RomSelect = state.RomSelect;
        AccessControl = state.AccessControl;
        if (previous != Irq) IrqChanged?.Invoke(Irq);
    }
}
