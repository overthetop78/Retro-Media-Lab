namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;
public sealed partial class Smpc
{
    private const uint RegisterAddressMask = 0x7f;
    internal const int RegisterByteShift = 1;
    internal const int CommandRegisterIndex = 15;
    internal const int OutputRegisterIndex = 16;
    internal const int OutputRegisterCount = 32;
    internal const int StatusRegisterIndex = 48;
    internal const int StatusFlagRegisterIndex = 49;
    internal const int PortDataRegisterIndex = 58;
    internal const int DataDirectionRegisterIndex = 60;
    internal const int IoSelectRegisterIndex = 62;
    internal const int ExternalLatchRegisterIndex = 63;
    private const uint RegisterOddAddressBit = 1;
    private const uint InputAddressStart = 0x01;
    private const uint InputAddressEnd = 0x0D;
    private const uint CommandAddress = 0x1F;
    private const uint OutputAddressStart = 0x21;
    private const uint StatusAddress = 0x61;
    private const uint StatusFlagAddress = 0x63;
    private const uint Port1Address = 0x75;
    private const uint Port2Address = 0x77;
    private const uint Direction1Address = 0x79;
    private const uint Direction2Address = 0x7B;
    private const uint IoSelectAddress = 0x7D;
    private const uint ExternalLatchAddress = 0x7F;
    private const byte StatusFlagSetMask = 1;
    private const byte Port1SelectBit = 1, Port2SelectBit = 2;
    private const byte PortSelectMask = 3;
}
