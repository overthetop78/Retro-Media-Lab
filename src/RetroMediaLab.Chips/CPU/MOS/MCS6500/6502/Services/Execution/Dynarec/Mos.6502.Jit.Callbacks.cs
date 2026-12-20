using Cpu6502JitConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502JitConstants;
using Cpu6502Constants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502Constants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Jit;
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
                return Cpu6502JitConstants.PhaseConsumed;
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
                _cpu.ExportPortable6502();
                return before == after ? Cpu6502JitConstants.PhaseReady : Cpu6502JitConstants.PhaseChanged;
            }
            if (before == Phase.Opcode)
            {
                _cpu.PortableWords[(int)Cpu6502JitConstants.Word.FlagsBefore] = _cpu.cmos ? _cpu._cmosFlagsBefore : _cpu._nmosFlagsBefore;
                _cpu.PortableWords[(int)Cpu6502JitConstants.Word.InstructionAddress] = _cpu._instructionAddress;
            }
            return Cpu6502JitConstants.PhaseReady;
        }

        public Dynarec.CallbackEffect InvokeHelper(
            int helper, ReadOnlySpan<Dynarec.Slot> arguments, out Dynarec.Slot result)
        {
            result = default;
            switch (helper)
            {
                case Cpu6502JitConstants.BeforePhaseHelper:
                    RequireArguments(arguments, 0);
                    long preparationStart = _cpu.Cycles;
                    result.Low = PreparePhase();
#if RML_DYNAREC_DIAGNOSTICS
                    if (result.Low != Cpu6502JitConstants.PhaseReady) _diagnosticInstructionInProgress = false;
#endif
                    return new(Dynarec.CallbackResult.Completed,
                        checked((uint)(_cpu.Cycles - preparationStart)), 0, true);
                case Cpu6502JitConstants.ReadOpcodeHelper:
                    return ReadOpcodeCycle(arguments, out result);
                case Cpu6502JitConstants.CommitReadCyclesHelper:
                    return CommitReadCycles(arguments, out result);
                case Cpu6502JitConstants.ReadHelper:
                    return ReadCycle(arguments, out result);
                case Cpu6502JitConstants.WriteHelper:
                    return WriteCycle(arguments, out result);
            }
            long before = _cpu.Cycles;
            switch (helper)
            {
                case Cpu6502JitConstants.FinishPhaseHelper:
                    RequireArguments(arguments, 5);
                    SampleBranch(arguments[2].Low != 0, arguments[3].Low != 0);
                    if (arguments[1].Low != 0)
                        CompleteInstruction((Phase)arguments[0].Low);
                    result.Low = EndCycle(arguments[4].Low != 0);
                    break;
                case Cpu6502JitConstants.ResolveVectorHelper:
                    RequireArguments(arguments, 0);
                    if (_cpu.cmos)
                    {
                        if (_cpu._cmosHardwareInterrupt && _cpu._cmosVector == Cpu6502Constants.IrqVector
                            && _cpu._nmiPending)
                        {
                            _cpu._cmosVector = Cpu6502Constants.NmiVector;
                            _cpu._nmiPending = _cpu._nmiAccepted = false;
                        }
                    }
                    else
                    {
                        _cpu._nmosVector = _cpu.InterruptVector(
                            _cpu._nmosVector, _cpu._nmosHardwareInterrupt);
                    }
                    break;
                case Cpu6502JitConstants.FinishOpcodeAndEndCycleHelper:
                    RequireArguments(arguments, 1);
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
                    result.Low = EndCycle(arguments[0].Low != 0);
                    break;
                case Cpu6502JitConstants.ResetCompleteHelper:
                    RequireArguments(arguments, 0);
                    _cpu._irqPending = false;
                    _cpu._nmiAccepted = _cpu._nmiPrevious;
                    if (_cpu.cmos) _cpu._cmosPhase = Phase.Opcode;
                    else _cpu._nmosPhase = Phase.Opcode;
                    break;
                case Cpu6502JitConstants.MemoryLockHelper:
                    RequireArguments(arguments, 1);
                    _cpu.SetMemoryLock(arguments[0].Low != 0);
                    break;
                case Cpu6502JitConstants.DecodeActualOpcodeHelper:
                    RequireArguments(arguments, 1);
                    if (arguments[0].Low >= (ulong)_metadata.Length)
                        throw new InvalidOperationException(Cpu6502JitConstants.StateError);
                    uint actualDescriptor = _metadata[checked((int)arguments[0].Low)];
                    uint[] words = _cpu.PortableWords;
                    words[(int)Cpu6502JitConstants.Word.Operation] = actualDescriptor & Cpu6502JitConstants.ByteMask;
                    words[(int)Cpu6502JitConstants.Word.AddressMode] = (actualDescriptor >> Cpu6502JitConstants.MetadataModeShift) & Cpu6502JitConstants.ByteMask;
                    words[(int)Cpu6502JitConstants.Word.RepeatedCycles] = (actualDescriptor >> Cpu6502JitConstants.MetadataRepeatedShift) & Cpu6502JitConstants.ByteMask;
                    words[(int)Cpu6502JitConstants.Word.NopRemaining] = words[(int)Cpu6502JitConstants.Word.RepeatedCycles];
                    words[(int)Cpu6502JitConstants.Word.Phase] = actualDescriptor >> Cpu6502JitConstants.MetadataPhaseShift;
                    _cpu.ImportPortable6502();
                    break;
                case Cpu6502JitConstants.InvalidateCodeHelper:
#if RML_DYNAREC_DIAGNOSTICS
                    _diagnosticOpcodeMismatches++;
#endif
                    RequireArguments(arguments, 0);
                    _instructionBlockStarts.Clear();
                    _engine!.InvalidateCode();
                    break;
                case Cpu6502JitConstants.EndCycleHelper:
                    RequireArguments(arguments, 1);
                    result.Low = EndCycle(arguments[0].Low != 0);
                    break;
                default:
                    throw new InvalidOperationException(Cpu6502JitConstants.StateError);
            }
            _cpu.ExportPortable6502();
            return new(Dynarec.CallbackResult.Completed,
                checked((uint)(_cpu.Cycles - before)), 0, true);
        }

        private void CompleteInstruction(Phase next)
        {
            if (_cpu.cmos)
            {
                if (next != Phase.Opcode)
                    throw new InvalidOperationException(Cpu6502JitConstants.StateError);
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
            return (!_cpu._portableSinglePhase && _canContinue?.Invoke() != true) ||
                (!prepareEveryPhase && _cpu._samplesReset) ? 1UL : 0UL;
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

        private static void RequireArguments(ReadOnlySpan<Dynarec.Slot> arguments, int count)
        {
            if (arguments.Length != count)
                throw new InvalidOperationException(Cpu6502JitConstants.StateError);
        }

        private Dynarec.CallbackEffect ReadOpcodeCycle(ReadOnlySpan<Dynarec.Slot> arguments, out Dynarec.Slot result)
        {
            RequireArguments(arguments, 0);
            long before = _cpu.Cycles;
            uint preparation = PreparePhase();
            uint preparationCycles = checked((uint)(_cpu.Cycles - before));
            if (preparation != Cpu6502JitConstants.PhaseReady)
            {
#if RML_DYNAREC_DIAGNOSTICS
                _diagnosticInstructionInProgress = false;
#endif
                result = new Dynarec.Slot
                {
                    Low = preparation == Cpu6502JitConstants.PhaseConsumed
                        ? Cpu6502JitConstants.OpcodePhaseConsumed : Cpu6502JitConstants.OpcodePhaseChanged
                };
                return new(Dynarec.CallbackResult.Completed, preparationCycles, 0, true);
            }

            Dynarec.CallbackEffect effect = ReadBusCycle(_cpu._pc, sync: true,
                acceptOpcode: true, out result);
            return new(effect.Result, checked(effect.ExtraCycles + preparationCycles),
                effect.AdvancedBaseCycles, true);
        }

        private Dynarec.CallbackEffect ReadCycle(ReadOnlySpan<Dynarec.Slot> arguments, out Dynarec.Slot result)
        {
            RequireArguments(arguments, 2);
            if (arguments[0].Low > ushort.MaxValue)
                throw new InvalidOperationException(Cpu6502JitConstants.StateError);
            return ReadBusCycle((ushort)arguments[0].Low,
                arguments[1].Low != 0, acceptOpcode: false, out result);
        }

        private Dynarec.CallbackEffect ReadBusCycle(ushort address, bool sync,
            bool acceptOpcode, out Dynarec.Slot result)
        {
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
            uint elapsed = checked((uint)(_cpu.Cycles - before));

            bool diverted = false;
            uint acceptCycles = 0;
            if (success && acceptOpcode)
            {
                before = _cpu.Cycles;
                diverted = AcceptHeldOpcode();
                acceptCycles = checked((uint)(_cpu.Cycles - before));
#if RML_DYNAREC_DIAGNOSTICS
                if (!diverted) _diagnosticInstructionInProgress = true;
#endif
            }

            _cpu.ExportPortable6502();
            result = new Dynarec.Slot
            {
                Low = value | (success ? Cpu6502JitConstants.ReadSuccess : 0u)
                    | (diverted ? Cpu6502JitConstants.OpcodeDiverted : 0u)
            };
            return new(Dynarec.CallbackResult.Completed,
                checked((elapsed == 0 ? 0u : elapsed - 1) + acceptCycles),
                elapsed == 0 ? 0u : 1u, true);
        }

        private Dynarec.CallbackEffect WriteCycle(ReadOnlySpan<Dynarec.Slot> arguments, out Dynarec.Slot result)
        {
            RequireArguments(arguments, 2);
            if (arguments[0].Low > ushort.MaxValue || arguments[1].Low > byte.MaxValue)
                throw new InvalidOperationException(Cpu6502JitConstants.StateError);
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
            result = new Dynarec.Slot { Low = success ? Cpu6502JitConstants.ReadSuccess : 0u };
            uint elapsed = checked((uint)(_cpu.Cycles - before));
            return new(Dynarec.CallbackResult.Completed,
                elapsed == 0 ? 0u : elapsed - 1,
                elapsed == 0 ? 0u : 1u, true);
        }
    }
}
