using System;
using System.Diagnostics;
using System.Numerics;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4SerialCommunicationRegisters
{
    internal void Initialize() => Reset();
    internal void Terminate() { }

    internal void Reset()
    {
        Array.Clear(Registers);
        Registers[1] = byte.MaxValue;
        Registers[3] = byte.MaxValue;
        Registers[4] = StatusReset;
    }

    internal uint Read(uint address, int size)
    {
        uint offset = address & AddressMask;
        if ((address & AlignmentMask) == 0 && offset < RegisterCount * sizeof(uint))
        {
            uint index = offset / sizeof(uint);
            if (size == sizeof(byte) && index != 6) return (byte)Registers[index];
            ValidateSize(size);
        }
        Trace.TraceInformation(InvalidRead, nameof(Sh4SerialCommunicationRegisters), nameof(Read), size, address);
        return 0;
    }

    internal void Write<T>(uint address, int size, T data) where T : unmanaged, IBinaryInteger<T>
    {
        uint offset = address & AddressMask;
        uint value = uint.CreateTruncating(data);
        if ((address & AlignmentMask) == 0 && offset < RegisterCount * sizeof(uint))
        {
            uint index = offset / sizeof(uint);
            if (size == sizeof(byte))
            {
                switch (index)
                {
                    case 0 or 1 or 2 or 3: Registers[index] = (byte)value; return;
                    case 4: Registers[index] = value & StatusWriteMask; return;
                    case 7: Registers[index] = value & PortWriteMask; return;
                }
            }
            ValidateSize(size);
        }
        Trace.TraceInformation(InvalidWrite, nameof(Sh4SerialCommunicationRegisters), nameof(Write), size, address, value);
    }

    private static void ValidateSize(int size)
    {
        if (size is not (sizeof(byte) or sizeof(ushort) or sizeof(uint)))
            throw new ArgumentOutOfRangeException(nameof(size), size, null);
    }
}
