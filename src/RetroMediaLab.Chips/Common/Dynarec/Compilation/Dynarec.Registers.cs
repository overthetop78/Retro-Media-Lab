using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal readonly record struct ValueLocation(int Register, int SpillOffset)
    {
        internal bool IsSpilled => Register == Limits.NoIndex;
    }

    internal sealed class RegisterAllocation
    {
        private readonly ValueLocation[] _locations;
        private readonly Dictionary<(int Block, int Instruction), Value[]> _callLive = [];
        internal ReadOnlySpan<Value> CallLive(int block, int instruction)
            => _callLive.TryGetValue((block, instruction), out Value[]? values)
                ? values : ReadOnlySpan<Value>.Empty;
        internal int SpillBytes { get; }
        internal ulong UsedGeneral { get; }
        internal ulong UsedVector { get; }
        internal ValueLocation this[Value value] => _locations[value.Id];

        internal RegisterAllocation(IrRegion region, ControlFlow flow,
            ReadOnlySpan<int> generalRegisters, ReadOnlySpan<int> vectorRegisters,
            ulong reservedGeneral, ulong reservedVector, bool general64 = true)
        {
            int values = region.Types.Length;
            int count = region.Blocks.Length;
            var incoming = Sets(count);
            var outgoing = Sets(count);
            var interference = Sets(values);
            var constants = new bool[values];
            foreach (IrBlock block in region.Blocks)
                foreach (IrInstruction instruction in block.Instructions)
                    if (instruction.Op == IrOp.Constant)
                        constants[instruction.Result.Id] = true;
            // SSA conflicts are added at instruction and phi definitions below.

            // Phi operands are read on their incoming edge, not in the successor.
            bool changed;
            do
            {
                changed = false;
                for (int b = count - 1; b >= 0; b--)
                {
                    var next = new HashSet<int>();
                    Terminal end = region.Blocks[b].Terminal;
                    if (end.Kind != TerminalKind.Exit) Successor(end.Taken);
                    if (end.Kind == TerminalKind.Branch) Successor(end.NotTaken);
                    var live = new HashSet<int>(next);
                    TerminalUses(region, end, live);
                    ReadOnlySpan<IrInstruction> instructions = region.Blocks[b].Instructions;
                    for (int i = instructions.Length - 1; i >= 0; i--)
                    {
                        IrInstruction instruction = instructions[i];
                        AfterExitUses(region, instruction, live);
                        if (!instruction.Result.IsNone) live.Remove(instruction.Result.Id);
                        Add(instruction.A, live);
                        Add(instruction.B, live);
                        Add(instruction.C, live);
                        InstructionExitUses(region, instruction, live);
                    }
                    foreach (Phi phi in region.Blocks[b].Phis) live.Remove(phi.Result.Id);
                    if (!next.SetEquals(outgoing[b]) || !live.SetEquals(incoming[b]))
                    {
                        outgoing[b] = next;
                        incoming[b] = live;
                        changed = true;
                    }

                    void Successor(int successor)
                    {
                        next.UnionWith(incoming[successor]);
                        foreach (Phi phi in region.Blocks[successor].Phis)
                            foreach (PhiInput input in phi.Inputs)
                                if (input.Predecessor == b) next.Add(input.Value.Id);
                    }
                }
            } while (changed);

            for (int b = 0; b < count; b++)
            {
                var live = new HashSet<int>(outgoing[b]);
                TerminalUses(region, region.Blocks[b].Terminal, live);
                // Each definition conflicts with the values live after it.
                ReadOnlySpan<IrInstruction> instructions = region.Blocks[b].Instructions;
                for (int i = instructions.Length - 1; i >= 0; i--)
                {
                    IrInstruction instruction = instructions[i];
                    AfterExitUses(region, instruction, live);
                    if (instruction.Op is IrOp.Service or IrOp.LoadMemory or IrOp.StoreMemory)
                    {
                        var preserved = new List<Value>();
                        foreach (int value in live)
                            if (!constants[value] &&
                                (instruction.Result.IsNone || value != instruction.Result.Id))
                                preserved.Add(new(value, region.Types[value]));
                        _callLive.Add((b, i), preserved.ToArray());
                    }
                    if (!instruction.Result.IsNone)
                    {
                        int definition = instruction.Result.Id;
                        foreach (int other in live) Conflict(definition, other);
                        live.Remove(definition);
                    }
                    Add(instruction.A, live);
                    Add(instruction.B, live);
                    Add(instruction.C, live);
                    InstructionExitUses(region, instruction, live);
                    // Each definition conflicts with the values live after it.
                }
                foreach (Phi phi in region.Blocks[b].Phis)
                    foreach (int other in live) Conflict(phi.Result.Id, other);
            }

            int[] general = ValidatePool(generalRegisters, reservedGeneral);
            int[] vector = ValidatePool(vectorRegisters, reservedVector);
            var candidates = new List<int>();
            foreach (IrBlock block in region.Blocks)
            {
                foreach (Phi phi in block.Phis) candidates.Add(phi.Result.Id);
                foreach (IrInstruction instruction in block.Instructions)
                    if (!instruction.Result.IsNone && instruction.Op != IrOp.Constant)
                        candidates.Add(instruction.Result.Id);
            }
            int[] order = candidates.ToArray();
            Array.Sort(order, (a, b) =>
            {
                int degree = interference[b].Count.CompareTo(interference[a].Count);
                return degree != 0 ? degree : a.CompareTo(b);
            });
            _locations = new ValueLocation[values];
            Array.Fill(_locations, new ValueLocation(Limits.NoIndex, Limits.NoIndex));
            int spillBytes = 0;
            ulong usedGeneral = 0, usedVector = 0;
            foreach (int value in order)
            {
                bool vectorValue = IsVector(region.Types[value]);
                int[] pool = vectorValue ? vector : !general64 && region.Types[value] == DataType.I64 ? [] : general;
                ulong occupied = 0;
                foreach (int neighbor in interference[value])
                {
                    ValueLocation location = _locations[neighbor];
                    if (location.Register >= 0)
                        occupied |= 1UL << location.Register;
                }
                int selected = Limits.NoIndex;
                foreach (int register in pool)
                    if ((occupied & (1UL << register)) == 0)
                    {
                        selected = register;
                        break;
                    }
                if (selected >= 0)
                {
                    _locations[value] = new(selected, Limits.NoIndex);
                    if (vectorValue) usedVector |= 1UL << selected;
                    else usedGeneral |= 1UL << selected;
                }
                else
                {
                    int bytes = Bytes(region.Types[value]);
                    spillBytes = HostAbi.Align(spillBytes, bytes);
                    _locations[value] = new(Limits.NoIndex, spillBytes);
                    spillBytes = checked(spillBytes + bytes);
                }
            }
            SpillBytes = HostAbi.Align(spillBytes, Limits.StackAlignment);
            UsedGeneral = usedGeneral;
            UsedVector = usedVector;

            // Liveness includes all exit-map uses; phi results are defined together at block entry.
            void Conflict(int a, int b)
            {
                if (a == b || constants[a] || constants[b] ||
                    IsVector(region.Types[a]) != IsVector(region.Types[b])) return;
                interference[a].Add(b);
                interference[b].Add(a);
            }
        }

        private static bool IsVector(DataType type)
            => type is DataType.F32 or DataType.F64 or DataType.V128;

        private static HashSet<int>[] Sets(int count)
        {
            var sets = new HashSet<int>[count];
            for (int i = 0; i < count; i++) sets[i] = [];
            return sets;
        }

        private static void Add(Value value, HashSet<int> live)
        {
            if (!value.IsNone) live.Add(value.Id);
        }

        private static void InstructionExitUses(IrRegion region,
            IrInstruction instruction, HashSet<int> live)
        {
            if (instruction.Op is IrOp.Guard or IrOp.BudgetGuard)
                ExitUses(region.Exits[instruction.Auxiliary], live);
            if (instruction.Op == IrOp.Service)
            {
                ServiceCallSite call = region.Calls[instruction.Auxiliary];
                foreach (Value argument in call.Arguments) Add(argument, live);
                ExitUses(region.Exits[call.FaultExitMap], live);
            }
            if (instruction.Op is IrOp.LoadMemory or IrOp.StoreMemory)
                ExitUses(region.Exits[(int)instruction.Immediate], live);
        }

        private static void TerminalUses(IrRegion region, Terminal end, HashSet<int> live)
        {
            if (end.Kind == TerminalKind.Branch) Add(end.Condition, live);
            if (end.Kind == TerminalKind.Exit) ExitUses(region.Exits[end.ExitMap], live);
        }

        private static void AfterExitUses(IrRegion region, IrInstruction instruction, HashSet<int> live)
        {
            if (instruction.Op == IrOp.Service)
            {
                ServiceCallSite call = region.Calls[instruction.Auxiliary];
                ExitUses(region.Exits[call.FaultExitMap], live);
                ExitUses(region.Exits[call.SuccessExitMap], live);
            }
            if (instruction.Op is IrOp.LoadMemory or IrOp.StoreMemory)
            {
                ExitUses(region.Exits[(int)instruction.Immediate], live);
                ExitUses(region.Exits[(int)instruction.High], live);
            }
        }

        private static void ExitUses(ExitMap map, HashSet<int> live)
        {
            foreach (StateBinding binding in map.Bindings) Add(binding.Value, live);
            foreach (LocationBinding binding in map.LocationValues) Add(binding.Value, live);
        }

        private static int[] ValidatePool(ReadOnlySpan<int> pool, ulong reserved)
        {
            ulong seen = reserved;
            foreach (int register in pool)
            {
                if ((uint)register >= Limits.AddressBits ||
                    (seen & (1UL << register)) != 0)
                    throw Errors.Create(ErrorCode.Layout);
                seen |= 1UL << register;
            }
            return pool.ToArray();
        }
    }
    internal readonly record struct SavedRegister(bool Vector, int Register, int Offset);

    internal sealed class CallPreservation
    {
        private readonly Dictionary<(int Block, int Instruction), SavedRegister[]> _calls = [];
        internal int CopyScratchOffset { get; }
        internal int MemoryBufferOffset { get; }
        internal int SpillBytes { get; }
        internal ReadOnlySpan<SavedRegister> At(int block, int instruction)
            => _calls.TryGetValue((block, instruction), out SavedRegister[]? registers)
                ? registers : ReadOnlySpan<SavedRegister>.Empty;

        internal CallPreservation(IrRegion region, RegisterAllocation allocation, HostAbi abi)
        {
            CopyScratchOffset = HostAbi.Align(allocation.SpillBytes, Limits.CopyScratchBytes);
            MemoryBufferOffset = checked(CopyScratchOffset + Limits.CopyScratchBytes);
            int offset = checked(MemoryBufferOffset + Limits.CopyScratchBytes);
            var slots = new Dictionary<(bool Vector, int Register), int>();
            for (int b = 0; b < region.Blocks.Length; b++)
                for (int i = 0; i < region.Blocks[b].Instructions.Length; i++)
                {
                    if (region.Blocks[b].Instructions[i].Op is not
                        (IrOp.Service or IrOp.LoadMemory or IrOp.StoreMemory)) continue;
                    var saved = new List<SavedRegister>();
                    var seen = new HashSet<(bool Vector, int Register)>();
                    foreach (Value value in allocation.CallLive(b, i))
                    {
                        ValueLocation location = allocation[value];
                        if (location.IsSpilled) continue;
                        bool vector = value.Type is DataType.F32 or DataType.F64 or DataType.V128;
                        ulong mask = vector ? abi.VectorSaveMask : abi.GeneralSaveMask;
                        if ((mask & (1UL << location.Register)) != 0 &&
                            (!vector || abi.PreservedVectorBytes >= Bytes(value.Type))) continue;
                        var key = (vector, location.Register);
                        if (!seen.Add(key)) continue;
                        if (!slots.TryGetValue(key, out int slot))
                        {
                            int bytes = vector ? Limits.CopyScratchBytes : abi.PointerBytes;
                            offset = HostAbi.Align(offset, bytes);
                            slot = offset;
                            offset = checked(offset + bytes);
                            slots.Add(key, slot);
                        }
                        saved.Add(new(vector, location.Register, slot));
                    }
                    if (saved.Count != 0) _calls.Add((b, i), saved.ToArray());
                }
            SpillBytes = HostAbi.Align(offset, Limits.StorageAlignmentBytes);
        }
    }

}
