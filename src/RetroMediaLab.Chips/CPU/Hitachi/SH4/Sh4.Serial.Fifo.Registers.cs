using System;
using System.Diagnostics;
using System.Numerics;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4SerialFifoRegisters
{
    internal Sh4SerialFifoRegisters(Sh4AddressSpace memory) => _memory = memory;

    internal uint Mode { get => Registers[0]; set => Registers[0] = value; }
    internal uint BitRate { get => Registers[1]; set => Registers[1] = value; }
    internal uint Control { get => Registers[2]; set => Registers[2] = value; }
    internal uint Status { get => Registers[4]; set => Registers[4] = value; }
    internal uint FifoControl { get => Registers[6]; set => Registers[6] = value; }
    internal uint Port { get => Registers[8]; set => Registers[8] = value; }
    internal uint LineStatus { get => Registers[9]; set => Registers[9] = value; }

    internal uint Read(uint address, int size)
    {
        uint offset = address & AddressMask;
        if ((address & AlignmentMask) == 0 && offset < RegisterCount * sizeof(uint))
        {
            uint index = offset / sizeof(uint);
            switch (index)
            {
                case 0 or 2 or 6 or 9 when size == sizeof(ushort): return (ushort)Registers[index];
                case 1 when size == sizeof(byte): return (byte)BitRate;
                case 4 when size == sizeof(ushort): return _memory.SerialFifoPort.ReadStatus();
                case 5 when size == sizeof(byte): return _memory.SerialFifoPort.ReadReceiveData();
                case 7 when size == sizeof(ushort): return _memory.SerialFifoPort.ReadFifoCount();
                case 8 when size == sizeof(ushort): return _memory.SerialFifoPort.ReadPort();
            }
            ValidateSize(size);
        }
        Trace.TraceInformation(InvalidRead, nameof(Sh4SerialFifoRegisters), nameof(Read), size, address);
        return 0;
    }

    internal void Write<T>(uint address, int size, T data) where T : unmanaged, IBinaryInteger<T>
    {
        uint offset = address & AddressMask;
        uint value = uint.CreateTruncating(data);
        if ((address & AlignmentMask) == 0 && offset < RegisterCount * sizeof(uint))
        {
            switch (offset / sizeof(uint))
            {
                case 0 when size == sizeof(ushort): _memory.SerialFifoPort.WriteMode(address, (ushort)value); return;
                case 1 when size == sizeof(byte): _memory.SerialFifoPort.WriteBitRate(address, (byte)value); return;
                case 2 when size == sizeof(ushort): _memory.SerialFifoPort.WriteControl((ushort)value); return;
                case 3 when size == sizeof(byte): _memory.SerialFifoPort.WriteTransmitData((byte)value); return;
                case 4 when size == sizeof(ushort): _memory.SerialFifoPort.WriteStatus((ushort)value); return;
                case 6 when size == sizeof(ushort): _memory.SerialFifoPort.WriteFifoControl((ushort)value); return;
                case 8 when size == sizeof(ushort): _memory.SerialFifoPort.WritePort((ushort)value); return;
                case 9 when size == sizeof(ushort): LineStatus = value & LineStatusWriteMask; return;
            }
            ValidateSize(size);
        }
        Trace.TraceInformation(InvalidWrite, nameof(Sh4SerialFifoRegisters), nameof(Write), size, address, value);
    }

    internal void Initialize()
    {
        _memory.SerialFifoPort.Initialize();
        Reset(hard: true);
    }

    internal void Reset(bool hard)
    {
        Array.Clear(Registers);
        BitRate = byte.MaxValue;
        Status = StatusReset;
        if (hard) _memory.SerialFifoPort.SetPipe(null);
        _memory.SerialFifoPort.Reset();
    }

    internal void Terminate() => _memory.SerialFifoPort.Terminate();

    private static void ValidateSize(int size)
    {
        if (size is not (sizeof(byte) or sizeof(ushort) or sizeof(uint)))
            throw new ArgumentOutOfRangeException(nameof(size), size, null);
    }
}
