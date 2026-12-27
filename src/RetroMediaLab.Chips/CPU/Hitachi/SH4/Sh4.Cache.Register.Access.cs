using System;
using System.Diagnostics;
using System.Numerics;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4CacheAndTlbController
{
    private static uint GetRegisterIndex(uint address) => (address & AddressMask) / sizeof(uint);
    private uint GetValue(uint address) => Registers[GetRegisterIndex(address)];
    private void SetValue(uint address, uint value) => Registers[GetRegisterIndex(address)] = value;

    internal uint Read(uint address, int size)
    {
        uint offset = address & AddressMask;
        if ((address & AlignmentMask) == 0 && offset < RegisterCount * sizeof(uint))
        {
            uint index = offset / sizeof(uint);
            switch (index)
            {
                case 0 or 1 or 2 or 3 or 4 or 7 or 8 or 9 or 10 or 13 or 14 or 15
                    when size == sizeof(uint): return Registers[index];
                case 5 or 6 when size == sizeof(byte): return (byte)Registers[index];
                case 12 when size == sizeof(uint): return ReadCpuVersion(address);
                case 17 when size == sizeof(uint): return ReadProcessorRevision(address);
            }
            ValidateSize(size);
        }
        Trace.TraceInformation(InvalidRead, nameof(Sh4CacheAndTlbController), nameof(Read), size, address);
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
                case 0 when size == sizeof(uint): WritePageTableEntryHigh(address, value); return;
                case 1 when size == sizeof(uint): Registers[index] = value & PageTableLowWriteMask; return;
                case 2 or 3 when size == sizeof(uint): Registers[index] = value; return;
                case 4 when size == sizeof(uint): WriteMmuControl(address, value); return;
                case 5 or 6 when size == sizeof(byte): Registers[index] = (byte)value; return;
                case 7 when size == sizeof(uint): WriteCacheControl(address, value); return;
                case 8 when size == sizeof(uint): Registers[index] = value & TrapWriteMask; return;
                case 9 or 10 when size == sizeof(uint): Registers[index] = value & EventWriteMask; return;
                case 13 when size == sizeof(uint): Registers[index] = value & AssistanceWriteMask; return;
                case 14 or 15 when size == sizeof(uint): WriteQueueAddress(address, value); return;
            }
            ValidateSize(size);
        }
        Trace.TraceInformation(InvalidWrite, nameof(Sh4CacheAndTlbController), nameof(Write), size, address, value);
    }

    private static void ValidateSize(int size)
    {
        if (size is not (sizeof(byte) or sizeof(ushort) or sizeof(uint)))
            throw new ArgumentOutOfRangeException(nameof(size), size, null);
    }
}
