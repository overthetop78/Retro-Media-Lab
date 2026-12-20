using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Compact.Constants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Compact;

internal sealed partial class BbcMasterCompactBoard
{
    private byte ReadEepromPort() => (byte)(CompactEepromConstants.OpenInputs
        | (_eeprom.ClockHigh ? CompactEepromConstants.ClockMask : 0)
        | (_eeprom.DataHigh ? CompactEepromConstants.DataMask : 0));

    private void WriteEepromPort(byte value) => _eeprom.SetLines(
        (value & CompactEepromConstants.ClockMask) != 0,
        (value & CompactEepromConstants.DataMask) != 0);
}
