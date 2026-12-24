namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private const int FmOutputMinimum = -(1 << 13);
    private const int FmOutputMaximum = (1 << 13) - 1;
    private const uint DiscreteDacBiasBase = 4u;
    private const int DiscreteDacBiasShift = 5;
    private const int DacChannelIndex = ChannelCount - 1;
    private const int ChannelVolumeUnit = 100;
    private const int Modulator2SignalIndex = 0;
    private const int Carrier1SignalIndex = 1;
    private const int Carrier2SignalIndex = 2;
    private const int MemorySignalIndex = 3;
    private const int ModulationSignalCount = 4;
    private const int SignalCount = ModulationSignalCount + ChannelCount;
    private const int OutputChannelCount = 2;
    private const int PanningEntryCount = ChannelCount * OutputChannelCount;
}
