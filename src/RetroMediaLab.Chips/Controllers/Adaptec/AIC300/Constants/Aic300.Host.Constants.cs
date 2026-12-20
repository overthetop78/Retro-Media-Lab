namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants;

internal static class Aic300HostConstants
{
    public const byte HostArbitrate = 0x01;
    public const byte HostInputEnable = 0x04;
    public const byte HostOutputEnable = 0x08;
    public const byte HostSelectInput = 0x10;
    public const byte HostBusyInput = 0x20;
    public const byte HostSelectOutput = 0x40;
    public const byte HostBusyOutput = 0x80;
    internal const byte HostOutputLatches = HostInputEnable | HostOutputEnable | HostSelectOutput | HostBusyOutput;
    internal const byte HostDrivenOutputs = HostOutputEnable | HostSelectOutput | HostBusyOutput;
    internal const uint HostArbitrationNanoseconds = 100;
}
