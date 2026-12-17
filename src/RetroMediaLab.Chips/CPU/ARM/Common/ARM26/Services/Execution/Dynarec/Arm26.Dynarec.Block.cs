using System.Runtime.CompilerServices;
using RetroMediaLab.Chips.Common.Dynarec;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using D = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26DynarecConstants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private enum BlockStart { Mismatch, Exception, Skipped, Execute }
    private delegate bool CompiledBlock(CpuArm26 cpu, Func<bool> canContinue);
    private struct BlockEntry
    {
        internal uint Address;
        internal int Hits;
        internal CompiledBlock? Code;
    }

    private BlockEntry[]? _blocks;
    private bool _blockCompilationUnavailable;

    /// <summary>Instructions fetched by translated blocks, including failed conditions.
    /// This host diagnostic is not part of an ARM context.</summary>
    public long CompiledInstructions { get; private set; }

    /// <summary>Runs until the host's instruction-boundary predicate becomes false.
    /// The predicate must not mutate or reenter this CPU.</summary>
    public void RunWhile(Func<bool> canContinue)
    {
        ArgumentNullException.ThrowIfNull(canContinue);
        if (!UseDynarec || _blockCompilationUnavailable ||
            !RuntimeFeature.IsDynamicCodeSupported || !RuntimeFeature.IsDynamicCodeCompiled)
        {
            while (canContinue()) ExecuteOneInterpreted();
            return;
        }

        // Reuse the supported host ABI inventory of Common/Dynarec.
        // CLR-generated blocks do not call the unmanaged per-opcode fragments.
        if (_blocks is null)
        {
            try { _ = Native.Platform.CallingConvention; }
            catch (PlatformNotSupportedException)
            {
                _blockCompilationUnavailable = true;
                while (canContinue()) ExecuteOneInterpreted();
                return;
            }
            _blocks = new BlockEntry[D.BlockCacheEntries];
        }

        while (canContinue())
        {
            if (_blockCompilationUnavailable)
            {
                ExecuteOneInterpreted();
                continue;
            }

            var address = _address;
            var index = (int)(unchecked((address / C.WordBytes) * D.HashMultiplier) >>
                (C.WordBits - D.BlockCacheBits));
            ref var entry = ref _blocks![index];
            if (entry.Hits == 0 || entry.Address != address)
                entry = new BlockEntry { Address = address, Hits = 1 };
            else if (entry.Code is { } block)
            {
                if (block(this, canContinue)) continue;

                // Only a PC/opcode mismatch invalidates code. No bus cycle was
                // performed for the mismatching instruction.
                entry = new BlockEntry { Address = address, Hits = 1 };
                if (canContinue()) ExecuteOneInterpreted();
                continue;
            }
            else if (entry.Hits < D.BlockCompileThreshold)
                entry.Hits++;

            if (entry.Hits == D.BlockCompileThreshold && _pipelineReady)
            {
                entry.Hits++; // Do not repeatedly compile a failed candidate.
                entry.Code = ObserveAndCompileBlock(address, canContinue);
                continue;
            }

            ExecuteOneInterpreted();
        }
    }

    private void ExecuteOneInterpreted()
    {
        if (TryBeginInstruction(out var instruction) && InstructionConditionPassed(instruction))
            Execute(instruction);
    }

    private CompiledBlock? ObserveAndCompileBlock(uint address, Func<bool> canContinue)
    {
        Span<uint> words = stackalloc uint[D.MaximumBlockInstructions];
        var count = 0;
        var expected = address;
        while (count < words.Length && canContinue() && _address == expected)
        {
            // Trace only instructions that have actually passed through the
            // architectural pipeline. Never read unexecuted words from memory.
            if (!TryBeginInstruction(out var instruction)) break;
            words[count++] = instruction;
            if (InstructionConditionPassed(instruction)) Execute(instruction);
            expected = (expected + C.WordBytes) & C.AddressMask;
            if (EndsTranslatedBlock(instruction)) break;
        }
        if (count == 0) return null;
        try { return CompileObservedBlock(address, words[..count]); }
        catch (NotSupportedException)
        {
            _blockCompilationUnavailable = true;
            return null;
        }
    }

    private static bool EndsTranslatedBlock(uint instruction)
    {
        var kind = (instruction >> C.InstructionClassShift) & C.InstructionClassMask;
        var rd = (instruction >> C.DestinationRegisterShift) & C.RegisterMask;
        if (kind >= C.InstructionClassBranch) return true;
        if (kind == C.InstructionClassBlockTransfer)
        {
            var list = instruction & C.RegisterListMask;
            return (instruction & C.Load) != 0 && (list == 0 || (list & C.EmptyRegisterList) != 0);
        }
        // Includes PSR transfers, writes to R15, and loads into R15.
        return rd == C.ProgramCounter;
    }

    private BlockStart BeginCompiledInstruction(uint address, uint instruction, uint conditionMask)
    {
        if (!_pipelineReady || _address != address || _pipeline[0] != instruction)
            return BlockStart.Mismatch;
        if (!TryBeginInstruction(out _)) return BlockStart.Exception;
        CompiledInstructions++;
        return conditionMask == ushort.MaxValue || (conditionMask & (1u << (int)(_status >> C.ConditionShift))) != 0
            ? BlockStart.Execute : BlockStart.Skipped;
    }

    private void CountDirectNativeInstruction() => NativeInstructions++;
}
