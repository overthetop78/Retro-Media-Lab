using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal static class Sh4DreamcastAudioClock
{
    // Preserve the existing cadence; the rational clock change is explicitly deferred.
    private const int AicaTick = 4535;
    internal static int SampleSchedulerId { get; private set; } = -1;
    internal static int RtcSchedulerId { get; private set; } = -1;

    private static int AicaUpdate(int tag, int cycles, int jitter, nint argument)
    {
        Arm7Di.Run(1);
        return AicaTick;
    }

    private static int DreamcastSecond(int tag, int cycles, int jitter, nint argument)
    {
        AicaRtc.AdvanceSecond();
#if DC_PROFILER
        Sh4DreamcastProfiler.Periodical();
#endif
#if !SH4_DYNAREC_NONE
        Sh4RecompilerDriver.Current.BlockManager.PeriodicalOneSecond();
#endif
        return Sh4Scheduler.MainClock;
    }

    internal static void Init()
    {
        bool initialized = false;
        try
        {
            // Same registration order as the former AICA lifecycle.
            if (RtcSchedulerId == -1)
                RtcSchedulerId = Sh4DreamcastRuntime.Scheduler.Register(0, DreamcastSecond);
            if (SampleSchedulerId == -1)
                SampleSchedulerId = Sh4DreamcastRuntime.Scheduler.Register(0, AicaUpdate);
            initialized = true;
        }
        finally
        {
            if (!initialized) Term();
        }
    }

    internal static void Reset(bool hard)
    {
        if (!hard) return;
        Sh4DreamcastRuntime.Scheduler.Request(SampleSchedulerId, AicaTick);
        Sh4DreamcastRuntime.Scheduler.Request(RtcSchedulerId, Sh4Scheduler.MainClock);
    }

    internal static void Term()
    {
        try
        {
            if (SampleSchedulerId != -1)
                Sh4DreamcastRuntime.Scheduler.Unregister(SampleSchedulerId);
        }
        finally
        {
            SampleSchedulerId = -1;
            try
            {
                if (RtcSchedulerId != -1)
                    Sh4DreamcastRuntime.Scheduler.Unregister(RtcSchedulerId);
            }
            finally { RtcSchedulerId = -1; }
        }
    }
}
