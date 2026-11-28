using System.Buffers.Binary;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal readonly struct DreamcastElfFile(
    ReadOnlyMemory<byte> image, bool is32Bit, int programHeaderOffset, int programHeaderCount)
{
    internal int ProgramHeaderCount => programHeaderCount;

    internal static bool TryOpen(ReadOnlyMemory<byte> image, out DreamcastElfFile file)
    {
        file = default;
        ReadOnlySpan<byte> data = image.Span;
        if (data.Length >= 52 && data[..4].SequenceEqual("\u007fELF"u8) && data[4] == 1)
        {
            int programEntrySize = Read16(data, 42);
            int sectionEntrySize = Read16(data, 46);
            int sectionCount = Read16(data, 48);
            if (programEntrySize != 32 || sectionEntrySize != 40 || Read16(data, 50) >= sectionCount)
                return false;

            uint programOffset = Read32(data, 28);
            int programCount = Read16(data, 44);
            uint programEnd = unchecked(programOffset + (uint)(programEntrySize * programCount));
            if (programEnd < programOffset || programEnd > data.Length)
                return false;
            uint sectionOffset = Read32(data, 32);
            uint sectionEnd = unchecked(sectionOffset + (uint)(sectionEntrySize * sectionCount));
            if (sectionEnd < sectionOffset || sectionEnd > data.Length)
                return false;

            file = new DreamcastElfFile(image, true, (int)programOffset, programCount);
            return true;
        }

        if (IntPtr.Size != sizeof(ulong) || data.Length < 64 ||
            !data[..4].SequenceEqual("\u007fELF"u8) || data[4] != 2)
            return false;

        int programEntrySize64 = Read16(data, 54);
        int sectionEntrySize64 = Read16(data, 58);
        int sectionCount64 = Read16(data, 60);
        if (programEntrySize64 != 56 || sectionEntrySize64 != 64 || Read16(data, 62) >= sectionCount64)
            return false;

        ulong programOffset64 = Read64(data, 32);
        int programCount64 = Read16(data, 56);
        ulong programEnd64 = unchecked(programOffset64 + (ulong)(programEntrySize64 * programCount64));
        if (programEnd64 < programOffset64 || programEnd64 > (ulong)data.Length)
            return false;
        ulong sectionOffset64 = Read64(data, 40);
        ulong sectionEnd64 = unchecked(sectionOffset64 + (ulong)(sectionEntrySize64 * sectionCount64));
        if (sectionEnd64 < sectionOffset64 || sectionEnd64 > (ulong)data.Length)
            return false;

        file = new DreamcastElfFile(image, false, (int)programOffset64, programCount64);
        return true;
    }

    internal uint GetProgramHeaderType(int index) => Read32(GetProgramHeader(index), 0);

    internal ulong GetProgramHeaderOffset(int index) => is32Bit
        ? Read32(GetProgramHeader(index), 4)
        : Read64(GetProgramHeader(index), 8);

    internal ulong GetProgramHeaderVirtualAddress(int index) => is32Bit
        ? Read32(GetProgramHeader(index), 8)
        : Read64(GetProgramHeader(index), 16);

    internal ulong GetProgramHeaderFileSize(int index) => is32Bit
        ? Read32(GetProgramHeader(index), 16)
        : Read64(GetProgramHeader(index), 32);

    internal ulong GetProgramHeaderMemorySize(int index) => is32Bit
        ? Read32(GetProgramHeader(index), 20)
        : Read64(GetProgramHeader(index), 40);

    private ReadOnlySpan<byte> GetProgramHeader(int index) =>
        image.Span[(programHeaderOffset + index * (is32Bit ? 32 : 56))..];

    private static ushort Read16(ReadOnlySpan<byte> data, int offset) =>
        BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);

    private static uint Read32(ReadOnlySpan<byte> data, int offset) =>
        BinaryPrimitives.ReadUInt32LittleEndian(data[offset..]);

    private static ulong Read64(ReadOnlySpan<byte> data, int offset) =>
        BinaryPrimitives.ReadUInt64LittleEndian(data[offset..]);
}
