using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed unsafe partial class MapleExternalStatefulPeripheral(
    MapleDeviceType type, IMapleStatefulPeripheral device) : MaplePeripheralBase
{
    public override MapleDeviceType DeviceType => type;


    public override void Dispose()
    {
        try
        {
            (device as IDisposable)?.Dispose();
        }
        finally
        {
            base.Dispose();
        }
    }

    protected override uint Dma(uint command)
    {
        var request = new ReadOnlySpan<byte>(
            DmaBufferIn,
            (int)ReadCount);

        int capacity = checked(
            (int)(DmaBufferOutEnd - DmaBufferOut));

        var response = new Span<byte>(
            DmaBufferOut,
            capacity);

        byte result = device.Reply(
            PlayerNumber,
            (byte)command,
            request,
            response,
            out int length,
            out bool relay);

        if ((uint)length > (uint)capacity
            || (length & MapleFrameConstants.WordAlignmentMask) != 0)
        {
            throw new MapleFrameException(
                MapleFrameDiagnostics.InvalidStatefulPeripheralResponseLength);
        }

        DmaBufferOut += length;
        *DmaCountOut += (uint)length;

        if (relay)
            RelayMapleLink();

        return result;
    }


    public override void Serialize(BinaryWriter writer)
    {
        base.Serialize(writer);
        device.Serialize(writer);
    }


    public override void Deserialize(BinaryReader reader, int version)
    {
        base.Deserialize(reader, version);
        device.Deserialize(reader, version);
    }

}
