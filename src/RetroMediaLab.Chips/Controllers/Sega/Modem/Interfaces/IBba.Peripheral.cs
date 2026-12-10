using System.IO;

namespace RetroMediaLab.Chips.Controllers.Sega.Modem;

public interface IBbaPeripheral
{
    void ConfigureMacAddress(ReadOnlySpan<byte> address);
    int ReceiveFrame(ReadOnlySpan<byte> frame);
    uint ReadMem(uint address, uint size);
    void WriteMem(uint address, uint data, uint size);
    void Reset(bool hard);
    void Term();
    void Serialize(BinaryWriter writer);
    void Deserialize(BinaryReader reader, int version);
}
