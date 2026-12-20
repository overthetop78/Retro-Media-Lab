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

    // Preserve the existing cadence; the rational clock change is explicitly deferred.
    internal int SampleSchedulerId { get; private set; } = -1;
    internal int RtcSchedulerId { get; private set; } = -1;

    private int AicaUpdate(int tag, int cycles, int jitter, nint argument)
    {
        _aica.AdvanceArm7(1);
        return DreamcastAudioClockConstants.AicaTick;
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
        _cpu.RequestPeripheralEvent(SampleSchedulerId, DreamcastAudioClockConstants.AicaTick);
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
