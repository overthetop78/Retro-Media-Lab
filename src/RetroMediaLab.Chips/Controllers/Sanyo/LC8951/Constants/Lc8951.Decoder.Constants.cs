namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private const int DecoderBlocksPerSecond = 75;
    private const int MicrosecondsPerSecond = 1_000_000;
    private const int MonitorInterruptMicroseconds = 2750;
    private const int DataInterruptMicroseconds = 1800;
    private const int Form2InterruptMicroseconds = 1500;
    private const byte StatusCrcOk = 0x80, StatusIllegalSync = 0x40, StatusNoSync = 0x20;
    private const byte StatusLongBlock = 0x10, StatusShortWord = 0x08, StatusShortBlock = 0x04;
    private const byte StatusErasureBlock = 0x02, StatusUncorrectableBlock = 0x01;
    private const byte StatusNoCorrection = 0x04, StatusMode2 = 0x08;
    private const byte StatusCorrectedBlock = 0x20, StatusLongWord = 0x40;
    private const byte RawModeError = 0x0f, RawModeHighBits = 0xf8, RawModeLowBits = 0x07;
    private const int RawModeStatusShift = 4;
    private const byte RawFormError = 0x02, RawForm2 = 0x01;
    private const byte DecoderSyncStatusMask = StatusIllegalSync | StatusNoSync | StatusLongBlock | StatusShortWord | StatusShortBlock;
    private const int Mode1EdcStart = 0;
    private const byte Mode2TrackMode = 2;
    private const int DecoderCrystalFrequency = 16_934_400;
    private const int SerialWordCrystalClocks = 192;
}
