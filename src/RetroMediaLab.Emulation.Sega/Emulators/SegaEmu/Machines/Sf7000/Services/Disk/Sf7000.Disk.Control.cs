using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Constants.Sf7000DiskConstants;
using System.IO;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.UPD765A.Services;
using TrackEncodingAttributeKeys = RetroMediaLab.Emulation.Constants.EmulationDiskEncoding;
using C = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services.Disk;

internal sealed partial class Sf7000DiskDrive
{
    internal void Reset()
    {
        PublishWriteWindow(CurrentNanoseconds);
        _lastMasterTick = _clockRemainder = 0;
        _cellRemainder = _cell = 0;
        _motor = _window = false;
        _image?.Mechanics.SetMotor(false);
        PrepareControllerEvent();
        Controller.SetReset(false);
        _resetAsserted = false;
        Controller.Reset();
        Controller.SetIndex(false);
    }

    internal void SetControl(byte value, byte mask)
    {
        bool motor = (mask & 2) != 0 && (value & 2) == 0;
        if (_motor && !motor) PublishWriteWindow(CurrentNanoseconds);
        _motor = motor;
        _image?.Mechanics.SetMotor(motor);
        PrepareControllerEvent();
        _resetAsserted = (mask & value & 8) != 0;
        Controller.SetReset(_resetAsserted);
        Controller.SetTerminalCount((mask & value & 4) != 0);
        Controller.SetIndex(Index);
        if (_motor && Controller.WriteEnable && _writingImage is null) CaptureWriteEnable(_serialHalfClocks, true);
    }

    private byte DriveStatus(int unit)
    {
        if (unit != 0) return 0;
        byte status = 0;
        if (_cylinder == 0) status |= C.TrackZeroPin;
        if (_motor && _image is not null) status |= C.ReadyPin;
        if (IsReadOnly) status |= C.WriteProtectedPin;
        return status;
    }

    private void Step(int unit, int direction)
    {
        if (unit == 0) _cylinder = Math.Clamp(_cylinder + direction, 0, Cylinders - 1);
    }
}
