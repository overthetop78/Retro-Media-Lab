using Cpu80186CompilationConstants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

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
        => _portable80186Words ??= GC.AllocateArray<uint>(Cpu80186CompilationConstants.StateWords, pinned: true);

    private ulong Portable80186Mode
    {
        get
        {
            uint[] words = Portable80186Words;
            Cpu80186CompilationConstants.Stage stage = (Cpu80186CompilationConstants.Stage)words[(int)Cpu80186CompilationConstants.Word.Continuation];
            ulong mode = (uint)stage;
            if (stage is not (Cpu80186CompilationConstants.Stage.Boundary or Cpu80186CompilationConstants.Stage.FetchOpcode))
                mode |= (ulong)words[(int)Cpu80186CompilationConstants.Word.Opcode] << Cpu80186CompilationConstants.OpcodeKeyShift;
            if (stage is Cpu80186CompilationConstants.Stage.ModRm or Cpu80186CompilationConstants.Stage.Shift)
                mode |= (ulong)words[(int)Cpu80186CompilationConstants.Word.ModRm] << Cpu80186CompilationConstants.ModRmKeyShift;
            if (stage is Cpu80186CompilationConstants.Stage.Shift or Cpu80186CompilationConstants.Stage.Enter or Cpu80186CompilationConstants.Stage.Radix)
                mode |= (ulong)words[(int)Cpu80186CompilationConstants.Word.AcquiredCount] << Cpu80186CompilationConstants.CountKeyShift;
            return mode;
        }
    }

    private Dynarec.TranslationLocation ExportPortable80186()
    {
        uint[] words = Portable80186Words;
        for (int i = 0; i < _registers.Length; i++) words[(int)Cpu80186CompilationConstants.Word.Ax + i] = _registers[i];
        for (int i = 0; i < _segments.Length; i++) words[(int)Cpu80186CompilationConstants.Word.Es + i] = _segments[i];
        words[(int)Cpu80186CompilationConstants.Word.Ip] = unchecked((uint)IP);
        words[(int)Cpu80186CompilationConstants.Word.Flags] = unchecked((uint)_flags);
        words[(int)Cpu80186CompilationConstants.Word.Start] = unchecked((uint)_start);
        words[(int)Cpu80186CompilationConstants.Word.SegmentOverride] = unchecked((uint)_segmentOverride);
        words[(int)Cpu80186CompilationConstants.Word.Repeat] = unchecked((uint)_repeat);
        words[(int)Cpu80186CompilationConstants.Word.Halted] = _halted ? 1u : 0u;
        words[(int)Cpu80186CompilationConstants.Word.InterruptDelay] = unchecked((uint)_interruptDelay);
        words[(int)Cpu80186CompilationConstants.Word.SuppressSingleStep] = _suppressSingleStep ? 1u : 0u;
        words[(int)Cpu80186CompilationConstants.Word.EnteredInterrupt] = _enteredInterrupt ? 1u : 0u;
        words[(int)Cpu80186CompilationConstants.Word.RepeatContinuation] = _repeatContinuation ? 1u : 0u;
        words[(int)Cpu80186CompilationConstants.Word.ContinuingRepeat] = _continuingRepeat ? 1u : 0u;
        words[(int)Cpu80186CompilationConstants.Word.RepeatStart] = unchecked((uint)_repeatStart);
        words[(int)Cpu80186CompilationConstants.Word.RepeatSegment] = unchecked((uint)_repeatSegment);
        words[(int)Cpu80186CompilationConstants.Word.SuspendedOpcode] = unchecked((uint)_suspendedOpcode);
        words[(int)Cpu80186CompilationConstants.Word.SuspendedEnd] = unchecked((uint)_suspendedEnd);
        words[(int)Cpu80186CompilationConstants.Word.SuspendedSegmentOverride] = unchecked((uint)_suspendedSegmentOverride);
        words[(int)Cpu80186CompilationConstants.Word.SuspendedRepeat] = unchecked((uint)_suspendedRepeat);
        words[(int)Cpu80186CompilationConstants.Word.Waiting] = _waiting ? 1u : 0u;
        words[(int)Cpu80186CompilationConstants.Word.PrefixPending] = _prefixPending ? 1u : 0u;
        words[(int)Cpu80186CompilationConstants.Word.PrefixTrace] = _prefixTrace ? 1u : 0u;
        words[(int)Cpu80186CompilationConstants.Word.LockPrefix] = _lockPrefix ? 1u : 0u;
        words[(int)Cpu80186CompilationConstants.Word.RepeatBusLock] = _repeatBusLock ? 1u : 0u;
        words[(int)Cpu80186CompilationConstants.Word.InterruptStatus] = unchecked((uint)_interruptStatus);
        words[(int)Cpu80186CompilationConstants.Word.PeripheralRelocation] = unchecked((uint)_peripheralRelocation);
        words[(int)Cpu80186CompilationConstants.Word.CoprocessorBusy] = CoprocessorBusy ? 1u : 0u;
        return PublishPortable80186Location();
    }

    private Dynarec.TranslationLocation PublishPortable80186Location()
    {
        uint[] words = Portable80186Words;
        ulong mode = Portable80186Mode;
        int modeWord = Cpu80186CompilationConstants.ModeOffset / sizeof(uint);
        words[modeWord] = (uint)mode;
        words[modeWord + 1] = (uint)(mode >> Cpu80186CompilationConstants.StateBits);
        int variantWord = Cpu80186CompilationConstants.VariantOffset / sizeof(uint);
        words[variantWord] = unchecked((ushort)words[(int)Cpu80186CompilationConstants.Word.Cs]);
        words[variantWord + 1] = 0;
        return new(unchecked((ushort)words[(int)Cpu80186CompilationConstants.Word.Ip]), mode, unchecked((ushort)words[(int)Cpu80186CompilationConstants.Word.Cs]), 0);
    }

    private void ImportPortable80186()
    {
        uint[] words = Portable80186Words;
        for (int i = 0; i < _registers.Length; i++) _registers[i] = (ushort)words[(int)Cpu80186CompilationConstants.Word.Ax + i];
        for (int i = 0; i < _segments.Length; i++) _segments[i] = (ushort)words[(int)Cpu80186CompilationConstants.Word.Es + i];
        IP = unchecked((ushort)words[(int)Cpu80186CompilationConstants.Word.Ip]);
        _flags = unchecked((ushort)words[(int)Cpu80186CompilationConstants.Word.Flags]);
        _start = unchecked((ushort)words[(int)Cpu80186CompilationConstants.Word.Start]);
        _segmentOverride = unchecked((int)words[(int)Cpu80186CompilationConstants.Word.SegmentOverride]);
        _repeat = unchecked((byte)words[(int)Cpu80186CompilationConstants.Word.Repeat]);
        _halted = words[(int)Cpu80186CompilationConstants.Word.Halted] != 0;
        _interruptDelay = unchecked((int)words[(int)Cpu80186CompilationConstants.Word.InterruptDelay]);
        _suppressSingleStep = words[(int)Cpu80186CompilationConstants.Word.SuppressSingleStep] != 0;
        _enteredInterrupt = words[(int)Cpu80186CompilationConstants.Word.EnteredInterrupt] != 0;
        _repeatContinuation = words[(int)Cpu80186CompilationConstants.Word.RepeatContinuation] != 0;
        _continuingRepeat = words[(int)Cpu80186CompilationConstants.Word.ContinuingRepeat] != 0;
        _repeatStart = unchecked((ushort)words[(int)Cpu80186CompilationConstants.Word.RepeatStart]);
        _repeatSegment = unchecked((ushort)words[(int)Cpu80186CompilationConstants.Word.RepeatSegment]);
        _suspendedOpcode = unchecked((byte)words[(int)Cpu80186CompilationConstants.Word.SuspendedOpcode]);
        _suspendedEnd = unchecked((ushort)words[(int)Cpu80186CompilationConstants.Word.SuspendedEnd]);
        _suspendedSegmentOverride = unchecked((int)words[(int)Cpu80186CompilationConstants.Word.SuspendedSegmentOverride]);
        _suspendedRepeat = unchecked((byte)words[(int)Cpu80186CompilationConstants.Word.SuspendedRepeat]);
        _waiting = words[(int)Cpu80186CompilationConstants.Word.Waiting] != 0;
        _prefixPending = words[(int)Cpu80186CompilationConstants.Word.PrefixPending] != 0;
        _prefixTrace = words[(int)Cpu80186CompilationConstants.Word.PrefixTrace] != 0;
        _lockPrefix = words[(int)Cpu80186CompilationConstants.Word.LockPrefix] != 0;
        _repeatBusLock = words[(int)Cpu80186CompilationConstants.Word.RepeatBusLock] != 0;
        _interruptStatus = unchecked((ushort)words[(int)Cpu80186CompilationConstants.Word.InterruptStatus]);
        _peripheralRelocation = unchecked((ushort)words[(int)Cpu80186CompilationConstants.Word.PeripheralRelocation]);
    }

    private byte FetchPortable80186()
    {
        if (_portable80186Replay && _portable80186ReplayIndex < _portable80186FetchCount)
            return _portable80186FetchHistory![_portable80186ReplayIndex++];
        byte value = FetchPrefetched();
        if (!_portable80186Replay && _portable80186Words is { } words
            && words[(int)Cpu80186CompilationConstants.Word.Recording] != 0)
        {
            byte[] history = _portable80186FetchHistory
                ??= new byte[Cpu80186CompilationConstants.FetchHistoryCapacity];
            if (_portable80186FetchCount >= history.Length)
                throw new InvalidOperationException(Cpu80186CompilationConstants.StateError);
            history[_portable80186FetchCount++] = value;
        }
        return value;
    }

    private void AbandonPortable80186()
    {
        if (_portable80186Words is { } words)
        {
            words[(int)Cpu80186CompilationConstants.Word.Continuation] = (uint)Cpu80186CompilationConstants.Stage.Boundary;
            words[(int)Cpu80186CompilationConstants.Word.Recording] = 0;
            words[(int)Cpu80186CompilationConstants.Word.ExecutionPrepared] = 0;
        }
        _portable80186FetchCount = _portable80186ReplayIndex = 0;
        _portable80186Replay = false;
    }
}
