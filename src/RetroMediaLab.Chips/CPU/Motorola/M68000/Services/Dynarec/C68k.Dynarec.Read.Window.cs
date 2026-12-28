using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed unsafe partial class PortableFrontend
    {
        private M68000ReadWindow? _readWindow;
        private int _readPages;

        private void ObserveReadWindow()
        {
            if (_cpu.ReadWindowProvider?.Invoke() != _readWindow)
                _cpu._jitReadLength = 0;
        }

        private void RefreshReadWindow()
        {
            if (_executingNative) throw new InvalidOperationException(C68kConstants.StateError);
            M68000ReadWindow? current = _cpu.ReadWindowProvider?.Invoke();
            _cpu._jitReadLength = 0;
            if (current is { } window &&
                (window.Length == 0 || (ulong)window.Start + window.Length > (ulong)uint.MaxValue + 1 ||
                 window.MirrorMask == uint.MaxValue ||
                 (window.MirrorMask & (window.MirrorMask + 1)) != 0 ||
                 (ulong)window.MirrorMask + 1 > (ulong)window.Memory.Length ||
                 (window.WordSwapped && window.MirrorMask == 0)))
                throw new InvalidOperationException(C68kConstants.StateError);
            if (current != _readWindow || (_readWindow is null && _readPages != 0))
            {
                _readWindow = null;
                while (_readPages != 0)
                {
                    _memory!.Unmap(C68kConstants.ReadDataSpace,
                        (ulong)(uint)(_readPages - 1) << C68kConstants.FetchPageShift);
                    _readPages--;
                }
                if (current is { } source)
                {
                    long bytes = (long)source.MirrorMask + 1;
                    int pages = checked((int)((bytes + C68kConstants.FetchPageBytes - 1) / C68kConstants.FetchPageBytes));
                    for (int page = 0; page < pages; page++)
                    {
                        int offset = checked(page * C68kConstants.FetchPageBytes);
                        _readPages = page + 1;
                        _memory!.MapRom(C68kConstants.ReadDataSpace, (ulong)(uint)offset,
                            source.Memory.Slice(offset, (int)Math.Min(C68kConstants.FetchPageBytes, bytes - offset)));
                    }
                }
                _readWindow = current;
            }
            if (current is { } ready)
            {
                _cpu._jitReadStart = ready.Start;
                _cpu._jitReadMask = ready.MirrorMask;
                _cpu._jitReadByteXor = ready.WordSwapped && BitConverter.IsLittleEndian ? 1u : 0u;
                _cpu._jitReadLength = ready.Length;
            }
        }
    }
}
