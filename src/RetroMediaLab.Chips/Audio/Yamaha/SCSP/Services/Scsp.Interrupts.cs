namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private void RecalculateSoundInterrupt()
    {
        int pending = _soundInterruptEnable & _soundInterruptPending & 0x7FF;
        int highest = 0;
        for (int bit = 0; bit < 11; bit++)
        {
            int source = 1 << bit;
            if ((pending & source) == 0) continue;
            int levelBit = source > 0x80 ? 0x80 : source;
            int level = ((_soundInterruptLevel0 & levelBit) != 0 ? 1 : 0)
                      | ((_soundInterruptLevel1 & levelBit) != 0 ? 2 : 0)
                      | ((_soundInterruptLevel2 & levelBit) != 0 ? 4 : 0);
            highest = Math.Max(highest, level);
        }
        _soundCpu.SetInterruptLevel(highest);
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
        RecalculateSoundInterrupt();
    }

}
