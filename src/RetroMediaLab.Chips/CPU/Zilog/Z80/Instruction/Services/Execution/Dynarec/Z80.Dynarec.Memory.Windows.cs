using System.Buffers;
using Z80InstructionCompilationConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionCompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private readonly ReadOnlyMemory<byte>[] _windowViews = new ReadOnlyMemory<byte>[Z80InstructionCompilationConstants.WindowSlotCount];
        private readonly MemoryHandle[] _windowPins = new MemoryHandle[Z80InstructionCompilationConstants.WindowSlotCount];
        private readonly bool[] _windowPinned = new bool[Z80InstructionCompilationConstants.WindowSlotCount];
        private readonly List<MemoryHandle> _retiredWindowPins = [];
        private readonly WindowMemory?[] _windowMemory = new WindowMemory?[Z80InstructionCompilationConstants.WindowSlotCount];
        private readonly List<WindowMemory> _retiredWindowMemory = [];
        private bool _windowVersionKnown;
        private long _windowVersion;
        private bool _executingNative;
        private sealed class WindowMemory(nint address, int length) : MemoryManager<byte>
        {
            private nint _address = address;
            public override Span<byte> GetSpan()
            {
                ObjectDisposedException.ThrowIf(_address == 0, this);
                return new((void*)_address, length);
            }
            public override MemoryHandle Pin(int elementIndex = 0)
            {
                ObjectDisposedException.ThrowIf(_address == 0, this);
                if ((uint)elementIndex > (uint)length) throw new ArgumentOutOfRangeException(nameof(elementIndex));
                return new((byte*)_address + elementIndex);
            }
            public override void Unpin() { }
            protected override void Dispose(bool disposing) => _address = 0;
        }

        private static ulong WindowSpace(int slot) => (slot / Z80InstructionCompilationConstants.WindowPageCount) switch
        {
            0 => Z80InstructionCompilationConstants.CodeReadSpace,
            1 => Z80InstructionCompilationConstants.DataReadSpace,
            2 => Z80InstructionCompilationConstants.DataWriteSpace,
            _ => throw new ArgumentOutOfRangeException(nameof(slot))
        };
        private static ReadOnlyMemory<byte> WindowView(ReadOnlyMemory<byte> view)
            => view.Length >= Z80InstructionCompilationConstants.WindowPageBytes ? view[..Z80InstructionCompilationConstants.WindowPageBytes] : default;

        private void UpdateWindow(int slot, ReadOnlyMemory<byte> requested)
        {
            if (_executingNative) throw new InvalidOperationException(Z80InstructionCompilationConstants.StateError);
            Dynarec.GuestMemory memory = _memory ?? throw new InvalidOperationException(Z80InstructionCompilationConstants.StateError);
            ReadOnlyMemory<byte> view = WindowView(requested);
            if (_windowViews[slot].Equals(view)) return;
            if (_windowPinned[slot]) _retiredWindowPins.EnsureCapacity(checked(_retiredWindowPins.Count + 1));
            MemoryHandle replacement = default;
            bool replacementPinned = false;
            bool adopted = false;
            WindowMemory? replacementMemory = null;
            try
            {
                if (!view.IsEmpty)
                {
                    replacement = view.Pin();
                    replacementPinned = true;
                    replacementMemory = new((nint)replacement.Pointer, view.Length);
                }
                ulong space = WindowSpace(slot);
                ulong address = (uint)(slot % Z80InstructionCompilationConstants.WindowPageCount) << Z80InstructionCompilationConstants.WindowPageShift;
                if (view.IsEmpty) memory.Unmap(space, address);
                else
                {
                    if (space == Z80InstructionCompilationConstants.DataWriteSpace)
                        memory.MapRam(space, address, replacementMemory!.Memory);
                    else memory.MapRom(space, address, replacementMemory!.Memory);
                }
                if (_windowPinned[slot]) _retiredWindowPins.Add(_windowPins[slot]);
                if (_windowMemory[slot] is { } previousMemory) _retiredWindowMemory.Add(previousMemory);
                _windowViews[slot] = view;
                _windowPins[slot] = replacement;
                _windowPinned[slot] = replacementPinned;
                _windowMemory[slot] = replacementMemory;
                adopted = true;
            }
            finally
            {
                if (!adopted)
                {
                    if (replacementMemory is not null) ((IDisposable)replacementMemory).Dispose();
                    if (replacementPinned) replacement.Dispose();
                }
            }
        }

        private void RefreshWindows()
        {
            if (_memory is null) return;
            var provider = _cpu._bus as ICpuZ80NativeMemoryBus;
            long version = 0;
            bool versioned = provider is not null && provider.TryGetNativeMemoryVersion(out version);
            if (_executingNative)
            {
                if (!versioned || !_windowVersionKnown || version != _windowVersion)
                    _cpu.PortableWords[(int)Z80InstructionCompilationConstants.Word.WindowReady] = 0;
                return;
            }
            if (versioned && _windowVersionKnown && version == _windowVersion)
            {
                _cpu.PortableWords[(int)Z80InstructionCompilationConstants.Word.WindowReady] = 1;
                return;
            }
            _windowVersionKnown = false;
            for (int page = 0; page < Z80InstructionCompilationConstants.WindowPageCount; page++)
            {
                UpdateWindow(page, page < _cpu._readMap.Length ? _cpu._readMap[page] : default);
                ReadOnlyMemory<byte> read = default;
                Memory<byte> write = default;
                provider?.GetNativeMemory(page, out read, out write);
                UpdateWindow(Z80InstructionCompilationConstants.WindowPageCount + page, read);
                UpdateWindow(2 * Z80InstructionCompilationConstants.WindowPageCount + page, write);
            }
            _windowVersion = version;
            _windowVersionKnown = versioned;
            _cpu.PortableWords[(int)Z80InstructionCompilationConstants.Word.WindowReady] = 1;
        }

        private void ReleaseRetiredWindows()
        {
            foreach (var memory in _retiredWindowMemory) ((IDisposable)memory).Dispose();
            _retiredWindowMemory.Clear();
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
            if (failures is not null) throw new AggregateException(Z80InstructionCompilationConstants.StateError, failures);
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
                    if (_windowMemory[i] is { } memory)
                    {
                        ((IDisposable)memory).Dispose();
                        _windowMemory[i] = null;
                    }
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
            if (failures is not null) throw new AggregateException(Z80InstructionCompilationConstants.StateError, failures);
        }
    }
}
