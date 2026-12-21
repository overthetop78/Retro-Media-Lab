namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class MapleHaptics
{
    internal IMapleForceFeedback? Driver { get; set; }


    internal void SetSpring(int port, float saturation, float speed) => Driver?.SetSpring(port, saturation, speed);


    internal void SetTorque(int port, float torque) => Driver?.SetTorque(port, torque);


    internal void SetDamper(int port, float positive, float negative) => Driver?.SetDamper(port, positive, negative);


    internal void SetSine(int port, float magnitude, float frequency, int durationMilliseconds) =>
        Driver?.SetSine(port, magnitude, frequency, durationMilliseconds);


    internal void StopAll(int port) => Driver?.StopAll(port);

}
