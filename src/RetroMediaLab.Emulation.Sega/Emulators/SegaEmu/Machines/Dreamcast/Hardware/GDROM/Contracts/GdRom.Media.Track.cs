using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
public readonly record struct GdRomMediaTrack(int Session, int Number, uint StartFad, uint EndFadExclusive, bool IsAudio)
{
    internal byte Control => IsAudio ? (byte)0 : (byte)4;
}
