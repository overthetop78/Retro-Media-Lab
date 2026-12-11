using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    public Span<byte> DmaSoundRam => _soundRam;

    public void NotifyDmaSoundRamWrite(uint address, uint length) => _soundCpu.WriteNotify(address, length);

    public byte SoundRamReadByte(uint address)
    {
        if (_useScsp2)
        {
            address &= SoundCpuRamMask;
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
            address &= SoundCpuRamMask;
            WriteByteWordSwapped(_soundRam, address, value);
            _soundCpu.WriteNotify(address, 1);
            return;
        }

        address &= 0xFFFFF;

        if (_mem4b == 0)
            address &= 0x3FFFF;
        else if (address > 0x7FFFF)
            return;

        WriteByteWordSwapped(_soundRam, address, value);
        _soundCpu.WriteNotify(address, 1);
    }

    public ushort SoundRamReadWord(uint address)
    {
        if (_useScsp2)
        {
            address &= SoundCpuRamMask;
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
            address &= SoundCpuRamMask;
            WriteWordWordSwapped(_soundRam, address, value);
            _soundCpu.WriteNotify(address, 2);
            return;
        }

        address &= 0xFFFFF;

        if (_mem4b == 0)
            address &= 0x3FFFF;
        else if (address > 0x7FFFF)
            return;

        WriteWordWordSwapped(_soundRam, address, value);
        _soundCpu.WriteNotify(address, 2);
    }

    public uint SoundRamReadLong(uint address)
    {
        if (_useScsp2)
        {
            address &= SoundCpuRamMask;
            return ReadLongWordSwapped(_soundRam, address);
        }

        address &= 0xFFFFF;

        if (_mem4b == 0)
            address &= 0x3FFFF;
        else if (address > 0x7FFFF)
            return uint.MaxValue;

        return ReadLongWordSwapped(_soundRam, address);
    }

    public void SoundRamWriteLong(uint address, uint value)
    {
        if (_useScsp2)
        {
            address &= SoundCpuRamMask;
            WriteLongWordSwapped(_soundRam, address, value);
            _soundCpu.WriteNotify(address, 4);
            return;
        }

        address &= 0xFFFFF;

        if (_mem4b == 0)
            address &= 0x3FFFF;
        else if (address > 0x7FFFF)
            return;

        WriteLongWordSwapped(_soundRam, address, value);
        _soundCpu.WriteNotify(address, 4);
    }

}
