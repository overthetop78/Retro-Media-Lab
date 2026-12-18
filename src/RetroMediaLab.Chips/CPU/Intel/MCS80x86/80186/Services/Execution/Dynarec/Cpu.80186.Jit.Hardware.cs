using static RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using N = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186JitConstants;
using T = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Timings;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private uint BeginPortable80186()
    {
        uint[] words = Portable80186Words;
        AbandonPortable80186();
        words[(int)N.Word.PrefixCycles] = words[(int)N.Word.PrefixCount] = 0;
        _busPenalty = 0;
        _prefetchStalls = _prefetchAdvancedClocks = _executionBusClocks = _executionWaitClocks = 0;
        if (GrantExternalBus()) return N.BoundaryConsumed;
        if (!_prefixPending && !ExternalBusLocked && TransferDma()) return N.BoundaryConsumed;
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
                    return N.BoundaryConsumed;
                }
                if (Has(InterruptEnable) && TryAcknowledgeMaskableInterrupt(out byte vector))
                {
                    Interrupt(vector);
                    PrefetchDuringExecution(InterruptCycles);
                    Cycles += _busPenalty;
                    return N.BoundaryConsumed;
                }
            }
            if (_interruptDelay > 0) _interruptDelay--;
            if (_halted) { Cycles++; return N.BoundaryConsumed; }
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
            words[(int)N.Word.Opcode] = _suspendedOpcode;
            IP = _suspendedEnd;
            _waiting = false;
            words[(int)N.Word.Continuation] = (uint)N.Stage.Execute;
            return N.BoundaryResume;
        }
        words[(int)N.Word.Continuation] = (uint)N.Stage.FetchOpcode;
        return N.BoundaryFetch;
    }

    private void PreparePortable80186Execution(bool stringInstruction)
    {
        uint[] words = Portable80186Words;
        if (words[(int)N.Word.ExecutionPrepared] != 0) return;
        _prefixPending = false;
        if (_repeat != 0 && stringInstruction)
            words[(int)N.Word.PrefixCycles] = unchecked(words[(int)N.Word.PrefixCycles] - T.Prefix);
        _suspendedOpcode = (byte)words[(int)N.Word.Opcode];
        _suspendedEnd = IP;
        _suspendedSegmentOverride = _segmentOverride;
        _suspendedRepeat = _repeat;
        _portable80186ExecutionStart = Cycles;
        words[(int)N.Word.ExecutionPrepared] = 1;
        words[(int)N.Word.Recording] = 1;
    }

    private void FinishPortable80186(int instructionCycles)
    {
        uint[] words = Portable80186Words;
        int prefixCycles = unchecked((int)words[(int)N.Word.PrefixCycles]);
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
        Cycles += unchecked((int)Portable80186Words[(int)N.Word.PrefixCycles]);
        AbandonPortable80186();
    }

    private void ContinuePortable80186Interpreted()
    {
        uint[] words = Portable80186Words;
        N.Stage stage = (N.Stage)words[(int)N.Word.Continuation];
        if (stage == N.Stage.Boundary)
        {
            ExecuteStep();
            AbandonPortable80186();
            return;
        }
        if (stage == N.Stage.PrefixLimit)
        {
            FinishPortable80186Prefixes();
            return;
        }
        if (stage == N.Stage.Prefix)
        {
            PrefetchDuringPrefix(T.Prefix);
            if (++words[(int)N.Word.PrefixCount] == PrefixWorkLimit)
            {
                FinishPortable80186Prefixes();
                return;
            }
            words[(int)N.Word.Continuation] = (uint)N.Stage.FetchOpcode;
            stage = N.Stage.FetchOpcode;
        }
        if (stage == N.Stage.FetchOpcode)
        {
            while (true)
            {
                byte opcode = Fetch();
                if (opcode is 0x26 or 0x2e or 0x36 or 0x3e) _segmentOverride = opcode >> 3 & 3;
                else if (opcode is 0xf2 or 0xf3) _repeat = opcode;
                else if (opcode == 0xf0) _lockPrefix = true;
                else
                {
                    words[(int)N.Word.Opcode] = opcode;
                    words[(int)N.Word.Continuation] = (uint)N.Stage.Execute;
                    stage = N.Stage.Execute;
                    break;
                }
                words[(int)N.Word.PrefixCycles] += T.Prefix;
                PrefetchDuringPrefix(T.Prefix);
                if (++words[(int)N.Word.PrefixCount] == PrefixWorkLimit)
                {
                    FinishPortable80186Prefixes();
                    return;
                }
            }
        }
        if (stage == N.Stage.Shift)
        {
            byte opcode = (byte)words[(int)N.Word.Opcode];
            byte modrm = (byte)words[(int)N.Word.ModRm];
            bool word = (opcode & 1) != 0;
            var operand = new Operand(words[(int)N.Word.OperandRegister] != 0,
                modrm & RegisterMask, unchecked((int)words[(int)N.Word.OperandSegment]),
                (ushort)words[(int)N.Word.OperandOffset]);
            int count = checked((int)words[(int)N.Word.AcquiredCount]);
            int value = Load(operand, word);
            if (count != 0) Store(operand, word, Shift(modrm >> ModRmOperationShift & RegisterMask, value, count, word));
            int cycles = opcode is 0xd0 or 0xd1
                ? operand.Register ? T.RegisterShiftOne : T.MemoryShiftOne
                : (operand.Register ? T.RegisterShiftBase : T.MemoryShiftBase) + count;
            FinishPortable80186(cycles);
            return;
        }
        if (stage == N.Stage.Transfer)
        {
            TransferControl((ushort)words[(int)N.Word.TransferIp]);
            FinishPortable80186(checked((int)words[(int)N.Word.InstructionCycles]));
            return;
        }
        if (stage == N.Stage.Complete)
        {
            FinishPortable80186(checked((int)words[(int)N.Word.InstructionCycles]));
            return;
        }
        if (stage == N.Stage.Exception)
        {
            if (words[(int)N.Word.ExceptionEntered] == 0)
            {
                Interrupt((byte)words[(int)N.Word.ExceptionVector], words[(int)N.Word.ExceptionFault] != 0);
                words[(int)N.Word.ExceptionEntered] = 1;
            }
            FinishPortable80186(checked((int)words[(int)N.Word.InstructionCycles]));
            return;
        }
        byte instruction = (byte)words[(int)N.Word.Opcode];
        PreparePortable80186Execution(IsStringInstruction(instruction));
        _portable80186Replay = true;
        _portable80186ReplayIndex = 0;
        try
        {
            int cycles = Execute(instruction);
            if (_portable80186ReplayIndex != _portable80186FetchCount)
                throw new InvalidOperationException(N.StateError);
            FinishPortable80186(cycles);
        }
        finally
        {
            _portable80186Replay = false;
        }
    }
}
