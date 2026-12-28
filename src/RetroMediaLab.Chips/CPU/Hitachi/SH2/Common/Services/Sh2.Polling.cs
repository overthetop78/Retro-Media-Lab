using System.Runtime.InteropServices;
using System.Threading;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using InstructionKind = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Enums.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;

internal partial class Sh2<TBus> where TBus : ISh2Bus
{
    // A turn returns to its entry word. Both NOPs (if present) and every wait
    // must be accounted for without fetching a device or filling a cache line.
    private bool TryRunIdleBranch(in FetchWindow fetch, uint address, ushort first)
    {
        if (!AccelerateIdleLoops || _branch != 0 || !_deferClockUpdates || ObserveInstructions
            || InterruptReady || Volatile.Read(ref _executionRequests) != 0
            || _busDeadline <= Cycles || Cycles >= _executionEnd || fetch.Memory.IsEmpty
            || fetch.Version != _bus.FetchMapVersion) return false;

        int words = first == Sh2ExecutionConstants.BranchToSelf ? 2 : 3;
        uint target = first == Sh2ExecutionConstants.BranchToPrevious
            ? unchecked(address - sizeof(ushort)) : address;
        uint offset = unchecked(target - fetch.Start);
        if ((ulong)offset + (uint)(words * sizeof(ushort)) > (uint)fetch.Memory.Length) return false;
        ReadOnlySpan<byte> code = fetch.Memory.Span[(int)offset..];
        if (first == Sh2ExecutionConstants.Nop
            && Word(code[sizeof(ushort)..], fetch.NativeWords) != Sh2ExecutionConstants.BranchToPrevious)
            return false;
        int clocks = words + Sh2ExecutionConstants.DelayedBranchExtraClocks;
        if (!fetch.NativeWords && (_bus is not ISh2NativeIdleBus idle
            || !idle.TryGetNativeIdleClocks(target, words, out clocks) || clocks <= 0))
            return false;
        ulong available = Math.Min(_executionEnd - Cycles, _busDeadline - Cycles - 1);
        if (available < (uint)clocks) return false;
        if (Word(code[((words - 1) * sizeof(ushort))..], fetch.NativeWords) != Sh2ExecutionConstants.Nop
            || (first == Sh2ExecutionConstants.BranchToPrevious
                && Word(code, fetch.NativeWords) != Sh2ExecutionConstants.Nop))
            return false;

        PPC = unchecked(target + Sh2CompilationConstants.PcAdvance);
        step(checked((int)(available - available % (uint)clocks)));
        return true;

        static ushort Word(ReadOnlySpan<byte> word, bool native)
            => native ? BitConverter.ToUInt16(word)
                : System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(word);
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private bool TryRunWaitLoop(in FetchWindow fetch, uint address, ushort load)
    {
        if (load is Sh2ExecutionConstants.BranchToSelf or Sh2ExecutionConstants.BranchToPrevious
            || (load == Sh2ExecutionConstants.Nop && _branch == 0))
            return TryRunIdleBranch(in fetch, address, load);
        if (!fetch.NativeWords) return false;
        InstructionKind kind = Sh2InstructionSet.Decode(load);
        return kind is InstructionKind.Movblg or InstructionKind.Movbl
            && TryRunPollingLoop(in fetch, address, load, kind);
    }

    // A read, a test and a backward conditional branch. Only complete turns
    // are folded. The first turn reaching a device event runs normally.
    private bool TryRunPollingLoop(in FetchWindow fetch, uint address, ushort load, InstructionKind loadKind)
    {
        if (!AccelerateIdleLoops || _branch != 0 || !_deferClockUpdates ||
            Volatile.Read(ref _executionRequests) != 0 || InterruptReady || ObserveInstructions)
            return false;
        int offset = (int)(address - fetch.Start);
        ReadOnlySpan<ushort> code = MemoryMarshal.Cast<byte, ushort>(fetch.Memory.Span[offset..]);
        if (code.Length < 3) return false;

        ushort branchWord = code[2];
        // The branch at address + 4 is relative to address + 8, in words.
        if (unchecked((sbyte)branchWord) != -4) return false;
        InstructionKind branch = Sh2InstructionSet.Decode(branchWord);
        if (branch is not (InstructionKind.Bt or InstructionKind.Bf or InstructionKind.Bts or InstructionKind.Bfs))
            return false;
        bool delayed = branch is InstructionKind.Bts or InstructionKind.Bfs;
        int clocks = delayed ? Sh2ExecutionConstants.DelayedPollClocks : Sh2ExecutionConstants.PollClocks;
        if (_busDeadline <= Cycles || Cycles >= _executionEnd) return false;
        ulong available = Math.Min(_executionEnd - Cycles, _busDeadline - Cycles - 1);
        if (available < (uint)clocks) return false;

        bool indexed = loadKind == InstructionKind.Movblg;
        int source = indexed ? -1 : (load >> 4) & 15;
        int destination = indexed ? 0 : (load >> 8) & 15;
        if (source == destination) return false;
        int n = (code[1] >> 8) & 15, m = (code[1] >> 4) & 15;
        InstructionKind test = Sh2InstructionSet.Decode(code[1]);
        if (n != destination || test is not (InstructionKind.Tst or InstructionKind.Cmppz)) return false;

        int counter = -1;
        if (delayed)
        {
            if (code.Length < 4) return false;
            InstructionKind slot = Sh2InstructionSet.Decode(code[3]);
            if (slot == InstructionKind.Addi)
            {
                counter = (code[3] >> 8) & 15;
                if (counter == source || counter == destination || (test == InstructionKind.Tst && counter == m))
                    return false;
            }
            else if (slot != InstructionKind.Nop) return false;
        }

        uint dataAddress = indexed ? unchecked(GBR + (byte)load) : R[source];
        if (!_bus.TryPeekStableByte(dataAddress, out byte data)) return false;
        uint value = unchecked((uint)(sbyte)data);
        bool flag = test == InstructionKind.Cmppz ? unchecked((int)value) >= 0
            : (value & (m == destination ? value : R[m])) == 0;
        if (flag != (branch is InstructionKind.Bt or InstructionKind.Bts)) return false;

        uint turns = (uint)(available / (uint)clocks);
        R[destination] = value;
        SR.T = B(flag);
        PPC = PC;
        if (counter >= 0)
            R[counter] = unchecked(R[counter] + turns * (uint)(sbyte)code[3]);
        step(checked((int)(turns * clocks)));
        return true;
    }
}
