using ElectronVideoConstants = RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Constants.ElectronVideoConstants;
using ElectronVideoTimingConstants = RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Constants.ElectronVideoTimingConstants;

namespace RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services;

internal sealed partial class ElectronVideo
{
    private void AdvanceMemory(int previousDot, int nextDot)
    {
        if (previousDot < ElectronVideoTimingConstants.HorizontalSyncStart && nextDot >= ElectronVideoTimingConstants.HorizontalSyncStart)
        {
            if (_raster == _modeRasters - 1)
                _rowAddress = _byteAddress & ElectronVideoConstants.RowAddressMask;
            else
                _byteAddress = _rowAddress;
        }
        if (previousDot < ElectronVideoTimingConstants.HorizontalSyncEnd && nextDot >= ElectronVideoTimingConstants.HorizontalSyncEnd)
        {
            if (++_raster >= _modeRasters) _raster = 0;
        }
    }

    private int FieldStart => Mode == ElectronVideoConstants.LowStartObservedMode && _start < ElectronVideoConstants.LowStartLimit
        && (_start & ElectronVideoConstants.LowStartLinearBit) == 0
            ? ElectronVideoConstants.DefaultStart | (_start & ElectronVideoConstants.LowStartOffsetMask)
            : _start;

    private int Wrap(int address)
    {
        if (Mode == ElectronVideoConstants.LowStartObservedMode && address == ElectronVideoConstants.LowStartCarryAddress) return ElectronVideoConstants.DefaultStart;
        return address >= ElectronVideoConstants.VideoWrapAddress ? address - ElectronVideoConstants.ModeBytes[Mode] : address;
    }
}
