using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using System.IO;

using RetroMediaLab.Chips.Audio.Yamaha.AICA;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastAudioOutput
{
    public delegate void SubmitSamples(ReadOnlySpan<short> stereoSamples);

    private const int FramesPerBlock = 512;
    private static readonly short[] Buffer = new short[FramesPerBlock * 2];
    private static int _writePosition;
    private static SubmitSamples? _submit;

    public static void Bind(SubmitSamples? submit)
    {
        _submit = submit;
        global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.AicaChip.SampleOutput = submit is null ? null : ReceiveAicaSample;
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

    internal static float VolumeScale { get; private set; } = 1f;
    internal static void SetVolume(int value)
    {
        VolumeScale = Math.Min(MathF.Exp(4.605f * value / 100f) / 100f, 1f);
        if (value < 10) VolumeScale *= value / 10f;
    }

    private static void ReceiveAicaSample(short left, short right)
    {
#if LIBRETRO
        if (DreamcastSettings.Aica.MuteAudio)
#else
        if (DreamcastSettings.Input.FastForwardMode || DreamcastSettings.Aica.MuteAudio)
#endif
            return;

        int beep = DreamcastMapleVmu.ReadToneSample();
        WriteSample((short)Math.Clamp(right + beep, short.MinValue, short.MaxValue),
            (short)Math.Clamp(left + beep, short.MinValue, short.MaxValue));
    }

    internal static void WriteSample(short right, short left)
    {
        float gain = VolumeScale;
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
