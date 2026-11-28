using System.Buffers.Binary;
using System.Diagnostics;
using System.Text;
using RetroMediaLab.Chips.Controllers.Sega.GdRom;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed unsafe partial class DreamcastIsoFileSystem
{
    private static uint DecodeIso733(ReadOnlySpan<byte> value) =>
        BinaryPrimitives.ReadUInt32BigEndian(value[4..]);

    internal DreamcastIsoFileSystem(GdRomMedia.MountedDisc disc)
    {
        _disc = disc;
        _baseFad = GdRomMedia.GetBaseFad(disc, GdRomMedia.GetDiscType());
    }

    internal partial Directory GetRoot()
    {
        Span<byte> data = stackalloc byte[2048];
        fixed (byte* pointer = data)
            GdRomMedia.ReadSector(_disc, pointer, _baseFad + 16, 1, 2048);

        Directory root = new(this);
        if (data[0] == 1 && data.Slice(1, 5).SequenceEqual("CD001"u8) && data[6] == 1)
        {
            ReadOnlySpan<byte> record = data[156..];
            uint lba = DecodeIso733(record[2..]);
            uint length = DecodeIso733(record[10..]);
            length = ((length + 2047) / 2048) * 2048;
            root.Data = new byte[length];

            Debug.WriteLine($"iso9660 root directory FAD: {150 + lba}, len: {length}");
            fixed (byte* pointer = root.Data)
                GdRomMedia.ReadSector(_disc, pointer, 150 + lba, length / 2048, 2048);
        }
        else
        {
            Debug.WriteLine("iso9660 PVD NOT found");
            root.Data = new byte[1];
        }
        return root;
    }

    internal sealed partial class Directory
    {
        private partial void Reset()
        {
            _index = 0;
            if (Data.Length == 0 && Length != 0)
            {
                Data = new byte[Length];
                fixed (byte* pointer = Data)
                    GdRomMedia.ReadSector(FileSystem._disc, pointer, StartFad, Length / 2048, 2048);
            }
        }

        private partial Entry? NextEntry()
        {
            if (_index >= Data.Length)
                return null;

            ReadOnlySpan<byte> record = Data.AsSpan((int)_index);
            if (record[0] == 0)
            {
                if ((_index & 2047) == 0)
                    return null;
                _index = ((_index + 2047) / 2048) * 2048;
                if (_index >= Data.Length)
                    return null;
                record = Data.AsSpan((int)_index);
                if (record[0] == 0)
                    return null;
            }
            string name = Encoding.Latin1.GetString(record.Slice(33, record[32]));
            uint startFad = DecodeIso733(record[2..]) + 150;
            uint length = DecodeIso733(record[10..]);
            Entry entry;
            if ((record[25] & 2) == 0)
            {
                entry = new File(FileSystem);
            }
            else
            {
                length = ((length + 2047) / 2048) * 2048;
                entry = new Directory(FileSystem);
            }
            entry.StartFad = startFad;
            entry.Length = length;
            entry.Name = name;
            _index += record[0];
            return entry;
        }

        internal partial Entry? GetEntry(string name)
        {
            string isoName = name + ';';
            Reset();
            while (true)
            {
                Entry? entry = NextEntry();
                if (entry is null)
                    return null;
                if (entry.Name.StartsWith(isoName, StringComparison.Ordinal))
                    return entry;
            }
        }
    }

    internal sealed partial class File
    {
        internal partial uint Read(Span<byte> buffer, uint offset)
        {
            uint size = Math.Min((uint)buffer.Length, unchecked(Length - offset));
            uint sectors = size / 2048;
            fixed (byte* pointer = buffer)
                GdRomMedia.ReadSector(FileSystem._disc, pointer, StartFad + offset / 2048, sectors, 2048);
            size -= sectors * 2048;
            if (size > 0)
            {
                Span<byte> temp = stackalloc byte[2048];
                fixed (byte* pointer = temp)
                    GdRomMedia.ReadSector(FileSystem._disc, pointer, StartFad + offset / 2048 + sectors, 1, 2048);
                temp[..(int)size].CopyTo(buffer[(int)(sectors * 2048)..]);
            }
            return sectors * 2048 + size;
        }
    }
}

internal sealed partial class DreamcastIsoFileSystem
{
    internal sealed partial class Directory
    {
        internal partial List<Entry> List()
        {
            List<Entry> entries = [];
            Reset();
            while (true)
            {
                Entry? entry = NextEntry();
                if (entry is null)
                    break;
                entries.Add(entry);
            }
            return entries;
        }
    }
}
