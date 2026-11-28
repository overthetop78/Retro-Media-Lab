namespace RetroMediaLab.Chips.Controllers.Sega.Modem;

internal interface IModemInStream
{
    int Read();
    int Available();
}

internal interface IModemOutStream
{
    void Write(byte value);
}

internal abstract class ModemTransformer : IModemInStream, IModemOutStream
{
    public abstract int Read();
    public abstract int Available();
    public abstract void Write(byte value);
}

internal sealed class ModemPipeOut(ModemTransformer transformer, IModemOutStream output) : IModemOutStream
{
    public void Write(byte value)
    {
        transformer.Write(value);
        while (transformer.Available() != 0)
            output.Write(unchecked((byte)transformer.Read()));
    }
}

internal sealed class ModemPipeIn(ModemTransformer transformer, IModemInStream input) : IModemInStream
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

internal abstract class ModemBufferedTransformer : ModemTransformer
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
}
