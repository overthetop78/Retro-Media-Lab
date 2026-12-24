namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Rtc;

internal sealed partial class AicaRtc
{
    private readonly Func<bool> _rollbackEnabled;
    private uint _writeEnable;
    private uint _realTimeClock;
}
