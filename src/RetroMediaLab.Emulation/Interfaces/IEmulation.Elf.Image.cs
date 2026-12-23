namespace RetroMediaLab.Emulation.Interfaces;

/// <summary>Stable ELF metadata with no open file handle.</summary>
public interface IEmulationElfImage
{
    ushort Machine { get; }
    ReadOnlyMemory<byte> GetSegmentData(int index);
    bool IsLittleEndian { get; }
    ulong EntryPoint { get; }
    int ProgramHeaderCount { get; }
    (uint Type, ulong Offset, ulong VirtualAddress, ulong FileSize, ulong MemorySize) GetProgramHeader(int index);
}