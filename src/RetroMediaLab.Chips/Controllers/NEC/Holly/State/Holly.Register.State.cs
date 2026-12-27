using System;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

internal sealed partial class HollyRegisters
{
    private readonly Holly _holly;
    private readonly RegisterEntry[] _entries = new RegisterEntry[HollyBusConstants.RegisterWordCount];
    internal uint[] Registers { get; } = new uint[HollyBusConstants.RegisterWordCount];

    private struct RegisterEntry
    {
        internal RegisterAccess Access;
        internal uint Mask, OrMask;
        internal Func<uint, uint>? Read;
        internal Action<uint, uint>? Write;
    }
}
