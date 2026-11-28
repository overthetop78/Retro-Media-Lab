namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

public static class AicaAudioOutput
{
    public delegate void SubmitSamples(ReadOnlySpan<short> stereoSamples);

    private const int FramesPerBlock = 512;
    private static readonly short[] Buffer = new short[FramesPerBlock * 2];
    private static int _writePosition;
    private static SubmitSamples? _submit;

    public static void Bind(SubmitSamples? submit)
    {
        _submit = submit;
        Reset();
    }

    public static void Reset() => _writePosition = 0;

    internal static void WriteSample(short right, short left)
    {
        float gain = AicaConfiguration.VolumeScale;
        Buffer[_writePosition++] = (short)(left * gain);
        Buffer[_writePosition++] = (short)(right * gain);
        if (_writePosition == Buffer.Length)
        {
            try
            {
                _submit?.Invoke(Buffer);
            }
            finally
            {
                _writePosition = 0;
            }
        }
    }
}
