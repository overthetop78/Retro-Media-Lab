using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDevices;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;

internal sealed class JvsNamcoFcb : JvsIoBoard
{
    internal JvsNamcoFcb(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : base(nodeId, parent, firstPlayer)
    {
        PlayerCount = 1;
        CoinInputCount = 2;
        DigitalInCount = 16;
        OutputCount = 6;
        LightGunCount = 1;
        AnalogCount = 7;
        EncoderCount = 2;
    }

    protected override string Id => "namco ltd.;FCB;Ver1.0;JPN,Touch Panel & Multipurpose";

    protected override ushort ReadAnalogAxis(int player, int axis, bool inverted)
    {
        if (InitInProgress)
            return 0;
        var position = MapleConfiguration.InputState[Math.Min(player, MapleConfiguration.InputState.Length - 1)].AbsolutePosition;
        return position.X < 0 || position.X > 639 || position.Y < 0 || position.Y > 479 ? (ushort)0 : (ushort)0x8000;
    }
}
