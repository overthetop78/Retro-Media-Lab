using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using System.IO;

using RetroMediaLab.Chips.Audio.Yamaha.AICA;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastAudioOutput
{
    public delegate void SubmitSamples(ReadOnlySpan<short> stereoSamples);

    private readonly AicaMachine _aica;
    private readonly DreamcastSettings _settings;
    private readonly MapleVmuAudio _vmuAudio;
    internal DreamcastAudioOutput(AicaMachine aica, DreamcastSettings settings, MapleVmuAudio vmuAudio)
    {
        _aica = aica;
        _settings = settings;
        _vmuAudio = vmuAudio;
    }

    private const int FramesPerBlock = 512;
    private readonly short[] Buffer = new short[FramesPerBlock * 2];
    private int _writePosition;
    private SubmitSamples? _submit;

    public void Bind(SubmitSamples? submit)
    {
        _submit = submit;
        _aica.SampleOutput = submit is null ? null : ReceiveAicaSample;
        Reset();
    }

    public void Reset() => _writePosition = 0;

    public void WritePendingSamples(BinaryWriter writer)
    {
        writer.Write((ushort)_writePosition);
        foreach (short sample in Buffer.AsSpan(0, _writePosition))
            writer.Write(sample);
    }

    public void ReadPendingSamples(BinaryReader reader)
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

    internal float VolumeScale { get; private set; } = 1f;
    internal void SetVolume(int value)
    {
        VolumeScale = Math.Min(MathF.Exp(4.605f * value / 100f) / 100f, 1f);
        if (value < 10) VolumeScale *= value / 10f;
    }

    private void ReceiveAicaSample(short left, short right)
    {
#if LIBRETRO
        if (_settings.Aica.MuteAudio)
#else
        if (_settings.Input.FastForwardMode || _settings.Aica.MuteAudio)
#endif
            return;

        int beep = _vmuAudio.ReadToneSample();
        WriteSample((short)Math.Clamp(right + beep, short.MinValue, short.MaxValue),
            (short)Math.Clamp(left + beep, short.MinValue, short.MaxValue));
    }

    internal void WriteSample(short right, short left)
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
