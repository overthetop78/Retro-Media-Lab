namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

internal sealed partial class HollyRegisters
{
    [System.Flags]
    private enum RegisterAccess : byte
    {
        None = 0,
        Read = 1,
        Write = 2
    }
}
