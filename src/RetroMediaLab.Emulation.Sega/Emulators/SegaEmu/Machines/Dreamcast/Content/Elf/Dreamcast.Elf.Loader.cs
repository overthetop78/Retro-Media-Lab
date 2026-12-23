using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastElfConstants;
using RetroMediaLab.Emulation.Sega.Common.Exceptions;
using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static unsafe class DreamcastElfLoader
{
    internal static bool LoadElf(Sh4FirmwareMemory addressSpace, string path, out uint entryPoint)
    {
        entryPoint = 0;
        if (!EmulationSdk.MediaProcessing.TryReadElf(path, MaximumImageBytes, out var file))
        {
            Debug.WriteLine(ErrorMessages.ContentRefused());
            return false;
        }
        if (file.Machine != SuperHMachine || !file.IsLittleEndian || file.EntryPoint > uint.MaxValue || (file.EntryPoint & 1) != 0
            || addressSpace.GetMemoryPointer((uint)file.EntryPoint, sizeof(ushort)) == null)
            return false;

        // Validate every destination before making the first guest-memory write.
        bool hasLoadableSegment = false;
        for (int index = 0; index < file.ProgramHeaderCount; index++)
        {
            var segment = file.GetProgramHeader(index);
            if (segment.Type != LoadableSegment)
                continue;
            ulong size = segment.MemorySize;
            if (size == 0)
                continue;
            ulong address = segment.VirtualAddress;
            if (address > uint.MaxValue || size > int.MaxValue || address + size > (ulong)uint.MaxValue + 1
                || addressSpace.GetMemoryPointer((uint)address, (uint)size) == null)
            {
                Debug.WriteLine(string.Format(SegmentAddressDiagnostic, ErrorMessages.ContentRefused(), index, address, size));
                return false;
            }
            hasLoadableSegment = true;
        }
        if (!hasLoadableSegment)
            return false;

        for (int index = 0; index < file.ProgramHeaderCount; index++)
        {
            var segment = file.GetProgramHeader(index);
            if (segment.Type != LoadableSegment)
                continue;
            int size = (int)segment.MemorySize;
            if (size == 0)
                continue;
            int length = (int)segment.FileSize;
            uint address = (uint)segment.VirtualAddress;
            byte* pointer = addressSpace.GetWritableMemoryPointer(address, (uint)size);
            if (pointer == null)
                return false;
            file.GetSegmentData(index).Span.CopyTo(new Span<byte>(pointer, length));
            new Span<byte>(pointer + length, size - length).Clear();
        }
        entryPoint = (uint)file.EntryPoint;
        return true;
    }
}