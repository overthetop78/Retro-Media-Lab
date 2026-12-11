using System;
using System.Buffers.Binary;
using System.IO;

namespace RetroMediaLab.Chips.Common.Memory;

public static partial class MemoryAccess
{
    public static bool Load(Span<byte> memory, int type, Stream? input)
    {
        if (input is null || type is < 1 or > 3)
            return false;

        try
        {
            long size = input.Length;
            if (size > memory.Length)
                return false;

            byte[] buffer = new byte[(int)size];
            input.Position = 0;
            input.ReadExactly(buffer);

            switch (type)
            {
                case 1:
                    for (uint i = 0; i < buffer.Length; i++)
                        WriteByteBigEndian(memory, i, buffer[i]);
                    break;
                case 2:
                    for (uint i = 0; i < buffer.Length; i++)
                        WriteByteWordSwapped(memory, i, buffer[i]);
                    break;
                case 3:
                    for (uint i = 0; i < buffer.Length; i++)
                        WriteByteReversed(memory, i, buffer[i]);
                    break;
            }
            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }

    public static bool Save(ReadOnlySpan<byte> memory, int type, Stream? output)
    {
        if (output is null)
            return true;

        byte[] buffer = new byte[memory.Length];
        switch (type)
        {
            case 1:
                for (uint i = 0; i < buffer.Length; i++)
                    buffer[i] = ReadByteBigEndian(memory, i);
                break;
            case 2:
                for (uint i = 0; i < buffer.Length; i++)
                    buffer[i] = ReadByteWordSwapped(memory, i);
                break;
            case 3:
                for (uint i = 0; i < buffer.Length; i++)
                    buffer[i] = ReadByteReversed(memory, i);
                break;
            default:
                return false;
        }

        try
        {
            output.Write(buffer);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }
}
