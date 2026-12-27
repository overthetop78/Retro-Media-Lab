using System;
using System.Diagnostics;
using System.Numerics;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4DmaRegisters
{
    private void SetValue(uint address, uint value) => Registers[(address & AddressMask) / sizeof(uint)] = value;

    internal uint Read(uint address, int size)
    {
        uint offset = address & AddressMask;
        if ((address & AlignmentMask) == 0 && offset < RegisterCount * sizeof(uint))
        {
            if (size == sizeof(uint)) return Registers[offset / sizeof(uint)];
            ValidateSize(size);
        }
        Trace.TraceInformation(InvalidRead, nameof(Sh4DmaRegisters), nameof(Read), size, address);
        return 0;
    }

    internal void Write<T>(uint address, int size, T data) where T : unmanaged, IBinaryInteger<T>
    {
        uint offset = address & AddressMask;
        uint value = uint.CreateTruncating(data);
        if ((address & AlignmentMask) == 0 && offset < RegisterCount * sizeof(uint))
        {
            if (size == sizeof(uint))
            {
                uint index = offset / sizeof(uint);
                if (index == RegisterCount - 1) Registers[index] = value & OperationWriteMask;
                else if (index % 4 == 3) WriteChannelControl((int)(index / 4), value);
                else Registers[index] = index % 4 == 2 ? value & CountWriteMask : value;
                return;
            }
            ValidateSize(size);
        }
        Trace.TraceInformation(InvalidWrite, nameof(Sh4DmaRegisters), nameof(Write), size, address, value);
    }

    private static void ValidateSize(int size)
    {
        if (size is not (sizeof(byte) or sizeof(ushort) or sizeof(uint)))
            throw new ArgumentOutOfRangeException(nameof(size), size, null);
    }
}
