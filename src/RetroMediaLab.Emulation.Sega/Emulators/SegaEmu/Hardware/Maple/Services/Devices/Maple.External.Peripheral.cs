using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class MapleExternalPeripheral(
    MapleDeviceType type, MaplePeripheralCommand handler, Func<int, bool>? samplePosition) : MaplePeripheralBase
{
    public override MapleDeviceType DeviceType => type;

    public override bool GetLightGunPosition() => samplePosition?.Invoke(PlayerNumber) ?? false;


    protected override uint Dma(uint command)
    {
        Span<byte> payload = stackalloc byte[byte.MaxValue * sizeof(uint)];
        byte result = handler(PlayerNumber, (byte)command, payload, out int length);
        WBytes(payload[..length]);
        return result;
    }

}
