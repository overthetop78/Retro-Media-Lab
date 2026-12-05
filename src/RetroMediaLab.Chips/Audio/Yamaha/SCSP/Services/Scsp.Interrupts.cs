using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private void TriggerSoundInterrupt(int id)
    {
        int level = 0;
        if (id > 0x80)
            id = 0x80;
        if ((_soundInterruptLevel0 & id) != 0)
            level |= 1;
        if ((_soundInterruptLevel1 & id) != 0)
            level |= 2;
        if ((_soundInterruptLevel2 & id) != 0)
            level |= 4;
        _soundCpu.SetInterruptLevel(level);
    }

    private void CheckSoundInterrupts(int mask)
    {
        for (int i = 0; i < 11; i++)
        {
            int id = 1 << i;
            if (_useScsp2)
            {
                if ((id & mask & _soundInterruptEnable & _soundInterruptPending) != 0)
                    SoundInterrupt(id);
            }
            else if ((id & mask & _soundInterruptEnable & _soundInterruptPending) != 0)
            {
                TriggerSoundInterrupt(id);
            }
        }
    }

    private void CheckMainInterrupts(int mask)
    {
        for (int i = 0; i < 11; i++)
        {
            int id = 1 << i;
            if (_useScsp2)
            {
                if ((id & mask & _mainInterruptEnable & _mainInterruptPending) != 0)
                    MainInterrupt(id);
            }
            else if ((_mainInterruptEnable & id) != 0 && (_mainInterruptPending & id) != 0)
            {
                _registers.SendMainInterrupt();
            }
        }
    }

    private void MainInterrupt(int id)
    {
        _mainInterruptPending |= id;
        if ((_mainInterruptEnable & id) != 0)
        {
            _registers.SendMainInterrupt();
        }
    }

    private void SoundInterrupt(int id)
    {
        _soundInterruptPending |= id;
        if ((_soundInterruptEnable & id) != 0)
            TriggerSoundInterrupt(id);
    }

}
