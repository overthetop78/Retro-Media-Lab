using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleHaptics
{
    internal static IMapleForceFeedback? Driver { get; set; }


    internal static void SetSpring(int port, float saturation, float speed) => Driver?.SetSpring(port, saturation, speed);


    internal static void SetTorque(int port, float torque) => Driver?.SetTorque(port, torque);


    internal static void SetDamper(int port, float positive, float negative) => Driver?.SetDamper(port, positive, negative);


    internal static void SetSine(int port, float magnitude, float frequency, int durationMilliseconds) =>
        Driver?.SetSine(port, magnitude, frequency, durationMilliseconds);


    internal static void StopAll(int port) => Driver?.StopAll(port);

}
