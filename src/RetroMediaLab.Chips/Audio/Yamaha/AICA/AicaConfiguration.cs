namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static class AicaConfiguration
{
    internal static bool DspEnabled { get; set; }
    internal static bool VmuSound { get; set; }
    internal static float VolumeScale { get; private set; } = 1f;

    internal static void SetVolume(int value)
    {
        VolumeScale = Math.Min(MathF.Exp(4.605f * value / 100f) / 100f, 1f);
        if (value < 10)
            VolumeScale *= value / 10f;
    }
}
