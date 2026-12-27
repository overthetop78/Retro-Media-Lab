namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

public sealed class SmpcPortData
{
    internal int Offset;
    public int Size;
    public readonly byte[] Data = new byte[Smpc.PeripheralBufferLength];
}
