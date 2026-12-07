namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private ulong SerialTransmissionClocks
    {
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        get => (ulong)(32 * (_io[1] + 1) * 10 * (1 << ((_io[0] & 3) * 2)));
    }
}
