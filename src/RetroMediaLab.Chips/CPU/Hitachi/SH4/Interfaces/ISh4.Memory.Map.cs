using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public unsafe interface ISh4MemoryMap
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
    bool HandlePeripheralWriteFault(nuint address);
    void WriteStoreQueue(uint address, MemoryBurst32* data);
    void ProtectWatchedMemory();
    void UnprotectWatchedMemory();
    void ResetMemoryWatch();
    bool TryGetCodeMemory(uint address, uint length, out ReadOnlyMemory<byte> memory);

}
