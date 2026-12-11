namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public unsafe interface IHollyMemory
{
    byte* Ram { get; }
    uint RamSize { get; }
    uint RamMask { get; }
    uint Read32WithoutMmu(uint address);
    byte* GetMemoryPointer(uint address, uint size);
    void CopyBlockWithoutMmu(uint destination, uint source, uint size);
    void WriteBlockWithoutMmu(uint address, uint* source, uint size);
}
