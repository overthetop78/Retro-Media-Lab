using System;
using System.Diagnostics;
using System.Numerics;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4InterruptControllerRegisters
{
    internal Sh4InterruptControllerRegisters(Sh4Interrupts interrupts) => _interrupts = interrupts;

    internal uint PriorityA => Registers[1];
    internal uint PriorityB => Registers[2];
    internal uint PriorityC => Registers[3];
    internal bool IndependentPins => (Registers[0] & IndependentPinsMask) != 0;

    internal uint Read(uint address, int size)
    {
        uint offset = address & AddressMask;
        if ((address & AlignmentMask) == 0 && offset < RegisterCount * sizeof(uint))
        {
            if (size == sizeof(ushort))
                return offset == 16 ? 0u : (ushort)Registers[offset / sizeof(uint)];
            ValidateSize(size);
        }
        Trace.TraceInformation(InvalidRead, nameof(Sh4InterruptControllerRegisters), nameof(Read), size, address);
        return 0;
    }

    internal void Write<T>(uint address, int size, T data) where T : unmanaged, IBinaryInteger<T>
    {
        uint offset = address & AddressMask;
        uint value = uint.CreateTruncating(data);
        if ((address & AlignmentMask) == 0 && offset < RegisterCount * sizeof(uint))
        {
            if (size == sizeof(ushort))
            {
                value = (ushort)value;
                switch (offset)
                {
                    case 0:
                        bool previousMode = IndependentPins;
                        Registers[0] = ControlFixedBits | (value & ControlWriteMask);
                        if (previousMode != IndependentPins)
                            _interrupts.RebuildSortedInterruptTable();
                        return;
                    case 4:
                    case 8:
                    case 12:
                        if (offset == 8) value &= PriorityBWriteMask;
                        uint index = offset / sizeof(uint);
                        if (Registers[index] != value)
                        {
                            Registers[index] = value;
                            _interrupts.RebuildSortedInterruptTable();
                        }
                        return;
                }
            }
            ValidateSize(size);
        }
        Trace.TraceInformation(InvalidWrite, nameof(Sh4InterruptControllerRegisters), nameof(Write), size, address, value);
    }

    internal void Initialize()
    {
        _interrupts.Initialize();
        Reset();
    }

    internal void Reset()
    {
        Array.Clear(Registers);
        Registers[0] = ControlFixedBits;
        _interrupts.Reset();
    }

    internal void Terminate() => _interrupts.Terminate();

    private static void ValidateSize(int size)
    {
        if (size is not (sizeof(byte) or sizeof(ushort) or sizeof(uint)))
            throw new ArgumentOutOfRangeException(nameof(size), size, null);
    }
}
