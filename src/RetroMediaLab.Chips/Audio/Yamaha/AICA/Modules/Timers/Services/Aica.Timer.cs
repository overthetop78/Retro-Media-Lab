using System.IO;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Timers;

internal sealed unsafe partial class AicaTimer
{
    internal void Init(byte* registerBase, uint timer)
    {
        _data = (AicaTimerData*)&registerBase[Aica.TIMER_A + timer * TimerRegisterStride];
        _armPending = (AicaInterruptInfo*)(registerBase + Aica.SCIPD_addr);
        _mainPending = (AicaInterruptInfo*)(registerBase + Aica.MCIPD_addr);
        _id = timer;
        SamplesPerTick = 1u << _data->Mode;
        SamplesUntilTick = (int)SamplesPerTick;
    }

    internal void StepOneSample()
    {
        if (--SamplesUntilTick != 0)
            return;
        SamplesUntilTick = (int)SamplesPerTick;
        _data->Count = unchecked((byte)(_data->Count + 1));
        if (_data->Count != 0)
            return;
        uint bit = 1u << (FirstTimerInterruptBit + (int)_id);
        _armPending->Full |= bit;
        _mainPending->Full |= bit;
    }

    internal void RegisterWrite()
    {
        uint newStep = 1u << _data->Mode;
        if (newStep != SamplesPerTick)
        {
            SamplesPerTick = newStep;
            SamplesUntilTick = (int)SamplesPerTick;
        }
    }

    internal void RestorePhase(int samplesUntilTick, uint samplesPerTick)
    {
        if (samplesPerTick == 0 || samplesPerTick > MaximumSamplesPerTick
            || (samplesPerTick & (samplesPerTick - 1)) != 0
            || samplesUntilTick < 1 || samplesUntilTick > samplesPerTick
            || samplesPerTick != (1u << _data->Mode))
            throw new InvalidDataException();
        SamplesUntilTick = samplesUntilTick;
        SamplesPerTick = samplesPerTick;
    }
}
