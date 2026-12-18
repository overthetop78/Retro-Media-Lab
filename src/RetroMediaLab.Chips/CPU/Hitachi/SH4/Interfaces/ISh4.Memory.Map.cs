namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public interface ISh4MemoryMap
{
    bool ReserveAddressSpace();
    void InitializeMappings();
    void ReleaseAddressSpace();
    void InitializeMap();
    void Map(uint region);
    void Initialize();
    void Reset(bool hard);
    void Terminate();
    bool TryReadCode(uint address, uint size, out uint value);
    bool HandleWriteFault(nuint address);
    void ProtectWatchedMemory();
    void UnprotectWatchedMemory();
    void ResetMemoryWatch();
    bool TryGetCodeMemory(uint address, uint length, out ReadOnlyMemory<byte> memory);

}
