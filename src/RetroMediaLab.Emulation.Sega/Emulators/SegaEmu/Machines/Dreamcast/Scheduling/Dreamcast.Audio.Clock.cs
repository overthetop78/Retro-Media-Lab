using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastAudioClock
{
    private readonly Sh4Machine _cpu;
    private readonly AicaMachine _aica;

    internal DreamcastAudioClock(Sh4Machine cpu, AicaMachine aica)
    {
        ArgumentNullException.ThrowIfNull(cpu);
        ArgumentNullException.ThrowIfNull(aica);
        _cpu = cpu;
        _aica = aica;
    }

    // Keep the existing 4535-cycle sample rate; batch only the delivery of elapsed samples.
    internal int SamplesPerBatch { get; set; } = DreamcastAudioClockConstants.AicaSamplesPerBatch;
    internal int SampleSchedulerId { get; private set; } = -1;
    internal int RtcSchedulerId { get; private set; } = -1;

    private ulong _deliveredSample;
    private bool _hasTimeBase;
    private bool _synchronizing;

    internal void Rebase()
    {
        _deliveredSample = _cpu.GetClockCycles() / DreamcastAudioClockConstants.AicaSampleCycles;
        _hasTimeBase = true;
    }

    internal void Synchronize()
    {
        if (SamplesPerBatch > 1)
            AdvanceTo(_cpu.GetClockCycles());
    }

    private void AdvanceTo(ulong now)
    {
        ulong target = now / DreamcastAudioClockConstants.AicaSampleCycles;
        if (!_hasTimeBase || target < _deliveredSample)
        {
            _deliveredSample = target;
            _hasTimeBase = true;
        }
        if (_synchronizing || target == _deliveredSample) return;
        uint samples = checked((uint)(target - _deliveredSample));
        _synchronizing = true;
        try { _aica.AdvanceArm7(samples); }
        finally
        {
            _deliveredSample += _aica.LastAdvancedSamples;
            _synchronizing = false;
        }
    }

    private int AicaUpdate(int tag, int cycles, int jitter, nint argument)
    {
        ulong now = _cpu.GetClockCycles();
        ulong elapsed = checked((ulong)((long)cycles + jitter));
        ulong start = unchecked(now - elapsed);
        if (!_hasTimeBase)
        {
            _deliveredSample = start / DreamcastAudioClockConstants.AicaSampleCycles;
            _hasTimeBase = true;
        }
        AdvanceTo(now);
        return checked(DreamcastAudioClockConstants.AicaSampleCycles * SamplesPerBatch);
    }

    private int DreamcastSecond(int tag, int cycles, int jitter, nint argument)
    {
        _aica.AdvanceRtcSecond();
#if DC_PROFILER
        Sh4Machine.AdvanceProfilingPeriod();
#endif
        return DreamcastAudioClockConstants.MainClock;
    }

    internal void Init()
    {
        bool initialized = false;
        try
        {
            // Same registration order as the former AICA lifecycle.
            if (RtcSchedulerId == -1)
                RtcSchedulerId = _cpu.RegisterPeripheralEvent(0, DreamcastSecond);
            if (SampleSchedulerId == -1)
                SampleSchedulerId = _cpu.RegisterPeripheralEvent(0, AicaUpdate);
            initialized = true;
        }
        finally
        {
            if (!initialized) Term();
        }
    }

    internal void Reset(bool hard)
    {
        if (!hard) return;
        Rebase();
        _cpu.RequestPeripheralEvent(SampleSchedulerId, checked(DreamcastAudioClockConstants.AicaSampleCycles * SamplesPerBatch));
        _cpu.RequestPeripheralEvent(RtcSchedulerId, DreamcastAudioClockConstants.MainClock);
    }

    internal void Term()
    {
        try
        {
            if (SampleSchedulerId != -1)
                _cpu.UnregisterPeripheralEvent(SampleSchedulerId);
        }
        finally
        {
            SampleSchedulerId = -1;
            try
            {
                if (RtcSchedulerId != -1)
                    _cpu.UnregisterPeripheralEvent(RtcSchedulerId);
            }
            finally { RtcSchedulerId = -1; }
        }
    }
}
