using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;
namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private uint SoundRamMask => _mem4b == 0 ? 0x3FFFFu : 0x7FFFFu;
    private uint SoundDataRamMask => _useScsp2 ? SoundRamMask : 0x7FFFFu;
    public ScspSoundMemory SoundMemory => new(_soundRam, SoundRamMask, SoundDataRamMask);
    public int SoundInterruptLevel { get; private set; }
    public uint CyclesUntilSample => 256u - _scspSampleTimer;

    private void SetSoundInterrupt(int level)
    {
        SoundInterruptLevel = level;
        _registers.SoundInterruptChanged?.Invoke(level);
    }

    private void NotifySoundMemoryMappingChanged() => _registers.SoundMemoryMappingChanged?.Invoke();
    private void NotifySoundMemoryWrite(uint address, uint length) => _registers.SoundMemoryWritten?.Invoke(address, length);
    public uint ReadSoundBusByte(uint address)
    {
        address &= 0xFFFFFF;
        if (address < 0x100000)
            return ReadByteWordSwapped(_soundRam, address & SoundDataRamMask);
        return ReadByte(address);
    }

    public void WriteSoundBusByte(uint address, uint data)
    {
        address &= 0xFFFFFF;
        if (address < 0x100000)
            WriteByteWordSwapped(_soundRam, address & SoundDataRamMask, unchecked((byte)data));
        else
            WriteByteDirect(address, unchecked((byte)data));
    }

    public uint ReadSoundBusWord(uint address)
    {
        address &= 0xFFFFFF;
        if (address < 0x100000)
        {
            uint offset = address & SoundDataRamMask;
            if (offset == _soundRam.Length - 1)
                return BitConverter.IsLittleEndian
                    ? (uint)(_soundRam[^1] | (_soundRam[0] << 8))
                    : (uint)((_soundRam[^1] << 8) | _soundRam[0]);
            return ReadWordWordSwapped(_soundRam, offset);
        }
        return ReadWord(address);
    }

    public void WriteSoundBusWord(uint address, uint data)
    {
        address &= 0xFFFFFF;
        if (address < 0x100000)
        {
            uint offset = address & SoundDataRamMask;
            if (offset == _soundRam.Length - 1)
            {
                _soundRam[^1] = unchecked((byte)(data >> (BitConverter.IsLittleEndian ? 0 : 8)));
                _soundRam[0] = unchecked((byte)(data >> (BitConverter.IsLittleEndian ? 8 : 0)));
                return;
            }
            WriteWordWordSwapped(_soundRam, offset, unchecked((ushort)data));
        }
        else
            WriteWordDirect(address, unchecked((ushort)data));
    }

}
