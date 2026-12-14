using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed unsafe partial class MapleExternalRawPeripheral(MapleDeviceType type, MaplePeripheralFrame handler) : MapleDevice
{
    public override MapleDeviceType DeviceType => type;


    public override uint RawDma(uint* input, uint inputLength, uint* output) =>
        (uint)handler(PlayerNumber, new ReadOnlySpan<uint>(input, (int)(inputLength / sizeof(uint))),
            new Span<uint>(output, MapleBusConstants.DmaOutputWordCount));

}
