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

internal abstract unsafe partial class JvsIoBoard
{

    private void InitMappings()
    {
        Array.Clear(_p1Mapping);
        Array.Clear(_p2Mapping);
        for (int i = 0; i < _currentMapping.Length; i++)
            _currentMapping[i] = 1u << i;
        if (MapleArcadeDevices.Devices?.Inputs is not { } game)
            return;
        for (int i = 0; i < game.Buttons.Length && game.Buttons[i].Source != 0; i++)
        {
            var button = game.Buttons[i];
            int index = 0;
            for (; index < 32; index++)
                if (1u << index == button.Source)
                    break;
            Sh4Machine.Verify(index < 32);
            _p1Mapping[index] = button.P1Target;
            _p2Mapping[index] = button.P2Target;
            if (button.Target != 0)
                _currentMapping[index] = button.Target;
            else if (_p1Mapping[index] != 0 || _p2Mapping[index] != 0)
                _currentMapping[index] = 0;
        }
    }

}
