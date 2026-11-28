namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

internal interface IMapleMicrophoneCapture
{
    void Start(int sampleRate);
    void Stop();
    int ReadPcm16(Span<byte> destination);
}

internal interface IMapleForceFeedback
{
    void SetSpring(int port, float saturation, float speed);
    void SetTorque(int port, float torque);
    void SetDamper(int port, float positive, float negative);
    void SetSine(int port, float magnitude, float frequency, int durationMilliseconds);
    void StopAll(int port);
}

internal static class MapleAudioRecording
{
    internal static IMapleMicrophoneCapture? Capture { get; set; }

    internal static void Start(bool eightKhz) => Capture?.Start(eightKhz ? 8000 : 11025);

    internal static void Stop() => Capture?.Stop();

    internal static uint Record(Span<byte> data, uint sampleCount)
    {
        int maxSamples = (int)Math.Min(sampleCount, (uint)(data.Length / sizeof(short)));
        if (maxSamples == 0 || Capture is not { } capture)
            return 0;
        return (uint)Math.Clamp(capture.ReadPcm16(data[..(maxSamples * sizeof(short))]), 0, maxSamples);
    }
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
