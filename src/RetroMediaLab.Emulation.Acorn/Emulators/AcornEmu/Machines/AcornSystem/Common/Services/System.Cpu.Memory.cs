using SystemConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Constants.SystemConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services;

internal static class SystemCpuMemory
{
    // Only the CPU card RAM and the monitor ROM have fixed, contiguous pages.
    // The System 1 monitor is mirrored, so expose its actual offset.
    internal static bool TryGetPage(ushort address, byte[] ram, byte[] rom, int romStart,
        out ReadOnlyMemory<byte> bytes, out ushort physicalAddress)
    {
        const int size = SystemConstants.CpuPageBytes;
        bytes = default;
        physicalAddress = address;
        if ((address & (size - 1)) != 0) return false;
        if (address < SystemConstants.CpuCardRamBytes)
        {
            bytes = ram.AsMemory(address, size);
            return true;
        }
        if (address < romStart) return false;
        int offset = (address - romStart) % rom.Length;
        if (rom.Length - offset < size) return false;
        physicalAddress = (ushort)(romStart + offset);
        bytes = rom.AsMemory(offset, size);
        return true;
    }
}
