using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;
using Cpu6502Constants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502Constants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Mode = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502AddressMode;
using Phase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;
namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;
public partial class Cpu6502
{
    private sealed unsafe partial class PortableFrontend
    {
private uint PreparePhase()
        {
            Phase before = _cpu.cmos ? _cpu._cmosPhase : _cpu._nmosPhase;
            bool resetWasHeld = _cpu.cmos ? _cpu._cmosResetHeld : _cpu._nmosResetHeld;
            if (_cpu._samplesReset && _cpu.ResetInputActive)
            {
                if (_cpu._portableSinglePhase)
                {
                    if (_cpu.cmos) _cpu.HoldCmosReset();
                    else _cpu.HoldNmosReset();
                    _cpu._clockPhaseAdvanced = false;
                    _cpu.Tick();
                }
                else
                {
                    // Le reset doit également publier les fronts de l'oscillateur.
                    // Le chemin canonique ne décode aucune instruction quand RESET
                    // était actif à la préparation de ce cycle.
                    bool interpreting = _cpu._portableInterpreting;
                    _cpu._portableInterpreting = true;
                    try { _cpu.Clock(); }
                    finally { _cpu._portableInterpreting = interpreting; }
                }
                return Cpu6502CompilationConstants.PhaseConsumed;
            }
            if (_cpu.cmos)
            {
                if (_cpu._cmosResetHeld) _cpu.BeginCmosReset();
                if (_cpu._cmosPhase == Phase.Opcode)
                {
                    _cpu._cmosFlagsBefore = _cpu._p;
                    if (_cpu._nmiAccepted) _cpu.BeginCmosInterrupt(Cpu6502Constants.NmiVector);
                    else if (_cpu._irqPending) _cpu.BeginCmosInterrupt(Cpu6502Constants.IrqVector);
                    else _cpu._instructionAddress = _cpu._pc;
                }
            }
            else
            {
                if (_cpu._nmosResetHeld) _cpu.BeginNmosReset();
                if (_cpu._nmosPhase == Phase.Opcode)
                {
                    _cpu._nmosFlagsBefore = _cpu._p;
                    if (_cpu._nmiAccepted) _cpu.BeginNmosInterrupt(Cpu6502Constants.NmiVector);
                    else if (_cpu._irqPending) _cpu.BeginNmosInterrupt(Cpu6502Constants.IrqVector);
                    else _cpu._instructionAddress = _cpu._pc;
                }
            }
            Phase after = _cpu.cmos ? _cpu._cmosPhase : _cpu._nmosPhase;
            if (before != after || resetWasHeld)
            {
                return before == after ? Cpu6502CompilationConstants.PhaseReady : Cpu6502CompilationConstants.PhaseChanged;
            }
            if (before == Phase.Opcode)
            {
                _cpu.PortableWords[(int)Cpu6502CompilationConstants.Word.FlagsBefore] = _cpu.cmos ? _cpu._cmosFlagsBefore : _cpu._nmosFlagsBefore;
                _cpu.PortableWords[(int)Cpu6502CompilationConstants.Word.InstructionAddress] = _cpu._instructionAddress;
            }
            return Cpu6502CompilationConstants.PhaseReady;
        }

private void CompleteInstruction(Phase next)
        {
            if (_cpu.cmos)
            {
                if (next != Phase.Opcode)
                    throw new InvalidOperationException(Cpu6502CompilationConstants.StateError);
                _cpu.CompleteCmosInstruction();
            }
            else _cpu.CompleteNmosInstruction(next);
#if RML_DYNAREC_DIAGNOSTICS
            if (_diagnosticInstructionInProgress) _diagnosticNativeInstructions++;
            _diagnosticInstructionInProgress = false;
#endif
        }

private void SampleBranch(bool enabled, bool accumulate)
        {
            if (!enabled) return;
            bool irq = _cpu._irqPrevious && (_cpu._p & InterruptDisable) == 0;
            if (accumulate)
            {
                _cpu._branchIrqSample |= irq;
                _cpu._branchNmiSample |= _cpu._nmiPrevious;
            }
            else
            {
                _cpu._branchIrqSample = irq;
                _cpu._branchNmiSample = _cpu._nmiPrevious;
            }
        }

private ulong EndCycle(bool prepareEveryPhase)
        {
            _cpu.FinishPortableClock();
            bool canYield = !_cpu._portableAtomicInstructions
                || _cpu.AtInstructionBoundary
                || !_cpu._clockPhaseAdvanced
                || (!_cpu.cmos && _cpu._nmosPhase == Phase.Jammed);
            return (!_cpu._portableSinglePhase && canYield && _canContinue?.Invoke() != true)
                || (!prepareEveryPhase && _cpu._samplesReset) ? 1UL : 0UL;
        }

private bool AcceptHeldOpcode()
        {
            bool held = _cpu.cmos ? _cpu._cmosOpcodeHeld : _cpu._nmosOpcodeHeld;
            if (held && (_cpu._nmiPrevious
                || _cpu._irqPrevious && (_cpu._p & InterruptDisable) == 0))
            {
                ushort vector = _cpu._nmiPrevious ? Cpu6502Constants.NmiVector : Cpu6502Constants.IrqVector;
                if (_cpu.cmos) _cpu.BeginCmosInterrupt(vector, opcodeRead: true);
                else _cpu.BeginNmosInterrupt(vector, opcodeRead: true);
                _cpu.FinishPortableClock();
                return true;
            }
            if (_cpu.cmos)
                _cpu._cmosOpcodeHeld = _cpu._cmosHardwareInterrupt = false;
            else
            {
                _cpu._nmosOpcodeHeld = _cpu._nmosHardwareInterrupt = false;
                _cpu._branchIrqSample = _cpu._branchNmiSample = null;
            }
            return false;
        }
        private static PortableFrontend Owner(Dynarec.NativeContext* context)
            => context != null && context->ServiceOwner != 0 &&
                GCHandle.FromIntPtr(context->ServiceOwner).Target is PortableFrontend owner
                ? owner : throw new InvalidOperationException(Cpu6502CompilationConstants.StateError);
        private static Dynarec.ServiceSet CreateServices()
        {
            var effects = new Dynarec.ServiceEffects(Dynarec.FieldSet.Every, Dynarec.FieldSet.Every,
                Dynarec.MemoryEffects.Read | Dynarec.MemoryEffects.Write | Dynarec.MemoryEffects.Observable,
                Dynarec.TimingEffects.None, false, false);
            var unmodified = new Dynarec.ServiceEffects(Dynarec.FieldSet.Empty, Dynarec.FieldSet.Empty,
                Dynarec.MemoryEffects.Observable, Dynarec.TimingEffects.None, false, false);
            Dynarec.ServiceEffects ControlEffects(bool mayExit, params Cpu6502CompilationConstants.Word[] written)
            {
                var fields = new int[written.Length + 4];
                fields[0] = (int)Cpu6502CompilationConstants.Word.ModeLow;
                fields[1] = (int)Cpu6502CompilationConstants.Word.ModeHigh;
                fields[2] = (int)Cpu6502CompilationConstants.Word.VariantLow;
                fields[3] = (int)Cpu6502CompilationConstants.Word.VariantHigh;
                for (int index = 0; index < written.Length; index++) fields[index + 4] = (int)written[index];
                return new(Dynarec.FieldSet.Every, new Dynarec.FieldSet(false, fields),
                    Dynarec.MemoryEffects.Observable, Dynarec.TimingEffects.None, mayExit, false);
            }
            var locationEffects = ControlEffects(true);
            var vectorEffects = ControlEffects(false, Cpu6502CompilationConstants.Word.Vector);
            var resetEffects = ControlEffects(false, Cpu6502CompilationConstants.Word.Phase);
            var decodeEffects = ControlEffects(false,
                Cpu6502CompilationConstants.Word.Operation, Cpu6502CompilationConstants.Word.AddressMode,
                Cpu6502CompilationConstants.Word.RepeatedCycles, Cpu6502CompilationConstants.Word.NopRemaining,
                Cpu6502CompilationConstants.Word.Phase);
            return new([
                new(Cpu6502CompilationConstants.BeforePhaseHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint>)&BeforePhaseService,
                    Dynarec.DataType.I32, [], effects, true),
                new(Cpu6502CompilationConstants.ReadHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint>)&ReadService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
                new(Cpu6502CompilationConstants.WriteHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint>)&WriteService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
                new(Cpu6502CompilationConstants.FinishPhaseHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, uint, uint, uint>)&FinishPhaseService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
                new(Cpu6502CompilationConstants.ResolveVectorHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&ResolveVectorService,
                    null, [], vectorEffects, true),
                new(Cpu6502CompilationConstants.ReadOpcodeHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint>)&ReadOpcodeService,
                    Dynarec.DataType.I32, [], effects, true),
                new(Cpu6502CompilationConstants.FinishOpcodeAndEndCycleHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&FinishOpcodeAndEndCycleService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32], effects, true),
                new(Cpu6502CompilationConstants.ResetCompleteHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&ResetCompleteService,
                    null, [], resetEffects, true),
                new(Cpu6502CompilationConstants.MemoryLockHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&MemoryLockService,
                    null, [Dynarec.DataType.I32], effects, true),
                new(Cpu6502CompilationConstants.EndCycleHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&EndCycleService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32], effects, true),
                new(Cpu6502CompilationConstants.InvalidateCodeHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&InvalidateCodeService,
                    null, [], locationEffects, true),
                new(Cpu6502CompilationConstants.DecodeActualOpcodeHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&DecodeActualOpcodeService,
                    null, [Dynarec.DataType.I32], decodeEffects, true),
                new(Cpu6502CompilationConstants.CommitReadCyclesHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint>)&CommitReadCyclesService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32], unmodified, true),
                new(Cpu6502CompilationConstants.ReadMetadataHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadMetadataService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], unmodified, true),
                new(Cpu6502CompilationConstants.ReadDirectHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadDirectService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], locationEffects, true),
                new(Cpu6502CompilationConstants.CommitStoreHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, uint>)&CommitStoreService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
                new(Cpu6502CompilationConstants.CommitModifyHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, uint, uint, uint, uint>)&CommitModifyService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32,
                        Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true),
                new(Cpu6502CompilationConstants.CommitStackHelper,
                    (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, uint, uint, uint, uint>)&CommitStackService,
                    Dynarec.DataType.I32, [Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32, Dynarec.DataType.I32], effects, true)
            ]);
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint BeforePhaseService(Dynarec.NativeContext* context)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                owner._cpu.ImportPortable6502();
                try
                {
                    return owner.PreparePhase();
                }
                finally { context->Location = owner._cpu.ExportPortable6502(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadService(Dynarec.NativeContext* context, uint address, uint sync)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                owner._cpu.ImportPortable6502();
                try
                {
                    return owner.ReadBusCycle(checked((ushort)address), sync != 0, false);
                }
                finally { context->Location = owner._cpu.ExportPortable6502(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint WriteService(Dynarec.NativeContext* context, uint address, uint value)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                owner._cpu.ImportPortable6502();
                try
                {
                    return owner.WriteBusCycle(checked((ushort)address), checked((byte)value));
                }
                finally { context->Location = owner._cpu.ExportPortable6502(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint FinishPhaseService(Dynarec.NativeContext* context, uint next, uint complete, uint sample, uint accumulate, uint prepare)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                owner._cpu.ImportPortable6502();
                try
                {
                    owner.SampleBranch(sample != 0, accumulate != 0);
                    if (complete != 0) owner.CompleteInstruction((Phase)next);
                    return checked((uint)owner.EndCycle(prepare != 0));
                }
                finally { context->Location = owner._cpu.ExportPortable6502(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void ResolveVectorService(Dynarec.NativeContext* context)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                uint[] words = owner._cpu.PortableWords;
                ushort vector = unchecked((ushort)words[(int)Cpu6502CompilationConstants.Word.Vector]);
                bool hardware = words[(int)Cpu6502CompilationConstants.Word.HardwareInterrupt] != 0;
                if (owner._cpu.cmos)
                {
                    owner._cpu._cmosVector = vector;
                    owner._cpu._cmosHardwareInterrupt = hardware;
                }
                else
                {
                    owner._cpu._nmosVector = vector;
                    owner._cpu._nmosHardwareInterrupt = hardware;
                }
                try { owner.ResolveVector(); }
                finally
                {
                    words[(int)Cpu6502CompilationConstants.Word.Vector] = owner._cpu.cmos
                        ? owner._cpu._cmosVector : owner._cpu._nmosVector;
                    context->Location = owner._cpu.PublishPortable6502Location();
                }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadOpcodeService(Dynarec.NativeContext* context)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                owner._cpu.ImportPortable6502();
                try
                {
                    return owner.ReadOpcodeCycle();
                }
                finally { context->Location = owner._cpu.ExportPortable6502(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint FinishOpcodeAndEndCycleService(Dynarec.NativeContext* context, uint prepare)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                owner._cpu.ImportPortable6502();
                try
                {
                    return owner.FinishOpcodeCycle(prepare != 0);
                }
                finally { context->Location = owner._cpu.ExportPortable6502(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void ResetCompleteService(Dynarec.NativeContext* context)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                owner._cpu._irqPending = false;
                owner._cpu._nmiAccepted = owner._cpu._nmiPrevious;
                owner._cpu.PortableWords[(int)Cpu6502CompilationConstants.Word.Phase] = (uint)Phase.Opcode;
                context->Location = owner._cpu.PublishPortable6502Location();
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void MemoryLockService(Dynarec.NativeContext* context, uint active)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                owner._cpu.ImportPortable6502();
                try
                {
                    owner._cpu.SetMemoryLock(active != 0);
                }
                finally { context->Location = owner._cpu.ExportPortable6502(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint EndCycleService(Dynarec.NativeContext* context, uint prepare)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                owner._cpu.ImportPortable6502();
                try
                {
                    return checked((uint)owner.EndCycle(prepare != 0));
                }
                finally { context->Location = owner._cpu.ExportPortable6502(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void InvalidateCodeService(Dynarec.NativeContext* context)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                try
                {
                    owner.InvalidateCurrentCode();
                }
                finally { context->Location = owner._cpu.PublishPortable6502Location(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void DecodeActualOpcodeService(Dynarec.NativeContext* context, uint opcode)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                try
                {
                    owner.DecodeActualOpcode(opcode);
                }
                finally { context->Location = owner._cpu.PublishPortable6502Location(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint CommitReadCyclesService(Dynarec.NativeContext* context, uint cycles, uint flags)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                // The native exit already publishes the destination. A read that can
                // continue has no reason to reconstruct the dispatch key in managed code.
                bool continuing = false;
                try
                {
                    uint status = owner.CommitReadCycles(cycles, flags);
                    continuing = status == 0;
                    return status;
                }
                finally
                {
                    if (!continuing) context->Location = owner.StateLocation();
                }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadMetadataService(Dynarec.NativeContext* context, ulong address)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                
                try
                {
                    if ((address & 3) != 0 || address >= (ulong)owner._metadata.Length * sizeof(uint))
                        throw new InvalidOperationException(Cpu6502CompilationConstants.MemoryError);
                    return owner._metadata[checked((int)(address / sizeof(uint)))];
                }
                finally { context->Location = owner.StateLocation(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadDirectService(Dynarec.NativeContext* context, ulong address)
        {
            try
            {
                PortableFrontend owner = Owner(context);
                try
                {
                    owner._directReadUnavailable = true;
                    owner._preciseReadAddresses.Add(unchecked((ushort)owner._cpu.PortableWords[(int)Cpu6502CompilationConstants.Word.Pc]));
                    owner._runtime!.Invalidate(Cpu6502CompilationConstants.CodeSpace, unchecked((ushort)owner._cpu.PortableWords[(int)Cpu6502CompilationConstants.Word.Pc]), 1);
                    context->Reason = Dynarec.ExitReason.Service;
                    return 0;
                }
                finally { context->Location = owner._cpu.PublishPortable6502Location(); }
            }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        private uint ReadOpcodeCycle()
        {
            uint preparation = PreparePhase();
            if (preparation != Cpu6502CompilationConstants.PhaseReady)
            {
#if RML_DYNAREC_DIAGNOSTICS
                _diagnosticInstructionInProgress = false;
#endif
                return preparation == Cpu6502CompilationConstants.PhaseConsumed
                    ? Cpu6502CompilationConstants.OpcodePhaseConsumed : Cpu6502CompilationConstants.OpcodePhaseChanged;
            }
            return ReadBusCycle(_cpu._pc, true, true);
        }
        private uint ReadBusCycle(ushort address, bool sync, bool acceptOpcode)
        {
            _cpu.BeginPortableClock(address, false, 0, sync);
            byte value = 0;
            bool success = false;
            if (_cpu.PreparePortableTransfer())
                success = _cpu.cmos ? _cpu.ReadCmosCycle(address, out value, sync)
                    : _cpu.ReadNmosCycle(address, out value, sync);
            _cpu._clockPhaseAdvanced = success;
            if (!success) _cpu.FinishPortableClock();
            bool diverted = success && acceptOpcode && AcceptHeldOpcode();
#if RML_DYNAREC_DIAGNOSTICS
            if (success && acceptOpcode && !diverted) _diagnosticInstructionInProgress = true;
#endif
            return value | (success ? Cpu6502CompilationConstants.ReadSuccess : 0u)
                | (diverted ? Cpu6502CompilationConstants.OpcodeDiverted : 0u);
        }
        private uint WriteBusCycle(ushort address, byte value)
        {
            _cpu.BeginPortableClock(address, true, value, false);
            bool success = false;
            if (_cpu.PreparePortableTransfer())
                success = _cpu.cmos ? _cpu.WriteCmosCycle(address, value) : _cpu.WriteNmosCycle(address, value);
            _cpu._clockPhaseAdvanced = success;
            if (!success) _cpu.FinishPortableClock();
            return success ? Cpu6502CompilationConstants.ReadSuccess : 0u;
        }
        private void ResolveVector()
        {
            if (_cpu.cmos)
            {
                if (_cpu._cmosHardwareInterrupt && _cpu._cmosVector == Cpu6502Constants.IrqVector && _cpu._nmiPending)
                {
                    _cpu._cmosVector = Cpu6502Constants.NmiVector;
                    _cpu._nmiPending = _cpu._nmiAccepted = false;
                }
            }
            else _cpu._nmosVector = _cpu.InterruptVector(_cpu._nmosVector, _cpu._nmosHardwareInterrupt);
        }
        private uint FinishOpcodeCycle(bool prepare)
        {
            if (_cpu.cmos && _cpu._cmosInstruction.Mode == Mode.NopOneCycle)
            {
                _cpu.CompleteCmosInstruction();
#if RML_DYNAREC_DIAGNOSTICS
                _diagnosticNativeInstructions++;
                _diagnosticInstructionInProgress = false;
#endif
            }
#if RML_DYNAREC_DIAGNOSTICS
            else _diagnosticInstructionInProgress = true;
#endif
            return checked((uint)EndCycle(prepare));
        }
        private void DecodeActualOpcode(uint opcode)
        {
            if (opcode >= (uint)_metadata.Length) throw new InvalidOperationException(Cpu6502CompilationConstants.StateError);
            uint descriptor = _metadata[checked((int)opcode)];
            uint[] words = _cpu.PortableWords;
            words[(int)Cpu6502CompilationConstants.Word.Operation] = descriptor & Cpu6502CompilationConstants.ByteMask;
            words[(int)Cpu6502CompilationConstants.Word.AddressMode] = (descriptor >> Cpu6502CompilationConstants.MetadataModeShift) & Cpu6502CompilationConstants.ByteMask;
            words[(int)Cpu6502CompilationConstants.Word.RepeatedCycles] = (descriptor >> Cpu6502CompilationConstants.MetadataRepeatedShift) & Cpu6502CompilationConstants.ByteMask;
            words[(int)Cpu6502CompilationConstants.Word.NopRemaining] = words[(int)Cpu6502CompilationConstants.Word.RepeatedCycles];
            words[(int)Cpu6502CompilationConstants.Word.Phase] = descriptor >> Cpu6502CompilationConstants.MetadataPhaseShift;
            _cpu.ImportPortable6502();
        }
        private void InvalidateCurrentCode()
        {
#if RML_DYNAREC_DIAGNOSTICS
            _diagnosticOpcodeMismatches++;
#endif
            _runtime!.Invalidate(Cpu6502CompilationConstants.CodeSpace, unchecked((ushort)_cpu.PortableWords[(int)Cpu6502CompilationConstants.Word.InstructionAddress]), 1);
        }
    }
}
