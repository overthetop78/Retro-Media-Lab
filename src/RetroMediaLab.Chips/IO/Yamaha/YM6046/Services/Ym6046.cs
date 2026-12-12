using RetroMediaLab.Chips.Common.Diagnostics;

namespace RetroMediaLab.Chips.IO.Yamaha.YM6046;

public sealed partial class Ym6046
{
    private readonly byte[] _registers;
    private readonly Func<byte>[] _reads = [ReadUnconnected, ReadUnconnected, ReadUnconnected];
    private readonly Action<byte, byte>[] _writes = [WriteUnconnected, WriteUnconnected, WriteUnconnected];

    public Ym6046(byte[]? registers = null)
    {
        if (registers is not null && registers.Length != ContextSize)
            throw new ChipException(ChipError.InvalidConfiguration, ComponentName, nameof(registers), registers.Length);
        _registers = registers ?? new byte[ContextSize];
    }

    public Memory<byte> Registers => _registers;

    public void BindPort(int index, IYm6046Port port)
    {
        if ((uint)index >= PortCount || port is null)
            throw new ChipException(ChipError.InvalidConfiguration, ComponentName, nameof(index), index);
        _reads[index] = port.Read;
        _writes[index] = port.Write;
    }

    private static byte ReadUnconnected() => UnconnectedPort;
    private static void WriteUnconnected(byte data, byte mask) { }
}
