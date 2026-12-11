using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Common.Memory;

[InlineArray(ChipMemoryConstants.BurstBytes)]
public struct MemoryBurst32
{
    private byte _byte;
}
