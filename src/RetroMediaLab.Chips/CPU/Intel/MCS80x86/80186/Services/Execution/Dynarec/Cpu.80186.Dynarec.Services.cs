using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Cpu80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using Cpu80186CompilationConstants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;
public sealed partial class Cpu80186
{
    private sealed unsafe partial class PortableFrontend
    {
        private static PortableFrontend Owner(Dynarec.NativeContext* context)
            => context != null && context->ServiceOwner != 0 &&
                GCHandle.FromIntPtr(context->ServiceOwner).Target is PortableFrontend owner
                ? owner : throw new InvalidOperationException(Cpu80186CompilationConstants.StateError);
        private static Dynarec.ServiceSet CreateServices()
        {
            var effects = new Dynarec.ServiceEffects(Dynarec.FieldSet.Every, Dynarec.FieldSet.Every,
                Dynarec.MemoryEffects.Read | Dynarec.MemoryEffects.Write | Dynarec.MemoryEffects.Observable,
                Dynarec.TimingEffects.None, false, false);
            return new([
                new(Cpu80186CompilationConstants.BeforeHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint>)&BeforeService,
                    Dynarec.DataType.I32, [], effects, true),
                new(Cpu80186CompilationConstants.FetchHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint>)&FetchService,
                    Dynarec.DataType.I32, [], effects, true),
                new(Cpu80186CompilationConstants.ReadByteHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&ReadByteService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32], effects, true),
                new(Cpu80186CompilationConstants.ReadWordHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&ReadWordService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32], effects, true),
                new(Cpu80186CompilationConstants.WriteByteHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&WriteByteService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
                new(Cpu80186CompilationConstants.WriteWordHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&WriteWordService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
                new(Cpu80186CompilationConstants.InputByteHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&InputByteService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32], effects, true),
                new(Cpu80186CompilationConstants.InputWordHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&InputWordService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32], effects, true),
                new(Cpu80186CompilationConstants.OutputByteHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&OutputByteService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
                new(Cpu80186CompilationConstants.OutputWordHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&OutputWordService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
                new(Cpu80186CompilationConstants.OutputAccumulatorHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&OutputAccumulatorService,
                    null, [Dynarec.DataType.I32], effects, true),
                new(Cpu80186CompilationConstants.FlushHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&FlushService,
                    null, [], effects, true),
                new(Cpu80186CompilationConstants.InterruptHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, uint, void>)&InterruptService,
                    null, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
                new(Cpu80186CompilationConstants.PrefixHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&PrefixService,
                    null, [Dynarec.DataType.I32], effects, true),
                new(Cpu80186CompilationConstants.FinishHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&FinishService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32], effects, true),
                new(Cpu80186CompilationConstants.FinishPrefixesHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&FinishPrefixesService,
                    null, [], effects, true),
                new(Cpu80186CompilationConstants.SynchronizeHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&SynchronizeService,
                    null, [], effects, true),
                new(Cpu80186CompilationConstants.StartExecutionHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&StartExecutionService,
                    null, [Dynarec.DataType.I32], effects, true)
            ]);
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint BeforeService(Dynarec.NativeContext* context)
        {
            try { return Owner(context).Before(context); }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        private uint Before(Dynarec.NativeContext* context)
        {
            _cpu.ImportPortable80186();
            try
            {
                return _cpu.BeginPortable80186();
            }
            finally { context->Location = _cpu.ExportPortable80186(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint FetchService(Dynarec.NativeContext* context)
        {
            try { return Owner(context).Fetch(context); }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        private uint Fetch(Dynarec.NativeContext* context)
        {
            _cpu.ImportPortable80186();
            try
            {
                return _cpu.Fetch();
            }
            finally { context->Location = _cpu.ExportPortable80186(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadByteService(Dynarec.NativeContext* context, uint address)
        {
            try { return Owner(context).ReadByte(context, address); }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        private uint ReadByte(Dynarec.NativeContext* context, uint address)
        {
            _cpu.ImportPortable80186();
            try
            {
                return _cpu.ReadMemoryByte((int)(address & Cpu80186Constants.AddressMask));
            }
            finally { context->Location = _cpu.ExportPortable80186(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadWordService(Dynarec.NativeContext* context, uint address)
        {
            try { return Owner(context).ReadWord(context, address); }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        private uint ReadWord(Dynarec.NativeContext* context, uint address)
        {
            _cpu.ImportPortable80186();
            try
            {
                return _cpu.ReadMemoryWord((int)(address & Cpu80186Constants.AddressMask));
            }
            finally { context->Location = _cpu.ExportPortable80186(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteByteService(Dynarec.NativeContext* context, uint address, uint value)
        {
            try { Owner(context).WriteByte(context, address, value); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        private void WriteByte(Dynarec.NativeContext* context, uint address, uint value)
        {
            _cpu.ImportPortable80186();
            try
            {
                _cpu.WriteMemoryByte((int)(address & Cpu80186Constants.AddressMask), unchecked((byte)value));
            }
            finally { context->Location = _cpu.ExportPortable80186(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteWordService(Dynarec.NativeContext* context, uint address, uint value)
        {
            try { Owner(context).WriteWord(context, address, value); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        private void WriteWord(Dynarec.NativeContext* context, uint address, uint value)
        {
            _cpu.ImportPortable80186();
            try
            {
                _cpu.WriteMemoryWord((int)(address & Cpu80186Constants.AddressMask), unchecked((ushort)value));
            }
            finally { context->Location = _cpu.ExportPortable80186(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint InputByteService(Dynarec.NativeContext* context, uint port)
        {
            try { return Owner(context).InputByte(context, port); }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        private uint InputByte(Dynarec.NativeContext* context, uint port)
        {
            _cpu.ImportPortable80186();
            try
            {
                return _cpu.ReadIoByte(unchecked((ushort)port));
            }
            finally { context->Location = _cpu.ExportPortable80186(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint InputWordService(Dynarec.NativeContext* context, uint port)
        {
            try { return Owner(context).InputWord(context, port); }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        private uint InputWord(Dynarec.NativeContext* context, uint port)
        {
            _cpu.ImportPortable80186();
            try
            {
                return _cpu.ReadIoWord(unchecked((ushort)port));
            }
            finally { context->Location = _cpu.ExportPortable80186(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void OutputByteService(Dynarec.NativeContext* context, uint port, uint value)
        {
            try { Owner(context).OutputByte(context, port, value); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        private void OutputByte(Dynarec.NativeContext* context, uint port, uint value)
        {
            _cpu.ImportPortable80186();
            try
            {
                _cpu.WriteIoByte(unchecked((ushort)port), unchecked((byte)value));
            }
            finally { context->Location = _cpu.ExportPortable80186(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void OutputWordService(Dynarec.NativeContext* context, uint port, uint value)
        {
            try { Owner(context).OutputWord(context, port, value); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        private void OutputWord(Dynarec.NativeContext* context, uint port, uint value)
        {
            _cpu.ImportPortable80186();
            try
            {
                _cpu.WriteIoWord(unchecked((ushort)port), unchecked((ushort)value));
            }
            finally { context->Location = _cpu.ExportPortable80186(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void OutputAccumulatorService(Dynarec.NativeContext* context, uint port)
        {
            try { Owner(context).OutputAccumulator(context, port); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        private void OutputAccumulator(Dynarec.NativeContext* context, uint port)
        {
            _cpu.ImportPortable80186();
            try
            {
                _cpu.WriteIoAccumulatorByte(unchecked((ushort)port));
            }
            finally { context->Location = _cpu.ExportPortable80186(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void FlushService(Dynarec.NativeContext* context)
        {
            try { Owner(context).Flush(context); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        private void Flush(Dynarec.NativeContext* context)
        {
            uint[] words = _cpu.Portable80186Words;
            _cpu.IP = unchecked((ushort)words[(int)Cpu80186CompilationConstants.Word.Ip]);
            _cpu._segments[Cpu80186Constants.Cs] = unchecked((ushort)words[(int)Cpu80186CompilationConstants.Word.Cs]);
            try { _cpu.FlushPrefetch(); }
            finally { context->Location = _cpu.PublishPortable80186Location(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void InterruptService(Dynarec.NativeContext* context, uint vector, uint fault, uint enabled, uint cycles)
        {
            try { Owner(context).Interrupt(context, vector, fault, enabled, cycles); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        private void Interrupt(Dynarec.NativeContext* context, uint vector, uint fault, uint enabled, uint cycles)
        {
            _cpu.ImportPortable80186();
            try
            {
                if (enabled != 0)
                {
                    uint[] words = _cpu.Portable80186Words;
                    if (words[(int)Cpu80186CompilationConstants.Word.ExceptionEntered] == 0)
                    {
                        _cpu.Interrupt(unchecked((byte)vector), fault != 0);
                        words[(int)Cpu80186CompilationConstants.Word.ExceptionEntered] = 1;
                    }
                    words[(int)Cpu80186CompilationConstants.Word.InstructionCycles] = cycles;
                    words[(int)Cpu80186CompilationConstants.Word.Continuation] = (uint)Cpu80186CompilationConstants.Stage.Exception;
                }
            }
            finally { context->Location = _cpu.ExportPortable80186(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void PrefixService(Dynarec.NativeContext* context, uint cycles)
        {
            try { Owner(context).Prefix(context, cycles); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        private void Prefix(Dynarec.NativeContext* context, uint cycles)
        {
            _cpu.ImportPortable80186();
            try
            {
                _cpu.PrefetchDuringPrefix(checked((int)cycles));
            }
            finally { context->Location = _cpu.ExportPortable80186(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint FinishService(Dynarec.NativeContext* context, uint cycles)
        {
            try { return Owner(context).Finish(context, cycles); }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        private uint Finish(Dynarec.NativeContext* context, uint cycles)
        {
            _cpu.ImportPortable80186();
            try
            {
                _cpu.FinishPortable80186(checked((int)cycles));
                if (_cpu.Cycles + _cpu._prefetchStalls >= _targetCycles)
                    return Cpu80186CompilationConstants.BoundaryConsumed;

                // Un front de RESET ou HOLD peut venir des horloges de cette instruction.
                _cpu.CompleteStep(_stepStart);
                if (_cpu._resetInput || _cpu._resetReleaseHalfClocks != 0 || _cpu.Cycles >= _targetCycles)
                {
                    _clocksPending = false;
                    return Cpu80186CompilationConstants.BoundaryConsumed;
                }
                _stepStart = _cpu.Cycles;
                return _cpu.BeginPortable80186();
            }
            finally { context->Location = _cpu.ExportPortable80186(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void FinishPrefixesService(Dynarec.NativeContext* context)
        {
            try { Owner(context).FinishPrefixes(context); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        private void FinishPrefixes(Dynarec.NativeContext* context)
        {
            try { _cpu.FinishPortable80186Prefixes(); }
            finally
            {
                _cpu.Portable80186Words[(int)Cpu80186CompilationConstants.Word.PrefixPending] = _cpu._prefixPending ? 1u : 0u;
                context->Location = _cpu.PublishPortable80186Location();
            }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void SynchronizeService(Dynarec.NativeContext* context)
        {
            try { Owner(context).Synchronize(context); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        private void Synchronize(Dynarec.NativeContext* context)
        {
            _cpu.ImportPortable80186();
            try
            {
                
            }
            finally { context->Location = _cpu.ExportPortable80186(); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void StartExecutionService(Dynarec.NativeContext* context, uint stringInstruction)
        {
            try { Owner(context).StartExecution(context, stringInstruction); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        private void StartExecution(Dynarec.NativeContext* context, uint stringInstruction)
        {
            _cpu.ImportPortable80186();
            try
            {
                _cpu.PreparePortable80186Execution(stringInstruction != 0);
            }
            finally { context->Location = _cpu.ExportPortable80186(); }
        }
    }
}
