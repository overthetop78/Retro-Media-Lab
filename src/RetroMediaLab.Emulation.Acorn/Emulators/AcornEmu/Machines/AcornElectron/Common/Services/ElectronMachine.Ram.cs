using RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Interfaces;
using RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services;
using ElectronConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Common.Constants.ElectronConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Common.Services;

internal sealed partial class ElectronMachine : IElectronRamPins
{
    private byte _ramRow;
    private byte _ramInput;
    private bool _ramRasHigh = true;
    private bool _ramCasHigh = true;

    byte IElectronRamPins.Data => _ramInput;

    void IElectronRamPins.Drive(byte address, bool rowStrobeHigh, bool columnStrobeHigh, bool writeEnableHigh, byte data)
    {
        if (_ramRasHigh && !rowStrobeHigh) _ramRow = address;
        if (_ramCasHigh && !columnStrobeHigh && !rowStrobeHigh)
        {
            var logical = ElectronUla.DecodeRamAddress(_ramRow, address);
            var odd = (address & ElectronConstants.RamOddColumnMask) != 0;
            var value = _ram[logical];
            if (!writeEnableHigh)
            {
                value = ElectronUla.MergeRamData(value, data, odd);
                _ram[logical] = value;
            }
            _ramInput = ElectronUla.SelectRamData(value, odd);
        }
        _ramRasHigh = rowStrobeHigh;
        _ramCasHigh = columnStrobeHigh;
    }
}
