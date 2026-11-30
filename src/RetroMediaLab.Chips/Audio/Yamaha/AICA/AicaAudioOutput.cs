using System.IO;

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

    public static void WritePendingSamples(BinaryWriter writer)
    {
        writer.Write((ushort)_writePosition);
        foreach (short sample in Buffer.AsSpan(0, _writePosition))
            writer.Write(sample);
    }

    public static void ReadPendingSamples(BinaryReader reader)
    {
        int count = reader.ReadUInt16();
        if (count >= Buffer.Length || (count & 1) != 0)
            throw new InvalidDataException("Invalid AICA pending sample count.");

        Span<short> pending = stackalloc short[count];
        for (int i = 0; i < pending.Length; i++)
            pending[i] = reader.ReadInt16();
        pending.CopyTo(Buffer);
        _writePosition = count;
    }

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
