using RetroMediaLab.Chips.Controllers.Sega.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed unsafe partial class MapleExternalRawPeripheral(
    MapleDeviceType type,
    MaplePeripheralFrame handler) : MapleDevice
{
    public override MapleDeviceType DeviceType => type;

    public override uint RawDma(
        uint* input,
        uint inputLength,
        uint* output)
    {
        const uint capacity =
            HollyMapleDma.DmaOutputWordCount * sizeof(uint);

        if (output == null)
            throw new ArgumentNullException(nameof(output));

        if (input == null
            || inputLength < sizeof(uint)
            || inputLength > capacity
            || (inputLength & MapleFrameConstants.WordAlignmentMask) != 0)
        {
            output[0] = uint.MaxValue;
            return sizeof(uint);
        }

        int length = handler(
            PlayerNumber,
            new ReadOnlySpan<uint>(
                input, (int)(inputLength / sizeof(uint))),
            new Span<uint>(
                output, HollyMapleDma.DmaOutputWordCount));

        if ((uint)length > capacity || (length & MapleFrameConstants.WordAlignmentMask) != 0)
        {
            output[0] = uint.MaxValue;
            return sizeof(uint);
        }

        return (uint)length;
    }
}
