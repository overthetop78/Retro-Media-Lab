using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal static unsafe partial class GdRom
{
    private const uint ATA_NOP = 0x00;
    private const uint ATA_SOFT_RESET = 0x08;
    private const uint ATA_EXEC_DIAG = 0x90;
    private const uint ATA_SPI_PACKET = 0xA0;
    private const uint ATA_IDENTIFY_DEV = 0xA1;
    private const uint ATA_IDENTIFY = 0xEC;
    private const uint ATA_SET_FEATURES = 0xEF;
}
