using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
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
        global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.AicaChip.AdvanceArm7(1);
        return DreamcastAudioClockConstants.AicaTick;
    }

    private static int DreamcastSecond(int tag, int cycles, int jitter, nint argument)
    {
        global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.AicaChip.AdvanceRtcSecond();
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
                RtcSchedulerId = DreamcastBoard.Instance.Sh4.RegisterPeripheralEvent(0, DreamcastSecond);
            if (SampleSchedulerId == -1)
                SampleSchedulerId = DreamcastBoard.Instance.Sh4.RegisterPeripheralEvent(0, AicaUpdate);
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
        DreamcastBoard.Instance.Sh4.RequestPeripheralEvent(SampleSchedulerId, DreamcastAudioClockConstants.AicaTick);
        DreamcastBoard.Instance.Sh4.RequestPeripheralEvent(RtcSchedulerId, DreamcastAudioClockConstants.MainClock);
    }

    internal static void Term()
    {
        try
        {
            if (SampleSchedulerId != -1)
                DreamcastBoard.Instance.Sh4.UnregisterPeripheralEvent(SampleSchedulerId);
        }
        finally
        {
            SampleSchedulerId = -1;
            try
            {
                if (RtcSchedulerId != -1)
                    DreamcastBoard.Instance.Sh4.UnregisterPeripheralEvent(RtcSchedulerId);
            }
            finally { RtcSchedulerId = -1; }
        }
    }
}
