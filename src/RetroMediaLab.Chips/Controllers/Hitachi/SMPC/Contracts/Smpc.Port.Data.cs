namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

public sealed class SmpcPortData
{
    public int Offset;
    public int Size;
    public readonly byte[] Data = new byte[Smpc.PeripheralBufferLength];
}
