using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleDeviceType;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDevices;
using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class MapleAtomiswaveLightGun : MapleLightGun
{
    protected override uint TransformKeyCode(uint keyCode)
    {
        MutualExclusion(ref keyCode, (uint)(AtomiswaveKey.Up | AtomiswaveKey.Down));
        MutualExclusion(ref keyCode, (uint)(AtomiswaveKey.Left | AtomiswaveKey.Right));
        return (keyCode & (uint)AtomiswaveKey.Trigger) == 0 ? ~(uint)AtomiswaveKey.Button0 : uint.MaxValue;
    }

}
