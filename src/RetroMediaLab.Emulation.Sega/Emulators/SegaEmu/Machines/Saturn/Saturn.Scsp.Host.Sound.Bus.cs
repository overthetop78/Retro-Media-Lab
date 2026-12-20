namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn;

internal sealed partial class SaturnScspHost
{
    public byte ReadByte(uint address)
        => _scsp2Worker is null ? Chip.ReadByte(address) : ReadByteOnOwner(address);

    private byte ReadByteOnOwner(uint address)
    {
        byte value = 0;
        InvokeScsp2Owner(() => value = Chip.ReadByte(address));
        return value;
    }

    public ushort ReadWord(uint address)
        => _scsp2Worker is null ? Chip.ReadWord(address) : ReadWordOnOwner(address);

    private ushort ReadWordOnOwner(uint address)
    {
        ushort value = 0;
        InvokeScsp2Owner(() => value = Chip.ReadWord(address));
        return value;
    }

    public uint ReadLong(uint address)
        => _scsp2Worker is null ? Chip.ReadLong(address) : ReadLongOnOwner(address);

    private uint ReadLongOnOwner(uint address)
    {
        uint value = 0;
        InvokeScsp2Owner(() => value = Chip.ReadLong(address));
        return value;
    }

    public byte SoundRamReadByte(uint address)
    {
        SynchronizeScsp2Thread();
        return Chip.SoundRamReadByte(address);
    }

    public ushort SoundRamReadWord(uint address)
    {
        SynchronizeScsp2Thread();
        return Chip.SoundRamReadWord(address);
    }

    public uint SoundRamReadLong(uint address)
    {
        SynchronizeScsp2Thread();
        return Chip.SoundRamReadLong(address);
    }

    public void SoundRamWriteByte(uint address, byte value)
    {
        SynchronizeScsp2Thread();
        Chip.SoundRamWriteByte(address, value);
    }

    public void SoundRamWriteWord(uint address, ushort value)
    {
        SynchronizeScsp2Thread();
        Chip.SoundRamWriteWord(address, value);
    }

    public void SoundRamWriteLong(uint address, uint value)
    {
        SynchronizeScsp2Thread();
        Chip.SoundRamWriteLong(address, value);
    }
}
