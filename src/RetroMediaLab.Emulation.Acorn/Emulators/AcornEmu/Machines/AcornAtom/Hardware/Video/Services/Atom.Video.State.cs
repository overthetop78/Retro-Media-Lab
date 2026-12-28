using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Hardware.Video.Contracts;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Hardware.Video.Services;
internal sealed partial class AtomVideo
{
    internal AtomVideoState CaptureState() => new(_chip.SaveContext(), (byte[])_drawing.Clone(), (byte[])_completed.Clone(), _controls);
    internal bool CanRestoreState(AtomVideoState s) => s is not null && s.Drawing?.Length == _drawing.Length && s.Completed?.Length == _completed.Length && s.Chip is not null && _chip.CanLoadContext(s.Chip);
    internal void RestoreState(AtomVideoState s)
    {
        if (!CanRestoreState(s)) throw new ArgumentException(null, nameof(s));
        _chip.LoadContext(s.Chip); _drawing = (byte[])s.Drawing.Clone(); _completed = (byte[])s.Completed.Clone(); _controls = s.Controls;
    }
}
