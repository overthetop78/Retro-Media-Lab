using System;
using System.Diagnostics;
using System.Numerics;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4TimerRegisters
{
    private uint GetValue(uint address) => Registers[(address & AddressMask) / sizeof(uint)];
    private void SetValue(uint address, uint value) => Registers[(address & AddressMask) / sizeof(uint)] = value;

    internal uint Read(uint address, int size)
    {
        uint offset = address & AddressMask;
        if ((address & AlignmentMask) == 0 && offset < RegisterCount * sizeof(uint))
        {
            uint index = offset / sizeof(uint);
            switch (index)
            {
                case 0 or 1 when size == sizeof(byte): return (byte)Registers[index];
                case 2 or 5 or 8 when size == sizeof(uint): return Registers[index];
                case 3 or 6 or 9 when size == sizeof(uint): return ReadCounterRegister((int)(index / 3) - 1);
                case 4 or 7 or 10 when size == sizeof(ushort): return (ushort)Registers[index];
                case 11 when size == sizeof(uint): return ReadCapture(address);
            }
            ValidateSize(size);
        }
        Trace.TraceInformation(InvalidRead, nameof(Sh4TimerRegisters), nameof(Read), size, address);
        return 0;
    }

    internal void Write<T>(uint address, int size, T data) where T : unmanaged, IBinaryInteger<T>
    {
        uint offset = address & AddressMask;
        uint value = uint.CreateTruncating(data);
        if ((address & AlignmentMask) == 0 && offset < RegisterCount * sizeof(uint))
        {
            uint index = offset / sizeof(uint);
            switch (index)
            {
                case 0 when size == sizeof(byte): Registers[index] = value & 1; return;
                case 1 when size == sizeof(byte): WriteStart(address, (byte)value); return;
                case 2 or 5 or 8 when size == sizeof(uint): Registers[index] = value; return;
                case 3 or 6 or 9 when size == sizeof(uint): WriteCounter((int)(index / 3) - 1, value); return;
                case 4 or 7 or 10 when size == sizeof(ushort): WriteControl((int)(index / 3) - 1, (ushort)value); return;
                case 11 when size == sizeof(uint): WriteCapture(address, value); return;
            }
            ValidateSize(size);
        }
        Trace.TraceInformation(InvalidWrite, nameof(Sh4TimerRegisters), nameof(Write), size, address, value);
    }

    private static void ValidateSize(int size)
    {
        if (size is not (sizeof(byte) or sizeof(ushort) or sizeof(uint)))
            throw new ArgumentOutOfRangeException(nameof(size), size, null);
    }
}
