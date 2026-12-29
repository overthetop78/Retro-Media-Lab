using RetroMediaLab.Chips.CPU.Motorola.M68000;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn;

internal sealed partial class SaturnScspHost
{
    private readonly Mc68000 _soundCpu;
    private readonly byte[] _soundRam;
    private bool _soundCpuRunning;
    private int _savedSoundCpuCycles;
    public bool UseSoundCpuDynarec
    {
        get => _soundCpu.UseDynarec;
        set => InvokeScsp2Owner(() => _soundCpu.UseDynarec = value);
    }

    public uint ExecuteSoundCycles(uint cycles)
    {
        uint samples = 0;
        while (cycles != 0)
        {
            uint slice = Math.Min(cycles, Chip.CyclesUntilSample);
            ExecuteSoundCpu((int)slice);
            samples += Chip.ExecuteScspCycles(slice);
            cycles -= slice;
        }
        return samples;
    }
    private void StartSoundProcessor()
    {
        _soundCpu.Reset();
        _savedSoundCpuCycles = 0;
        _soundCpuRunning = true;
    }

    private void StopSoundProcessor()
    {
        _soundCpuRunning = false;
    }

    private void SynchronizeSoundProcessor()
    {
        _soundCpu.Synchronize();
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

    private uint SoundCpuRamMask => Chip.SoundMemory.FetchMask;

    private uint SoundCpuDataRamMask => Chip.SoundMemory.DataMask;

    private M68000ReadWindow? GetSoundCpuReadWindow()
    {
        var memory = Chip.SoundMemory;
        return new M68000ReadWindow(0, 0x100000, memory.Ram, memory.DataMask, true);
    }

    private void UpdateSoundCpuFetch()
    {
        if (SoundCpuRamMask == 0x7FFFFu)
        {
            _soundCpu.SetFetch(0x000000, 0x07FFFF, _soundRam);
            _soundCpu.SetFetch(0x080000, 0x0FFFFF, _soundRam);
        }
        else
        {
            _soundCpu.SetFetch(0x000000, 0x03FFFF, _soundRam);
            _soundCpu.SetFetch(0x040000, 0x07FFFF, _soundRam);
            _soundCpu.SetFetch(0x080000, 0x0BFFFF, _soundRam);
            _soundCpu.SetFetch(0x0C0000, 0x0FFFFF, _soundRam);
        }
    }

    private uint SoundCpuReadByte(uint address) => Chip.ReadSoundBusByte(address);
    private uint SoundCpuReadWord(uint address) => Chip.ReadSoundBusWord(address);
    private void SoundCpuWriteByte(uint address, uint value) => Chip.WriteSoundBusByte(address, value);
    private void SoundCpuWriteWord(uint address, uint value) => Chip.WriteSoundBusWord(address, value);
}
