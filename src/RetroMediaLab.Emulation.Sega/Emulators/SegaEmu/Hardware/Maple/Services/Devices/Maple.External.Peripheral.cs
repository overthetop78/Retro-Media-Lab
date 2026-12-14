namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class MapleExternalPeripheral(
    MapleDeviceType type, MaplePeripheralCommand handler, Func<int, bool>? samplePosition) : MaplePeripheralBase
{
    public override MapleDeviceType DeviceType => type;

    public override bool GetLightGunPosition() => samplePosition?.Invoke(PlayerNumber) ?? false;

    protected override unsafe uint Dma(uint command)
    {
        int capacity = checked(
            (int)(DmaBufferOutEnd - DmaBufferOut));

        Span<byte> payload =
            new Span<byte>(DmaBufferOut, capacity);

        byte result = handler(
            PlayerNumber,
            (byte)command,
            payload,
            out int length);

        if ((uint)length > (uint)capacity
            || (length & MapleFrameConstants.WordAlignmentMask) != 0)
        {
            throw new MapleFrameException(
                MapleFrameDiagnostics.InvalidExternalPeripheralResponseLength);
        }

        DmaBufferOut += length;
        *DmaCountOut += (uint)length;

        return result;
    }

}
