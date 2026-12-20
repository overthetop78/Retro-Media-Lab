namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants;

internal static partial class Sh7095Constants
{
    public const int DmaChannelCount = 2;
    internal const int DmaChannelRegisterBase = 0x180;
    internal const int DmaChannelRegisterStride = 0x10;
    internal const int DmaDestinationRegisterOffset = 4;
    internal const int DmaCountRegisterOffset = 8;
    internal const int DmaControlRegisterOffset = 12;
    internal const int DmaOperationRegisterOffset = 0x1b0;
    internal const int DmaOperationLowByteOffset = DmaOperationRegisterOffset + 3;

}
