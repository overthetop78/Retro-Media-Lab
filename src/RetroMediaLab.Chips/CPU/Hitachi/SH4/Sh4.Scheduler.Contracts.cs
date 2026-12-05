using RetroMediaLab.Chips.Dreamcast.Holly;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Controllers.Sega.GdRom;
using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal delegate int Sh4SchedulerCallback(int tag, int scheduledCycles, int jitter, nint argument);

internal sealed partial class Sh4Scheduler
{
    internal const int MainClock = 200_000_000;
    internal const int TimeSlice = 448;

    private static Sh4SchedulerSaveSlots SaveSlots => new(
        Sh4DreamcastAudioClock.SampleSchedulerId, Sh4DreamcastAudioClock.RtcSchedulerId, GdRomInterface.SchedulerId,
        MapleInterface.SchedulerId, HollyG2Dma.SchedulerId,
        PvrScanGenerator.RenderEndScheduleId, PvrScanGenerator.VblankScheduleId);

    internal static uint CyclesForTransfer(uint size, uint unitsPerSecond)
        => (uint)((ulong)MainClock * size / unitsPerSecond);
}

internal readonly record struct Sh4SchedulerSaveSlots(
    int Aica, int AicaRtc, int GdRom, int Maple, int AicaDma, int RenderEnd, int VBlank);
