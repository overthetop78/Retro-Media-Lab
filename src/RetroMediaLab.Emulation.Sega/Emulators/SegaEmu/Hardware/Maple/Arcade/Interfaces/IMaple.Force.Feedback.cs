namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal interface IMapleForceFeedback
{
    void SetSpring(int port, float saturation, float speed);
    void SetTorque(int port, float torque);
    void SetDamper(int port, float positive, float negative);
    void SetSine(int port, float magnitude, float frequency, int durationMilliseconds);
    void StopAll(int port);
}
