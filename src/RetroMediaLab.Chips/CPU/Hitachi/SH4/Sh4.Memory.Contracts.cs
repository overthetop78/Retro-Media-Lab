using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4AddressSpace
{
    internal unsafe nuint RamBuffer => (nuint)Unsafe.AsPointer(ref MainRam[0]);

    internal Func<uint, byte> ReadGuest8 => _readMemory8;
    internal Func<uint, ushort> ReadGuest16 => _readMemory16;
    internal Func<uint, ushort> ReadGuestInstruction => _readInstruction16;
    internal Func<uint, uint> ReadGuest32 => _readMemory32;
    internal Func<uint, ulong> ReadGuest64 => _readMemory64;

    internal Action<uint, byte> WriteGuest8 => _writeMemory8;
    internal Action<uint, ushort> WriteGuest16 => _writeMemory16;
    internal Action<uint, uint> WriteGuest32 => _writeMemory32;
    internal Action<uint, ulong> WriteGuest64 => _writeMemory64;

    internal byte Read8WithoutMmu(uint address) => Read8(address);
    internal ushort ReadMemory16WithoutMmu(uint address) => Read16(address);
    internal uint Read32WithoutMmu(uint address) => Read32(address);

    internal void Write8WithoutMmu(uint address, byte data) => Write8(address, data);
    internal void Write16WithoutMmu(uint address, ushort data) => Write16(address, data);
    internal void Write32WithoutMmu(uint address, uint data) => Write32(address, data);



    internal static bool IsOnRam(uint address)
    {
        return ((address >> 26) & 7) == 3 && ((address >> 29) & 7) != 7;
    }
}
