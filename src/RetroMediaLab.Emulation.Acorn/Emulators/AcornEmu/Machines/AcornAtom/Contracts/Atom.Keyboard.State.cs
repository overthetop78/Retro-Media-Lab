namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornAtom.Contracts;
internal sealed record AtomKeyboardState(byte[] Pins, int Column, bool Break, bool Repeat);
