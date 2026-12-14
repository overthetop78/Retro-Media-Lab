using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDevices;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal abstract unsafe partial class MapleBaseMie
{
    protected virtual void FirmwareLoaded(uint hash) { }

}

internal abstract unsafe partial class MapleBaseMie
{
    private static byte[]? _firmwareRam;

    private static readonly byte[] JvsId = new byte[56];

}

internal sealed unsafe partial class MapleMieImpl
{

    protected override void FirmwareLoaded(uint hash)
    {
        _hotd2p = hash == 0xa6784e26;
        _crazyMode = hash is 0xa7c50459 or 0xae841e36 || _hotd2p;
        for (int i = 0; i < 32; i++)
            _repeatRequests[i, 0] = 0;
    }

}
