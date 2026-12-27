using System;
using System.Diagnostics;
using RetroMediaLab.Chips.Common.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

internal sealed partial class HollyRegisters
{
    private static uint Index(uint address) =>
        (unchecked(address - Holly.SB_BASE) & HollyBusConstants.RegisterAddressMask) / sizeof(uint);

    private ref RegisterEntry Entry(uint address)
    {
        uint index = Index(address);
        if (index >= _entries.Length)
            throw new ArgumentOutOfRangeException(nameof(address), address, null);
        return ref _entries[index];
    }

    internal uint Read(uint address)
    {
        uint index = Index(address);
        if (index >= _entries.Length)
        {
            Trace.TraceInformation(InvalidRead, nameof(IndexOutOfRangeException), nameof(Read), sizeof(uint), address);
            return 0;
        }
        if ((address & AlignmentMask) != 0)
        {
            Trace.TraceInformation(InvalidRead, nameof(DataMisalignedException), nameof(Read), sizeof(uint), address);
            return 0;
        }
        ref RegisterEntry entry = ref _entries[index];
        if ((entry.Access & RegisterAccess.Read) != 0)
            return entry.Read is { } read ? read(address) : Registers[index];
        Trace.TraceInformation(InvalidRead, nameof(ChipError.InvalidRegister), nameof(Read), sizeof(uint), address);
        return 0;
    }

    internal void Write(uint address, uint data)
    {
        uint index = Index(address);
        if (index >= _entries.Length)
        {
            Trace.TraceInformation(InvalidWrite, nameof(IndexOutOfRangeException), nameof(Write), sizeof(uint), address, unchecked((int)data));
            return;
        }
        if ((address & AlignmentMask) != 0)
        {
            Trace.TraceInformation(InvalidWrite, nameof(DataMisalignedException), nameof(Write), sizeof(uint), address, unchecked((int)data));
            return;
        }
        ref RegisterEntry entry = ref _entries[index];
        if ((entry.Access & RegisterAccess.Write) == 0)
        {
            Trace.TraceInformation(InvalidWrite, nameof(ChipError.InvalidRegister), nameof(Write), sizeof(uint), address, unchecked((int)data));
            return;
        }
        if (entry.Write is { } write) write(address, data);
        else Registers[index] = (data & entry.Mask) | entry.OrMask;
    }
}
