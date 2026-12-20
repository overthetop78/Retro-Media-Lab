using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static unsafe partial class DreamcastElfLoader
{
    internal static partial bool LoadElf(string elf)
    {
        FileStream stream;
        try
        {
            stream = File.OpenRead(elf);
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }

        byte[] bytes;
        int bytesRead;
        try
        {
            long size = stream.Seek(0, SeekOrigin.End);
            if (size == 0 || size > 16 * 1024 * 1024)
                return false;

            bytes = GC.AllocateUninitializedArray<byte>((int)size);
            stream.Seek(0, SeekOrigin.Begin);
            bytesRead = stream.ReadAtLeast(bytes, bytes.Length, false);
        }
        finally
        {
            stream.Dispose();
        }

        if (bytesRead != bytes.Length || !DreamcastElfFile.TryOpen(bytes, out DreamcastElfFile file))
            return false;

        ushort machine = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(18));
        if (machine != 42)
            Debug.WriteLine($"Elf file is not for Hitachi SH: machine {machine}");

        for (int i = 0; i < file.ProgramHeaderCount; i++)
        {
            uint type = file.GetProgramHeaderType(i);
            if (type != 1)
            {
                Debug.WriteLine($"Ignoring section {i} type {type}");
                continue;
            }
            ulong destination = file.GetProgramHeaderVirtualAddress(i);
            ulong length = file.GetProgramHeaderFileSize(i);
            ulong offset = file.GetProgramHeaderOffset(i);
            ulong memorySize = file.GetProgramHeaderMemorySize(i);
            if (memorySize < length)
            {
                Debug.WriteLine($"Invalid memory size for section {i}: {memorySize:x}");
                continue;
            }
            if (memorySize == 0)
                continue;
            byte* pointer = DreamcastBoard.Instance.Sh4.FirmwareContext.AddressSpace.GetMemoryPointer((uint)destination, (uint)memorySize);
            if (pointer == null)
            {
                Debug.WriteLine($"Invalid load address or size for section {i}: {destination:x8} size {memorySize:x}");
                continue;
            }
            Debug.WriteLine($"Loading section {i} to {destination:x8} - {(destination + memorySize - 1):x8}");
            bytes.AsSpan(checked((int)offset), checked((int)length))
                .CopyTo(new Span<byte>(pointer, checked((int)length)));
            new Span<byte>(pointer + length, checked((int)(memorySize - length))).Clear();
        }

        return true;
    }
}
