using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V14;
using RetroMediaLab.Network.Protocols.HDLC;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V42Bis;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Network.Protocols.Modem;
public sealed class ModemPipeOut(ModemTransformer transformer, IModemOutStream output) : IModemOutStream
{
    public void Write(byte value)
    {
        transformer.Write(value);
        while (transformer.Available() != 0)
            output.Write(unchecked((byte)transformer.Read()));
    }
}
