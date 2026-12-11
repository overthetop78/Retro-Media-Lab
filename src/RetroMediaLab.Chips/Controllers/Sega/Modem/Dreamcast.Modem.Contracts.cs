using System.IO;

namespace RetroMediaLab.Chips.Controllers.Sega.Modem;

public static partial class DreamcastModem
{
    public static partial void Init();
    public static partial void Reset();
    public static partial void Term();
    public static partial uint ReadMemArea0_006(uint address, uint size);
    public static partial void WriteMemArea0_006(uint address, uint data, uint size);
    internal static partial void Serialize(BinaryWriter writer);
    internal static partial void Deserialize(BinaryReader reader, int version);
}
