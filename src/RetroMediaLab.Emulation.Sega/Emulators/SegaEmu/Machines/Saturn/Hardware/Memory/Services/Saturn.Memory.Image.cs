using System;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;
internal static class SaturnMemoryImage
{
    internal static bool Load(Span<byte> memory, SaturnMemoryImageLayout layout, Stream? input)
    {
        if (input is null || layout is not (SaturnMemoryImageLayout.Linear or SaturnMemoryImageLayout.WordSwapped or SaturnMemoryImageLayout.Reversed))
            return false;
        try
        {
            long length = input.Length;
            if (length < 0 || length > memory.Length)
                return false;
            int size = (int)length;
            if (layout == SaturnMemoryImageLayout.WordSwapped && BitConverter.IsLittleEndian && (size & 1) != 0 && size == memory.Length)
            {
                return false;
            }

            byte[] buffer = new byte[size];
            input.Position = 0;
            input.ReadExactly(buffer);
            Span<byte> source = buffer;
            switch (layout)
            {
                case SaturnMemoryImageLayout.Linear:
                    source.CopyTo(memory);
                    break;
                case SaturnMemoryImageLayout.WordSwapped:
                    if (!BitConverter.IsLittleEndian)
                    {
                        source.CopyTo(memory);
                        break;
                    }

                    int evenLength = size & ~1;
                    for (int i = 0; i < evenLength; i += 2)
                    {
                        memory[i] = source[i + 1];
                        memory[i + 1] = source[i];
                    }

                    if (evenLength != size)
                        memory[evenLength + 1] = source[evenLength];
                    break;
                case SaturnMemoryImageLayout.Reversed:
                    if (BitConverter.IsLittleEndian)
                    {
                        source.Reverse();
                        source.CopyTo(memory[(memory.Length - size)..]);
                    }
                    else
                    {
                        source.CopyTo(memory);
                    }

                    break;
            }

            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }

    internal static bool Save(ReadOnlySpan<byte> memory, SaturnMemoryImageLayout layout, Stream? output)
    {
        if (output is null)
            return true;
        if (layout is not (SaturnMemoryImageLayout.Linear or SaturnMemoryImageLayout.WordSwapped or SaturnMemoryImageLayout.Reversed))
            return false;
        if (layout == SaturnMemoryImageLayout.WordSwapped && BitConverter.IsLittleEndian && (memory.Length & 1) != 0)
        {
            return false;
        }

        try
        {
            if (layout == SaturnMemoryImageLayout.Linear || !BitConverter.IsLittleEndian)
            {
                output.Write(memory);
                return true;
            }

            byte[] buffer = memory.ToArray();
            Span<byte> destination = buffer;
            if (layout == SaturnMemoryImageLayout.WordSwapped)
            {
                for (int i = 0; i < destination.Length; i += 2)
                {
                    (destination[i], destination[i + 1]) = (destination[i + 1], destination[i]);
                }
            }
            else
            {
                destination.Reverse();
            }

            output.Write(destination);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }
}
