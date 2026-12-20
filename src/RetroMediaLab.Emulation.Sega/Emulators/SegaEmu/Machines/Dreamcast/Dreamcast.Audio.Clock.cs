using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastAudioClock
{
    // Preserve the existing cadence; the rational clock change is explicitly deferred.
    internal static int SampleSchedulerId { get; private set; } = -1;
    internal static int RtcSchedulerId { get; private set; } = -1;

    private static int AicaUpdate(int tag, int cycles, int jitter, nint argument)
    {
        AicaMachine.AdvanceArm7(1);
        return DreamcastAudioClockConstants.AicaTick;
    }

    private static int DreamcastSecond(int tag, int cycles, int jitter, nint argument)
    {
        AicaMachine.AdvanceRtcSecond();
#if DC_PROFILER
        Sh4Machine.AdvanceProfilingPeriod();
#endif
        return DreamcastAudioClockConstants.MainClock;
    }

    internal static void Init()
    {
        bool initialized = false;
        try
        {
            // Same registration order as the former AICA lifecycle.
            if (RtcSchedulerId == -1)
                RtcSchedulerId = Sh4Machine.RegisterPeripheralEvent(0, DreamcastSecond);
            if (SampleSchedulerId == -1)
                SampleSchedulerId = Sh4Machine.RegisterPeripheralEvent(0, AicaUpdate);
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
        Sh4Machine.RequestPeripheralEvent(SampleSchedulerId, DreamcastAudioClockConstants.AicaTick);
        Sh4Machine.RequestPeripheralEvent(RtcSchedulerId, DreamcastAudioClockConstants.MainClock);
    }

    internal static void Term()
    {
        try
        {
            if (SampleSchedulerId != -1)
                Sh4Machine.UnregisterPeripheralEvent(SampleSchedulerId);
        }
        finally
        {
            SampleSchedulerId = -1;
            try
            {
                if (RtcSchedulerId != -1)
                    Sh4Machine.UnregisterPeripheralEvent(RtcSchedulerId);
            }
            finally { RtcSchedulerId = -1; }
        }
    }
}
