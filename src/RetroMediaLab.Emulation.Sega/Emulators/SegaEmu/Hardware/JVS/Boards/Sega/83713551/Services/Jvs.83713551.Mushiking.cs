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

internal sealed class Jvs83713551Mushiking(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : Jvs83713551(nodeId, parent, firstPlayer)
{
    private bool _testDown;

    protected override void ReadDigitalIn(ReadOnlySpan<uint> buttons, Span<uint> values)
    {
        base.ReadDigitalIn(buttons, values);
        if ((values[0] & NAOMI_TEST_KEY) == 0)
        {
            values[0] |= NAOMI_START_KEY;
            _testDown = false;
        }
        else if (!_testDown)
        {
            _testDown = true;
            values[0] &= ~NAOMI_TEST_KEY;
        }
        values[0] &= ~NAOMI_RIGHT_KEY;
        values[1] &= ~NAOMI_START_KEY;
    }
}
