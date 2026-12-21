using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRomMediaConstants;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
public sealed unsafe partial class GdRomMedia
{
    public void SerializeAudioSamples(BinaryWriter writer) => _drive.SerializeAudioSamples(writer);
    public void Serialize(BinaryWriter writer)
    {
        writer.Write(Volatile.Read(ref _nullDriveDiscType));
        writer.Write(Subchannel);
        _drive.Bus.CaptureEvent(writer, _swapSchedulerId);
    }
}
