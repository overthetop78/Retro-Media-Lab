namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

internal enum Sh7095MemoryArea : byte
{
    Cached,
    CacheThrough,
    AssociativePurge,
    AddressArray,
    DataArray,
    SdramMode,
    InternalRegisters,
    Reserved
}
