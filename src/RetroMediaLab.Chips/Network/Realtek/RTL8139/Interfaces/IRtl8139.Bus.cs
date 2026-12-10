using System.IO;

namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public interface IRtl8139Bus
{
    long NowNanoseconds { get; }
    int NanosecondsToCycles(long delay);
    void ValidatePciBar(int region, ulong size);
    void ReadDma(ulong address, Span<byte> destination);
    void WriteDma(ulong address, ReadOnlySpan<byte> source);
    void SetInterrupt(int level);
    void SendFrame(ReadOnlySpan<byte> frame);
    int RegisterEvent(Func<int> callback);
    void RequestEvent(int id, int cycles);
    void UnregisterEvent(int id);
    void CaptureEvent(BinaryWriter writer, int id);
    void RestoreEvent(BinaryReader reader, int id);
}
