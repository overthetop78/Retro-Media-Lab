// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2006 Theo Berkau
// Translated from the SCSP bus and register access routines in Yabause scsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private void RunNewSample(out int outputLeft, out int outputRight)
    {
        int pendingStart = _cddaNextIn - _cddaBytesLeft;
        int outputPosition = pendingStart < 0 ? pendingStart + _cdda.Length : pendingStart;
        short left = 0;
        short right = 0;
        short cdLeft = 0;
        short cdRight = 0;

        if (_cddaBytesLeft > 0)
        {
            cdLeft = unchecked((short)((_cdda[outputPosition + 1] << 8) | _cdda[outputPosition]));
            cdRight = unchecked((short)((_cdda[outputPosition + 3] << 8) | _cdda[outputPosition + 2]));
            _cddaBytesLeft -= 4;
        }

        UpdateTimers(1);
        GenerateSample(_ringBase, _ringLength, ref left, ref right, _masterVolume, cdLeft, cdRight);

        outputLeft = left;
        outputRight = right;
        UpdateMonitor();
    }

    // scsp.c, new_scsp_exec.
    public void ExecuteNewScspMixer(int cycles)
    {
        int remaining = _legacyNewCycles - cycles;
        if (remaining < 0)
        {
            RunNewSample(out int left, out int right);
            if (_legacyNewOutputPosition < 900)
            {
                _legacyNewOutputLeft[_legacyNewOutputPosition] = left;
                _legacyNewOutputRight[_legacyNewOutputPosition] = right;
            }
            _legacyNewOutputPosition++;
            remaining += 512;
        }
        _legacyNewCycles = remaining;
    }

    public void ClearCdda()
    {
        if (_useScsp2)
        {
            SynchronizeScsp2Thread();
            _scsp2CddaNextIn = 0;
            _scsp2CddaNextOut = 0;
            _scsp2CddaDelay = Scsp2CddaDelaySamples;
            return;
        }

        _cddaNextIn = 0;
        _cddaBytesLeft = 0;
    }

    public void ReceiveCdda(ReadOnlySpan<byte> sector)
    {
        if (_useScsp2)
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
            _registers.SetCdAudioPlaying(false);
            _registers.SetCdTiming(1);
            _registers.SetCdAudioPlaying(true);
        }
        else if (_cddaBytesLeft > _cdda.Length * 3 / 4)
        {
            _registers.SetCdTiming(0);
        }
        else
        {
            _registers.SetCdAudioPlaying(true);
            _registers.SetCdTiming(1);
        }

        sector[..2352].CopyTo(_cdda.AsSpan(_cddaNextIn));
        if (_cdda.Length - _cddaNextIn <= 2352)
            _cddaNextIn = 0;
        else
            _cddaNextIn += 2352;

        _cddaBytesLeft += 2352;
        if (_cddaBytesLeft > _cdda.Length)
            _cddaBytesLeft = _cdda.Length;
    }

    public void ReceiveMpeg(ReadOnlySpan<byte> samples)
    {
        int length = samples.Length;
        samples.CopyTo(_cdda.AsSpan(_cddaNextIn));
        if (_cdda.Length - _cddaNextIn <= length)
            _cddaNextIn = 0;
        else
            _cddaNextIn += length;

        _cddaBytesLeft += length;
        if (_cddaBytesLeft > _cdda.Length)
            _cddaBytesLeft = _cdda.Length;
    }

    public void ChangeVideoFormat(bool pal)
    {
        _scspClockIncrement = pal ? ScspClockIncrementPal : ScspClockIncrementNtsc;
        int frameRate = pal ? 50 : 60;
        _soundLength = 44100 / frameRate;
        _soundLines = pal ? 313 : 263;
        int bufferSize = _soundLength * SoundBufferCount;
        _soundLeft = new int[bufferSize];
        _soundRight = new int[bufferSize];
        _registers.ChangeAudioVideoFormat(frameRate);
    }

    public void Execute()
    {
        _soundTimingFraction += ((_soundLength << 16) + _soundLines / 2) / _soundLines;
        if (!_useNewScsp)
            UpdateTimers((uint)(_soundTimingFraction >> 16));
        _soundTimingFraction &= 0xFFFF;
        _soundTimingLines++;

        int bufferSize = _soundLeft.Length;
        if (_soundTimingLines >= _soundLines)
        {
            _soundTimingLines -= _soundLines;
            _soundTimingFraction = 0;

            if (_soundGeneratePosition + _soundLength > bufferSize)
                _soundGeneratePosition = 0;

            if (_soundOutputLeft + _soundLength > bufferSize)
            {
                int overrun = _soundOutputLeft + _soundLength - bufferSize;
                _soundOutputLeft -= overrun;
            }

            Span<int> left = _soundLeft.AsSpan(_soundGeneratePosition, _soundLength);
            Span<int> right = _soundRight.AsSpan(_soundGeneratePosition, _soundLength);
            left.Clear();
            right.Clear();
            if (_useNewScsp)
            {
                int count = Math.Min(_legacyNewOutputPosition, _soundLength);
                _legacyNewOutputLeft.AsSpan(0, count).CopyTo(left);
                _legacyNewOutputRight.AsSpan(0, count).CopyTo(right);
                _legacyNewOutputPosition = 0;
            }
            else
            {
                UpdateLegacySamples(left, right, _soundLength);
            }
            _soundGeneratePosition += _soundLength;
            _soundOutputLeft += _soundLength;
        }

        int audioSize;
        while (_soundOutputLeft > 0 && (audioSize = _registers.GetAudioSpace()) > 0)
        {
            int outputStart = _soundGeneratePosition - _soundOutputLeft;
            if (outputStart < 0)
                outputStart += bufferSize;
            if (audioSize > _soundOutputLeft)
                audioSize = _soundOutputLeft;
            if (audioSize > bufferSize - outputStart)
                audioSize = bufferSize - outputStart;

            _registers.UpdateAudio(_soundLeft.AsSpan(outputStart, audioSize),
                _soundRight.AsSpan(outputStart, audioSize), audioSize);
            _soundOutputLeft -= audioSize;
        }

        if (!_useNewScsp)
            UpdateMonitor();

        if (_registers.WriteMidiOutput is { } writeMidiOutput)
        {
            while (_midiOutputCount > 0)
                writeMidiOutput(ReadMidiOutput());
        }
    }

}
