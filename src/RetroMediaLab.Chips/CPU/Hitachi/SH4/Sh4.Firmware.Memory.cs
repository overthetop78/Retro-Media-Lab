namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public readonly unsafe struct Sh4FirmwareMemory
{
    private readonly Sh4AddressSpace _memory;

    internal Sh4FirmwareMemory(Sh4AddressSpace memory) => _memory = memory;

    public Span<byte> GetMemory(uint address, uint size) => _memory.GetMemory(address, size);
    public byte* GetMemoryPointer(uint address, uint size) => _memory.GetMemoryPointer(address, size);
    public byte* GetWritableMemoryPointer(uint address, uint size) => _memory.GetWritableMemoryPointer(address, size);
    public byte Read8WithoutMmu(uint address) => _memory.Read8WithoutMmu(address);
    public void Write8WithoutMmu(uint address, byte value) => _memory.Write8WithoutMmu(address, value);
    public void Write16WithoutMmu(uint address, ushort value) => _memory.Write16WithoutMmu(address, value);
    public void Write32WithoutMmu(uint address, uint value) => _memory.Write32WithoutMmu(address, value);
    public void WriteBlockWithoutMmu(uint address, uint* source, uint size) =>
        _memory.WriteBlockWithoutMmu(address, source, size);
    public uint Read32WithoutMmu(uint address) => _memory.Read32WithoutMmu(address);
    public void CopyBlockWithoutMmu(uint destination, uint source, uint size) => _memory.CopyBlockWithoutMmu(destination, source, size);
}
