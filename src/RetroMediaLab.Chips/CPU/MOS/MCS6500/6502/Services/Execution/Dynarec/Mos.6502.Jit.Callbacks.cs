using N = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502JitConstants;
using C = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502Constants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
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
                _cpu.ExportPortable6502();
                return N.PhaseConsumed;
            }
            if (_cpu.cmos)
            {
                if (_cpu._cmosResetHeld) _cpu.BeginCmosReset();
                if (_cpu._cmosPhase == Phase.Opcode)
                {
                    _cpu._cmosFlagsBefore = _cpu._p;
                    if (_cpu._nmiAccepted) _cpu.BeginCmosInterrupt(C.NmiVector);
                    else if (_cpu._irqPending) _cpu.BeginCmosInterrupt(C.IrqVector);
                    else _cpu._instructionAddress = _cpu._pc;
                }
            }
            else
            {
                if (_cpu._nmosResetHeld) _cpu.BeginNmosReset();
                if (_cpu._nmosPhase == Phase.Opcode)
                {
                    _cpu._nmosFlagsBefore = _cpu._p;
                    if (_cpu._nmiAccepted) _cpu.BeginNmosInterrupt(C.NmiVector);
                    else if (_cpu._irqPending) _cpu.BeginNmosInterrupt(C.IrqVector);
                    else _cpu._instructionAddress = _cpu._pc;
                }
            }
            Phase after = _cpu.cmos ? _cpu._cmosPhase : _cpu._nmosPhase;
            if (before != after || resetWasHeld)
            {
                _cpu.ExportPortable6502();
                return before == after ? N.PhaseReady : N.PhaseChanged;
            }
            if (before == Phase.Opcode)
            {
                _cpu.PortableWords[(int)N.Word.FlagsBefore] = _cpu.cmos ? _cpu._cmosFlagsBefore : _cpu._nmosFlagsBefore;
                _cpu.PortableWords[(int)N.Word.InstructionAddress] = _cpu._instructionAddress;
            }
            return N.PhaseReady;
        }

        public J.CallbackEffect InvokeHelper(
            int helper, ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            result = default;
            switch (helper)
            {
                case N.BeforePhaseHelper:
                    RequireArguments(arguments, 0);
                    long preparationStart = _cpu.Cycles;
                    result.Low = PreparePhase();
#if RML_DYNAREC_DIAGNOSTICS
                    if (result.Low != N.PhaseReady) _diagnosticInstructionInProgress = false;
#endif
                    return new(J.CallbackResult.Completed,
                        checked((uint)(_cpu.Cycles - preparationStart)), 0, true);
                case N.CommitReadCyclesHelper:
                    return CommitReadCycles(arguments, out result);
                case N.ReadHelper:
                    return ReadCycle(arguments, out result);
                case N.WriteHelper:
                    return WriteCycle(arguments, out result);
            }
            long before = _cpu.Cycles;
            switch (helper)
            {
                case N.CompleteHelper:
                    RequireArguments(arguments, 2);
                    if (arguments[1].Low == 0) break;
                    Phase next = (Phase)arguments[0].Low;
                    if (_cpu.cmos)
                    {
                        if (next != Phase.Opcode)
                            throw new InvalidOperationException(N.StateError);
                        _cpu.CompleteCmosInstruction();
                    }
                    else _cpu.CompleteNmosInstruction(next);
#if RML_DYNAREC_DIAGNOSTICS
                    if (_diagnosticInstructionInProgress) _diagnosticNativeInstructions++;
                    _diagnosticInstructionInProgress = false;
#endif
                    break;
                case N.BranchSampleHelper:
                    RequireArguments(arguments, 2);
                    if (arguments[0].Low == 0) break;
                    bool irq = _cpu._irqPrevious && (_cpu._p & InterruptDisable) == 0;
                    if (arguments[1].Low != 0)
                    {
                        _cpu._branchIrqSample |= irq;
                        _cpu._branchNmiSample |= _cpu._nmiPrevious;
                    }
                    else
                    {
                        _cpu._branchIrqSample = irq;
                        _cpu._branchNmiSample = _cpu._nmiPrevious;
                    }
                    break;
                case N.ResolveVectorHelper:
                    RequireArguments(arguments, 0);
                    if (_cpu.cmos)
                    {
                        if (_cpu._cmosHardwareInterrupt && _cpu._cmosVector == C.IrqVector
                            && _cpu._nmiPending)
                        {
                            _cpu._cmosVector = C.NmiVector;
                            _cpu._nmiPending = _cpu._nmiAccepted = false;
                        }
                    }
                    else
                    {
                        _cpu._nmosVector = _cpu.InterruptVector(
                            _cpu._nmosVector, _cpu._nmosHardwareInterrupt);
                    }
                    break;
                case N.AcceptHeldOpcodeHelper:
                    RequireArguments(arguments, 0);
                    result.Low = AcceptHeldOpcode() ? 1UL : 0UL;
#if RML_DYNAREC_DIAGNOSTICS
                    if (result.Low == 0) _diagnosticInstructionInProgress = true;
#endif
                    break;
                case N.FinishOpcodeHelper:
                    RequireArguments(arguments, 0);
                    if (_cpu.cmos && _cpu._cmosInstruction.Mode == Mode.NopOneCycle)
                        _cpu.CompleteCmosInstruction();
#if RML_DYNAREC_DIAGNOSTICS
                    if (_cpu.cmos && _cpu._cmosInstruction.Mode == Mode.NopOneCycle)
                    {
                        _diagnosticNativeInstructions++;
                        _diagnosticInstructionInProgress = false;
                    }
                    else _diagnosticInstructionInProgress = true;
#endif
                    break;
                case N.ResetCompleteHelper:
                    RequireArguments(arguments, 0);
                    _cpu._irqPending = false;
                    _cpu._nmiAccepted = _cpu._nmiPrevious;
                    if (_cpu.cmos) _cpu._cmosPhase = Phase.Opcode;
                    else _cpu._nmosPhase = Phase.Opcode;
                    break;
                case N.MemoryLockHelper:
                    RequireArguments(arguments, 1);
                    _cpu.SetMemoryLock(arguments[0].Low != 0);
                    break;
                case N.DecodeActualOpcodeHelper:
                    RequireArguments(arguments, 1);
                    if (arguments[0].Low >= (ulong)_metadata.Length)
                        throw new InvalidOperationException(N.StateError);
                    uint actualDescriptor = _metadata[checked((int)arguments[0].Low)];
                    uint[] words = _cpu.PortableWords;
                    words[(int)N.Word.Operation] = actualDescriptor & N.ByteMask;
                    words[(int)N.Word.AddressMode] = (actualDescriptor >> N.MetadataModeShift) & N.ByteMask;
                    words[(int)N.Word.RepeatedCycles] = (actualDescriptor >> N.MetadataRepeatedShift) & N.ByteMask;
                    words[(int)N.Word.NopRemaining] = words[(int)N.Word.RepeatedCycles];
                    words[(int)N.Word.Phase] = actualDescriptor >> N.MetadataPhaseShift;
                    _cpu.ImportPortable6502();
                    break;
                case N.InvalidateCodeHelper:
#if RML_DYNAREC_DIAGNOSTICS
                    _diagnosticOpcodeMismatches++;
#endif
                    RequireArguments(arguments, 0);
                    _instructionBlockStarts.Clear();
                    _engine!.InvalidateCode();
                    break;
                case N.EndCycleHelper:
                    RequireArguments(arguments, 1);
                    _cpu.FinishPortableClock();
                    result.Low = (!_cpu._portableSinglePhase && _canContinue?.Invoke() != true) ||
                        (arguments[0].Low == 0 && _cpu._samplesReset) ? 1UL : 0UL;
                    break;
                default:
                    throw new InvalidOperationException(N.StateError);
            }
            if (helper != N.BranchSampleHelper)
                _cpu.ExportPortable6502();
            return new(J.CallbackResult.Completed,
                checked((uint)(_cpu.Cycles - before)), 0, true);
        }

        private bool AcceptHeldOpcode()
        {
            bool held = _cpu.cmos ? _cpu._cmosOpcodeHeld : _cpu._nmosOpcodeHeld;
            if (held && (_cpu._nmiPrevious
                || _cpu._irqPrevious && (_cpu._p & InterruptDisable) == 0))
            {
                ushort vector = _cpu._nmiPrevious ? C.NmiVector : C.IrqVector;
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

        private static void RequireArguments(ReadOnlySpan<J.Slot> arguments, int count)
        {
            if (arguments.Length != count)
                throw new InvalidOperationException(N.StateError);
        }

        private J.CallbackEffect ReadCycle(ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            RequireArguments(arguments, 2);
            if (arguments[0].Low > ushort.MaxValue)
                throw new InvalidOperationException(N.StateError);
            ushort address = (ushort)arguments[0].Low;
            bool sync = arguments[1].Low != 0;
            long before = _cpu.Cycles;
            _cpu.BeginPortableClock(address, writing: false, value: 0, sync: sync);
            byte value = 0;
            bool success = false;
            if (_cpu.PreparePortableTransfer())
                success = _cpu.cmos
                    ? _cpu.ReadCmosCycle(address, out value, sync)
                    : _cpu.ReadNmosCycle(address, out value, sync);
            _cpu._clockPhaseAdvanced = success;
            if (!success) _cpu.FinishPortableClock();
            _cpu.ExportPortable6502();
            result = new J.Slot { Low = value | (success ? N.ReadSuccess : 0u) };
            uint elapsed = checked((uint)(_cpu.Cycles - before));
            return new(J.CallbackResult.Completed,
                elapsed == 0 ? 0u : elapsed - 1,
                elapsed == 0 ? 0u : 1u, true);
        }

        private J.CallbackEffect WriteCycle(ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            RequireArguments(arguments, 2);
            if (arguments[0].Low > ushort.MaxValue || arguments[1].Low > byte.MaxValue)
                throw new InvalidOperationException(N.StateError);
            ushort address = (ushort)arguments[0].Low;
            byte value = (byte)arguments[1].Low;
            long before = _cpu.Cycles;
            _cpu.BeginPortableClock(address, writing: true, value: value, sync: false);
            bool success = false;
            if (_cpu.PreparePortableTransfer())
                success = _cpu.cmos
                    ? _cpu.WriteCmosCycle(address, value)
                    : _cpu.WriteNmosCycle(address, value);
            _cpu._clockPhaseAdvanced = success;
            if (!success) _cpu.FinishPortableClock();
            _cpu.ExportPortable6502();
            result = new J.Slot { Low = success ? N.ReadSuccess : 0u };
            uint elapsed = checked((uint)(_cpu.Cycles - before));
            return new(J.CallbackResult.Completed,
                elapsed == 0 ? 0u : elapsed - 1,
                elapsed == 0 ? 0u : 1u, true);
        }
    }
}
