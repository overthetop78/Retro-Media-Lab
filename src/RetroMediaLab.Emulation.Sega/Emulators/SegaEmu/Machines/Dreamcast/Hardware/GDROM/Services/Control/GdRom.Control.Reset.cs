using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal sealed unsafe partial class GdRom
{
    private void ResetDrive()
    {
        SetDisc();
        SetState(DriveState.WaitCmd);
    }

    internal void RegTerm()
    {
        if (_schedulerId < 0)
            return;
        int schedulerId = _schedulerId;
        _schedulerId = -1;
        Bus.UnregisterEvent(schedulerId);
    }

    internal void RegReset(bool hard)
    {
        if (_schedulerId >= 0)
            Bus.RequestEvent(_schedulerId, -1);
        if (hard)
        {
            _hardware = default;
            fixed (DriveHardwareInfo* hardware = &_hardware)
            {
                hardware->Speed = 0;
                hardware->StandbyHigh = 0x00;
                hardware->StandbyLow = DefaultStandbyTime;
                hardware->ReadFlags = DefaultReadFlags;
                hardware->ReadRetry = DefaultReadRetry;
                DriveInformation.CopyTo(new Span<byte>(hardware->DriveInfo, 8));
                SystemVersion.CopyTo(new Span<byte>(hardware->SystemVersion, 8));
                SystemDate.CopyTo(new Span<byte>(hardware->SystemDate, 6));
            }

            Media.TermDrive();
        }

        _deviceControl = 0;
        _commandInterruptPending = false;
        _openRequested = false;
        _scanStep = 0;
        Bus.SetCommandInterrupt(false);
        _state = DriveState.WaitCmd;
        SenseAsc = 0;
        SenseAscq = 0;
        SenseKey = 0;
        _setModeOffset = 0;
        _readParameters = default;
        _packet = default;
        Dma.Clear();
        Pio.Clear();
        _ataCommand = 0;
        _cdda = default;
        InvalidateCddaSector();
        _discType = GdRomDiscType.NoDisk;
        _dataWriteMode = 0;
        _driveSelect = MasterDriveSelect;
        _error = default;
        _interruptReason = default;
        _features = default;
        _sectorCount = default;
        _sectorNumber = default;
        _status = default;
        _byteCount = default;
        DiscChange();
    }
}
