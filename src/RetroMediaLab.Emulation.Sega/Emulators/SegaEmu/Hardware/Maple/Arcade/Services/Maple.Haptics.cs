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
