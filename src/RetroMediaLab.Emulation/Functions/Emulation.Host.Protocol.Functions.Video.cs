using System.Globalization;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Numerics;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Services;

namespace RetroMediaLab.Emulation.Functions;

internal static partial class EmulationHostProtocolFunctions
{
    private static EmulationVideoScanMode ReadVideoScanMode(BinaryReader reader)
    {
        var mode = (EmulationVideoScanMode)reader.ReadInt32();
        if (!Enum.IsDefined(mode)) throw new InvalidDataException(EmulationHostProtocolConstants.InvalidSharedVideoMetadata);
        return mode;
    }

    /// <summary>Ouvre et libère la mémoire vidéo et sa vue autour du callback qui les emprunte.</summary>
    internal static void WithSharedVideoMap(string videoMapName, long viewOffset, Action<MemoryMappedViewAccessor> run)
    {
        using var videoMemory = OpenSharedVideoMemory(videoMapName, MemoryMappedFileAccess.ReadWrite);
        using var videoMap = videoMemory.CreateViewAccessor(viewOffset, EmulationHostProtocolConstants.VideoMapCapacity,
            MemoryMappedFileAccess.ReadWrite);
        run(videoMap);
    }

    /// <summary>Calcule une capacité de slot bornée et arrondie à une puissance de deux.</summary>
    internal static int CalculateVideoSlotCapacity(int frameLength, int minimumSlotCapacity, string hostName)
    {
        if (frameLength <= 0 || frameLength > EmulationHostProtocolConstants.VideoSlotCapacity)
            throw new InvalidDataException(string.Format(CultureInfo.InvariantCulture, EmulationHostProtocolConstants.InvalidVideoFrameLengthFormat, hostName, frameLength, EmulationHostProtocolConstants.VideoSlotCapacity));
        var minimum = Math.Max(frameLength, minimumSlotCapacity);
        return checked((int)BitOperations.RoundUpToPowerOf2((uint)minimum));
    }

    /// <summary>Écrit une image dans l’écrivain vidéo emprunté et transmet le nom et les dimensions du slot.</summary>
    internal static void WriteResizableSharedFrame(BinaryWriter writer, VideoFrame? frame, IEmulationSharedVideoWriter video)
    {
        writer.Write(frame is not null);
        if (frame is null) return;
        var length = frame.Pixels.Length;
        video.EnsureCapacity(length);
        var slot = (int)(frame.Sequence & (EmulationHostProtocolConstants.VideoSlotCount - 1));
        var pixels = frame.Pixels.ToArray();
        video.View!.WriteArray((long)slot * video.SlotCapacity, pixels, 0, pixels.Length);
        writer.Write(video.Name!);
        writer.Write(video.SlotCapacity);
        writer.Write(frame.Width);
        writer.Write(frame.Height);
        writer.Write(frame.Pitch);
        writer.Write((int)frame.PixelFormat);
        writer.Write(frame.AspectRatio);
        writer.Write(frame.Sequence);
        writer.Write(frame.Timestamp.Ticks);
        writer.Write((int)frame.ScanMode);
        writer.Write(slot);
        writer.Write(length);
    }

    /// <summary>Remplace si nécessaire les références de mémoire possédées par l’appelant, puis lit et valide l’image.</summary>
    internal static VideoFrame? ReadResizableSharedFrame(BinaryReader reader, ref MemoryMappedFile? memory, ref MemoryMappedViewAccessor? view, ref string? activeName, int minimumSlotCapacity)
    {
        if (!reader.ReadBoolean()) return null;
        var mapName = reader.ReadString();
        var slotCapacity = reader.ReadInt32();
        if (slotCapacity < minimumSlotCapacity
            || slotCapacity > EmulationHostProtocolConstants.VideoSlotCapacity
            || !BitOperations.IsPow2(slotCapacity))
            throw new InvalidDataException(EmulationHostProtocolConstants.InvalidSharedVideoMetadata);
        if (!string.Equals(mapName, activeName, StringComparison.Ordinal))
        {
            var previousView = view;
            var previousMemory = memory;
            view = null;
            memory = null;
            activeName = null;
            try { previousView?.Dispose(); }
            finally { previousMemory?.Dispose(); }
            var nextMemory = OpenSharedVideoMemory(mapName, MemoryMappedFileAccess.Read);
            try
            {
                view = nextMemory.CreateViewAccessor(0, checked((long)slotCapacity * EmulationHostProtocolConstants.VideoSlotCount), MemoryMappedFileAccess.Read);
                memory = nextMemory;
            }
            catch
            {
                nextMemory.Dispose();
                throw;
            }
            activeName = mapName;
        }
        var width = reader.ReadInt32();
        var height = reader.ReadInt32();
        var pitch = reader.ReadInt32();
        var format = (EmulationPixelFormat)reader.ReadInt32();
        var aspect = reader.ReadSingle();
        var sequence = reader.ReadInt64();
        var timestamp = TimeSpan.FromTicks(reader.ReadInt64());
        var scanMode = ReadVideoScanMode(reader);
        var slot = reader.ReadInt32();
        var length = reader.ReadInt32();
        if (width <= 0 || height <= 0 || pitch <= 0 || length != checked(pitch * height)
            || slot is < 0 or >= EmulationHostProtocolConstants.VideoSlotCount
            || length > slotCapacity)
            throw new InvalidDataException(EmulationHostProtocolConstants.InvalidSharedVideoMetadata);
        var pixels = GC.AllocateUninitializedArray<byte>(length);
        var read = view!.ReadArray((long)slot * slotCapacity, pixels, 0, length);
        if (read != length) throw new EndOfStreamException(EmulationHostProtocolConstants.SharedVideoEndedEarly);
        return new VideoFrame(pixels, width, height, pitch, format, aspect, sequence, timestamp) { ScanMode = scanMode };
    }
}
