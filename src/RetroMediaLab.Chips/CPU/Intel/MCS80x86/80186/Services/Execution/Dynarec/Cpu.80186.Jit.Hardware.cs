using static RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using Cpu80186JitConstants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186JitConstants;
using Cpu80186Timings = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Timings;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private uint BeginPortable80186()
    {
        uint[] words = Portable80186Words;
        AbandonPortable80186();
        words[(int)Cpu80186JitConstants.Word.PrefixCycles] = words[(int)Cpu80186JitConstants.Word.PrefixCount] = 0;
        _busPenalty = 0;
        _prefetchStalls = _prefetchAdvancedClocks = _executionBusClocks = _executionWaitClocks = 0;
        if (GrantExternalBus()) return Cpu80186JitConstants.BoundaryConsumed;
        if (!_prefixPending && !ExternalBusLocked && TransferDma()) return Cpu80186JitConstants.BoundaryConsumed;
        if (!_prefixPending)
        {
            if (_interruptDelay == 0)
            {
                if (_nmiPending)
                {
                    _nmiPending = false;
                    Interrupt(NmiVector);
                    PrefetchDuringExecution(InterruptCycles);
                    Cycles += _busPenalty;
                    return Cpu80186JitConstants.BoundaryConsumed;
                }
                if (Has(InterruptEnable) && TryAcknowledgeMaskableInterrupt(out byte vector))
                {
                    Interrupt(vector);
                    PrefetchDuringExecution(InterruptCycles);
                    Cycles += _busPenalty;
                    return Cpu80186JitConstants.BoundaryConsumed;
                }
            }
            if (_interruptDelay > 0) _interruptDelay--;
            if (_halted) { Cycles++; return Cpu80186JitConstants.BoundaryConsumed; }
            _continuingRepeat = _repeatContinuation && _repeatSegment == _segments[Cs] && _repeatStart == IP;
            _repeatContinuation = false;
            _lockPrefix = _continuingRepeat && _repeatBusLock;
            _start = IP;
            _segmentOverride = _continuingRepeat || _waiting ? _suspendedSegmentOverride : -1;
            _repeat = _continuingRepeat || _waiting ? _suspendedRepeat : (byte)0;
            _prefixTrace = Has(Trap);
        }
        _enteredInterrupt = _suppressSingleStep = false;
        if (_continuingRepeat || _waiting)
        {
            words[(int)Cpu80186JitConstants.Word.Opcode] = _suspendedOpcode;
            IP = _suspendedEnd;
            _waiting = false;
            words[(int)Cpu80186JitConstants.Word.Continuation] = (uint)Cpu80186JitConstants.Stage.Execute;
            return Cpu80186JitConstants.BoundaryResume;
        }
        words[(int)Cpu80186JitConstants.Word.Continuation] = (uint)Cpu80186JitConstants.Stage.FetchOpcode;
        return Cpu80186JitConstants.BoundaryFetch;
    }

    private void PreparePortable80186Execution(bool stringInstruction)
    {
        uint[] words = Portable80186Words;
        if (words[(int)Cpu80186JitConstants.Word.ExecutionPrepared] != 0) return;
        _prefixPending = false;
        if (_repeat != 0 && stringInstruction)
            words[(int)Cpu80186JitConstants.Word.PrefixCycles] = unchecked(words[(int)Cpu80186JitConstants.Word.PrefixCycles] - Cpu80186Timings.Prefix);
        _suspendedOpcode = (byte)words[(int)Cpu80186JitConstants.Word.Opcode];
        _suspendedEnd = IP;
        _suspendedSegmentOverride = _segmentOverride;
        _suspendedRepeat = _repeat;
        _portable80186ExecutionStart = Cycles;
        words[(int)Cpu80186JitConstants.Word.ExecutionPrepared] = 1;
        words[(int)Cpu80186JitConstants.Word.Recording] = 1;
    }

    private void FinishPortable80186(int instructionCycles)
    {
        uint[] words = Portable80186Words;
        int prefixCycles = unchecked((int)words[(int)Cpu80186JitConstants.Word.PrefixCycles]);
        Cycles += instructionCycles + (_continuingRepeat ? 0 : prefixCycles);
        _flags |= Reserved;
        if (_prefixTrace && !_suppressSingleStep && !_enteredInterrupt) Interrupt(SingleStepVector);
        PrefetchDuringExecution(checked((int)(Cycles - _portable80186ExecutionStart)));
        Cycles += _busPenalty;
        AbandonPortable80186();
    }

    private void FinishPortable80186Prefixes()
    {
        _prefixPending = true;
        Cycles += unchecked((int)Portable80186Words[(int)Cpu80186JitConstants.Word.PrefixCycles]);
        AbandonPortable80186();
    }

    private void ContinuePortable80186Interpreted()
    {
        uint[] words = Portable80186Words;
        Cpu80186JitConstants.Stage stage = (Cpu80186JitConstants.Stage)words[(int)Cpu80186JitConstants.Word.Continuation];
        if (stage == Cpu80186JitConstants.Stage.Boundary)
        {
            ExecuteStep();
            AbandonPortable80186();
            return;
        }
        if (stage == Cpu80186JitConstants.Stage.PrefixLimit)
        {
            FinishPortable80186Prefixes();
            return;
        }
        if (stage == Cpu80186JitConstants.Stage.Prefix)
        {
            PrefetchDuringPrefix(Cpu80186Timings.Prefix);
            if (++words[(int)Cpu80186JitConstants.Word.PrefixCount] == PrefixWorkLimit)
            {
                FinishPortable80186Prefixes();
                return;
            }
            words[(int)Cpu80186JitConstants.Word.Continuation] = (uint)Cpu80186JitConstants.Stage.FetchOpcode;
            stage = Cpu80186JitConstants.Stage.FetchOpcode;
        }
        if (stage == Cpu80186JitConstants.Stage.FetchOpcode)
        {
            while (true)
            {
                byte opcode = Fetch();
                if (opcode is 0x26 or 0x2e or 0x36 or 0x3e) _segmentOverride = opcode >> 3 & 3;
                else if (opcode is 0xf2 or 0xf3) _repeat = opcode;
                else if (opcode == 0xf0) _lockPrefix = true;
                else
                {
                    words[(int)Cpu80186JitConstants.Word.Opcode] = opcode;
                    words[(int)Cpu80186JitConstants.Word.Continuation] = (uint)Cpu80186JitConstants.Stage.Execute;
                    stage = Cpu80186JitConstants.Stage.Execute;
                    break;
                }
                words[(int)Cpu80186JitConstants.Word.PrefixCycles] += Cpu80186Timings.Prefix;
                PrefetchDuringPrefix(Cpu80186Timings.Prefix);
                if (++words[(int)Cpu80186JitConstants.Word.PrefixCount] == PrefixWorkLimit)
                {
                    FinishPortable80186Prefixes();
                    return;
                }
            }
        }
        if (stage == Cpu80186JitConstants.Stage.Shift)
        {
            byte opcode = (byte)words[(int)Cpu80186JitConstants.Word.Opcode];
            byte modrm = (byte)words[(int)Cpu80186JitConstants.Word.ModRm];
            bool word = (opcode & 1) != 0;
            var operand = new Operand(words[(int)Cpu80186JitConstants.Word.OperandRegister] != 0,
                modrm & RegisterMask, unchecked((int)words[(int)Cpu80186JitConstants.Word.OperandSegment]),
                (ushort)words[(int)Cpu80186JitConstants.Word.OperandOffset]);
            int count = checked((int)words[(int)Cpu80186JitConstants.Word.AcquiredCount]);
            int value = Load(operand, word);
            if (count != 0) Store(operand, word, Shift(modrm >> ModRmOperationShift & RegisterMask, value, count, word));
            int cycles = opcode is 0xd0 or 0xd1
                ? operand.Register ? Cpu80186Timings.RegisterShiftOne : Cpu80186Timings.MemoryShiftOne
                : (operand.Register ? Cpu80186Timings.RegisterShiftBase : Cpu80186Timings.MemoryShiftBase) + count;
            FinishPortable80186(cycles);
            return;
        }
        if (stage == Cpu80186JitConstants.Stage.Transfer)
        {
            TransferControl((ushort)words[(int)Cpu80186JitConstants.Word.TransferIp]);
            FinishPortable80186(checked((int)words[(int)Cpu80186JitConstants.Word.InstructionCycles]));
            return;
        }
        if (stage == Cpu80186JitConstants.Stage.Complete)
        {
            FinishPortable80186(checked((int)words[(int)Cpu80186JitConstants.Word.InstructionCycles]));
            return;
        }
        if (stage == Cpu80186JitConstants.Stage.Exception)
        {
            if (words[(int)Cpu80186JitConstants.Word.ExceptionEntered] == 0)
            {
                Interrupt((byte)words[(int)Cpu80186JitConstants.Word.ExceptionVector], words[(int)Cpu80186JitConstants.Word.ExceptionFault] != 0);
                words[(int)Cpu80186JitConstants.Word.ExceptionEntered] = 1;
            }
            FinishPortable80186(checked((int)words[(int)Cpu80186JitConstants.Word.InstructionCycles]));
            return;
        }
        byte instruction = (byte)words[(int)Cpu80186JitConstants.Word.Opcode];
        PreparePortable80186Execution(IsStringInstruction(instruction));
        _portable80186Replay = true;
        _portable80186ReplayIndex = 0;
        try
        {
            int cycles = Execute(instruction);
            if (_portable80186ReplayIndex != _portable80186FetchCount)
                throw new InvalidOperationException(Cpu80186JitConstants.StateError);
            FinishPortable80186(cycles);
        }
        finally
        {
            _portable80186Replay = false;
        }
    }
}
