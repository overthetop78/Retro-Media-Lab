using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V14;
using RetroMediaLab.Network.Protocols.HDLC;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V42Bis;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Network.Protocols.V42;
public static class V42Sequence
{
    public static bool LessThanOrEqual(int left, int right)
    {
        if (left == right)
            return true;
        int remainder = 128 - left;
        return (right + remainder) % 128 <= 64;
    }

    public static int Increment(int value) => (value + 1) % 128;
    public static int Decrement(int value) => value == 0 ? 127 : value - 1;
}
