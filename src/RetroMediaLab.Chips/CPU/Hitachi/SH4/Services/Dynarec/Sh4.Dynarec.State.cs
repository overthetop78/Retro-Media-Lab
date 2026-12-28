using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh4CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4CompilationConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4PortableFrontend
{
    private Dynarec.FloatingEnvironment _floatingEnvironment = Dynarec.FloatingEnvironment.Default;

    private void RefreshControlKey()
    {
        ulong mode = _context.Fpscr.Full & Sh4CompilationConstants.FpscrCodeMask;
        if (_driver.Mmu.Enabled) mode |= Sh4CompilationConstants.MmuMode;
        if (_driver.AddressSpace.Configuration.RollbackEnabled)
            mode |= Sh4CompilationConstants.RollbackMode;
        ulong variant = _context.StatusRegister.Status & Sh4CompilationConstants.StatusCodeMask;
        if (_driver.Mmu.Enabled) variant |= (ulong)_driver.PortablePhysicalPC << 32;
        *(ulong*)(_context.NativeAddress + Sh4CompilationConstants.KeyModeOffset) = mode;
        *(ulong*)(_context.NativeAddress + Sh4CompilationConstants.KeyVariantOffset) = variant;
    }

    public Dynarec.TranslationLocation GetKey()
        => _continuationKey ?? GetInstructionKey();

    private Dynarec.TranslationLocation GetInstructionKey()
    {
        PublishPendingRamPages();
        RefreshControlKey();
        return new(Sh4CompilationConstants.DispatchAddress(_context.ProgramCounter, _context.Data.IssueState),
            *(ulong*)(_context.NativeAddress + Sh4CompilationConstants.KeyModeOffset),
            *(ulong*)(_context.NativeAddress + Sh4CompilationConstants.KeyVariantOffset), 0);
    }

    public void CommitKey(Dynarec.TranslationLocation key)
    {
        if (key.Continuation != 0)
        {
            _continuationKey = key;
            return;
        }
        _continuationKey = null;
        RefundPrepayment();
        _context.ProgramCounter = Sh4CompilationConstants.GuestPc(key.Pc);
        RefreshControlKey();
        ulong actualMode = *(ulong*)(_context.NativeAddress + Sh4CompilationConstants.KeyModeOffset);
        ulong actualVariant = *(ulong*)(_context.NativeAddress + Sh4CompilationConstants.KeyVariantOffset);
        if (Sh4CompilationConstants.IssueAt(key.Pc) != _context.Data.IssueState ||
            actualMode != key.Mode || actualVariant != key.Variant)
            throw new InvalidOperationException(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                Sh4CompilationConstants.KeyStateError, key.Pc, key.Mode, key.Variant, actualMode, actualVariant));
    }

    private Dynarec.FloatingEnvironment GetFloatingEnvironment()
        => ConfigureFloatingEnvironment(_floatingEnvironment);

    private Dynarec.FloatingEnvironment ConfigureFloatingEnvironment(Dynarec.FloatingEnvironment current)
    {
        uint rounding = _context.Fpscr.RoundingMode == 1 ? Sh4CompilationConstants.HostRoundTowardZero : 0;
        uint mxcsr = current.Mxcsr & ~((Sh4CompilationConstants.HostRoundingMask <<
            Sh4CompilationConstants.HostMxcsrRoundingShift) | Sh4CompilationConstants.HostMxcsrFlushOutput);
        ulong fpcr = current.Fpcr & ~(((ulong)Sh4CompilationConstants.HostRoundingMask <<
            Sh4CompilationConstants.HostFpcrRoundingShift) | Sh4CompilationConstants.HostFpcrFlushOutput);
        mxcsr |= rounding << Sh4CompilationConstants.HostMxcsrRoundingShift;
        fpcr |= (ulong)rounding << Sh4CompilationConstants.HostFpcrRoundingShift;
        if (_context.Fpscr.Dn)
        {
            mxcsr |= Sh4CompilationConstants.HostMxcsrFlushOutput;
            fpcr |= Sh4CompilationConstants.HostFpcrFlushOutput;
        }
        return new(mxcsr, fpcr, current.Fpsr);
    }

    private void RefundPrepayment()
    {
        ref uint balance = ref _context.Data.PrepaidCycles;
        if (_context.CpuRunning)
            _context.CycleCounter += checked((int)balance);
        balance = 0;
    }

    internal void ChargeException()
    {
        RefundPrepayment();
        _context.CycleCounter -= Sh4Cycles.ExceptionClocks * _context.AddressSpace.Configuration.CpuCycleRatio;
    }

}
