using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal interface IMapleForceFeedback
{
    void SetSpring(int port, float saturation, float speed);
    void SetTorque(int port, float torque);
    void SetDamper(int port, float positive, float negative);
    void SetSine(int port, float magnitude, float frequency, int durationMilliseconds);
    void StopAll(int port);
}
