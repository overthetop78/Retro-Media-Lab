namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

internal interface IMapleForceFeedback
{
    void SetSpring(int port, float saturation, float speed);
    void SetTorque(int port, float torque);
    void SetDamper(int port, float positive, float negative);
    void SetSine(int port, float magnitude, float frequency, int durationMilliseconds);
    void StopAll(int port);
}

internal static class MapleHaptics
{
    internal static IMapleForceFeedback? Driver { get; set; }

    internal static void SetSpring(int port, float saturation, float speed) => Driver?.SetSpring(port, saturation, speed);

    internal static void SetTorque(int port, float torque) => Driver?.SetTorque(port, torque);

    internal static void SetDamper(int port, float positive, float negative) => Driver?.SetDamper(port, positive, negative);

    internal static void SetSine(int port, float magnitude, float frequency, int durationMilliseconds) =>
        Driver?.SetSine(port, magnitude, frequency, durationMilliseconds);

    internal static void StopAll(int port) => Driver?.StopAll(port);
}

internal static class MapleNetworkOutput
{
    internal static Action<string, int>? Publish { get; set; }

    internal static void Output(string name, int value) => Publish?.Invoke(name, value);
}
