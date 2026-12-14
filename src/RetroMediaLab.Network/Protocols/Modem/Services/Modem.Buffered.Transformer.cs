using System.IO;
using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V14;
using RetroMediaLab.Network.Protocols.HDLC;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V42Bis;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Network.Protocols.Modem;
public abstract class ModemBufferedTransformer : ModemTransformer
{
    protected readonly Queue<byte> Buffer = new();
    public override int Read()
    {
        if (Buffer.Count == 0)
            return -1;
        return Buffer.Dequeue();
    }

    public override int Available() => Buffer.Count;
    public virtual void Reset() => Buffer.Clear();
    public override void CaptureContext(BinaryWriter writer)
    {
        base.CaptureContext(writer);
        ModemContextFunctions.WriteBytes(writer, Buffer);
    }

    public override void RestoreContext(BinaryReader reader)
    {
        base.RestoreContext(reader);
        Buffer.Clear();
        foreach (byte value in ModemContextFunctions.ReadBytes(reader))
            Buffer.Enqueue(value);
    }
}
