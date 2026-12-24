using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Audio;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Audio;

internal sealed partial class SaturnCdAudio
{
    public void ReceiveCdda(ReadOnlySpan<byte> sector)
    {
        if (_sectorBuffered)
        {
            int nextIn = _scsp2CddaNextIn;
            int nextNextIn = (nextIn + 1) % Scsp2CddaNumBuffers;
            int nextOut = _scsp2CddaNextOut;
            int start = nextIn * Scsp2CddaSectorSize;
            if (nextNextIn * Scsp2CddaSectorSize == nextOut ||
                (nextOut > start && nextOut <= start + Scsp2CddaSectorSize))
                return;
            sector[..Scsp2CddaSectorSize].CopyTo(_scsp2Cdda.AsSpan(start));
            _scsp2CddaNextIn = nextNextIn;
            return;
        }

        if (_cddaBytesLeft < _cdda.Length / 2)
        {
            _setAudioPlaying(false);
            _setTiming(1);
            _setAudioPlaying(true);
        }
        else if (_cddaBytesLeft > _cdda.Length * 3 / 4)
        {
            _setTiming(0);
        }
        else
        {
            _setAudioPlaying(true);
            _setTiming(1);
        }

        ReceiveMpeg(sector[..2352]);
    }

    public void ReceiveMpeg(ReadOnlySpan<byte> samples)
    {
        // A full circular buffer retains the latest bytes, as on repeated writes.
        int writePosition = _cddaNextIn;
        int length = samples.Length;
        if (length > _cdda.Length)
        {
            int discarded = length - _cdda.Length;
            writePosition = (writePosition + discarded % _cdda.Length) % _cdda.Length;
            samples = samples[discarded..];
        }
        int first = Math.Min(samples.Length, _cdda.Length - writePosition);
        samples[..first].CopyTo(_cdda.AsSpan(writePosition));
        samples[first..].CopyTo(_cdda);
        _cddaNextIn = (writePosition + samples.Length) % _cdda.Length;
        _cddaBytesLeft = (int)Math.Min((long)_cddaBytesLeft + length, _cdda.Length);
    }

}
