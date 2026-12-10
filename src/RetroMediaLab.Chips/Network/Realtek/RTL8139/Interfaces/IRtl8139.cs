using System.IO;

namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public interface IRtl8139 : IDisposable
{
    ReadOnlySpan<byte> PciConfiguration { get; }
    ulong ReadPort(ulong address, uint size);
    void WritePort(ulong address, ulong value, uint size);
    void Reset();
    bool CanReceive();
    nint Receive(ReadOnlySpan<byte> frame);
    void Serialize(BinaryWriter writer);
    bool Deserialize(BinaryReader reader, int version);
}
