using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Contracts;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Services;
internal sealed partial class AtomKeyboard
{
    internal AtomKeyboardState CaptureState() => new((byte[])_pins.Clone(), _column, Break, Repeat);
    internal bool CanRestoreState(AtomKeyboardState s) => s is not null && s.Pins?.Length == _pins.Length && (uint)s.Column < _pins.Length;
    internal void RestoreState(AtomKeyboardState s)
    {
        if (!CanRestoreState(s)) throw new ArgumentException(null, nameof(s));
        s.Pins.CopyTo(_pins, 0); _column = s.Column; Break = s.Break; Repeat = s.Repeat;
    }
}
