namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal readonly record struct MapleArcadeAxis(string? Name, int Axis, MapleArcadeAxisType Type, bool Inverted);
