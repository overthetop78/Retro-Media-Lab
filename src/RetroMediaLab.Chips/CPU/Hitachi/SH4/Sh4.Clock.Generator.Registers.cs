using System;
using System.Diagnostics;
using System.Numerics;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4ClockGeneratorRegisters
{
    internal void Initialize() => Reset();
    internal void Reset() => Array.Clear(Registers);
    internal void Terminate() { }

    internal uint Read(uint address, int size)
    {
        uint offset = address & AddressMask;
        if ((address & AlignmentMask) == 0)
        {
            switch (offset)
            {
                case 0 when size == sizeof(ushort): return (ushort)Registers[0];
                case 4 when size == sizeof(byte): return (byte)Registers[1];
                case 8 when size == sizeof(byte): return (byte)Registers[2];
                case 12 when size == sizeof(ushort): return (ushort)Registers[3];
                case 16 when size == sizeof(byte): return (byte)Registers[4];
            }
        }
        if ((address & AlignmentMask) == 0 && offset < RegisterCount * sizeof(uint))
            ValidateSize(size);
        Trace.TraceInformation(InvalidRead, nameof(Sh4ClockGeneratorRegisters), nameof(Read), size, address);
        return 0;
    }

    internal void Write<T>(uint address, int size, T data) where T : unmanaged, IBinaryInteger<T>
    {
        uint value = uint.CreateTruncating(data);
        uint offset = address & AddressMask;
        if ((address & AlignmentMask) == 0)
        {
            switch (offset)
            {
                case 0 when size == sizeof(ushort): Registers[0] = value & FrequencyMask; return;
                case 4 when size == sizeof(byte): Registers[1] = (byte)value; return;
                case 8 when size == sizeof(byte): Registers[2] = (byte)value; return;
                case 12 when size == sizeof(ushort): Registers[3] = value & byte.MaxValue; return;
                case 16 when size == sizeof(byte): Registers[4] = value & StandbyMask; return;
            }
        }
        if ((address & AlignmentMask) == 0 && offset < RegisterCount * sizeof(uint))
            ValidateSize(size);
        Trace.TraceInformation(InvalidWrite, nameof(Sh4ClockGeneratorRegisters), nameof(Write), size, address, value);
    }

    private static void ValidateSize(int size)
    {
        if (size is not (sizeof(byte) or sizeof(ushort) or sizeof(uint)))
            throw new ArgumentOutOfRangeException(nameof(size), size, null);
    }
}
