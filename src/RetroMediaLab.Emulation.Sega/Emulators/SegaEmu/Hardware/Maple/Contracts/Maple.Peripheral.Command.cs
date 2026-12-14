namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public delegate byte MaplePeripheralCommand(int player, byte command, Span<byte> response, out int length);
