using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal sealed unsafe partial class GdRom
{
    private void ProcessSpiRequestMode(byte* packet)
    {
        fixed (DriveHardwareInfo* hardware = &_hardware)
        {
            hardware->Speed = 0;
            hardware->Reserved0[0] = 0;
            hardware->Reserved0[1] = 0;
            hardware->Reserved1 = 0;
            hardware->Reserved2[0] = 0;
            hardware->Reserved2[1] = 0;
            hardware->ReadFlags &= GdRom.ReadFlagsMask;
            Debug.WriteLine(string.Format(GdRomDiagnostics.SPIREQMODECdRomSpeedFlags, hardware->Speed, hardware->ReadFlags, hardware->ReadRetry));
            EndSpiPioSlice((byte*)hardware, (uint)sizeof(DriveHardwareInfo), packet[2], packet[4]);
        }

        return;
    }

    private void ProcessSpiSetMode(byte* packet)
    {
        {
            Debug.WriteLine(GdRomDiagnostics.SPISETMODE);
            uint offset = packet[2];
            uint count = Math.Min((uint)packet[4], 10u - offset);
            _setModeOffset = offset;
            EndSpiPioRead(count, DriveState.ProcessSetMode);
            return;
        }
    }
}
