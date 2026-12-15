using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
#if OPTIMIZED_DMA
    private static readonly byte[] DmaMemoryType = InitializeDmaMemoryType();
#endif
#if OPTIMIZED_DMA
private static byte[] InitializeDmaMemoryType()
    {
        var memoryType = new byte[0x20000000 >> 19];
        memoryType[0x00200000 >> 19] = 0x24;
        memoryType[0x00280000 >> 19] = 0x24;
        memoryType[0x05A00000 >> 19] = 0x22;
        memoryType[0x05A80000 >> 19] = 0x22;
        memoryType[0x05C00000 >> 19] = 0x12;
        memoryType[0x05E00000 >> 19] = 0x12;
        memoryType[0x05E80000 >> 19] = 0x12;
        memoryType[0x05F00000 >> 19] = 0x23;
        memoryType.AsSpan((0x06000000 >> 19), 0x02000000 >> 19).Fill(0x24);
        return memoryType;
    }
#endif
#if OPTIMIZED_DMA
private Span<byte> DmaMemoryPointer(uint address) =>
        DmaMemory is { } memory ? memory.GetBuffer(address, DmaMemoryType[(address & 0x1FF80000) >> 19]) : default;
#endif
#if OPTIMIZED_DMA
    private static uint ByteSwap16(uint value) =>
        ((value >> 8) & 0x00FF00FF) | ((value & 0x00FF00FF) << 8);
#endif
}
