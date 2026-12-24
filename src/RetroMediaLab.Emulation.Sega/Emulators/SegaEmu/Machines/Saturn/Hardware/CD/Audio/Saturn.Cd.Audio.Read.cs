using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Audio;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Audio;

internal sealed partial class SaturnCdAudio
{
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

    public void ReadBlock(int requested, out int leadingSilence,
        out ReadOnlySpan<byte> first, out ReadOnlySpan<byte> second)
    {
        leadingSilence = 0;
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
            leadingSilence = delay;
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
