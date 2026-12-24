using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    public Span<byte> DmaSoundRam => _soundRam;

    public void NotifyDmaSoundRamWrite(uint address, uint length) => NotifySoundMemoryWrite(address, length);

    public byte SoundRamReadByte(uint address)
    {
        if (_useScsp2)
        {
            address &= SoundRamMask;
            return ReadByteWordSwapped(_soundRam, address);
        }

        address &= 0xFFFFF;

        if (_mem4b == 0)
            address &= 0x3FFFF;
        else if (address > 0x7FFFF)
            return byte.MaxValue;

        return ReadByteWordSwapped(_soundRam, address);
    }

    public void SoundRamWriteByte(uint address, byte value)
    {
        if (_useScsp2)
        {
            address &= SoundRamMask;
            WriteByteWordSwapped(_soundRam, address, value);
            NotifySoundMemoryWrite(address, 1);
            return;
        }

        address &= 0xFFFFF;

        if (_mem4b == 0)
            address &= 0x3FFFF;
        else if (address > 0x7FFFF)
            return;

        WriteByteWordSwapped(_soundRam, address, value);
        NotifySoundMemoryWrite(address, 1);
    }

    public ushort SoundRamReadWord(uint address)
    {
        if (_useScsp2)
        {
            address &= SoundRamMask;
            return ReadWordWordSwapped(_soundRam, address);
        }

        address &= 0xFFFFF;

        if (_mem4b == 0)
            address &= 0x3FFFF;
        else if (address > 0x7FFFF)
            return ushort.MaxValue;

        return ReadWordWordSwapped(_soundRam, address);
    }

    public void SoundRamWriteWord(uint address, ushort value)
    {
        if (_useScsp2)
        {
            address &= SoundRamMask;
            WriteWordWordSwapped(_soundRam, address, value);
            NotifySoundMemoryWrite(address, 2);
            return;
        }

        address &= 0xFFFFF;

        if (_mem4b == 0)
            address &= 0x3FFFF;
        else if (address > 0x7FFFF)
            return;

        WriteWordWordSwapped(_soundRam, address, value);
        NotifySoundMemoryWrite(address, 2);
    }

    public uint SoundRamReadLong(uint address)
    {
        if (_useScsp2)
        {
            address &= SoundRamMask;
            if (address > SoundRamMask - (sizeof(uint) - 1))
                return ((uint)SoundRamReadWord(address) << 16) | SoundRamReadWord(address + 2);
            return ReadLongWordSwapped(_soundRam, address);
        }

        address &= 0xFFFFF;

        if (_mem4b == 0)
            address &= 0x3FFFF;
        else if (address > 0x7FFFF)
            return uint.MaxValue;

        if (address > SoundRamMask - (sizeof(uint) - 1))
            return ((uint)SoundRamReadWord(address) << 16) | SoundRamReadWord(address + 2);
        return ReadLongWordSwapped(_soundRam, address);
    }

    public void SoundRamWriteLong(uint address, uint value)
    {
        if (_useScsp2)
        {
            address &= SoundRamMask;
            if (address > SoundRamMask - (sizeof(uint) - 1))
            {
                SoundRamWriteWord(address, unchecked((ushort)(value >> 16)));
                SoundRamWriteWord(address + 2, unchecked((ushort)value));
                return;
            }
            WriteLongWordSwapped(_soundRam, address, value);
            NotifySoundMemoryWrite(address, 4);
            return;
        }

        address &= 0xFFFFF;

        if (_mem4b == 0)
            address &= 0x3FFFF;
        else if (address > 0x7FFFF)
            return;

        if (address > SoundRamMask - (sizeof(uint) - 1))
        {
            SoundRamWriteWord(address, unchecked((ushort)(value >> 16)));
            SoundRamWriteWord(address + 2, unchecked((ushort)value));
            return;
        }
        WriteLongWordSwapped(_soundRam, address, value);
        NotifySoundMemoryWrite(address, 4);
    }

}
