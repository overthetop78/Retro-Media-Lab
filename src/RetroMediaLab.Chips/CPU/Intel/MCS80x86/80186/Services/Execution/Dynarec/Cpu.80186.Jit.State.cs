using Cpu80186JitConstants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186JitConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Jit;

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
        => _portable80186Words ??= GC.AllocateArray<uint>(Cpu80186JitConstants.StateWords, pinned: true);

    private ulong Portable80186Mode
    {
        get
        {
            uint[] words = Portable80186Words;
            Cpu80186JitConstants.Stage stage = (Cpu80186JitConstants.Stage)words[(int)Cpu80186JitConstants.Word.Continuation];
            ulong mode = (uint)stage;
            if (stage is not (Cpu80186JitConstants.Stage.Boundary or Cpu80186JitConstants.Stage.FetchOpcode))
                mode |= (ulong)words[(int)Cpu80186JitConstants.Word.Opcode] << Cpu80186JitConstants.OpcodeKeyShift;
            if (stage is Cpu80186JitConstants.Stage.ModRm or Cpu80186JitConstants.Stage.Shift)
                mode |= (ulong)words[(int)Cpu80186JitConstants.Word.ModRm] << Cpu80186JitConstants.ModRmKeyShift;
            if (stage is Cpu80186JitConstants.Stage.Shift or Cpu80186JitConstants.Stage.Enter or Cpu80186JitConstants.Stage.Radix)
                mode |= (ulong)words[(int)Cpu80186JitConstants.Word.AcquiredCount] << Cpu80186JitConstants.CountKeyShift;
            return mode;
        }
    }

    private Dynarec.Key ExportPortable80186()
    {
        uint[] words = Portable80186Words;
        for (int i = 0; i < _registers.Length; i++) words[(int)Cpu80186JitConstants.Word.Ax + i] = _registers[i];
        for (int i = 0; i < _segments.Length; i++) words[(int)Cpu80186JitConstants.Word.Es + i] = _segments[i];
        words[(int)Cpu80186JitConstants.Word.Ip] = unchecked((uint)IP);
        words[(int)Cpu80186JitConstants.Word.Flags] = unchecked((uint)_flags);
        words[(int)Cpu80186JitConstants.Word.Start] = unchecked((uint)_start);
        words[(int)Cpu80186JitConstants.Word.SegmentOverride] = unchecked((uint)_segmentOverride);
        words[(int)Cpu80186JitConstants.Word.Repeat] = unchecked((uint)_repeat);
        words[(int)Cpu80186JitConstants.Word.Halted] = _halted ? 1u : 0u;
        words[(int)Cpu80186JitConstants.Word.InterruptDelay] = unchecked((uint)_interruptDelay);
        words[(int)Cpu80186JitConstants.Word.SuppressSingleStep] = _suppressSingleStep ? 1u : 0u;
        words[(int)Cpu80186JitConstants.Word.EnteredInterrupt] = _enteredInterrupt ? 1u : 0u;
        words[(int)Cpu80186JitConstants.Word.RepeatContinuation] = _repeatContinuation ? 1u : 0u;
        words[(int)Cpu80186JitConstants.Word.ContinuingRepeat] = _continuingRepeat ? 1u : 0u;
        words[(int)Cpu80186JitConstants.Word.RepeatStart] = unchecked((uint)_repeatStart);
        words[(int)Cpu80186JitConstants.Word.RepeatSegment] = unchecked((uint)_repeatSegment);
        words[(int)Cpu80186JitConstants.Word.SuspendedOpcode] = unchecked((uint)_suspendedOpcode);
        words[(int)Cpu80186JitConstants.Word.SuspendedEnd] = unchecked((uint)_suspendedEnd);
        words[(int)Cpu80186JitConstants.Word.SuspendedSegmentOverride] = unchecked((uint)_suspendedSegmentOverride);
        words[(int)Cpu80186JitConstants.Word.SuspendedRepeat] = unchecked((uint)_suspendedRepeat);
        words[(int)Cpu80186JitConstants.Word.Waiting] = _waiting ? 1u : 0u;
        words[(int)Cpu80186JitConstants.Word.PrefixPending] = _prefixPending ? 1u : 0u;
        words[(int)Cpu80186JitConstants.Word.PrefixTrace] = _prefixTrace ? 1u : 0u;
        words[(int)Cpu80186JitConstants.Word.LockPrefix] = _lockPrefix ? 1u : 0u;
        words[(int)Cpu80186JitConstants.Word.RepeatBusLock] = _repeatBusLock ? 1u : 0u;
        words[(int)Cpu80186JitConstants.Word.InterruptStatus] = unchecked((uint)_interruptStatus);
        words[(int)Cpu80186JitConstants.Word.PeripheralRelocation] = unchecked((uint)_peripheralRelocation);
        words[(int)Cpu80186JitConstants.Word.CoprocessorBusy] = CoprocessorBusy ? 1u : 0u;
        ulong mode = Portable80186Mode;
        int modeWord = Cpu80186JitConstants.ModeOffset / sizeof(uint);
        words[modeWord] = (uint)mode;
        words[modeWord + 1] = (uint)(mode >> Cpu80186JitConstants.StateBits);
        int variantWord = Cpu80186JitConstants.VariantOffset / sizeof(uint);
        words[variantWord] = _segments[Constants.Cpu80186Constants.Cs];
        words[variantWord + 1] = 0;
        return new(IP, mode, _segments[Constants.Cpu80186Constants.Cs]);
    }

    private void ImportPortable80186()
    {
        uint[] words = Portable80186Words;
        for (int i = 0; i < _registers.Length; i++) _registers[i] = (ushort)words[(int)Cpu80186JitConstants.Word.Ax + i];
        for (int i = 0; i < _segments.Length; i++) _segments[i] = (ushort)words[(int)Cpu80186JitConstants.Word.Es + i];
        IP = unchecked((ushort)words[(int)Cpu80186JitConstants.Word.Ip]);
        _flags = unchecked((ushort)words[(int)Cpu80186JitConstants.Word.Flags]);
        _start = unchecked((ushort)words[(int)Cpu80186JitConstants.Word.Start]);
        _segmentOverride = unchecked((int)words[(int)Cpu80186JitConstants.Word.SegmentOverride]);
        _repeat = unchecked((byte)words[(int)Cpu80186JitConstants.Word.Repeat]);
        _halted = words[(int)Cpu80186JitConstants.Word.Halted] != 0;
        _interruptDelay = unchecked((int)words[(int)Cpu80186JitConstants.Word.InterruptDelay]);
        _suppressSingleStep = words[(int)Cpu80186JitConstants.Word.SuppressSingleStep] != 0;
        _enteredInterrupt = words[(int)Cpu80186JitConstants.Word.EnteredInterrupt] != 0;
        _repeatContinuation = words[(int)Cpu80186JitConstants.Word.RepeatContinuation] != 0;
        _continuingRepeat = words[(int)Cpu80186JitConstants.Word.ContinuingRepeat] != 0;
        _repeatStart = unchecked((ushort)words[(int)Cpu80186JitConstants.Word.RepeatStart]);
        _repeatSegment = unchecked((ushort)words[(int)Cpu80186JitConstants.Word.RepeatSegment]);
        _suspendedOpcode = unchecked((byte)words[(int)Cpu80186JitConstants.Word.SuspendedOpcode]);
        _suspendedEnd = unchecked((ushort)words[(int)Cpu80186JitConstants.Word.SuspendedEnd]);
        _suspendedSegmentOverride = unchecked((int)words[(int)Cpu80186JitConstants.Word.SuspendedSegmentOverride]);
        _suspendedRepeat = unchecked((byte)words[(int)Cpu80186JitConstants.Word.SuspendedRepeat]);
        _waiting = words[(int)Cpu80186JitConstants.Word.Waiting] != 0;
        _prefixPending = words[(int)Cpu80186JitConstants.Word.PrefixPending] != 0;
        _prefixTrace = words[(int)Cpu80186JitConstants.Word.PrefixTrace] != 0;
        _lockPrefix = words[(int)Cpu80186JitConstants.Word.LockPrefix] != 0;
        _repeatBusLock = words[(int)Cpu80186JitConstants.Word.RepeatBusLock] != 0;
        _interruptStatus = unchecked((ushort)words[(int)Cpu80186JitConstants.Word.InterruptStatus]);
        _peripheralRelocation = unchecked((ushort)words[(int)Cpu80186JitConstants.Word.PeripheralRelocation]);
    }

    private byte FetchPortable80186()
    {
        if (_portable80186Replay && _portable80186ReplayIndex < _portable80186FetchCount)
            return _portable80186FetchHistory![_portable80186ReplayIndex++];
        byte value = FetchPrefetched();
        if (!_portable80186Replay && _portable80186Words is { } words
            && words[(int)Cpu80186JitConstants.Word.Recording] != 0)
        {
            byte[] history = _portable80186FetchHistory
                ??= new byte[Cpu80186JitConstants.FetchHistoryCapacity];
            if (_portable80186FetchCount >= history.Length)
                throw new InvalidOperationException(Cpu80186JitConstants.StateError);
            history[_portable80186FetchCount++] = value;
        }
        return value;
    }

    private void AbandonPortable80186()
    {
        if (_portable80186Words is { } words)
        {
            words[(int)Cpu80186JitConstants.Word.Continuation] = (uint)Cpu80186JitConstants.Stage.Boundary;
            words[(int)Cpu80186JitConstants.Word.Recording] = 0;
            words[(int)Cpu80186JitConstants.Word.ExecutionPrepared] = 0;
        }
        _portable80186FetchCount = _portable80186ReplayIndex = 0;
        _portable80186Replay = false;
    }
}
