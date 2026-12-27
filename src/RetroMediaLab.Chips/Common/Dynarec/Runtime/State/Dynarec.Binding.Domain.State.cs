using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class BindingDomain
    {
        private readonly record struct SourcePage(ulong Space, ulong Address);
        private sealed class Binding(SharedCodeCache.CodeLease code,
            CodeDependency[] dependencies, SourcePage[] pages, ulong pc, long sequence)
        {
            internal readonly SharedCodeCache.CodeLease Code = code;
            internal readonly List<ulong> Entries = [];
            internal readonly CodeDependency[] Dependencies = dependencies;
            internal readonly SourcePage[] Pages = pages;
            internal readonly long Sequence = sequence;
            internal readonly LinkedListNode<ulong> Retirement = new(pc);
        }
    }
}
