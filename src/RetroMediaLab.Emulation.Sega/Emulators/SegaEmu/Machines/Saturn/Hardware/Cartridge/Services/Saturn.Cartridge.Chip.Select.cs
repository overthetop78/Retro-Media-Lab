namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Cartridge;

internal sealed class SaturnCartridgeChipSelect(
    Func<byte> cartridgeId,
    Func<uint, byte> cartridgeReadByte,
    Func<uint, ushort> cartridgeReadWord,
    Func<uint, uint> cartridgeReadLong,
    Action<uint, byte> cartridgeWriteByte,
    Action<uint, ushort> cartridgeWriteWord,
    Action<uint, uint> cartridgeWriteLong)
{
    internal byte Cs1ReadByte(uint address)
    {
        address &= 0xFFFFFF;
        if (address == 0xFFFFFF)
            return cartridgeId();

        return cartridgeReadByte(address);
    }

    internal ushort Cs1ReadWord(uint address)
    {
        address &= 0xFFFFFF;
        if (address == 0xFFFFFE)
            return (ushort)(0xFF00 | cartridgeId());

        return cartridgeReadWord(address);
    }

    internal uint Cs1ReadLong(uint address)
    {
        address &= 0xFFFFFF;
        if (address == 0xFFFFFC)
            return 0xFF00FF00u | ((uint)cartridgeId() << 16) | cartridgeId();

        return cartridgeReadLong(address);
    }

    internal void Cs1WriteByte(uint address, byte value)
    {
        address &= 0xFFFFFF;
        if (address == 0xFFFFFF)
            return;

        cartridgeWriteByte(address, value);
    }

    internal void Cs1WriteWord(uint address, ushort value)
    {
        address &= 0xFFFFFF;
        if (address == 0xFFFFFE)
            return;

        cartridgeWriteWord(address, value);
    }

    internal void Cs1WriteLong(uint address, uint value)
    {
        address &= 0xFFFFFF;
        if (address == 0xFFFFFC)
            return;

        cartridgeWriteLong(address, value);
    }
}
