using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal static unsafe partial class GdRom
{
    private static void EndSpiPioRead(uint length, DriveState nextState)
    {
        if (length >= PioBuffer.Capacity || !Pio.ResetSize(length))
        {
            RejectPioTransfer();
            return;
        }

        Pio.NextState = nextState;
        if (length == 0)
            SetState(nextState);
        else
            SetState(DriveState.PioGetData);
    }
}
