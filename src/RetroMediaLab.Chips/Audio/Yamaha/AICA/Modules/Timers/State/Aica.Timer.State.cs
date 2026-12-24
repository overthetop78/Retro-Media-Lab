namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Timers;

internal sealed unsafe partial class AicaTimer
{
    private AicaTimerData* _data;
    private AicaInterruptInfo* _armPending;
    private AicaInterruptInfo* _mainPending;
    private uint _id;
    internal int SamplesUntilTick;
    internal uint SamplesPerTick;
}
