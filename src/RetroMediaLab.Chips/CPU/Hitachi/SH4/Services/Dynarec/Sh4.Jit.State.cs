using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Native = RetroMediaLab.Chips.Common.Dynarec.Native;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4PortableFrontend
{
    private J.FloatingEnvironment _floatingEnvironment = J.FloatingEnvironment.Default;

    private void RefreshControlKey()
    {
        ulong mode = _context.Fpscr.Full & N.FpscrCodeMask;
        if (_driver.Mmu.Enabled) mode |= N.MmuMode;
        ulong variant = _context.StatusRegister.Status & N.StatusCodeMask;
        if (_driver.Mmu.Enabled) variant |= (ulong)_driver.PortablePhysicalPC << 32;
        *(ulong*)(_context.NativeAddress + N.KeyModeOffset) = mode;
        *(ulong*)(_context.NativeAddress + N.KeyVariantOffset) = variant;
    }

    public J.Key GetKey()
    {
        PublishPendingRamPages();
        RefreshControlKey();
        return new(_context.ProgramCounter,
            *(ulong*)(_context.NativeAddress + N.KeyModeOffset),
            *(ulong*)(_context.NativeAddress + N.KeyVariantOffset));
    }

    public void SetInstructionPoint(J.Key key)
    {
        ulong point = *(ulong*)(_context.NativeAddress + N.InstructionPointOffset);
        uint address = (uint)point;
        if (address != unchecked((uint)key.Pc))
            throw new InvalidOperationException(N.StateError);
        _context.ProgramCounter = unchecked(address + sizeof(ushort));
    }

    public void CommitKey(J.Key key)
    {
        _context.ProgramCounter = unchecked((uint)key.Pc);
        RefreshControlKey();
        if (*(ulong*)(_context.NativeAddress + N.KeyModeOffset) != key.Mode ||
            *(ulong*)(_context.NativeAddress + N.KeyVariantOffset) != key.Variant)
            throw new InvalidOperationException(N.StateError);
    }

    public J.FloatingEnvironment GetFloatingEnvironment(Native.Target target)
    {
        bool truncate = _context.Fpscr.RoundingMode == 1;
        bool flush = _context.Fpscr.Dn;
        uint mxcsr = Native.FloatingConstants.MxcsrExceptionMasks |
            (_floatingEnvironment.Mxcsr & Native.FloatingConstants.MxcsrFlags);
        if (truncate) mxcsr |= Native.FloatingConstants.MxcsrRounding;
        if (flush) mxcsr |= Native.FloatingConstants.MxcsrFlushOutput;
        ulong fpcr = truncate ? Native.FloatingConstants.ArmRounding : 0;
        if (flush) fpcr |= Native.FloatingConstants.ArmFlush;
        return new(mxcsr, fpcr, _floatingEnvironment.Fpsr & Native.FloatingConstants.ArmStatus);
    }

    public void SetFloatingEnvironment(Native.Target target, J.FloatingEnvironment environment)
    {
        J.ValidateFloatingEnvironment(target, environment);
        _floatingEnvironment = environment;
    }

    public ulong CyclesUntilEvent => _context.CycleCounter > 0 ? (uint)_context.CycleCounter : 0;

    public void AdvanceCycles(ulong cycles)
    {
        // Native blocks and cold instructions already debit the architectural counter.
        // The common runtime still accounts these cycles in its own budget.
    }
}
