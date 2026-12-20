using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using BlipBuffer = RetroMediaLab.Chips.Audio.Common.Resampling.BandLimitedBuffer;
using Psg = RetroMediaLab.Chips.Audio.Sega.PSG.Services.SegaPsg;
using PsgType = RetroMediaLab.Chips.Audio.Sega.PSG.Contracts.SegaPsgType;
using Ym2413 = RetroMediaLab.Chips.Audio.Yamaha.YM2413.Ym2413;
using Ym2612 = RetroMediaLab.Chips.Audio.Yamaha.YM2612.Ym2612;
using Ym3438 = RetroMediaLab.Chips.Audio.Yamaha.YM3438.Ym3438;
using RetroMediaLab.Chips.Audio.Yamaha.YM2413;
using RetroMediaLab.Chips.Video.Sega.VDP;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Audio;

internal sealed partial class SoundUnit
{
    private const int Ym2612ClockRatio = 7 * 6;
    private readonly SoundConfiguration _configuration;
    private readonly BlipBuffer _output;
    private readonly bool _isMd;
    private readonly bool _fmEnabled;
    private readonly bool _fmPresent;
    private readonly byte[]? _legacyFmContext;
    private int[] _fmBuffer = [];
    private bool _fmCreated;
    private readonly int[] _fmLast = new int[2];
    private int _fmPosition, _fmCyclesRatio, _fmCyclesStart, _fmCyclesCount, _fmCyclesBusy;
    private Ym2612? _ym2612;
    private Ym2413.Sample? _ym2413;
    private Ym3438? _ym3438;
    private Ym2413.Cycle? _opll;
    private int _ym3438SumLeft, _ym3438SumRight;
    private int _ym3438SampleLeft, _ym3438SampleRight;
    private int _ym3438Cycles;
    private int _opllSum;
    private int _opllSample, _opllCycles, _fmOutputEnabled;
    private readonly Psg? _discretePsg;
    private readonly Vdp? _psgVdp;
    public BlipBuffer Output => _output;
    public void ConfigureChannels()
    {
        SetPsgChannelVolumes(_configuration.PsgChannelVolumes);
        if (_ym2612 is not null) _configuration.MdChannelVolumes.AsSpan().CopyTo(_ym2612.ChannelVolumes);
        if (_ym3438 is not null) _configuration.MdChannelVolumes.AsSpan().CopyTo(_ym3438.ChannelVolumes);
        if (_ym2413 is not null) _configuration.SmsChannelVolumes.AsSpan().CopyTo(_ym2413.ChannelVolumes);
        if (_opll is not null) _configuration.SmsChannelVolumes.AsSpan().CopyTo(_opll.ChannelVolumes);
    }

    public SoundUnit(byte hardware, SoundConfiguration configuration, BlipBuffer output, Vdp vdp, bool fmPresent = true)
    {
        _configuration = configuration;
        _output = output;
        _isMd = (hardware & 0x81) == 0x80;
        _fmPresent = fmPresent;
        _fmEnabled = fmPresent && (_isMd || (configuration.Ym2413Mode & 1) != 0);
        if (!fmPresent) _legacyFmContext = new byte[FmContextSize];
        _fmCyclesRatio = _isMd ? (configuration.UseYm3438 ? Ym2612ClockRatio : Ym2612ClockRatio * 24) : configuration.UseOpll ? 4 * 15 : 72 * 15;
        if (hardware is SystemHardware.Sg1000 or SystemHardware.Sg1000II or SystemHardware.Sg1000IIExtendedRam)
        {
            _discretePsg = new(output, PsgType.Discrete, MachineClockRatios.Psg)
            {
                HighQuality = configuration.HighQualityPsg
            };
        }
        else
        {
            _psgVdp = vdp;
            vdp.InitializeSound(output, MachineClockRatios.Psg, configuration.HighQualityPsg);
        }
        if (_fmEnabled) EnsureFm();
        ConfigureChannels();
    }

    private void EnsureFm()
    {
        if (!_fmPresent) throw new InvalidOperationException(SoundUnitConstants.FmNotPresent);
        if (_fmCreated) return;
        if (_isMd)
        {
            if (_configuration.UseYm3438)
            {
                _ym3438 = new();
                _ym3438.Configure(_configuration.Ym3438Type);
                _fmCyclesRatio = Ym2612ClockRatio;
            }
            else
            {
                _ym2612 = new();
                _ym2612.Configure(_configuration.Ym2612Type);
                _fmCyclesRatio = Ym2612ClockRatio * 24;
            }
        }
        else if (_configuration.UseOpll)
        {
            _opll = new();
            _fmCyclesRatio = 4 * 15;
        }
        else
        {
            _ym2413 = new();
            _fmCyclesRatio = 72 * 15;
        }
        _fmBuffer = new int[1080 * 2 * 24];
        _fmCreated = true;
        _ym2612?.Reset(); _ym2413?.Reset();
        ConfigureChannels();
    }
    public void Reset()
    {
        ResetFm(0);
        ResetPsg();
        ConfigurePsg(0, _configuration.PsgPreamp, 0xff);
        _fmLast.AsSpan().Clear();
        _fmPosition = 0;
        _fmCyclesStart = _fmCyclesCount = 0;
    }

    private void Synchronize(int cycles)
    {
        if (cycles <= _fmCyclesCount) return;
        EnsureFm();
        int samples = (cycles - _fmCyclesCount + _fmCyclesRatio - 1) / _fmCyclesRatio;
        Span<int> buffer = _fmBuffer.AsSpan(_fmPosition, samples * 2);
        if (_isMd)
        {
            if (_configuration.UseYm3438) UpdateYm3438(buffer, samples);
            else _ym2612!.Update(buffer, samples);
        }
        else if (_configuration.UseOpll) UpdateOpll(buffer, samples);
        else
        {
            _ym2413!.Update(buffer, samples);
            if (_fmOutputEnabled == 0) buffer.Clear();
        }
        _fmPosition += samples * 2;
        _fmCyclesCount += samples * _fmCyclesRatio;
    }

    private void UpdateYm3438(Span<int> buffer, int length)
    {
        Span<short> sample = stackalloc short[2];
        for (int i = 0; i < length; i++)
        {
            _ym3438!.Clock(sample);
            _ym3438SumLeft += sample[0];
            _ym3438SumRight += sample[1];
            if (++_ym3438Cycles == 24)
            {
                _ym3438SampleLeft = _ym3438SumLeft;
                _ym3438SampleRight = _ym3438SumRight;
                _ym3438SumLeft = _ym3438SumRight = 0;
                _ym3438Cycles = 0;
            }
            buffer[i * 2] = _ym3438SampleLeft * 11;
            buffer[i * 2 + 1] = _ym3438SampleRight * 11;
        }
    }

    private void UpdateOpll(Span<int> buffer, int length)
    {
        Span<int> sample = stackalloc int[2];
        for (int i = 0; i < length; i++)
        {
            _opll!.Clock(sample);
            _opllSum += sample[0] + sample[1];
            if (++_opllCycles == 18)
            {
                _opllSample = _opllSum;
                _opllSum = 0;
                _opllCycles = 0;
            }
            int value = _opllSample * 16 * _fmOutputEnabled;
            buffer[i * 2] = value;
            buffer[i * 2 + 1] = value;
        }
    }

    public void ResetFm(uint cycles)
    {
        if (!_fmCreated) return;
        Synchronize(unchecked((int)cycles));
        if (_isMd)
        {
            if (_configuration.UseYm3438)
            {
                _ym3438!.Reset();
                _ym3438SumLeft = _ym3438SumRight = 0;
                _ym3438SampleLeft = _ym3438SampleRight = 0;
                _ym3438Cycles = 0;
            }
            else { _ym2612!.Reset(); _fmCyclesBusy = 0; }
        }
        else if (_configuration.UseOpll)
        {
            _opll!.Reset(Ym2413.Cycle.Ym2413);
            _opllSum = 0;
            _opllSample = 0;
            _opllCycles = 0;
        }
        else _ym2413!.Reset();
    }

    public void WriteFm(uint cycles, uint address, uint data)
    {
        EnsureFm();
        if (_isMd)
        {
            if (_configuration.UseYm3438)
            {
                Synchronize(unchecked((int)cycles));
                _ym3438!.Write(address, unchecked((byte)data));
            }
            else
            {
                if ((address & 1) != 0)
                {
                    Synchronize(unchecked((int)cycles));
                    if (_configuration.Ym2612Type < Ym2612.Enhanced)
                        _fmCyclesBusy = unchecked((int)(((cycles + Ym2612ClockRatio - 1) / Ym2612ClockRatio + 32) * Ym2612ClockRatio));
                }
                _ym2612!.Write(address, data);
            }
        }
        else if ((address & 2u) == 0)
        {
            Synchronize(unchecked((int)cycles));
            if (_configuration.UseOpll) _opll!.Write(address, (byte)data);
            else _ym2413!.Write(address, data);
        }
        else
        {
            Synchronize(unchecked((int)cycles));
            _fmOutputEnabled = (int)data & 1;
        }
    }

    public uint ReadFm(uint cycles, uint address)
    {
        EnsureFm();
        if (!_isMd) return (uint)(0xf8 | _fmOutputEnabled);
        if (_configuration.UseYm3438)
        {
            Synchronize(unchecked((int)cycles));
            return _ym3438!.Read(address);
        }
        if (address != 0 && _configuration.Ym2612Type == Ym2612.Discrete) return 0;
        Synchronize(unchecked((int)cycles));
        return _ym2612!.Read() | (cycles >= (uint)_fmCyclesBusy ? 0u : 0x80u);
    }

    public int EndFrame(uint cycles)
    {
        EndPsgFrame(cycles);
        if (_fmEnabled)
        {
            Synchronize(unchecked((int)cycles));
            int time = _fmCyclesStart;
            int previousLeft = _fmLast[0], previousRight = _fmLast[1];
            int position = 0;
            do
            {
                int left = unchecked(_fmBuffer[position++] * _configuration.FmPreamp) / 100;
                int right = unchecked(_fmBuffer[position++] * _configuration.FmPreamp) / 100;
                if (_configuration.HighQualityFm) _output.AddDelta((uint)time, left - previousLeft, right - previousRight);
                else _output.AddDeltaFast((uint)time, left - previousLeft, right - previousRight);
                previousLeft = left; previousRight = right;
                time += _fmCyclesRatio;
            } while ((uint)time < cycles);
            _fmPosition = 0;
            _fmLast[0] = previousLeft; _fmLast[1] = previousRight;
            _fmCyclesCount = _fmCyclesStart = time - unchecked((int)cycles);
            _fmCyclesBusy = (uint)_fmCyclesBusy > cycles ? _fmCyclesBusy - unchecked((int)cycles) : 0;
        }
        _output.EndFrame(cycles);
        return _output.SamplesAvailable;
    }
}
