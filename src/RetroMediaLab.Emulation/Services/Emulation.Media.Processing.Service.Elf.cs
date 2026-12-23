using System.Diagnostics.CodeAnalysis;
using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.MediaEngine.Images.Reading.Executables;

namespace RetroMediaLab.Emulation.Services;

internal sealed partial class EmulationMediaProcessingService
{
    public bool TryReadElf(string path, int maximumImageBytes, [NotNullWhen(true)] out IEmulationElfImage? file)
    {
        file = null;
        if (!ElfFile.TryOpen(path, maximumImageBytes, out ElfFile parsed))
            return false;
        file = new ElfImage(parsed);
        return true;
    }

    private sealed class ElfImage(ElfFile file) : IEmulationElfImage
    {
        public ushort Machine => file.Machine;
        public ReadOnlyMemory<byte> GetSegmentData(int index) => file.GetSegmentData(index);
        public bool IsLittleEndian => file.IsLittleEndian;
        public ulong EntryPoint => file.EntryPoint;
        public int ProgramHeaderCount => file.ProgramHeaderCount;
        public (uint Type, ulong Offset, ulong VirtualAddress, ulong FileSize, ulong MemorySize) GetProgramHeader(int index) =>
            file.GetProgramHeader(index);
    }
}