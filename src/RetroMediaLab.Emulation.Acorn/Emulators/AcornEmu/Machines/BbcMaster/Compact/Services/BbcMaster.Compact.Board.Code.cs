using Io = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.BbcMicroIoConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Compact;

internal sealed partial class BbcMasterCompactBoard
{
    public bool TryReadCode(ushort address, out byte value)
    {
        if (address is >= Io.IoWindowStart and < Io.IoWindowEnd && !_masterMemory.TestRom(address))
        {
            value = 0;
            return false;
        }
        // The instruction being inspected selects its own shadow mapping.
        value = address < Io.DirectRamEnd
            ? _masterMemory.Read(address, address, _ram)
            : ReadBus(address);
        return true;
    }
}
