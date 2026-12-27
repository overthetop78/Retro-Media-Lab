using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class CodeArena
    {
        private readonly record struct FreeRange(int Offset, int Bytes);
        private readonly object Gate = new();
        private readonly ExecutableMemory _memory;
        private readonly List<FreeRange> _free = [];
        private readonly List<CodeAllocation> _retired = [];
        private int _owners;
        private int _active;
        private int _liveAllocations;
        private bool _draining;
    }
}
