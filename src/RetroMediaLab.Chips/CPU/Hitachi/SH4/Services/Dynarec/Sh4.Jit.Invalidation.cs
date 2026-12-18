using System.Threading;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4RecompilerDriver
{
    internal uint CanonicalCodeAddress(uint address)
    {
        uint physical = address & N.PhysicalAddressMask;
        return Sh4AddressSpace.IsOnRam(physical)
            ? N.MainRamBase | (physical & _addressSpace.RamMask)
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
        uint pageBytes = 1u << N.DependencyPageShift;
        ulong cursor = address;
        ulong end = cursor + bytes;
        while (cursor < end)
        {
            uint current = unchecked((uint)cursor);
            uint part = (uint)Math.Min(end - cursor, pageBytes - (current & (pageBytes - 1)));
            _portableFrontend?.BeforeCodeWrite(new J.Dependency(N.CodeSpace, CanonicalCodeAddress(current), part));
            cursor += part;
        }
    }
}

internal sealed unsafe partial class Sh4PortableFrontend
{
    internal void BeforeCodeWrite(J.Dependency range)
    {
        _memory?.BeforePhysicalWrite(range);
    }
}
