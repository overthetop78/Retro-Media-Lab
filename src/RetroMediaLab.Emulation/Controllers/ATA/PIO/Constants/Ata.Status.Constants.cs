namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants;

public static partial class AtaConstants
{
    public const byte Busy = 0x80;
    public const byte Ready = 0x40;
    public const byte WriteFault = 0x20;
    public const byte SeekComplete = 0x10;
    public const byte DataRequest = 0x08;
    public const byte Error = 0x01;
    public const byte IdleStatus = Ready | SeekComplete;
    public const byte AbortError = 0x04;
    public const byte IdNotFound = 0x10;
    public const byte Uncorrectable = 0x40;
    public const byte DiagnosticPassed = 0x01;
}
