using System.IO;

namespace RetroMediaLab.Chips.Controllers.Sega.Modem;

internal static partial class DreamcastModem
{
    internal static partial void Init();
    internal static partial void Reset();
    internal static partial void Term();
    internal static partial uint ReadMemArea0_006(uint address, uint size);
    internal static partial void WriteMemArea0_006(uint address, uint data, uint size);
    internal static partial void Serialize(BinaryWriter writer);
    internal static partial void Deserialize(BinaryReader reader, int version);
}
