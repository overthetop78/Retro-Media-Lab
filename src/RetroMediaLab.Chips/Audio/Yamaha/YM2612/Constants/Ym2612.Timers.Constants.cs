namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private const uint SpecialChannelModeMask = 0xC0u;
    private const int CsmKeyOffMask = 2;
    private const int TimerAMaximumRegister = 1023;
    private const int TimerAMinimumPeriod = 1;
    private const int TimerAMaximumPeriod = 1024;
    private const int TimerBMaximumRegister = 255;
    private const int TimerBMinimumPeriod = 16;
    private const int TimerBMaximumPeriod = 4096;
    private const int TimerBPeriodMask = TimerBMinimumPeriod - 1;
    private const int TimerStatusResetMask = 0x30;
    private const uint TimerALoadMask = 1u;
    private const uint TimerBLoadMask = 2u;
    private const uint TimerAStatusEnableMask = 4u;
    private const uint TimerBStatusEnableMask = 8u;
    private const byte TimerAStatusFlag = 1;
    private const byte TimerBStatusFlag = 2;
    private const uint CsmModeValue = 0x80u;
    private const byte CsmKeyOnMask = 1;
    private const int StatusResetShift = 4;
}
