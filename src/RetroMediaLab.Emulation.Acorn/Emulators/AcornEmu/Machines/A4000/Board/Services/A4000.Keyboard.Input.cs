using RetroMediaLab.Chips.IO.Acorn.Archimedes.Keyboard.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Board.Dictionaries;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Board.Services;

internal static class A4000KeyboardInput
{
    internal static void SetInput(this ArchimedesKeyboard keyboard, EmulationInputSnapshot snapshot)
    {
        var keys = snapshot.Keys.Where(A4000KeyboardMap.Keys.ContainsKey).Select(key => (int)A4000KeyboardMap.Keys[key]).ToArray();
        keyboard.SetInput(keys, snapshot.Keys.Contains(EmulationKey.Break), snapshot.Pointer.Left,
            snapshot.Pointer.Middle, snapshot.Pointer.Right, snapshot.Pointer.DeltaX, snapshot.Pointer.DeltaY);
    }
}
