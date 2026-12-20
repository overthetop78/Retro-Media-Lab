using RetroMediaLab.Chips.Video.VLSI.VL86C310.Enums;
using RetroMediaLab.Chips.Video.VLSI.VL86C310.Interfaces;
using Vl86C310Constants = RetroMediaLab.Chips.Video.VLSI.VL86C310.Constants.Vl86C310Constants;

namespace RetroMediaLab.Chips.Video.VLSI.VL86C310.Services;

public sealed partial class Vl86C310
{
    private static readonly short[] SoundDac = CreateSoundDac();
    private readonly byte[] _stereo = new byte[Vl86C310Constants.StereoChannels];
    private uint _soundWord;
    private int _soundWordBytes;
    private byte _soundHeld;
    private int _soundChannel;
    private int _soundRemaining;
    private int _soundLeft;
    private int _soundRight;
    private long _audioLeftArea;
    private long _audioRightArea;
    private long _audioClocks;

    private int SoundPeriod => ((int)(Register(Vl86C310Register.SoundFrequency) & Vl86C310Constants.SoundFrequencyMask) + Vl86C310Constants.SoundPeriodOffset) * Vl86C310Constants.SoundClockDivider;

    private void ResetSound()
    {
        Array.Clear(_stereo);
        _soundWord = 0;
        _soundWordBytes = _soundHeld = 0;
        _soundChannel = _soundLeft = _soundRight = 0;
        _soundRemaining = SoundPeriod;
        _audioLeftArea = _audioRightArea = _audioClocks = 0;
    }

    private void AdvanceSound(int clocks)
    {
        while (clocks > 0)
        {
            var elapsed = Math.Min(clocks, _soundRemaining);
            _audioLeftArea += (long)_soundLeft * elapsed;
            _audioRightArea += (long)_soundRight * elapsed;
            _audioClocks += elapsed;
            _soundRemaining -= elapsed;
            clocks -= elapsed;
            if (_soundRemaining != 0) continue;
            SampleSound();
            _soundRemaining = SoundPeriod;
        }
    }

    private void SampleSound()
    {
        if (_soundWordBytes == 0 && _soundFifo.TryTake(out _soundWord)) _soundWordBytes = sizeof(uint);
        if (_soundWordBytes > 0)
        {
            _soundHeld = (byte)_soundWord;
            _soundWord >>= Vl86C310Constants.ByteBits;
            _soundWordBytes--;
        }
        if (_soundFifo.Count == 0) SoundDmaRequest = true;
        var sample = SoundDac[_soundHeld];
        var position = _stereo[_soundChannel];
        _soundLeft = sample * Vl86C310Constants.LeftStereoWeights[position] * Vl86C310Constants.SoundDeglitchNumerator / (Vl86C310Constants.StereoDivisor * Vl86C310Constants.SoundDeglitchDivisor);
        _soundRight = sample * Vl86C310Constants.RightStereoWeights[position] * Vl86C310Constants.SoundDeglitchNumerator / (Vl86C310Constants.StereoDivisor * Vl86C310Constants.SoundDeglitchDivisor);
        _soundChannel = (_soundChannel + 1) & (Vl86C310Constants.StereoChannels - 1);
    }

    /// <summary>Intègre les créneaux multiplexés, plutôt que d'échantillonner une seule voie.</summary>
    public (short Left, short Right) TakeAudioSample()
    {
        if (_audioClocks == 0) return ((short)_soundLeft, (short)_soundRight);
        var sample = ((short)(_audioLeftArea / _audioClocks), (short)(_audioRightArea / _audioClocks));
        _audioLeftArea = _audioRightArea = _audioClocks = 0;
        return sample;
    }

    private static short[] CreateSoundDac()
    {
        var table = new short[byte.MaxValue + 1];
        for (var code = 0; code < table.Length; code++)
        {
            var point = (code >> Vl86C310Constants.SoundPointShift) & Vl86C310Constants.SoundPointMask;
            var chord = code >> Vl86C310Constants.SoundChordShift;
            var magnitude = (1 << (chord + Vl86C310Constants.SoundChordBase)) - (1 << Vl86C310Constants.SoundChordBase) + (point << chord);
            table[code] = (short)(magnitude * Vl86C310Constants.SoundPcmGain * ((code & Vl86C310Constants.SoundSignMask) != 0 ? -1 : 1));
        }
        return table;
    }
}
