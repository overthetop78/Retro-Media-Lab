global using BroadbandAdapter = RetroMediaLab.Chips.Controllers.Sega.Bba.BroadbandAdapter;

using System.IO;

namespace RetroMediaLab.Chips.Controllers.Sega.Bba;

internal static unsafe partial class BroadbandAdapter
{
    internal static partial void Term();
    internal static partial void Reset(bool hard);
    internal static partial uint ReadMem(uint address, uint size);
    internal static partial void WriteMem(uint address, uint data, uint size);
    internal static partial void Serialize(BinaryWriter writer);
    internal static partial void Deserialize(BinaryReader reader, int version);
    internal static partial int ReceiveFrame(ReadOnlySpan<byte> packet);
}
