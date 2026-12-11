using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Interfaces;
using RetroMediaLab.Chips.CPU.Hitachi.SH1;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;
using RetroMediaLab.Chips.Controllers.Sega;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Media;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Drive;

internal sealed partial class SaturnCdDrive
{

    private void UpdateSeekStatus()
    {
        UpdateStatusInfo();
        _drive.State.CurrentOperation = (byte)StatusOperation.Seeking;
        MakeStatusData(_drive.State, _drive.StateData);
        _communication = CommunicationState.NoTransfer;
    }

    private void DoSeekCommon(StatusOperation postSeekState)
    {
        _drive.DiscFad = unchecked(GetFadFromCommand(_drive.ReceivedData) - 4);
        _drive.TargetFad = _drive.DiscFad;
        _drive.SeekTime = 0;
        _drive.PostSeekState = (byte)postSeekState;
    }

    private void DoSeek()
    {
        DoSeekCommon(StatusOperation.Idle);
        UpdateSeekStatus();
    }
}
