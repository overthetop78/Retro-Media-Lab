using N = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private uint[]? _portable80186Words;
    private byte[]? _portable80186FetchHistory;
    private int _portable80186FetchCount;
    private int _portable80186ReplayIndex;
    private bool _portable80186Replay;
    private long _portable80186ExecutionStart;

    private uint[] Portable80186Words
        => _portable80186Words ??= GC.AllocateArray<uint>(N.StateWords, pinned: true);

    private ulong Portable80186Mode
    {
        get
        {
            uint[] words = Portable80186Words;
            N.Stage stage = (N.Stage)words[(int)N.Word.Continuation];
            ulong mode = (uint)stage;
            if (stage is not (N.Stage.Boundary or N.Stage.FetchOpcode))
                mode |= (ulong)words[(int)N.Word.Opcode] << N.OpcodeKeyShift;
            if (stage is N.Stage.ModRm or N.Stage.Shift)
                mode |= (ulong)words[(int)N.Word.ModRm] << N.ModRmKeyShift;
            if (stage is N.Stage.Shift or N.Stage.Enter or N.Stage.Radix)
                mode |= (ulong)words[(int)N.Word.AcquiredCount] << N.CountKeyShift;
            return mode;
        }
    }

    private J.Key ExportPortable80186()
    {
        uint[] words = Portable80186Words;
        for (int i = 0; i < _registers.Length; i++) words[(int)N.Word.Ax + i] = _registers[i];
        for (int i = 0; i < _segments.Length; i++) words[(int)N.Word.Es + i] = _segments[i];
        words[(int)N.Word.Ip] = unchecked((uint)IP);
        words[(int)N.Word.Flags] = unchecked((uint)_flags);
        words[(int)N.Word.Start] = unchecked((uint)_start);
        words[(int)N.Word.SegmentOverride] = unchecked((uint)_segmentOverride);
        words[(int)N.Word.Repeat] = unchecked((uint)_repeat);
        words[(int)N.Word.Halted] = _halted ? 1u : 0u;
        words[(int)N.Word.InterruptDelay] = unchecked((uint)_interruptDelay);
        words[(int)N.Word.SuppressSingleStep] = _suppressSingleStep ? 1u : 0u;
        words[(int)N.Word.EnteredInterrupt] = _enteredInterrupt ? 1u : 0u;
        words[(int)N.Word.RepeatContinuation] = _repeatContinuation ? 1u : 0u;
        words[(int)N.Word.ContinuingRepeat] = _continuingRepeat ? 1u : 0u;
        words[(int)N.Word.RepeatStart] = unchecked((uint)_repeatStart);
        words[(int)N.Word.RepeatSegment] = unchecked((uint)_repeatSegment);
        words[(int)N.Word.SuspendedOpcode] = unchecked((uint)_suspendedOpcode);
        words[(int)N.Word.SuspendedEnd] = unchecked((uint)_suspendedEnd);
        words[(int)N.Word.SuspendedSegmentOverride] = unchecked((uint)_suspendedSegmentOverride);
        words[(int)N.Word.SuspendedRepeat] = unchecked((uint)_suspendedRepeat);
        words[(int)N.Word.Waiting] = _waiting ? 1u : 0u;
        words[(int)N.Word.PrefixPending] = _prefixPending ? 1u : 0u;
        words[(int)N.Word.PrefixTrace] = _prefixTrace ? 1u : 0u;
        words[(int)N.Word.LockPrefix] = _lockPrefix ? 1u : 0u;
        words[(int)N.Word.RepeatBusLock] = _repeatBusLock ? 1u : 0u;
        words[(int)N.Word.InterruptStatus] = unchecked((uint)_interruptStatus);
        words[(int)N.Word.PeripheralRelocation] = unchecked((uint)_peripheralRelocation);
        words[(int)N.Word.CoprocessorBusy] = CoprocessorBusy ? 1u : 0u;
        ulong mode = Portable80186Mode;
        int modeWord = N.ModeOffset / sizeof(uint);
        words[modeWord] = (uint)mode;
        words[modeWord + 1] = (uint)(mode >> N.StateBits);
        int variantWord = N.VariantOffset / sizeof(uint);
        words[variantWord] = _segments[Constants.Cpu80186Constants.Cs];
        words[variantWord + 1] = 0;
        return new(IP, mode, _segments[Constants.Cpu80186Constants.Cs]);
    }

    private void ImportPortable80186()
    {
        uint[] words = Portable80186Words;
        for (int i = 0; i < _registers.Length; i++) _registers[i] = (ushort)words[(int)N.Word.Ax + i];
        for (int i = 0; i < _segments.Length; i++) _segments[i] = (ushort)words[(int)N.Word.Es + i];
        IP = unchecked((ushort)words[(int)N.Word.Ip]);
        _flags = unchecked((ushort)words[(int)N.Word.Flags]);
        _start = unchecked((ushort)words[(int)N.Word.Start]);
        _segmentOverride = unchecked((int)words[(int)N.Word.SegmentOverride]);
        _repeat = unchecked((byte)words[(int)N.Word.Repeat]);
        _halted = words[(int)N.Word.Halted] != 0;
        _interruptDelay = unchecked((int)words[(int)N.Word.InterruptDelay]);
        _suppressSingleStep = words[(int)N.Word.SuppressSingleStep] != 0;
        _enteredInterrupt = words[(int)N.Word.EnteredInterrupt] != 0;
        _repeatContinuation = words[(int)N.Word.RepeatContinuation] != 0;
        _continuingRepeat = words[(int)N.Word.ContinuingRepeat] != 0;
        _repeatStart = unchecked((ushort)words[(int)N.Word.RepeatStart]);
        _repeatSegment = unchecked((ushort)words[(int)N.Word.RepeatSegment]);
        _suspendedOpcode = unchecked((byte)words[(int)N.Word.SuspendedOpcode]);
        _suspendedEnd = unchecked((ushort)words[(int)N.Word.SuspendedEnd]);
        _suspendedSegmentOverride = unchecked((int)words[(int)N.Word.SuspendedSegmentOverride]);
        _suspendedRepeat = unchecked((byte)words[(int)N.Word.SuspendedRepeat]);
        _waiting = words[(int)N.Word.Waiting] != 0;
        _prefixPending = words[(int)N.Word.PrefixPending] != 0;
        _prefixTrace = words[(int)N.Word.PrefixTrace] != 0;
        _lockPrefix = words[(int)N.Word.LockPrefix] != 0;
        _repeatBusLock = words[(int)N.Word.RepeatBusLock] != 0;
        _interruptStatus = unchecked((ushort)words[(int)N.Word.InterruptStatus]);
        _peripheralRelocation = unchecked((ushort)words[(int)N.Word.PeripheralRelocation]);
    }

    private byte FetchPortable80186()
    {
        if (_portable80186Replay && _portable80186ReplayIndex < _portable80186FetchCount)
            return _portable80186FetchHistory![_portable80186ReplayIndex++];
        byte value = FetchPrefetched();
        if (!_portable80186Replay && _portable80186Words is { } words
            && words[(int)N.Word.Recording] != 0)
        {
            byte[] history = _portable80186FetchHistory
                ??= new byte[N.FetchHistoryCapacity];
            if (_portable80186FetchCount >= history.Length)
                throw new InvalidOperationException(N.StateError);
            history[_portable80186FetchCount++] = value;
        }
        return value;
    }

    private void AbandonPortable80186()
    {
        if (_portable80186Words is { } words)
        {
            words[(int)N.Word.Continuation] = (uint)N.Stage.Boundary;
            words[(int)N.Word.Recording] = 0;
            words[(int)N.Word.ExecutionPrepared] = 0;
        }
        _portable80186FetchCount = _portable80186ReplayIndex = 0;
        _portable80186Replay = false;
    }
}
