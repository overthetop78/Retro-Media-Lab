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
            long length = input.Length;
            if (length < 0 || length > memory.Length)
                return false;
            int size = (int)length;
            if (type == 2 && BitConverter.IsLittleEndian && (size & 1) != 0 && size == memory.Length)
            {
                return false;
            }

            byte[] buffer = new byte[size];
            input.Position = 0;
            input.ReadExactly(buffer);
            Span<byte> source = buffer;
            switch (type)
            {
                case 1:
                    source.CopyTo(memory);
                    break;
                case 2:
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
                case 3:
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

    public static bool Save(ReadOnlySpan<byte> memory, int type, Stream? output)
    {
        if (output is null)
            return true;
        if (type is < 1 or > 3)
            return false;
        if (type == 2 && BitConverter.IsLittleEndian && (memory.Length & 1) != 0)
        {
            return false;
        }

        try
        {
            if (type == 1 || !BitConverter.IsLittleEndian)
            {
                output.Write(memory);
                return true;
            }

            byte[] buffer = memory.ToArray();
            Span<byte> destination = buffer;
            if (type == 2)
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
