using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal readonly record struct MemorySpaceSpec(ulong Id, int AddressBits, int PageShift)
    {
        internal int PageBytes => 1 << PageShift;
        internal ulong PageMask => (ulong)PageBytes - 1;
        internal void Validate()
        {
            new DispatchGeometry(AddressBits, PageShift).Validate();
            if (PageShift < 0 || PageShift > Limits.MaximumGuestPageShift)
                throw Errors.Create(ErrorCode.Layout);
        }
    }


    internal interface ICodeInvalidationTarget
    {
        void Invalidate(ulong space, ulong address, ulong bytes);
    }

    internal sealed class GuestMemoryLayout
    {
        private readonly MemorySpaceSpec[] _spaces;
        private readonly Dictionary<ulong, int> _indices;
        internal int Count => _spaces.Length;
        internal GuestMemoryLayout(ReadOnlySpan<MemorySpaceSpec> spaces)
        {
            if (spaces.IsEmpty) throw Errors.Create(ErrorCode.Layout);
            _spaces = spaces.ToArray();
            _indices = new Dictionary<ulong, int>(_spaces.Length);
            for (int i = 0; i < _spaces.Length; i++)
            {
                _spaces[i].Validate();
                if (!_indices.TryAdd(_spaces[i].Id, i)) throw Errors.Create(ErrorCode.Layout);
            }
        }
        internal int SpaceIndex(ulong id)
            => _indices.TryGetValue(id, out int index) ? index : throw Errors.Create(ErrorCode.Layout);
        internal bool TrySpaceIndex(ulong id, out int index) => _indices.TryGetValue(id, out index);
        internal MemorySpaceSpec Space(int index)
            => (uint)index < (uint)_spaces.Length ? _spaces[index] : throw Errors.Create(ErrorCode.Layout);
    }
}
