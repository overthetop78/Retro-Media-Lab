using System.Buffers.Binary;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void CopyPhysicalDmaRead()
    {
        ref var t = ref _dmaTransaction;
        ref var bus = ref _busTransaction;
        if (bus.Type != Sh7095BusCycleType.DmaRead || bus.Completed != t.Size)
            throw new InvalidOperationException("The DMA source did not complete its bus transaction.");
        t.Data0 = bus.Data0; t.Data1 = bus.Data1; t.Data2 = bus.Data2; t.Data3 = bus.Data3;
        if (bus.LittleEndian)
        {
            if (t.Size == 2) t.Data0 = BinaryPrimitives.ReverseEndianness((ushort)t.Data0);
            else if (t.Size >= 4)
            {
                t.Data0 = BinaryPrimitives.ReverseEndianness(t.Data0);
                t.Data1 = BinaryPrimitives.ReverseEndianness(t.Data1);
                t.Data2 = BinaryPrimitives.ReverseEndianness(t.Data2);
                t.Data3 = BinaryPrimitives.ReverseEndianness(t.Data3);
            }
        }
        t.WordsRead = t.Size == 16 ? (byte)4 : (byte)1;
    }

}
