namespace RetroMediaLab.Chips.Controllers.Sega.CD;

// Sector buffering belongs to the Saturn CD/MPEG integration, not the SCSP.
public sealed class SaturnCdAudio
{
    private readonly bool _sectorBuffered;
    private readonly Action<bool> _setAudioPlaying;
    private readonly Action<int> _setTiming;
    private readonly byte[] _cdda = new byte[2 * 75 * 2352];
    private int _cddaNextIn;
    private int _cddaBytesLeft;
    private const int Scsp2CddaSectorSize = 2352;
    private const int Scsp2CddaNumBuffers = 3;
    private const int Scsp2CddaDelaySamples = 100;
    private readonly byte[] _scsp2Cdda = new byte[Scsp2CddaNumBuffers * Scsp2CddaSectorSize];
    private volatile int _scsp2CddaNextIn;
    private volatile int _scsp2CddaNextOut;
    private int _scsp2CddaDelay;
    private int _pendingReadBytes;

    public SaturnCdAudio(bool sectorBuffered, Action<bool> setAudioPlaying, Action<int> setTiming)
    {
        _sectorBuffered = sectorBuffered;
        _setAudioPlaying = setAudioPlaying;
        _setTiming = setTiming;
        Clear();
    }

    public void Clear()
    {
        _pendingReadBytes = 0;
        if (_sectorBuffered)
        {
            _scsp2CddaNextIn = 0;
            _scsp2CddaNextOut = 0;
            _scsp2CddaDelay = Scsp2CddaDelaySamples;
        }
        else
        {
            _cddaNextIn = 0;
            _cddaBytesLeft = 0;
        }
    }

    public void ReceiveCdda(ReadOnlySpan<byte> sector)
    {
        if (_sectorBuffered)
        {
            int nextIn = _scsp2CddaNextIn;
            int nextNextIn = (nextIn + 1) % Scsp2CddaNumBuffers;
            int nextOut = _scsp2CddaNextOut;
            int start = nextIn * Scsp2CddaSectorSize;
            if (nextOut > start && nextOut <= start + Scsp2CddaSectorSize)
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

    public void ReadSample(out short left, out short right)
    {
        left = right = 0;
        if (_cddaBytesLeft < 4)
            return;
        int position = _cddaNextIn - _cddaBytesLeft;
        if (position < 0) position += _cdda.Length;
        if (position <= _cdda.Length - 4)
        {
            left = unchecked((short)((_cdda[position + 1] << 8) | _cdda[position]));
            right = unchecked((short)((_cdda[position + 3] << 8) | _cdda[position + 2]));
        }
        else
        {
            left = unchecked((short)((_cdda[(position + 1) % _cdda.Length] << 8) | _cdda[position]));
            right = unchecked((short)((_cdda[(position + 3) % _cdda.Length] << 8) | _cdda[(position + 2) % _cdda.Length]));
        }
        _cddaBytesLeft -= 4;
    }

    public void ReadBlock(int requested, out ReadOnlySpan<byte> first, out ReadOnlySpan<byte> second)
    {
        first = second = ReadOnlySpan<byte>.Empty;
        _pendingReadBytes = 0;
        if (!_sectorBuffered)
        {
            int bytes = Math.Min(requested, _cddaBytesLeft / 4) * 4;
            int position = _cddaNextIn - _cddaBytesLeft;
            if (position < 0) position += _cdda.Length;
            int firstBytes = Math.Min(bytes, _cdda.Length - position);
            first = _cdda.AsSpan(position, firstBytes);
            second = _cdda.AsSpan(0, bytes - firstBytes);
            _pendingReadBytes = bytes;
            return;
        }
        if (_scsp2CddaNextOut != _scsp2CddaNextIn * Scsp2CddaSectorSize)
        {
            int delay = Math.Min(requested, _scsp2CddaDelay);
            requested -= delay;
            _scsp2CddaDelay -= delay;
            int nextOut = _scsp2CddaNextOut;
            int pending = _scsp2CddaNextIn * Scsp2CddaSectorSize - nextOut;
            if (pending < 0) pending += _scsp2Cdda.Length;
            int bytes = Math.Min(requested, pending / 4) * 4;
            int firstBytes = Math.Min(bytes, _scsp2Cdda.Length - nextOut);
            first = _scsp2Cdda.AsSpan(nextOut, firstBytes);
            second = _scsp2Cdda.AsSpan(0, bytes - firstBytes);
            _pendingReadBytes = bytes;
        }
    }

    public void CompleteRead()
    {
        if (_sectorBuffered)
        {
            _scsp2CddaNextOut = (_scsp2CddaNextOut + _pendingReadBytes) % _scsp2Cdda.Length;
            if (_scsp2CddaNextOut == _scsp2CddaNextIn * Scsp2CddaSectorSize)
                _scsp2CddaDelay = Scsp2CddaDelaySamples;
        }
        else
            _cddaBytesLeft -= _pendingReadBytes;
        _pendingReadBytes = 0;
    }
}
