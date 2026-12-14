using System.IO;
using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V14;
using RetroMediaLab.Network.Protocols.HDLC;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V42Bis;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Network.Protocols.Modem;
public abstract class ModemTransformer : IModemInStream, IModemOutStream
{
    public abstract int Read();
    public abstract int Available();
    public abstract void Write(byte value);
    public virtual void CaptureContext(BinaryWriter writer)
    {
        ModemContextFunctions.Header(writer);
    }

    public virtual void RestoreContext(BinaryReader reader)
    {
        ModemContextFunctions.Header(reader);
    }
}
