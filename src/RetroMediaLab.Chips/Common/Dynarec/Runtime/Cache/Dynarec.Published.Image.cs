using System;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class PublishedImage : IDisposable
    {
        private CodeArena.CodeAllocation? _allocation;
#if RML_DYNAREC_COUNTERS
        internal int CodeBytes => _allocation!.Bytes;
#endif
        private readonly nint _address;
        private readonly NativeEntry[] _entries;
        internal ReadOnlySpan<NativeEntry> Entries => _entries;
        internal int SpillBytes { get; }
        internal HostLayoutKey Layout { get; }
        internal nint Address
        {
            get
            {
                ObjectDisposedException.ThrowIf(Volatile.Read(ref _allocation) is null, this);
                return _address;
            }
        }
        internal PublishedImage(CodeArena.CodeAllocation allocation, int spillBytes, HostLayoutKey layout,
            ReadOnlySpan<NativeEntry> entries)
        {
            _address = allocation.EntryAddress;
            _allocation = allocation;
            SpillBytes = spillBytes;
            Layout = layout;
            _entries = entries.ToArray();
        }
        public void Dispose()
            => Interlocked.Exchange(ref _allocation, null)?.Retire();
    }
}
