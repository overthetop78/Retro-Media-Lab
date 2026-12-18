using System.Buffers;
using N = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionJitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private readonly ReadOnlyMemory<byte>[] _windowViews = new ReadOnlyMemory<byte>[N.WindowSlotCount];
        private readonly MemoryHandle[] _windowPins = new MemoryHandle[N.WindowSlotCount];
        private readonly bool[] _windowPinned = new bool[N.WindowSlotCount];
        private readonly List<MemoryHandle> _retiredWindowPins = [];
        private bool _windowVersionKnown;
        private long _windowVersion;

        private static ulong WindowSpace(int slot) => (slot / N.WindowPageCount) switch
        {
            0 => N.CodeReadSpace,
            1 => N.DataReadSpace,
            2 => N.DataWriteSpace,
            _ => throw new ArgumentOutOfRangeException(nameof(slot))
        };
        private static ReadOnlyMemory<byte> WindowView(ReadOnlyMemory<byte> view)
            => view.Length >= N.WindowPageBytes ? view[..N.WindowPageBytes] : default;

        private void UpdateWindow(int slot, ReadOnlyMemory<byte> requested)
        {
            J.MemoryContext memory = _memory ?? throw new InvalidOperationException(N.StateError);
            ReadOnlyMemory<byte> view = WindowView(requested);
            if (_windowViews[slot].Equals(view)) return;
            if (_windowPinned[slot]) _retiredWindowPins.EnsureCapacity(checked(_retiredWindowPins.Count + 1));
            MemoryHandle replacement = default;
            bool replacementPinned = false;
            bool adopted = false;
            try
            {
                if (!view.IsEmpty)
                {
                    replacement = view.Pin();
                    replacementPinned = true;
                }
                ulong space = WindowSpace(slot);
                ulong address = (uint)(slot % N.WindowPageCount) << N.WindowPageShift;
                if (view.IsEmpty) memory.Unmap(space, address);
                else
                {
                    memory.Map(space, address, new J.FastPage
                    {
                        Host = (nint)replacement.Pointer,
                        Flags = space == N.DataWriteSpace ? J.PageFlags.Write : J.PageFlags.Read,
                        ValidBytes = N.WindowPageBytes,
                        PhysicalSpace = space,
                        PhysicalAddress = address
                    });
                }
                if (_windowPinned[slot]) _retiredWindowPins.Add(_windowPins[slot]);
                _windowViews[slot] = view;
                _windowPins[slot] = replacement;
                _windowPinned[slot] = replacementPinned;
                adopted = true;
            }
            finally { if (!adopted && replacementPinned) replacement.Dispose(); }
        }

        private void RefreshWindows()
        {
            if (_memory is null) return;
            var provider = _cpu._bus as ICpuZ80NativeMemoryBus;
            long version = 0;
            bool versioned = provider is not null && provider.TryGetNativeMemoryVersion(out version);
            if (versioned && _windowVersionKnown && version == _windowVersion) return;
            _windowVersionKnown = false;
            for (int page = 0; page < N.WindowPageCount; page++)
            {
                UpdateWindow(page, page < _cpu._readMap.Length ? _cpu._readMap[page] : default);
                ReadOnlyMemory<byte> read = default;
                Memory<byte> write = default;
                provider?.GetNativeMemory(page, out read, out write);
                UpdateWindow(N.WindowPageCount + page, read);
                UpdateWindow(2 * N.WindowPageCount + page, write);
            }
            _windowVersion = version;
            _windowVersionKnown = versioned;
        }

        private void ReleaseRetiredWindows()
        {
            if (_retiredWindowPins.Count == 0) return;
            List<Exception>? failures = null;
            try
            {
                foreach (MemoryHandle pin in _retiredWindowPins)
                {
                    try { pin.Dispose(); }
                    catch (Exception exception) { (failures ??= []).Add(exception); }
                }
            }
            finally { _retiredWindowPins.Clear(); }
            if (failures is not null) throw new AggregateException(N.StateError, failures);
        }

        private void ReleaseWindows()
        {
            List<Exception>? failures = null;
            try
            {
                for (int i = 0; i < _windowPins.Length; i++)
                {
                    if (!_windowPinned[i]) continue;
                    MemoryHandle pin = _windowPins[i];
                    _windowPinned[i] = false;
                    _windowPins[i] = default;
                    _windowViews[i] = default;
                    try { pin.Dispose(); }
                    catch (Exception exception) { (failures ??= []).Add(exception); }
                }
            }
            finally
            {
                try { ReleaseRetiredWindows(); }
                catch (Exception exception) { (failures ??= []).Add(exception); }
                _windowVersionKnown = false;
            }
            if (failures is not null) throw new AggregateException(N.StateError, failures);
        }
    }
}
