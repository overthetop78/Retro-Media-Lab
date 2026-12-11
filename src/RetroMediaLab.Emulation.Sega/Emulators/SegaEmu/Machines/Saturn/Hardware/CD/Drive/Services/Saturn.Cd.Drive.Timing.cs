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

    private int ExecuteCommandCycle()
    {
        if (_communication == CommunicationState.Reset)
        {
            _drive.State.CurrentOperation = (byte)GetMediaOperation();
            MakeStatusData(_drive.State, _drive.StateData);
            _communication = CommunicationState.NoTransfer;
            return TimePowerOn + TimeWaiting;
        }
        else if (_communication == CommunicationState.SendingFirstByte || _communication == CommunicationState.SendingByte)
            return TimeByte;
        else if (_communication == CommunicationState.NoTransfer)
        {
            _drive.BitCounter = 0;
            _drive.ByteCounter = 0;
            _communication = CommunicationState.SendingFirstByte;
            Array.Clear(_drive.ReceivedData);
            sh1.SetStart(true);
            sh1.SetOutputEnableFallingEdge();
            return TimeStart;
        }
        else if (_communication == CommunicationState.WaitToOeFirstByte)
        {
            sh1.SetOutputEnableFallingEdge();
            sh1.SetStart(false);
            _communication = CommunicationState.SendingByte;
            return TimeOe;
        }
        else if (_communication == CommunicationState.WaitToOe)
        {
            sh1.SetOutputEnableFallingEdge();
            _communication = CommunicationState.SendingByte;
            return TimeOe;
        }
        else if (_communication == CommunicationState.WaitToRxio)
            return DoCommand();

        Debug.Fail("Unknown Saturn CD drive communication state.");
        return 1;
    }

    public void Execute(int cycles)
    {
        int remainder = _drive.CyclesRemainder - cycles;
        while (remainder < 0)
            remainder += ExecuteCommandCycle();
        _drive.CyclesRemainder = remainder;
    }
}
