using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal static unsafe partial class GdRom
{
    private static void EndSpiPio(byte* buffer, uint length, DriveState nextState = DriveState.PioEnd)
    {
        if (buffer != null)
        {
            if (length >= PioBuffer.Capacity)
            {
                RejectPioTransfer();
                return;
            }

            new ReadOnlySpan<byte>(buffer, (int)length).CopyTo(MemoryMarshal.AsBytes(Pio.Fill(length)));
        }

        Pio.NextState = nextState;
        if (Pio.IsEmpty)
            SetState(nextState);
        else
            SetState(DriveState.PioSendData);
    }

    private static void EndSpiPioSlice(byte* buffer, uint size, uint offset, uint requestedLength)
    {
        offset = Math.Min(offset, size);
        EndSpiPio(buffer + offset, Math.Min(requestedLength, size - offset));
    }

    private static void RejectPioTransfer()
    {
        Pio.Clear();
        _byteCount.Full = 0;
        SenseKey = 5; // ILLEGAL REQUEST: invalid field in CDB.
        SenseAsc = 0x24;
        SenseAscq = 0;
        _error.Abrt = 1;
        _status.Check = 1;
        SetState(DriveState.ProcessPacketDone);
    }
}
