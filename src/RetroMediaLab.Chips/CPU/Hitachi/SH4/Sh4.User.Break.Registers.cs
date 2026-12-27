using System;
using System.Diagnostics;
using System.Numerics;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4UserBreakRegisters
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
                case 0 when size == sizeof(uint): return (uint)Registers[0];
                case 4 when size == sizeof(byte): return (byte)Registers[1];
                case 8 when size == sizeof(ushort): return (ushort)Registers[2];
                case 12 when size == sizeof(uint): return (uint)Registers[3];
                case 16 when size == sizeof(byte): return (byte)Registers[4];
                case 20 when size == sizeof(ushort): return (ushort)Registers[5];
                case 24 when size == sizeof(uint): return (uint)Registers[6];
                case 28 when size == sizeof(uint): return (uint)Registers[7];
                case 32 when size == sizeof(ushort): return (ushort)Registers[8];
            }
        }
        if ((address & AlignmentMask) == 0 && offset < RegisterCount * sizeof(uint))
            ValidateSize(size);
        Trace.TraceInformation(InvalidRead, nameof(Sh4UserBreakRegisters), nameof(Read), size, address);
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
                case 0 when size == sizeof(uint): Registers[0] = value & Register00WriteMask; return;
                case 4 when size == sizeof(byte): Registers[1] = value & Register04WriteMask; return;
                case 8 when size == sizeof(ushort): Registers[2] = value & Register08WriteMask; return;
                case 12 when size == sizeof(uint): Registers[3] = value & Register0CWriteMask; return;
                case 16 when size == sizeof(byte): Registers[4] = value & Register10WriteMask; return;
                case 20 when size == sizeof(ushort): Registers[5] = value & Register14WriteMask; return;
                case 24 when size == sizeof(uint): Registers[6] = value & Register18WriteMask; return;
                case 28 when size == sizeof(uint): Registers[7] = value & Register1CWriteMask; return;
                case 32 when size == sizeof(ushort): Registers[8] = value & Register20WriteMask; return;
            }
        }
        if ((address & AlignmentMask) == 0 && offset < RegisterCount * sizeof(uint))
            ValidateSize(size);
        Trace.TraceInformation(InvalidWrite, nameof(Sh4UserBreakRegisters), nameof(Write), size, address, value);
    }

    private static void ValidateSize(int size)
    {
        if (size is not (sizeof(byte) or sizeof(ushort) or sizeof(uint)))
            throw new ArgumentOutOfRangeException(nameof(size), size, null);
    }
}
