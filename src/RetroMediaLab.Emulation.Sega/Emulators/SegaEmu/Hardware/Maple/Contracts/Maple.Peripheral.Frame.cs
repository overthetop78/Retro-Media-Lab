namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public delegate int MaplePeripheralFrame(int player, ReadOnlySpan<uint> input, Span<uint> output);
