using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V14;
using RetroMediaLab.Network.Protocols.HDLC;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V42Bis;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Network.Protocols.Modem;
public sealed class ModemPipeIn(ModemTransformer transformer, IModemInStream input) : IModemInStream
{
    public int Read()
    {
        FlushIn();
        return transformer.Read();
    }

    public int Available()
    {
        FlushIn();
        return transformer.Available();
    }

    private void FlushIn()
    {
        while (input.Available() != 0)
            transformer.Write(unchecked((byte)input.Read()));
    }
}
