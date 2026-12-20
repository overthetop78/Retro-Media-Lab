using System.Threading;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh4CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4CompilationConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4RecompilerDriver
{
    internal uint CanonicalCodeAddress(uint address)
    {
        uint physical = address & Sh4CompilationConstants.PhysicalAddressMask;
        return Sh4AddressSpace.IsOnRam(physical)
            ? Sh4CompilationConstants.MainRamBase | (physical & _addressSpace.RamMask)
            : physical;
    }

    internal void NotifyCodeWrite(uint address, uint bytes)
    {
        if (bytes == 0) return;
        if (_portableOwner != Environment.CurrentManagedThreadId)
        {
            InvalidateFromMemory();
            return;
        }
        uint pageBytes = 1u << Sh4CompilationConstants.DependencyPageShift;
        ulong cursor = address;
        ulong end = cursor + bytes;
        while (cursor < end)
        {
            uint current = unchecked((uint)cursor);
            uint part = (uint)Math.Min(end - cursor, pageBytes - (current & (pageBytes - 1)));
            _portableFrontend?.BeforeCodeWrite(CanonicalCodeAddress(current), part);
            cursor += part;
        }
    }
}

internal sealed unsafe partial class Sh4PortableFrontend
{
    private readonly Dictionary<uint, ulong> _codeGenerations = [];

    internal ulong CodeGeneration(uint address)
    {
        uint page = address & ~Sh4CompilationConstants.PageOffsetMask;
        return _codeGenerations.GetValueOrDefault(page);
    }

    internal void BeforeCodeWrite(uint address, uint bytes)
    {
        EnsureOwner();
        if (bytes == 0) return;
        _resumeSourcesDirty = true;
        uint pageBytes = 1u << Sh4CompilationConstants.DependencyPageShift;
        ulong end = (ulong)address + bytes;
        for (ulong page = address & ~(pageBytes - 1); page < end; page += pageBytes)
        {
            uint key = checked((uint)page);
            _codeGenerations[key] = checked(_codeGenerations.GetValueOrDefault(key) + 1);
        }
        _runtime!.Invalidate(Sh4CompilationConstants.CodeSpace, address, bytes);
    }
}
