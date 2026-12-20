using RetroMediaLab.Chips.CPU.ARM.ARM250.Enums;
using Arm250VidcConstants = RetroMediaLab.Chips.CPU.ARM.ARM250.Constants.Arm250VidcConstants;

namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Services;

public sealed partial class Arm250
{

    private sealed partial class VideoController
    {
        private static readonly short[] SoundDac = CreateSoundDac();
        private readonly byte[] _stereo = new byte[Arm250VidcConstants.StereoChannels];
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

        private int SoundPeriod => ((int)(Register(Arm250VidcRegister.SoundFrequency) & Arm250VidcConstants.SoundFrequencyMask) + Arm250VidcConstants.SoundPeriodOffset) * Arm250VidcConstants.SoundClockDivider;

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
                _soundWord >>= Arm250VidcConstants.ByteBits;
                _soundWordBytes--;
            }
            if (_soundFifo.Count == 0) SoundDmaRequest = true;
            var sample = SoundDac[_soundHeld];
            var position = _stereo[_soundChannel];
            _soundLeft = sample * Arm250VidcConstants.LeftStereoWeights[position] * Arm250VidcConstants.SoundDeglitchNumerator / (Arm250VidcConstants.StereoDivisor * Arm250VidcConstants.SoundDeglitchDivisor);
            _soundRight = sample * Arm250VidcConstants.RightStereoWeights[position] * Arm250VidcConstants.SoundDeglitchNumerator / (Arm250VidcConstants.StereoDivisor * Arm250VidcConstants.SoundDeglitchDivisor);
            _soundChannel = (_soundChannel + 1) & (Arm250VidcConstants.StereoChannels - 1);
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
                var point = (code >> Arm250VidcConstants.SoundPointShift) & Arm250VidcConstants.SoundPointMask;
                var chord = code >> Arm250VidcConstants.SoundChordShift;
                var magnitude = (1 << (chord + Arm250VidcConstants.SoundChordBase)) - (1 << Arm250VidcConstants.SoundChordBase) + (point << chord);
                table[code] = (short)(magnitude * Arm250VidcConstants.SoundPcmGain * ((code & Arm250VidcConstants.SoundSignMask) != 0 ? -1 : 1));
            }
            return table;
        }
    }

}
