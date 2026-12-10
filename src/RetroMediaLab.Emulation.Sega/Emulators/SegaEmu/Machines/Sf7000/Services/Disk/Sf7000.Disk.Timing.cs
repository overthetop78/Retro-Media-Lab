using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Constants.Sf7000DiskConstants;
using System.IO;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.UPD765A.Services;
using TrackEncodingAttributeKeys = RetroMediaLab.Emulation.Constants.EmulationDiskEncoding;
using C = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services.Disk;

internal sealed partial class Sf7000DiskDrive
{
    internal void Advance(ulong masterTick, uint masterClock)
    {
        if (masterTick <= _lastMasterTick) return;
        ulong numerator = (masterTick - _lastMasterTick) * C.ReferenceClockHz + _clockRemainder;
        int ticks = checked((int)(numerator / masterClock));
        _clockRemainder = numerator % masterClock;
        _lastMasterTick = masterTick;
        while (ticks != 0)
        {
            if (!_motor || _image is null)
            {
                AdvanceController(ticks);
                return;
            }
            int step = Math.Min(ticks, CellTicks - _cellRemainder);
            AdvanceController(step);
            ticks -= step;
            _cellRemainder += step;
            if (_cellRemainder != CellTicks) continue;
            _cellRemainder = 0;
            PrepareControllerEvent();
            Controller.SetWriteClock(false);
            Controller.SetWriteClock(true);
            if (Controller.Active && Controller.HeadLoaded && Controller.Mfm)
            {
                _window = !_window;
                Controller.SetReadSignals(_window, false);
                if (Track()[_cell])
                    Controller.SetReadSignals(_window, true);
            }
            _cell = (_cell + 1) % RevolutionCells;
            if (_cell == 0) PublishWriteWindow(CurrentNanoseconds, keepWriting: true);
            Controller.SetIndex(Index);
        }
    }
    private void AdvanceController(int ticks)
    {
        PrepareControllerEvent();
        Controller.Advance(ticks);
        if (!_resetAsserted) _serialHalfClocks += (ulong)ticks * 2;
        _timeTicks += (ulong)ticks;
    }

}
