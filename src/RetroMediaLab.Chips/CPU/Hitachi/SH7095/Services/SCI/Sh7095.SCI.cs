namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private ulong _serialReady;

    public Action<byte>? SerialTransmitted { get; set; }
}
