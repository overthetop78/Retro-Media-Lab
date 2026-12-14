using RetroMediaLab.Chips.Controllers.Sega.Maple;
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
        var request = new ReadOnlySpan<byte>(DmaBufferIn, (int)ReadCount);
        var response = new Span<byte>(DmaBufferOut, (MapleBusConstants.DmaOutputWordCount - 1) * sizeof(uint));
        byte result = device.Reply(PlayerNumber, (byte)command, request, response, out int length, out bool relay);
        *DmaCountOut = (uint)length;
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
