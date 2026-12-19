using RetroMediaLab.Chips.IO.Acorn.Archimedes.Keyboard.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Board.Dictionaries;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Board.Services;

internal static class A3020KeyboardInput
{
    internal static void SetInput(this ArchimedesKeyboard keyboard, EmulationInputSnapshot snapshot)
    {
        var keys = snapshot.Keys.Where(A3020KeyboardMap.Keys.ContainsKey).Select(key => (int)A3020KeyboardMap.Keys[key]).ToArray();
        keyboard.SetInput(keys, snapshot.Keys.Contains(EmulationKey.Break), snapshot.Pointer.Left,
            snapshot.Pointer.Middle, snapshot.Pointer.Right, snapshot.Pointer.DeltaX, snapshot.Pointer.DeltaY);
    }
}
