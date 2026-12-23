using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using System.IO;

using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Emulation.Sega.Common.Constants;
using RetroMediaLab.Emulation.Sega.Common.Exceptions;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastAudioOutput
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
            throw new InvalidDataException(ExceptionText.Get(CoreErrorResourceKeys.DreamcastAudioInvalidPendingSampleCount));

        Span<short> pending = stackalloc short[count];
        for (int i = 0; i < pending.Length; i++)
            pending[i] = reader.ReadInt16();
        pending.CopyTo(Buffer);
        _writePosition = count;
    }

    private void ReceiveAicaSample(short left, short right)
    {
        if (_settings.Input.FastForwardMode)
            return;

        int beep = _vmuAudio.ReadToneSample();
        if (beep != 0)
        {
            left = (short)Math.Clamp(left + beep, short.MinValue, short.MaxValue);
            right = (short)Math.Clamp(right + beep, short.MinValue, short.MaxValue);
        }
        Buffer[_writePosition++] = left;
        Buffer[_writePosition++] = right;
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
