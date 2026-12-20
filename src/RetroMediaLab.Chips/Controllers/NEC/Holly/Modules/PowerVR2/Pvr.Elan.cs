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

internal sealed unsafe class PvrElan
{
    private readonly PvrGraphicsModule _module;
    internal PvrElan(PvrGraphicsModule module) => _module = module;

    internal IPvrElan? Device { get; set; }
    internal byte* Ram { get; set; }

    internal uint RamSize => _module.IsGeometryEnabled ? 32u * 1024 * 1024 : 0;

    internal IPvrElan? ForPlatform => _module.IsGeometryEnabled
        ? Device ?? throw new NotSupportedException(HollyGraphicsConstants.UnsupportedGeometryPlatform)
        : null;
}
