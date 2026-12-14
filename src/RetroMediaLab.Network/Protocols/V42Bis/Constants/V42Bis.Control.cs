using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V14;
using RetroMediaLab.Network.Protocols.HDLC;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V42Bis;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Network.Protocols.V42Bis;
public static class V42BisControl
{
    public const ushort Etm = 0;
    public const ushort Flush = 1;
    public const ushort StepUp = 2;
    public const byte Ecm = 0;
    public const byte Eid = 1;
    public const byte Reset = 2;
}
