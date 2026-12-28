using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4PortableFrontend
{
    private ExceptionDispatchInfo? _serviceException;

    private void AdjustFaultForInstructionPoint(Sh4InstructionException exception)
    {
        ulong point = *(ulong*)(_context.NativeAddress + Sh4CompilationConstants.InstructionPointOffset);
        if ((point & (1UL << 32)) != 0) exception.AdjustForDelaySlot();
    }

    private static Sh4PortableFrontend Owner(Dynarec.NativeContext* context)
        => context != null && context->ServiceOwner != 0 &&
            GCHandle.FromIntPtr(context->ServiceOwner).Target is Sh4PortableFrontend owner
            ? owner : throw new InvalidOperationException(Sh4CompilationConstants.StateError);

    private static Dynarec.ServiceSet CreateServices()
    {
        Dynarec.FieldSet writtenFields = Sh4PortableEmitter.HelperWrittenFields();
        var codeReadEffects = new Dynarec.ServiceEffects(
            Dynarec.FieldSet.Empty, Dynarec.FieldSet.Empty,
            Dynarec.MemoryEffects.Read, Dynarec.TimingEffects.None, false, false);
        var effects = new Dynarec.ServiceEffects(Dynarec.FieldSet.Every, writtenFields,
            Dynarec.MemoryEffects.Read | Dynarec.MemoryEffects.Write | Dynarec.MemoryEffects.Observable,
            Dynarec.TimingEffects.None, false, true);
        var memoryEffects = new Dynarec.ServiceEffects(Dynarec.FieldSet.Every,
            Sh4PortableEmitter.HelperWrittenFields(preservesRegisterFiles: true),
            Dynarec.MemoryEffects.Read | Dynarec.MemoryEffects.Write | Dynarec.MemoryEffects.Observable,
            Dynarec.TimingEffects.None, false, true);
        // Both publication helpers may execute the protected instruction path.
        // Its exception entry can change the entire CPU state, not only FPSCR.
        var protectedFloatingEffects = new Dynarec.ServiceEffects(
            Dynarec.FieldSet.Every, writtenFields,
            Dynarec.MemoryEffects.Read | Dynarec.MemoryEffects.Write | Dynarec.MemoryEffects.Observable,
            Dynarec.TimingEffects.None, true, true);
        Dynarec.FieldSet floatingFields = Sh4PortableEmitter.FloatingHelperFields(true);
        var innerProductEffects = new Dynarec.ServiceEffects(floatingFields,
            Sh4PortableEmitter.FloatingHelperFields(false),
            Dynarec.MemoryEffects.None, Dynarec.TimingEffects.None, false, true);
        var transformEffects = new Dynarec.ServiceEffects(floatingFields, floatingFields,
            Dynarec.MemoryEffects.None, Dynarec.TimingEffects.None, false, true);
        return new([
            new((int)Sh4CompilationConstants.Helper.Read8,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&Read8Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], memoryEffects, true),
            new((int)Sh4CompilationConstants.Helper.Read16,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&Read16Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], memoryEffects, true),
            new((int)Sh4CompilationConstants.Helper.Read32,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&Read32Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], memoryEffects, true),
            new((int)Sh4CompilationConstants.Helper.Read64,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, ulong>)&Read64Service,
                Dynarec.DataType.I64, [Dynarec.DataType.I64], memoryEffects, true),
            new((int)Sh4CompilationConstants.Helper.Write8,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&Write8Service,
                null, [Dynarec.DataType.I64, Dynarec.DataType.I32], memoryEffects, true),
            new((int)Sh4CompilationConstants.Helper.Write16,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&Write16Service,
                null, [Dynarec.DataType.I64, Dynarec.DataType.I32], memoryEffects, true),
            new((int)Sh4CompilationConstants.Helper.Write32,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&Write32Service,
                null, [Dynarec.DataType.I64, Dynarec.DataType.I32], memoryEffects, true),
            new((int)Sh4CompilationConstants.Helper.Write64,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, ulong, void>)&Write64Service,
                null, [Dynarec.DataType.I64, Dynarec.DataType.I64], memoryEffects, true),
            new((int)Sh4CompilationConstants.Helper.SyncSr,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&SyncSrService,
                null, [], effects, true),
            new((int)Sh4CompilationConstants.Helper.SyncFpscr,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&SyncFpscrService,
                null, [], effects, true),
            new((int)Sh4CompilationConstants.Helper.Prefetch,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&PrefetchService,
                null, [Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.Illegal,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&IllegalService,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.Debug1,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&Debug1Service,
                null, [Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.Debug3,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, void>)&Debug3Service,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.FloatProtected,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint>)&FloatProtectedService,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32], protectedFloatingEffects, true),
            new((int)Sh4CompilationConstants.Helper.FloatConvert,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint>)&FloatConvertService,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.FloatInnerProduct,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint>)&FloatInnerProductService,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32], innerProductEffects, true),
            new((int)Sh4CompilationConstants.Helper.FloatTransform,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, void>)&FloatTransformService,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], transformEffects, true),
            new((int)Sh4CompilationConstants.Helper.FloatFusedMultiplyAdd,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, uint>)&FloatFusedMultiplyAddService,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.RaiseException,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&RaiseExceptionService,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.UpdateInterrupts,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong>)&UpdateInterruptsService,
                Dynarec.DataType.I64, [], effects, true),
            new((int)Sh4CompilationConstants.Helper.Fallback,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint>)&FallbackService,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
            new((int)Sh4CompilationConstants.Helper.InvalidateCode,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&InvalidateCodeService,
                null, [], effects, true),
            new((int)Sh4CompilationConstants.Helper.CodeRead8,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&CodeRead8Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], codeReadEffects, true),
            new((int)Sh4CompilationConstants.Helper.CodeRead16,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&CodeRead16Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], codeReadEffects, true),
            new((int)Sh4CompilationConstants.Helper.CodeRead32,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&CodeRead32Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], codeReadEffects, true),
            new((int)Sh4CompilationConstants.Helper.CodeRead64,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, ulong>)&CodeRead64Service,
                Dynarec.DataType.I64, [Dynarec.DataType.I64], codeReadEffects, true),
            new((int)Sh4CompilationConstants.Helper.FloatCommit32,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, float, uint>)&FloatCommit32Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.F32], protectedFloatingEffects, true),
            new((int)Sh4CompilationConstants.Helper.FloatCommit64,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, double, uint>)&FloatCommit64Service,
                Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.F64], protectedFloatingEffects, true),
            new((int)Sh4CompilationConstants.Helper.SynchronizeTime,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong>)&SynchronizeTimeService,
                Dynarec.DataType.I64, [], effects, true),
            new((int)Sh4CompilationConstants.Helper.ReadFsca64,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, ulong>)&ReadFsca64Service,
                Dynarec.DataType.I64, [Dynarec.DataType.I64], codeReadEffects, true),
        ]);
    }

    private void PrepareService(Sh4CompilationConstants.Helper helper)
    {
#if RML_DYNAREC_COUNTERS
        _serviceCalls[(int)helper]++;
#endif
        // The block-ending interrupt helper already has its branch destination.
        if (helper == Sh4CompilationConstants.Helper.UpdateInterrupts ||
            helper == Sh4CompilationConstants.Helper.SynchronizeTime ||
            helper == Sh4CompilationConstants.Helper.InvalidateCode)
            return;
        ulong point = *(ulong*)(_context.NativeAddress + Sh4CompilationConstants.InstructionPointOffset);
        _context.ProgramCounter = unchecked((uint)point + sizeof(ushort));
    }

    private void CompleteDispatch(Dynarec.NativeContext* context)
    {
        RefreshControlKey();
        context->Location = new(Sh4CompilationConstants.DispatchAddress(_context.ProgramCounter, _context.Data.IssueState),
            *(ulong*)(_context.NativeAddress + Sh4CompilationConstants.KeyModeOffset),
            *(ulong*)(_context.NativeAddress + Sh4CompilationConstants.KeyVariantOffset),
            context->Location.MemoryView, context->Location.Continuation);
    }

    private void HandleServiceException(Dynarec.NativeContext* context, Exception error)
    {
        if (error is Sh4InstructionException instruction)
        {
            AdjustFaultForInstructionPoint(instruction);
            _serviceException ??= ExceptionDispatchInfo.Capture(error);
            context->Reason = Dynarec.ExitReason.Service;
        }
        else if (error is Sh4DebuggerStopException)
        {
            _serviceException ??= ExceptionDispatchInfo.Capture(error);
            context->Reason = Dynarec.ExitReason.Service;
        }
        else Dynarec.ReportFault(context, error);
    }

    private ulong ReadCodeBytes(ulong address, int bytes)
    {
        if (address > uint.MaxValue || address + (uint)bytes > (ulong)uint.MaxValue + 1)
            throw new InvalidOperationException(Sh4CompilationConstants.ParameterError);
        uint pageBytes = 1u << Sh4CompilationConstants.DependencyPageShift;
        ulong value = 0;
        for (int index = 0; index < bytes; index++)
        {
            uint current = checked((uint)(address + (uint)index));
            uint pageAddress = current & ~(pageBytes - 1);
            if (!_codePages.TryGetValue(pageAddress, out CodePage? page) || !page.Installed)
                throw new InvalidOperationException(Sh4CompilationConstants.StateError);
            int offset = (int)(current - pageAddress);
            byte next = page.Host != 0 ? ((byte*)page.Host)[offset] : page.Source.Span[offset];
            value |= (ulong)next << (index * 8);
        }
        return value;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint Read8Service(Dynarec.NativeContext* context, ulong first)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
            return owner.Read8(context, first);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            return 0;
        }
    }

    private uint Read8(Dynarec.NativeContext* context, ulong first)
    {
        PrepareService(Sh4CompilationConstants.Helper.Read8);
        try
        {
            uint value = _context.ReadMemory8(checked((uint)first));
            QueueRamRange(checked((uint)first), 1);
            return value;
                    }
        finally
        {
            RefreshControlKey();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint Read16Service(Dynarec.NativeContext* context, ulong first)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
            return owner.Read16(context, first);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            return 0;
        }
    }

    private uint Read16(Dynarec.NativeContext* context, ulong first)
    {
        PrepareService(Sh4CompilationConstants.Helper.Read16);
        try
        {
            uint value = _context.ReadMemory16(checked((uint)first));
            QueueRamRange(checked((uint)first), 2);
            return value;
                    }
        finally
        {
            RefreshControlKey();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint Read32Service(Dynarec.NativeContext* context, ulong first)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
            return owner.Read32(context, first);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            return 0;
        }
    }

    private uint Read32(Dynarec.NativeContext* context, ulong first)
    {
        PrepareService(Sh4CompilationConstants.Helper.Read32);
        try
        {
            uint value = _context.ReadMemory32(checked((uint)first));
            QueueRamRange(checked((uint)first), 4);
            return value;
                    }
        finally
        {
            RefreshControlKey();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static ulong Read64Service(Dynarec.NativeContext* context, ulong first)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
            return owner.Read64(context, first);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            return 0;
        }
    }

    private ulong Read64(Dynarec.NativeContext* context, ulong first)
    {
        PrepareService(Sh4CompilationConstants.Helper.Read64);
        try
        {
            ulong value = _context.ReadMemory64(checked((uint)first));
            QueueRamRange(checked((uint)first), 8);
            return value;
                    }
        finally
        {
            RefreshControlKey();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Write8Service(Dynarec.NativeContext* context, ulong first, uint second)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
            owner.Write8(context, first, second);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            
        }
    }

    private void Write8(Dynarec.NativeContext* context, ulong first, uint second)
    {
        PrepareService(Sh4CompilationConstants.Helper.Write8);
        try
        {
            _context.WriteMemory8(checked((uint)first), unchecked((byte)second));
            QueueRamRange(checked((uint)first), 1);
        }
        finally
        {
            QueueRamRange(checked((uint)first), 1);
            RefreshControlKey();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Write16Service(Dynarec.NativeContext* context, ulong first, uint second)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
            owner.Write16(context, first, second);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            
        }
    }

    private void Write16(Dynarec.NativeContext* context, ulong first, uint second)
    {
        PrepareService(Sh4CompilationConstants.Helper.Write16);
        try
        {
            _context.WriteMemory16(checked((uint)first), unchecked((ushort)second));
            QueueRamRange(checked((uint)first), 2);
        }
        finally
        {
            QueueRamRange(checked((uint)first), 2);
            RefreshControlKey();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Write32Service(Dynarec.NativeContext* context, ulong first, uint second)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
            owner.Write32(context, first, second);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            
        }
    }

    private void Write32(Dynarec.NativeContext* context, ulong first, uint second)
    {
        PrepareService(Sh4CompilationConstants.Helper.Write32);
        try
        {
            _context.WriteMemory32(checked((uint)first), second);
            QueueRamRange(checked((uint)first), 4);
        }
        finally
        {
            QueueRamRange(checked((uint)first), 4);
            RefreshControlKey();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Write64Service(Dynarec.NativeContext* context, ulong first, ulong second)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
            owner.Write64(context, first, second);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            
        }
    }

    private void Write64(Dynarec.NativeContext* context, ulong first, ulong second)
    {
        PrepareService(Sh4CompilationConstants.Helper.Write64);
        try
        {
            _context.WriteMemory64(checked((uint)first), second);
            QueueRamRange(checked((uint)first), 8);
        }
        finally
        {
            QueueRamRange(checked((uint)first), 8);
            RefreshControlKey();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void SyncSrService(Dynarec.NativeContext* context)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
            owner.SyncSr(context);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            
        }
    }

    private void SyncSr(Dynarec.NativeContext* context)
    {
        PrepareService(Sh4CompilationConstants.Helper.SyncSr);
        try
        {
            _context.UpdateStatusRegister();
        }
        finally
        {
            RefreshControlKey();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void SyncFpscrService(Dynarec.NativeContext* context)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
            owner.SyncFpscr(context);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            
        }
    }

    private void SyncFpscr(Dynarec.NativeContext* context)
    {
        PrepareService(Sh4CompilationConstants.Helper.SyncFpscr);
        try
        {
            _context.UpdateFpscr(updateHostMode: false);
            var current = new Dynarec.FloatingEnvironment(context->GuestMxcsr, context->GuestFpcr, context->GuestFpsr);
            var updated = ConfigureFloatingEnvironment(current);
            context->GuestMxcsr = updated.Mxcsr;
            context->GuestFpcr = updated.Fpcr;
            context->GuestFpsr = updated.Fpsr;
            // Managed vector operations run with the controls saved at native entry.
            if (updated.Mxcsr != current.Mxcsr || updated.Fpcr != current.Fpcr)
            {
                _roundingChanged = true;
                RequestStop();
            }
        }
        finally
        {
            RefreshControlKey();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void PrefetchService(Dynarec.NativeContext* context, uint first)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
            owner.Prefetch(context, first);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            
        }
    }

    private void Prefetch(Dynarec.NativeContext* context, uint first)
    {
        PrepareService(Sh4CompilationConstants.Helper.Prefetch);
        try
        {
            if (first >> 26 == Sh4CompilationConstants.StoreQueueRegion) _context.WriteStoreQueue(first);
        }
        finally
        {
            RefreshControlKey();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void IllegalService(Dynarec.NativeContext* context, uint first, uint second)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
            owner.Illegal(context, first, second);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            
        }
    }

    private void Illegal(Dynarec.NativeContext* context, uint first, uint second)
    {
        PrepareService(Sh4CompilationConstants.Helper.Illegal);
        try
        {
            _context.RaiseException(unchecked(first - (second == 1 ? 2u : 0u)),
                                second == 1 ? Sh4ExceptionEvent.SlotIllegalInstruction : Sh4ExceptionEvent.IllegalInstruction);
                            ChargeException();
        }
        finally
        {
            RefreshControlKey();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Debug1Service(Dynarec.NativeContext* context, uint first)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
            owner.Debug1(context, first);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            
        }
    }

    private void Debug1(Dynarec.NativeContext* context, uint first)
    {
        PrepareService(Sh4CompilationConstants.Helper.Debug1);
        try
        {
            Trace.WriteLine(string.Format(Sh4CompilationConstants.DebugOneFormat, first));
        }
        finally
        {
            RefreshControlKey();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Debug3Service(Dynarec.NativeContext* context, uint first, uint second, uint third)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
            owner.Debug3(context, first, second, third);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            
        }
    }

    private void Debug3(Dynarec.NativeContext* context, uint first, uint second, uint third)
    {
        PrepareService(Sh4CompilationConstants.Helper.Debug3);
        try
        {
            Trace.WriteLine(string.Format(Sh4CompilationConstants.DebugThreeFormat, first, second, third));
        }
        finally
        {
            RefreshControlKey();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint FloatProtectedService(Dynarec.NativeContext* context, uint first, uint second)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
            return owner.FloatProtected(context, first, second);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            return 0;
        }
    }

    private uint FloatProtected(Dynarec.NativeContext* context, uint first, uint second)
    {
        PrepareService(Sh4CompilationConstants.Helper.FloatProtected);
#if RML_DYNAREC_COUNTERS
        _protectedOpcodes[unchecked((ushort)first)]++;
#endif
        try
        {
            uint failed = unchecked((uint)Sh4OpcodeTable.ExecuteProtectedFallback(_driver, _context, first, second));
            if (failed != 0) ChargeException();
            return failed;
        }
        finally
        {
            RefreshControlKey();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint FloatConvertService(Dynarec.NativeContext* context, uint first, uint second)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
            return owner.FloatConvert(context, first, second);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            return 0;
        }
    }

    private uint FloatConvert(Dynarec.NativeContext* context, uint first, uint second)
    {
        PrepareService(Sh4CompilationConstants.Helper.FloatConvert);
        try
        {
            return ConvertFloating(first, second);
        }
        finally
        {
            RefreshControlKey();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint FloatInnerProductService(Dynarec.NativeContext* context, uint first, uint second)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
#if RML_DYNAREC_COUNTERS
            owner._serviceCalls[(int)Sh4CompilationConstants.Helper.FloatInnerProduct]++;
#endif
            return owner.InnerProduct(first, second);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void FloatTransformService(Dynarec.NativeContext* context, uint first, uint second, uint third)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
#if RML_DYNAREC_COUNTERS
            owner._serviceCalls[(int)Sh4CompilationConstants.Helper.FloatTransform]++;
#endif
            owner.Transform(first, second, third);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static ulong ReadFsca64Service(Dynarec.NativeContext* context, ulong address)
    {
        try
        {
#if RML_DYNAREC_COUNTERS
            Owner(context)._serviceCalls[(int)Sh4CompilationConstants.Helper.ReadFsca64]++;
#endif
            if ((address & (sizeof(ulong) - 1)) != 0 ||
                address > (ulong)(Sh4CompilationConstants.FscaTableBytes - sizeof(ulong)))
            {
                throw new InvalidOperationException(Sh4CompilationConstants.ParameterError);
            }

            return SineCosine((uint)(address / sizeof(ulong)));
        }
        catch (Exception error)
        {
            Dynarec.ReportFault(context, error);
            return 0;
        }
    }



    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint FloatFusedMultiplyAddService(Dynarec.NativeContext* context, uint first, uint second, uint third)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
            return owner.FloatFusedMultiplyAdd(context, first, second, third);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            return 0;
        }
    }

    private uint FloatFusedMultiplyAdd(Dynarec.NativeContext* context, uint first, uint second, uint third)
    {
        PrepareService(Sh4CompilationConstants.Helper.FloatFusedMultiplyAdd);
        try
        {
            return FusedMultiplyAdd(first, second, third);
        }
        finally
        {
            RefreshControlKey();
        }
    }



    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void RaiseExceptionService(Dynarec.NativeContext* context, uint first, uint second)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
            owner.RaiseException(context, first, second);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            
        }
    }

    private void RaiseException(Dynarec.NativeContext* context, uint first, uint second)
    {
        PrepareService(Sh4CompilationConstants.Helper.RaiseException);
        try
        {
            _context.RaiseException(first, (Sh4ExceptionEvent)second);
                            ChargeException();
        }
        finally
        {
            RefreshControlKey();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static ulong UpdateInterruptsService(Dynarec.NativeContext* context)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
            return owner.UpdateInterrupts(context);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            return 0;
        }
    }

    private ulong UpdateInterrupts(Dynarec.NativeContext* context)
    {
        PrepareService(Sh4CompilationConstants.Helper.UpdateInterrupts);
        try
        {
            _context.Interrupts.Update();
#if RML_DYNAREC_COUNTERS
            _context.Interrupts.ObserveHandlerEntry();
#endif
            return Sh4CompilationConstants.DispatchAddress(_context.ProgramCounter, _context.Data.IssueState);
        }
        finally
        {
            CompleteDispatch(context);
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static ulong SynchronizeTimeService(Dynarec.NativeContext* context)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
#if RML_DYNAREC_COUNTERS
            owner._serviceCalls[(int)Sh4CompilationConstants.Helper.SynchronizeTime]++;
#endif
            try
            {
                // The native path has already credited the first elapsed quantum.
                owner._driver.UpdateSystemInterrupts();
                while (owner._context.CpuRunning && owner._context.CycleCounter <= 0)
                {
                    owner._context.CycleCounter += Sh4Scheduler.TimeSlice;
                    owner._driver.UpdateSystemInterrupts();
                }
                return Sh4CompilationConstants.DispatchAddress(owner._context.ProgramCounter, owner._context.Data.IssueState);
            }
            finally
            {
                owner.CompleteDispatch(context);
            }
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint FallbackService(Dynarec.NativeContext* context, uint first, uint second)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
            return owner.Fallback(context, first, second);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            return 0;
        }
    }

    private uint Fallback(Dynarec.NativeContext* context, uint first, uint second)
    {
        PrepareService(Sh4CompilationConstants.Helper.Fallback);
#if RML_DYNAREC_COUNTERS
        _fallbackOpcodes[unchecked((ushort)first)]++;
#endif
        try
        {
            uint failed = unchecked((uint)Sh4OpcodeTable.ExecuteProtectedFallback(_driver, _context, first, second));
            if (failed != 0) ChargeException();
            return failed;
        }
        finally
        {
            RefreshControlKey();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void InvalidateCodeService(Dynarec.NativeContext* context)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
            owner.InvalidateCode(context);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            
        }
    }

    private void InvalidateCode(Dynarec.NativeContext* context)
    {
        PrepareService(Sh4CompilationConstants.Helper.InvalidateCode);
        try
        {
            uint physical = _driver.Mmu.Enabled ? _driver.PortablePhysicalPC : Sh4CompilationConstants.GuestPc(context->Location.Pc);
            uint canonical = _driver.CanonicalCodeAddress(physical);
            _runtime!.Invalidate(Sh4CompilationConstants.CodeSpace, canonical, 1);
        }
        finally
        {
            RefreshControlKey();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint CodeRead8Service(Dynarec.NativeContext* context, ulong first)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
#if RML_DYNAREC_COUNTERS
            owner._serviceCalls[(int)Sh4CompilationConstants.Helper.CodeRead8]++;
#endif
            return (uint)owner.ReadCodeBytes(first, 1);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            return 0;
        }
    }


    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint CodeRead16Service(Dynarec.NativeContext* context, ulong first)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
#if RML_DYNAREC_COUNTERS
            owner._serviceCalls[(int)Sh4CompilationConstants.Helper.CodeRead16]++;
#endif
            return (uint)owner.ReadCodeBytes(first, 2);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            return 0;
        }
    }


    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint CodeRead32Service(Dynarec.NativeContext* context, ulong first)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
#if RML_DYNAREC_COUNTERS
            owner._serviceCalls[(int)Sh4CompilationConstants.Helper.CodeRead32]++;
#endif
            return (uint)owner.ReadCodeBytes(first, 4);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            return 0;
        }
    }


    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static ulong CodeRead64Service(Dynarec.NativeContext* context, ulong first)
    {
        Sh4PortableFrontend? owner = null;
        try
        {
            owner = Owner(context);
#if RML_DYNAREC_COUNTERS
            owner._serviceCalls[(int)Sh4CompilationConstants.Helper.CodeRead64]++;
#endif
            return owner.ReadCodeBytes(first, 8);
        }
        catch (Exception error)
        {
            if (owner is not null) owner.HandleServiceException(context, error);
            else Dynarec.ReportFault(context, error);
            return 0;
        }
    }

}

