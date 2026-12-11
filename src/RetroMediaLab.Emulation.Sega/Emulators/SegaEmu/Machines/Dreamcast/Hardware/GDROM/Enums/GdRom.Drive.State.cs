using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal static unsafe partial class GdRom
{
    private enum DriveState
    {
        WaitCmd,
        ProcessAta,
        WaitPacket,
        ProcessPacket,
        PioSendData,
        PioGetData,
        PioEnd,
        ProcessPacketDone,
        ReadSectorPio,
        ReadSectorDma,
        ProcessSetMode,
    }
}
