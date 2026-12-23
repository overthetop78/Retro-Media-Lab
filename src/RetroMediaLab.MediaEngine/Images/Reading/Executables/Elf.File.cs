using static RetroMediaLab.MediaEngine.Constants.ElfConstants;
using System.Buffers.Binary;
using System.IO;

namespace RetroMediaLab.MediaEngine.Images.Reading.Executables;

/// <summary>Validated view of ELF headers over borrowed, stable image bytes.</summary>
/// <remarks>Extended table numbering is not decoded; such files are rejected.</remarks>
public readonly struct ElfFile
{
    private readonly ReadOnlyMemory<byte> image;
    private readonly bool is32Bit;
    private readonly int programHeaderOffset;

    private ElfFile(ReadOnlyMemory<byte> image, bool is32Bit, bool littleEndian, int programHeaderOffset,
        int programHeaderCount, ulong entryPoint, ushort machine)
    {
        this.image = image;
        this.is32Bit = is32Bit;
        IsLittleEndian = littleEndian;
        this.programHeaderOffset = programHeaderOffset;
        ProgramHeaderCount = programHeaderCount;
        EntryPoint = entryPoint;
        Machine = machine;
    }

    public int ProgramHeaderCount { get; }
    public ulong EntryPoint { get; }
    public ushort Machine { get; }
    public bool IsLittleEndian { get; }

    /// <summary>Reads a bounded image and closes its stream before returning the validated view.</summary>
    public static bool TryOpen(string path, int maximumImageBytes, out ElfFile file)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumImageBytes);
        file = default;
        try
        {
            using FileStream stream = File.OpenRead(path);
            long size = stream.Length;
            if (size == 0 || size > maximumImageBytes)
                return false;
            byte[] bytes = GC.AllocateUninitializedArray<byte>((int)size);
            stream.ReadExactly(bytes);
            return TryOpen(bytes, out file);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public static bool TryOpen(ReadOnlyMemory<byte> image, out ElfFile file)
    {
        file = default;
        ReadOnlySpan<byte> data = image.Span;
        if (data.Length < HeaderSize32 || !data[..Signature.Length].SequenceEqual(Signature)
            || data[EncodingOffset] is not (LittleEndian or BigEndian)
            || data[IdentificationVersionOffset] != CurrentVersion)
            return false;
        bool littleEndian = data[EncodingOffset] == LittleEndian;
        if (Read32(data, VersionOffset, littleEndian) != CurrentVersion)
            return false;
        bool is32Bit = data[ClassOffset] == Class32;
        if (!is32Bit && data[ClassOffset] != Class64)
            return false;
        int headerSize = is32Bit ? HeaderSize32 : HeaderSize64;
        if (data.Length < headerSize || Read16(data, is32Bit ? HeaderSizeOffset32 : HeaderSizeOffset64, littleEndian) != headerSize)
            return false;

        int programEntrySize = Read16(data, is32Bit ? ProgramEntrySizeOffset32 : ProgramEntrySizeOffset64, littleEndian);
        int programCount = Read16(data, is32Bit ? ProgramCountOffset32 : ProgramCountOffset64, littleEndian);
        if (programCount == ExtendedProgramCount)
            return false;
        ulong programOffset = is32Bit ? Read32(data, ProgramOffset32, littleEndian) : Read64(data, ProgramOffset64, littleEndian);
        int expectedProgramSize = is32Bit ? ProgramEntrySize32 : ProgramEntrySize64;
        if (programCount == 0)
        {
            if (programOffset != 0 || programEntrySize != 0 && programEntrySize != expectedProgramSize)
                return false;
        }
        else if (programEntrySize != expectedProgramSize || !Contains(data.Length, programOffset, (ulong)(programCount * programEntrySize)))
            return false;

        int sectionEntrySize = Read16(data, is32Bit ? SectionEntrySizeOffset32 : SectionEntrySizeOffset64, littleEndian);
        int sectionCount = Read16(data, is32Bit ? SectionCountOffset32 : SectionCountOffset64, littleEndian);
        int sectionNamesIndex = Read16(data, is32Bit ? SectionNamesIndexOffset32 : SectionNamesIndexOffset64, littleEndian);
        ulong sectionOffset = is32Bit ? Read32(data, SectionOffset32, littleEndian) : Read64(data, SectionOffset64, littleEndian);
        int expectedSectionSize = is32Bit ? SectionEntrySize32 : SectionEntrySize64;
        if (sectionCount == 0)
        {
            if (sectionOffset != 0 || sectionNamesIndex != 0 || sectionEntrySize != 0 && sectionEntrySize != expectedSectionSize)
                return false;
        }
        else if (sectionEntrySize != expectedSectionSize || sectionNamesIndex >= sectionCount
            || !Contains(data.Length, sectionOffset, (ulong)(sectionCount * sectionEntrySize)))
            return false;

        ulong entryPoint = is32Bit ? Read32(data, EntryPointOffset, littleEndian) : Read64(data, EntryPointOffset, littleEndian);
        ushort machine = Read16(data, MachineOffset, littleEndian);
        var candidate = new ElfFile(image, is32Bit, littleEndian, (int)programOffset, programCount, entryPoint, machine);
        for (int index = 0; index < programCount; index++)
        {
            var segment = candidate.GetProgramHeader(index);
            if (segment.Type == LoadableSegment && (segment.MemorySize < segment.FileSize
                || segment.FileSize != 0 && !Contains(data.Length, segment.Offset, segment.FileSize)))
                return false;
        }
        file = candidate;
        return true;
    }

    private static bool Contains(int length, ulong offset, ulong size) =>
        offset <= (ulong)length && size <= (ulong)length - offset;

    public ReadOnlyMemory<byte> GetSegmentData(int index)
    {
        var header = GetProgramHeader(index);
        if (header.FileSize == 0)
            return ReadOnlyMemory<byte>.Empty;
        if (!Contains(image.Length, header.Offset, header.FileSize))
            throw new ArgumentOutOfRangeException(nameof(index));
        return image.Slice((int)header.Offset, (int)header.FileSize);
    }

    public (uint Type, ulong Offset, ulong VirtualAddress, ulong FileSize, ulong MemorySize) GetProgramHeader(int index)
    {
        if ((uint)index >= (uint)ProgramHeaderCount)
            throw new ArgumentOutOfRangeException(nameof(index));
        int size = is32Bit ? ProgramEntrySize32 : ProgramEntrySize64;
        ReadOnlySpan<byte> header = image.Span.Slice(programHeaderOffset + index * size, size);
        uint type = Read32(header, 0, IsLittleEndian);
        return is32Bit
            ? (type, Read32(header, SegmentOffset32, IsLittleEndian), Read32(header, SegmentAddress32, IsLittleEndian),
                Read32(header, SegmentFileSize32, IsLittleEndian), Read32(header, SegmentMemorySize32, IsLittleEndian))
            : (type, Read64(header, SegmentOffset64, IsLittleEndian), Read64(header, SegmentAddress64, IsLittleEndian),
                Read64(header, SegmentFileSize64, IsLittleEndian), Read64(header, SegmentMemorySize64, IsLittleEndian));
    }

    private static ushort Read16(ReadOnlySpan<byte> data, int offset, bool littleEndian) => littleEndian
        ? BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]) : BinaryPrimitives.ReadUInt16BigEndian(data[offset..]);
    private static uint Read32(ReadOnlySpan<byte> data, int offset, bool littleEndian) => littleEndian
        ? BinaryPrimitives.ReadUInt32LittleEndian(data[offset..]) : BinaryPrimitives.ReadUInt32BigEndian(data[offset..]);
    private static ulong Read64(ReadOnlySpan<byte> data, int offset, bool littleEndian) => littleEndian
        ? BinaryPrimitives.ReadUInt64LittleEndian(data[offset..]) : BinaryPrimitives.ReadUInt64BigEndian(data[offset..]);
}
