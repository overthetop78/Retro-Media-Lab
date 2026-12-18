using System.Buffers;
using System.Runtime.ExceptionServices;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4PortableFrontend
{
    private sealed class CodePage(nint host, ReadOnlyMemory<byte> source, MemoryHandle pin, bool ownsPin)
    {
        internal readonly nint Host = host;
        internal readonly ReadOnlyMemory<byte> Source = source;
        internal MemoryHandle Pin = pin;
        internal readonly bool OwnsPin = ownsPin;
        internal bool Installed;
        internal void Release() { if (OwnsPin) Pin.Dispose(); }
    }

    private J.MemoryContext? _memory;
    private readonly Dictionary<uint, CodePage> _codePages = [];

    public void AttachMemory(J.MemoryContext context)
    {
        if (_memory is not null) throw new InvalidOperationException(N.StateError);
        _memory = context;
    }

    public void DetachMemory(J.MemoryContext context)
    {
        if (ReferenceEquals(_memory, context)) _memory = null;
        // Pins remain owned until the engine is fully disposed.
    }

    private bool TryGetCodePage(uint address, uint bytes, out nint direct, out ReadOnlyMemory<byte> source)
    {
        source = default;
        if (Sh4AddressSpace.TryGetDirectCodeView(address, bytes, out direct)) return true;
        return _driver.AddressSpace.ExternalMemoryMap.TryGetCodeMemory(address, bytes, out source)
            && source.Length == bytes;
    }

    internal bool MapCodeRange(uint address, uint length)
    {
        if (length == 0) return false;
        J.MemoryContext memory = _memory ?? throw new InvalidOperationException(N.StateError);
        ulong end = (ulong)address + length;
        if (end > (ulong)uint.MaxValue + 1) return false;
        uint pageBytes = 1u << N.DependencyPageShift;
        ulong first = address & ~(pageBytes - 1);
        for (ulong page = first; page < end; page += pageBytes)
            if (!TryGetCodePage((uint)page, pageBytes, out _, out _)) return false;

        for (ulong page = first; page < end; page += pageBytes)
        {
            uint guestPage = (uint)page;
            if (!TryGetCodePage(guestPage, pageBytes, out nint direct, out ReadOnlyMemory<byte> source))
                throw new InvalidOperationException(N.StateError);
            if (_codePages.TryGetValue(guestPage, out CodePage? old))
            {
                if (old.Installed && old.Host == direct && !old.OwnsPin && source.IsEmpty ||
                    old.Installed && old.OwnsPin && old.Source.Equals(source))
                    continue;
                memory.Unmap(N.CodeSpace, page);
                _codePages.Remove(guestPage);
                old.Release();
            }
            MemoryHandle pin = default;
            bool adopted = false;
            bool ownsPin = direct == 0;
            try
            {
                if (ownsPin)
                {
                    pin = source.Pin();
                    direct = (nint)pin.Pointer;
                    if (direct == 0) throw new InvalidOperationException(N.StateError);
                }
                var entry = new CodePage(direct, source, pin, ownsPin);
                _codePages.Add(guestPage, entry);
                adopted = true;
                memory.Map(N.CodeSpace, page, new J.FastPage
                {
                    Host = direct, Flags = J.PageFlags.Read, ValidBytes = pageBytes,
                    PhysicalSpace = N.CodeSpace, PhysicalAddress = _driver.CanonicalCodeAddress(guestPage)
                });
                entry.Installed = true;
            }
            finally { if (ownsPin && !adopted) pin.Dispose(); }
        }
        return true;
    }

    internal byte[] CopyCapturedCode(uint address, uint length)
    {
        if (!MapCodeRange(address, length)) throw new InvalidOperationException(N.StateError);
        byte[] bytes = new byte[checked((int)length)];
        uint pageBytes = 1u << N.DependencyPageShift;
        int offset = 0;
        while (offset < bytes.Length)
        {
            uint current = checked(address + (uint)offset);
            uint page = current & ~(pageBytes - 1);
            int inside = (int)(current - page);
            int count = Math.Min(bytes.Length - offset, (int)pageBytes - inside);
            new ReadOnlySpan<byte>((void*)(_codePages[page].Host + inside), count).CopyTo(bytes.AsSpan(offset));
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
                if (unmap && _memory is { } memory) memory.Unmap(N.CodeSpace, address);
                page.Release();
                _codePages.Remove(address);
            }
            catch (Exception exception) { failure ??= ExceptionDispatchInfo.Capture(exception); }
        }
        failure?.Throw();
    }
}
