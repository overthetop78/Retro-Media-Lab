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

internal sealed partial class MapleAtomiswaveController : MapleSegaController
{
    protected override uint GetCapabilities() => 0xff663f00;


    protected override ushort GetButtonState(PlainJoystickState state)
    {
        uint keyCode = state.Keys;
        MutualExclusion(ref keyCode, (uint)(AtomiswaveKey.Up | AtomiswaveKey.Down));
        MutualExclusion(ref keyCode, (uint)(AtomiswaveKey.Left | AtomiswaveKey.Right));
        return (ushort)(keyCode | (uint)AtomiswaveKey.Trigger);
    }


    protected override uint GetAnalogAxis(int index, PlainJoystickState state)
        => index < 2 || index > 5 ? 0x80u : state.Joy[index - 2];

}
