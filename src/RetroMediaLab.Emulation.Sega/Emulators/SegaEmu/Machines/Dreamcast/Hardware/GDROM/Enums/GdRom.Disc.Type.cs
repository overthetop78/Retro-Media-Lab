using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
public enum GdRomDiscType
{
    CdDA = 0x00,
    CdRom = 0x10,
    CdRom_XA = 0x20,
    CdRom_Extra = 0x30,
    CdRom_CDI = 0x40,
    GdRom = 0x80,
    NoDisk = 0x1,
    Open = 0x2
}
