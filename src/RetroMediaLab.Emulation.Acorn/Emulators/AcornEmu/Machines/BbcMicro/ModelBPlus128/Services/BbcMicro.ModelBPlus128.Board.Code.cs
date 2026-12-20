using Io = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.BbcMicroIoConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelBPlus128;

internal sealed partial class BbcMicroModelBPlus128Board
{
    public bool TryReadCode(ushort address, out byte value)
    {
        value = 0;
        return false;
    }
    private readonly bool _deferredReadCycles;

    public bool SupportsDeferredReadCycles => _deferredReadCycles;

    public bool TryGetDirectReadPage(ushort address, out ReadOnlyMemory<byte> bytes, out ushort physicalAddress)
    {
        bytes = default;
        physicalAddress = 0;
        if (!_deferredReadCycles || (address & (Io.DirectReadPageBytes - 1)) != 0)
            return false;
        if (address < Io.DirectRamEnd)
        {
            int offset = address & (_ram.Length - 1);
            bytes = _ram.AsMemory(offset, Io.DirectReadPageBytes);
            physicalAddress = checked((ushort)offset);
            return true;
        }
        if (address >= Io.MosStart && (address < Io.IoWindowStart || address >= Io.IoWindowEnd))
        {
            bytes = _mos.AsMemory(address & Io.MosMask, Io.DirectReadPageBytes);
            physicalAddress = address;
            return true;
        }
        return false;
    }

    public void CompleteDirectReadCycle() => CompleteViaBusCycle();
}
