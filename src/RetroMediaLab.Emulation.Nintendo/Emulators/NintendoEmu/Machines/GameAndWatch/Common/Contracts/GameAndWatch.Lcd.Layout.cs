namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Common.Contracts;

/// <summary>Géométrie des signaux LCD et paramètres de persistance fournis par la board.</summary>
internal sealed record GameAndWatchLcdLayout(int Groups, int SegmentsPerGroup, int Commons,
    int TickPeriod, int DecayPivot, int DecayLength, uint BackgroundColorArgb = 0xffffffff);
