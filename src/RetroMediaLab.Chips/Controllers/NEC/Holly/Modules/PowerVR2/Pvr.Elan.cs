using System.IO;


namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal interface IPvrElan
{
    void InitializeMemoryMap(IHollyAddressMap addressMap);
    void MapMemory(IHollyAddressMap addressMap, uint region);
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

    internal static uint RamSize => global::RetroMediaLab.Chips.Controllers.NEC.Holly.Holly.GraphicsIsNaomi2 ? 32u * 1024 * 1024 : 0;

    internal static IPvrElan? ForPlatform => global::RetroMediaLab.Chips.Controllers.NEC.Holly.Holly.GraphicsIsNaomi2
        ? Device ?? throw new NotSupportedException(HollyGraphicsConstants.UnsupportedGeometryPlatform)
        : null;
}
