namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Modem;

internal static class SaturnJapaneseModem
{
    internal static byte Cs0ReadByte(uint address)
    {
        if ((address & 1) != 0)
            return 0xA5;
        else
            return 0xFF;
    }

    internal static ushort Cs0ReadWord(uint address) => 0xFFA5;

    internal static uint Cs0ReadLong(uint address) => 0xFFA5FFA5;

    internal static byte Cs1ReadByte(uint address) => 0xFF;

    internal static ushort Cs1ReadWord(uint address) => 0xFFFF;

    internal static uint Cs1ReadLong(uint address) => 0xFFFFFFFF;

    internal static void Cs1WriteByte(uint address, byte value) { }

    internal static void Cs1WriteWord(uint address, ushort value) { }

    internal static void Cs1WriteLong(uint address, uint value) { }

    internal static byte Cs2ReadByte(uint address) => 0xFF;

    internal static void Cs2WriteByte(uint address, byte value) { }
}
