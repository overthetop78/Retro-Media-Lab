using A3000BoardConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Board.Constants.A3000BoardConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Board.Services;

internal partial class A3000Arm3Board
{
    private readonly List<short> _audio = [];
    private readonly double _speakerFilter = 1 - Math.Exp(-2 * Math.PI * A3000BoardConstants.SpeakerFilterHz / A3000BoardConstants.AudioSampleRate);
    private int _audioPhase;
    private double _speakerLeft;
    private double _speakerRight;

    /// <summary>Sortie casque stéréo entrelacée ; la coupure du haut-parleur interne ne coupe pas le casque.</summary>
    public short[] DrainAudio(bool discard = false)
    {
        var samples = discard ? Array.Empty<short>() : _audio.ToArray();
        _audio.Clear();
        return samples;
    }

    private void AdvanceAudio(int masterTicks)
    {
        _audioPhase += masterTicks * A3000BoardConstants.AudioSampleRate;
        if (_audioPhase < A3000BoardConstants.MasterClockHz) return;
        _audioPhase -= A3000BoardConstants.MasterClockHz;
        var (left, right) = _vidc.TakeAudioSample();
        _speakerLeft += _speakerFilter * (left - _speakerLeft);
        _speakerRight += _speakerFilter * (right - _speakerRight);
        _audio.Add((short)Math.Clamp(_speakerLeft, short.MinValue, short.MaxValue));
        _audio.Add((short)Math.Clamp(_speakerRight, short.MinValue, short.MaxValue));
    }
}
