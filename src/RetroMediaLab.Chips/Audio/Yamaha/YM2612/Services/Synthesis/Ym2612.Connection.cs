
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private void setup_connection(Channel.State channel, int index)
    {
        Channel.State ch = channel;
        int carrier = 4 + index;
        ch.connect4Index = carrier;
        (ch.connect1Index, ch.connect3Index, ch.connect2Index, ch.mem_connectIndex) = ch.ALGO switch
        {
            0 => (1, 2, 3, 0),
            1 => (3, 2, 3, 0),
            2 => (2, 2, 3, 0),
            3 => (1, 2, 3, 2),
            4 => (1, 2, carrier, 3),
            5 => (-1, carrier, carrier, 0),
            6 => (1, carrier, carrier, 3),
            _ => (carrier, carrier, carrier, 3)
        };
    }
}
