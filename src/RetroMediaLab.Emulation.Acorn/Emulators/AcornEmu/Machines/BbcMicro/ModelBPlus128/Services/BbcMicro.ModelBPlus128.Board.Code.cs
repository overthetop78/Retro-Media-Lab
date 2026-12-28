using ModelBPlusConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelBPlus.Constants.ModelBPlusConstants;
using Io = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.BbcMicroIoConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelBPlus128;

internal sealed partial class BbcMicroModelBPlus128Board
{
    public bool TryReadCode(ushort address, out byte value)
    {
        if (address is >= Io.IoWindowStart and < Io.IoWindowEnd)
        {
            value = 0;
            return false;
        }
        // The instruction being inspected selects its own shadow mapping.
        value = address < Io.DirectRamEnd
            ? _plusMemory.Read(address, address, _ram)
            : ReadBus(address);
        return true;
    }
    private readonly bool _deferredReadCycles;

    public bool SupportsDeferredReadCycles => _deferredReadCycles;

    public bool TryGetDirectReadPage(ushort address, out ReadOnlyMemory<byte> bytes, out ushort physicalAddress)
    {
        bytes = default;
        physicalAddress = 0;
        if (!_deferredReadCycles || (address & (Io.DirectReadPageBytes - 1)) != 0)
            return false;
        if (address < ModelBPlusConstants.ShadowStart)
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
