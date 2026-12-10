using System.IO;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public interface IGaps
{
    uint ReadMem(uint address, uint size);
    void WriteMem(uint address, uint data, uint size);
    void ReadDma(ulong address, Span<byte> destination);
    void WriteDma(ulong address, ReadOnlySpan<byte> source);
    void SetPciIrq(int level);
    void Reset();
    void Serialize(BinaryWriter writer);
    void Deserialize(BinaryReader reader);
}
