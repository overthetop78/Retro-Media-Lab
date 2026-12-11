using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRomMediaConstants;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
public sealed unsafe partial class GdRomMedia
{
    public void ReadAudioSample(out int left, out int right) => GdRom.ReadCddaSample(out left, out right);
    public void ResetAudioSamples() => GdRom.ResetAudioSamples();
}
