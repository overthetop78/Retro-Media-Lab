using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    public void StartSoundCpu()
    {
        _soundCpu.Reset();
        _savedSoundCpuCycles = 0;
        _soundCpuRunning = true;
    }

    public void StopSoundCpu()
    {
        _soundCpuRunning = false;
    }

    public void SynchronizeSoundCpu()
    {
        _soundCpu.Sync();
    }

    public void ExecuteSoundCpu(int cycles)
    {
        int newCycles = _savedSoundCpuCycles - cycles;
        if (_soundCpuRunning)
        {
            if (newCycles < 0)
            {
                int cyclesToExecute = -newCycles;
                newCycles += _soundCpu.Execute(cyclesToExecute);
            }
            _savedSoundCpuCycles = newCycles;
        }
    }

    private uint SoundCpuRamMask => _mem4b == 0 ? 0x3FFFFu : 0x7FFFFu;

    private uint SoundCpuDataRamMask => _useScsp2 ? SoundCpuRamMask : 0x7FFFFu;

    private void UpdateSoundCpuFetch()
    {
        if (_mem4b != 0)
        {
            _soundCpu.SetFetch(0x000000, 0x080000, _soundRam);
        }
        else
        {
            _soundCpu.SetFetch(0x000000, 0x040000, _soundRam);
            _soundCpu.SetFetch(0x040000, 0x080000, _soundRam);
            _soundCpu.SetFetch(0x080000, 0x0C0000, _soundRam);
            _soundCpu.SetFetch(0x0C0000, 0x100000, _soundRam);
        }
    }

    public uint SoundCpuReadByte(uint address)
    {
        address &= 0xFFFFFF;
        if (address < 0x100000)
            return T2ReadByte(_soundRam, address & SoundCpuDataRamMask);
        return ReadByte(address);
    }

    public void SoundCpuWriteByte(uint address, uint data)
    {
        address &= 0xFFFFFF;
        if (address < 0x100000)
            T2WriteByte(_soundRam, address & SoundCpuDataRamMask, unchecked((byte)data));
        else
            WriteByteDirect(address, unchecked((byte)data));
    }

    public uint SoundCpuReadWord(uint address)
    {
        address &= 0xFFFFFF;
        if (address < 0x100000)
        {
            uint offset = address & SoundCpuDataRamMask;
            if (offset == _soundRam.Length - 1)
                return BitConverter.IsLittleEndian
                    ? (uint)(_soundRam[^1] | (_soundRam[0] << 8))
                    : (uint)((_soundRam[^1] << 8) | _soundRam[0]);
            return T2ReadWord(_soundRam, offset);
        }
        return ReadWord(address);
    }

    public void SoundCpuWriteWord(uint address, uint data)
    {
        address &= 0xFFFFFF;
        if (address < 0x100000)
        {
            uint offset = address & SoundCpuDataRamMask;
            if (offset == _soundRam.Length - 1)
            {
                _soundRam[^1] = unchecked((byte)(data >> (BitConverter.IsLittleEndian ? 0 : 8)));
                _soundRam[0] = unchecked((byte)(data >> (BitConverter.IsLittleEndian ? 8 : 0)));
                return;
            }
            T2WriteWord(_soundRam, offset, unchecked((ushort)data));
        }
        else
            WriteWordDirect(address, unchecked((ushort)data));
    }

}
