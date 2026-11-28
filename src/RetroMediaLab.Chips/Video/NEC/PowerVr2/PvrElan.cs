using System.IO;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Chips.Video.NEC.PowerVr2;

internal interface IPvrElan
{
    void InitializeMemoryMap(Sh4AddressSpace addressSpace);
    void MapMemory(Sh4AddressSpace addressSpace, uint region);
    void Init();
    void Reset(bool hard);
    void Term();
    void Serialize(BinaryWriter writer, bool rollback);
    void Deserialize(BinaryReader reader, int version, bool rollback);
}

internal static unsafe class PvrElan
{
    internal static IPvrElan? Device { get; set; }
    internal static byte* Ram { get; set; }

    internal static uint RamSize => Sh4DreamcastRuntime.Platform.IsNaomi2 ? 32u * 1024 * 1024 : 0;

    internal static IPvrElan? ForPlatform => Sh4DreamcastRuntime.Platform.IsNaomi2
        ? Device ?? throw new NotSupportedException(nameof(Sh4PlatformSystem.Naomi2))
        : null;
}
