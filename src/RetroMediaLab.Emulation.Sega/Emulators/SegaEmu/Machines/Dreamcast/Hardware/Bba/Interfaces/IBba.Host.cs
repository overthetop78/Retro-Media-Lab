using RetroMediaLab.Network.Interfaces;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;

public interface IBbaHost
{
    long NowNanoseconds { get; }
    int NanosecondsToCycles(long delay);
    bool Enabled { get; }
    bool IsSupported { get; }
    INetworkSession? Transport { get; }
    int Register(int tag, Func<int, int, int, nint, int> callback);
    void Request(int id, int cycles);
    void Unregister(int id);
    void Serialize(BinaryWriter writer, int id);
    void Deserialize(BinaryReader reader, int id);
    void SetPciInterrupt(bool asserted);
    void ValidatePciBar(int region, ulong size);
}

