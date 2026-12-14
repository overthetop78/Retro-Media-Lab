using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public abstract unsafe partial class MapleHostedPeripheral(MapleDeviceType type) : MaplePeripheralBase
{
    public sealed override MapleDeviceType DeviceType => type;

    protected sealed override void OnSetup() => Initialize();

    public sealed override bool LinkStatus() => IsLinkReady();

    public sealed override ReadOnlyMemory<byte>? GetData() => GetPersistentData();


    public sealed override void Serialize(BinaryWriter writer)
    {
        base.Serialize(writer);
        WriteState(writer);
    }


    public sealed override void Deserialize(BinaryReader reader, int version)
    {
        base.Deserialize(reader, version);
        ReadState(reader, version);
    }


    protected virtual void Initialize() { }

    protected virtual bool IsLinkReady() => true;

    protected virtual ReadOnlyMemory<byte>? GetPersistentData() => null;

    protected virtual void WriteState(BinaryWriter writer) { }

    protected virtual void ReadState(BinaryReader reader, int version) { }


    protected bool HasPhysicalLink => MapleLink.GetMapleLink(BusId, BusPort) is not null;

    protected bool IsPhysicalLinkConnected => MapleLink.GetMapleLink(BusId, BusPort)?.IsConnected ?? false;


    protected void SendPhysicalFrame(in MapleMessage request) =>
        MapleLink.GetMapleLink(BusId, BusPort)?.Send(request);


    protected bool ExchangePhysicalFrame(in MapleMessage request, out MapleMessage response)
    {
        response = default;
        return MapleLink.GetMapleLink(BusId, BusPort)?.SendReceive(request, out response) ?? false;
    }


    protected bool HandlePhysicalError(in MapleMessage request) =>
        MapleLink.GetMapleLink(BusId, BusPort)?.HandleGetLastError(request) ?? false;

}
