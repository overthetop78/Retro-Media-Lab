using System.Buffers;
using System.Runtime.ExceptionServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh4CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4CompilationConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4PortableFrontend
{
    private sealed unsafe class NativeMemoryView(nint address, int length) : MemoryManager<byte>
    {
        public override Span<byte> GetSpan() => new((void*)address, length);
        public override MemoryHandle Pin(int elementIndex = 0)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)elementIndex, (uint)length);
            return new((byte*)address + elementIndex);
        }
        public override void Unpin() { }
        // The SH-4 address space owns this storage, not its dynarec view.
        protected override void Dispose(bool disposing) { }
    }

    private sealed class CodePage(nint host, ReadOnlyMemory<byte> source, NativeMemoryView? view)
    {
        internal readonly nint Host = host;
        internal readonly ReadOnlyMemory<byte> Source = source;
        internal readonly NativeMemoryView? View = view;
        internal bool Installed;
        internal void Release() => ((IDisposable?)View)?.Dispose();
    }

    private Dynarec.GuestMemory? _memory;
    private readonly Dictionary<uint, CodePage> _codePages = [];

    private void AttachMemory(Dynarec.GuestMemory context)
    {
        if (_memory is not null) throw new InvalidOperationException(Sh4CompilationConstants.StateError);
        _memory = context;
    }

    private bool TryGetCodePage(uint address, uint bytes, out nint direct, out ReadOnlyMemory<byte> source)
    {
        source = default;
        if (_driver.AddressSpace.TryGetDirectCodeView(address, bytes, out direct)) return true;
        return _driver.AddressSpace.ExternalMemoryMap.TryGetCodeMemory(address, bytes, out source)
            && source.Length == bytes;
    }

    internal bool MapCodeRange(uint address, uint length)
    {
        if (length == 0) return false;
        EnsureOwner();
        Dynarec.GuestMemory memory = _memory ?? throw new InvalidOperationException(Sh4CompilationConstants.StateError);
        ulong end = (ulong)address + length;
        if (end > (ulong)uint.MaxValue + 1) return false;
        uint pageBytes = 1u << Sh4CompilationConstants.DependencyPageShift;
        ulong first = address & ~(pageBytes - 1);
        for (ulong page = first; page < end; page += pageBytes)
            if (!TryGetCodePage((uint)page, pageBytes, out _, out _)) return false;

        for (ulong page = first; page < end; page += pageBytes)
        {
            uint guestPage = (uint)page;
            if (!TryGetCodePage(guestPage, pageBytes, out nint direct, out ReadOnlyMemory<byte> source))
                throw new InvalidOperationException(Sh4CompilationConstants.StateError);
            if (_codePages.TryGetValue(guestPage, out CodePage? old))
            {
                if (old.Installed && old.Host == direct &&
                    (direct != 0 || old.Source.Equals(source)))
                    continue;
                memory.Unmap(Sh4CompilationConstants.CodeSpace, page);
                _codePages.Remove(guestPage);
                old.Release();
            }
            NativeMemoryView? view = direct == 0 ? null : new(direct, checked((int)pageBytes));
            bool adopted = false;
            try
            {
                var entry = new CodePage(direct, source, view);
                _codePages.Add(guestPage, entry);
                adopted = true;
                memory.MapRom(Sh4CompilationConstants.CodeSpace, page,
                    view is null ? source : view.Memory);
                entry.Installed = true;
            }
            finally { if (!adopted) ((IDisposable?)view)?.Dispose(); }
        }
        return true;
    }

    internal byte[] CopyCapturedCode(uint address, uint length)
    {
        if (!MapCodeRange(address, length)) throw new InvalidOperationException(Sh4CompilationConstants.StateError);
        byte[] bytes = new byte[checked((int)length)];
        uint pageBytes = 1u << Sh4CompilationConstants.DependencyPageShift;
        int offset = 0;
        while (offset < bytes.Length)
        {
            uint current = checked(address + (uint)offset);
            uint page = current & ~(pageBytes - 1);
            int inside = (int)(current - page);
            int count = Math.Min(bytes.Length - offset, (int)pageBytes - inside);
            CodePage entry = _codePages[page];
            ReadOnlySpan<byte> data = entry.Host != 0
                ? new ReadOnlySpan<byte>((void*)(entry.Host + inside), count)
                : entry.Source.Span.Slice(inside, count);
            data.CopyTo(bytes.AsSpan(offset));
            offset += count;
        }
        return bytes;
    }

    internal void ReleaseCodePages(bool unmap)
    {
        ExceptionDispatchInfo? failure = null;
        foreach (KeyValuePair<uint, CodePage> pair in _codePages)
        {
            uint address = pair.Key;
            CodePage page = pair.Value;
            try
            {
                if (unmap && _memory is { } memory) memory.Unmap(Sh4CompilationConstants.CodeSpace, address);
                page.Release();
                _codePages.Remove(address);
            }
            catch (Exception exception) { failure ??= ExceptionDispatchInfo.Capture(exception); }
        }
        failure?.Throw();
    }
}
