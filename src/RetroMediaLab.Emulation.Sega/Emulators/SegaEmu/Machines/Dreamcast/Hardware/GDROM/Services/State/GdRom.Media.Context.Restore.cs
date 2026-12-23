using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRomMediaConstants;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
public sealed unsafe partial class GdRomMedia
{
    public void DeserializeAudioSamples(BinaryReader reader) => _drive.DeserializeAudioSamples(reader);
    public void Deserialize(BinaryReader reader)
    {
        Volatile.Write(ref _nullDriveDiscType, reader.ReadInt32());
        reader.BaseStream.ReadExactly(Subchannel);
        _drive.Bus.RestoreEvent(reader, _swapSchedulerId);
    }
}
