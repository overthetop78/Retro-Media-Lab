using System.IO;
using System.IO.MemoryMappedFiles;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class ExecutableMemory
    {
        private readonly HostSystem _system;
        private nint _mapping;
        private nint _writable;
        private nint _executable;
        private nint _region;
        private MemoryMappedViewAccessor? _linuxWritableView;
        private MemoryMappedViewAccessor? _linuxExecutableView;
    }
}
