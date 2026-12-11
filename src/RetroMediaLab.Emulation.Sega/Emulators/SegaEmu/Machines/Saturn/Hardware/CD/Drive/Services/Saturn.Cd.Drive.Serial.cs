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

    public int GetSerialBit()
    {
        int bit = 1 << (7 - _drive.BitCounter);
        return (_drive.StateData[_drive.ByteCounter] & bit) != 0 ? 1 : 0;
    }

    public void SetSerialBit(int bit)
    {
        _drive.ReceivedData[_drive.ByteCounter] |= (byte)(bit << _drive.BitCounter);
        _drive.BitCounter++;

        if (_drive.BitCounter == 8)
        {
            _drive.ByteCounter++;
            _drive.BitCounter = 0;
            // In cd_drive.c the OE rising edge is trace-only.

            if (_communication == CommunicationState.SendingFirstByte)
                _communication = CommunicationState.WaitToOeFirstByte;
            else if (_communication == CommunicationState.SendingByte)
                _communication = CommunicationState.WaitToOe;

            if (_drive.ByteCounter == 13)
                _communication = CommunicationState.WaitToRxio;
        }
    }

    private static void SetChecksum(Span<byte> data)
    {
        byte parity = 0;
        for (int index = 0; index < 11; index++)
            parity = unchecked((byte)(parity + data[index]));
        data[11] = unchecked((byte)~parity);
        data[12] = 0;
    }
}
