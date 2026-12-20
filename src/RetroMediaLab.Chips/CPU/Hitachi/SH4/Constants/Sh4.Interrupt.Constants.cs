namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public sealed partial class Sh4Machine
{
    private const int ExternalInterruptLevel6 = 6;
    private const int ExternalInterruptLevel4 = 4;
    private const int ExternalInterruptLevel2 = 2;
}

internal sealed partial class Sh4Interrupts
{
    private const string BlockedExceptionError = "Fatal: SH4 exception {0} at {1:X8} when blocked (PC={2:X8}, SR={3:X8}, SPC={4:X8})";
}
