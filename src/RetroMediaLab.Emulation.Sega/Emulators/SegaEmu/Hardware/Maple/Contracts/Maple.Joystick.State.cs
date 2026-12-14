using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class PlainJoystickState
{
    internal uint Keys = uint.MaxValue;

    internal readonly byte[] Joy = new byte[(int)PlainJoystickAxis.Count];

    internal readonly byte[] Trigger = new byte[(int)PlainJoystickTrigger.Count];


    internal PlainJoystickState()
    {
        for (int i = 0; i < Joy.Length; i++)
            Joy[i] = 0x80;
        for (int i = 0; i < Trigger.Length; i++)
            Trigger[i] = 0;
    }

}
