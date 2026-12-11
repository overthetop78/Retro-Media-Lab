using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal static unsafe partial class GdRom
{
    internal static void SerializeAudioSamples(BinaryWriter writer)
    {
        writer.Write(MemoryMarshal.AsBytes(CddaSector.AsSpan()));
        writer.Write(_cddaIndex);
    }

    internal static void Serialize(BinaryWriter writer)
    {
        writer.Write(MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref _hardware, 1)));
        writer.Write(SenseAsc);
        writer.Write(SenseAscq);
        writer.Write(SenseKey);
        writer.Write(MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref _packet, 1)));
        writer.Write(_setModeOffset);
        writer.Write(MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref _readParameters, 1)));
        Dma.Serialize(writer);
        Pio.Serialize(writer);
        writer.Write(_ataCommand);
        writer.Write(MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref _cdda, 1)));
        writer.Write((int)_state);
        writer.Write((int)_discType);
        writer.Write(_dataWriteMode);
        writer.Write(_driveSelect);
        writer.Write(_error.Raw);
        writer.Write(_interruptReason.Raw);
        writer.Write(_features.Raw);
        writer.Write(_sectorCount.Raw);
        writer.Write(_sectorNumber.Raw);
        writer.Write(_status.Raw);
        writer.Write(_byteCount.Full);
        writer.Write(_deviceControl);
        writer.Write(_commandInterruptPending);
        writer.Write(_openRequested);
        writer.Write(_scanStep);
        Bus.CaptureEvent(writer, _schedulerId);
    }
}
