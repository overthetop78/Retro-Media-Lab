
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private void setup_connection(ChannelState channel, int index)
    {
        int carrier = ModulationSignalCount + index;
        channel.connect4Index = carrier;
        (channel.connect1Index, channel.connect3Index, channel.connect2Index, channel.mem_connectIndex) = channel.ALGO switch
        {
            0 => (Carrier1SignalIndex, Carrier2SignalIndex, MemorySignalIndex, Modulator2SignalIndex),
            1 => (MemorySignalIndex, Carrier2SignalIndex, MemorySignalIndex, Modulator2SignalIndex),
            2 => (Carrier2SignalIndex, Carrier2SignalIndex, MemorySignalIndex, Modulator2SignalIndex),
            3 => (Carrier1SignalIndex, Carrier2SignalIndex, MemorySignalIndex, Carrier2SignalIndex),
            4 => (Carrier1SignalIndex, Carrier2SignalIndex, carrier, MemorySignalIndex),
            5 => (-Carrier1SignalIndex, carrier, carrier, Modulator2SignalIndex),
            6 => (Carrier1SignalIndex, carrier, carrier, MemorySignalIndex),
            _ => (carrier, carrier, carrier, MemorySignalIndex)
        };
    }
}
