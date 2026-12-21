using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastStateFiles
{
    private readonly DreamcastEmulator _owner;
    internal DreamcastStateFiles(DreamcastEmulator owner) => _owner = owner;

    private const int ChunkSize = 1024 * 1024;
    private static ReadOnlySpan<byte> StateMagic => "FLYSAVE1"u8;
    private static ReadOnlySpan<byte> RzipMagic => "#RZIPv\u0001#"u8;

    internal partial bool CanSave() => _owner.Settings.Content.Path.Length != 0
        && !_owner.Settings.Network.Online
        && !_owner.Settings.Naomi.Multiboard
        && !_owner.Maple.AnyStorageEnabled();

    internal void SaveAutomatic(bool stopRestart)
    {
        DreamcastEmulator machine = _owner;
        bool resume = stopRestart && machine.Running;
        if (resume)
            machine.Stop();
        try
        {
            Save(_owner.Options.SavestateSlot.Value);
        }
        finally
        {
            if (resume)
                machine.Start();
        }
    }

    internal byte[] Capture()
    {
        using var counter = new DreamcastStateWriter(_owner);
        DreamcastStateSerializer.Serialize(_owner, counter);
        byte[] state = GC.AllocateUninitializedArray<byte>(checked((int)counter.Size));
        int written;
        using (var stateWriter = new DreamcastStateWriter(_owner, state.AsMemory(), state.Length, false))
        {
            DreamcastStateSerializer.Serialize(_owner, stateWriter);
            written = checked((int)stateWriter.Size);
        }
        if (written != state.Length)
            Array.Resize(ref state, written);
        return state;
    }

    internal void Restore(ReadOnlyMemory<byte> data)
    {
        using var state = new DreamcastStateDeserializer(_owner, data);
        _owner.LoadState(state);
    }

    internal partial void Save(int index, ReadOnlySpan<byte> pngData)
    {
        if (!CanSave())
            return;
        byte[] state = Capture();

        string path = GetPath(index);
        string stagingPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var writer = new BinaryWriter(File.Open(stagingPath, FileMode.CreateNew)))
            {
                writer.Write(StateMagic);
                writer.Write(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                writer.Write((int)DreamcastStateVersion.Current);
                writer.Write(pngData.Length);
                writer.Write(pngData);
                WriteCompressed(writer, state);
            }
            File.Move(stagingPath, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(stagingPath))
                File.Delete(stagingPath);
        }
    }

    internal partial void Load(int index)
    {
        if (!CanSave() || _owner.Settings.RaHardcoreMode)
            return;
        string path = GetPath(index);
        if (!File.Exists(path))
            return;

        using var reader = new BinaryReader(File.OpenRead(path));
        if (ReadHeader(reader, out _, out uint pngSize))
            reader.BaseStream.Seek(pngSize, SeekOrigin.Current);
        if (index == -1 && _owner.Options.GGPOEnable.Value)
        {
            long payloadPosition = reader.BaseStream.Position;
            MD5.HashData(reader.BaseStream).CopyTo(_owner.Settings.Network.Md5.SaveState, 0);
            reader.BaseStream.Position = payloadPosition;
        }
        Restore(ReadState(reader));
    }

    internal partial long GetCreationDate(int index)
    {
        string path = GetPath(index);
        if (!File.Exists(path))
            return 0;
        using var reader = new BinaryReader(File.OpenRead(path));
        return ReadHeader(reader, out long creationTime, out _)
            ? creationTime
            : new DateTimeOffset(File.GetLastWriteTimeUtc(path)).ToUnixTimeSeconds();
    }

    internal partial void GetScreenshot(int index, List<byte> pngData)
    {
        pngData.Clear();
        string path = GetPath(index);
        if (!File.Exists(path))
            return;
        using var reader = new BinaryReader(File.OpenRead(path));
        if (ReadHeader(reader, out _, out uint pngSize) && pngSize > 0 && pngSize <= int.MaxValue)
            pngData.AddRange(reader.ReadBytes((int)pngSize));
    }

    private string GetPath(int index)
    {
        string basename = Path.GetFileNameWithoutExtension(_owner.Settings.Content.FileName);
        string slot = index > 0 ? "_" + Math.Min(index, 99).ToString(CultureInfo.InvariantCulture) : string.Empty;
        string extension = index switch { -1 => ".state.net", -2 => ".state.tmp", _ => ".state" };
        return _owner.Sh4.GetWritableDataPath(basename + slot + extension);
    }

    private static bool ReadHeader(BinaryReader reader, out long creationTime, out uint pngSize)
    {
        long origin = reader.BaseStream.Position;
        creationTime = 0;
        pngSize = 0;
        if (reader.BaseStream.Length - origin < 24 || !reader.ReadBytes(8).AsSpan().SequenceEqual(StateMagic))
        {
            reader.BaseStream.Position = origin;
            return false;
        }
        creationTime = reader.ReadInt64();
        reader.ReadUInt32();
        pngSize = reader.ReadUInt32();
        if (pngSize > reader.BaseStream.Length - reader.BaseStream.Position)
            throw new InvalidDataException();
        return true;
    }

    private static void WriteCompressed(BinaryWriter writer, ReadOnlySpan<byte> data)
    {
        writer.Write(RzipMagic);
        writer.Write(ChunkSize);
        writer.Write((ulong)data.Length);
        using var compressed = new MemoryStream();
        while (!data.IsEmpty)
        {
            int length = Math.Min(data.Length, ChunkSize);
            compressed.SetLength(0);
            using (var zlib = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
                zlib.Write(data[..length]);
            writer.Write((int)compressed.Length);
            writer.Write(compressed.GetBuffer(), 0, (int)compressed.Length);
            data = data[length..];
        }
    }

    private static byte[] ReadState(BinaryReader reader)
    {
        Stream stream = reader.BaseStream;
        long origin = stream.Position;
        if (!reader.ReadBytes(8).AsSpan().SequenceEqual(RzipMagic))
        {
            stream.Position = origin;
            return reader.ReadBytes(checked((int)(stream.Length - origin)));
        }

        uint chunkSize = reader.ReadUInt32();
        ulong size = reader.ReadUInt64();
        if (size >> 32 != 0)
        {
            size &= uint.MaxValue;
            stream.Seek(-4, SeekOrigin.Current);
        }
        if (chunkSize == 0 || chunkSize > int.MaxValue || size > (ulong)Array.MaxLength)
            throw new InvalidDataException();

        byte[] state = GC.AllocateUninitializedArray<byte>((int)size);
        int offset = 0;
        while (offset < state.Length)
        {
            uint packedSize = reader.ReadUInt32();
            if (packedSize == 0)
                continue;
            if (packedSize > int.MaxValue || packedSize > stream.Length - stream.Position)
                throw new InvalidDataException();
            using var packed = new MemoryStream(reader.ReadBytes((int)packedSize), writable: false);
            using var zlib = new ZLibStream(packed, CompressionMode.Decompress);
            int limit = Math.Min(state.Length - offset, (int)chunkSize);
            int count = zlib.ReadAtLeast(state.AsSpan(offset, limit), limit, false);
            if (count == 0 || zlib.ReadByte() != -1)
                throw new InvalidDataException();
            offset += count;
        }
        return state;
    }
}
