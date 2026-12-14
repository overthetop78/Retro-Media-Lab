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

internal sealed class JvsNamcoFca : JvsIoBoard
{
    internal JvsNamcoFca(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : base(nodeId, parent, firstPlayer)
    {
        PlayerCount = 1;
        CoinInputCount = 1;
        DigitalInCount = 16;
        OutputCount = 6;
        AnalogCount = 7;
        EncoderCount = 2;
    }

    protected override string Id => "namco ltd.;FCA-1;Ver1.01;JPN,Multipurpose + Rotary Encoder";
}
