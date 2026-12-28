using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static partial class RegionOptimizer
    {
        // Each lowered block keeps one contiguous slice of its owner plus at most one comparison.
        private sealed class PredicateBlock(int id, int owner, int first = 0)
        {
            internal readonly int Id = id, Owner = owner, First = first;
            internal int Length;
            internal IrInstruction? Comparison;
            internal Terminal? End;
        }

        private static IrRegion LowerBooleanPredicates(IrRegion source)
        {
            var analysis = new PredicateAnalysis(source);
            bool needed = false;
            foreach (IrBlock block in source.Blocks)
            {
                int start = 0;
                for (int i = 0; i < block.Instructions.Length; i++)
                {
                    IrInstruction instruction = block.Instructions[i];
                    if (instruction.Op == IrOp.Guard) needed = true;
                    if (Barrier(instruction.Op)) start = i + 1;
                }
                if (block.Terminal.Kind == TerminalKind.Branch && Compound(block.Terminal.Condition, block.Id, start))
                    needed = true;
            }
            if (!needed) return source;
            var types = new List<DataType>(source.Types.Length);
            types.AddRange(source.Types);
            var blocks = new List<PredicateBlock>(source.Blocks.Length);
            foreach (IrBlock block in source.Blocks) blocks.Add(new(block.Id, block.Id));
            foreach (IrBlock original in source.Blocks)
            {
                PredicateBlock current = blocks[original.Id];
                int start = 0;
                for (int i = 0; i < original.Instructions.Length; i++)
                {
                    IrInstruction instruction = original.Instructions[i];
                    if (instruction.Op == IrOp.Guard)
                    {
                        PredicateBlock next = NewBlock(original.Id, i + 1), leave = NewBlock(original.Id);
                        Emit(instruction.A, current, next.Id, leave.Id, original.Id, start);
                        leave.End = new(TerminalKind.Exit, Limits.NoIndex, Limits.NoIndex, Value.None,
                            (ExitReason)instruction.Immediate, instruction.Auxiliary);
                        current = next;
                    }
                    else current.Length++;
                    if (Barrier(instruction.Op)) start = i + 1;
                }
                Terminal terminal = original.Terminal;
                if (terminal.Kind == TerminalKind.Branch && Compound(terminal.Condition, original.Id, start))
                    Emit(terminal.Condition, current, terminal.Taken, terminal.NotTaken, original.Id, start);
                else current.End = terminal;
            }
            var predecessors = new List<int>?[source.Blocks.Length];
            foreach (PredicateBlock block in blocks)
            {
                Terminal end = block.End ?? throw Errors.Create(ErrorCode.Graph);
                if (end.Kind != TerminalKind.Exit) Connect(block.Id, end.Taken);
                if (end.Kind == TerminalKind.Branch && end.NotTaken != end.Taken)
                    Connect(block.Id, end.NotTaken);
            }
            var result = new IrBlock[blocks.Count];
            IrInstruction[] scratch = [];
            foreach (PredicateBlock block in blocks)
            {
                IrBlock original = source.Blocks[block.Owner];
                Terminal end = block.End!.Value;
                if (block.Owner == block.Id && original.Phis.IsEmpty && block.Comparison is null &&
                    block.Length == original.Instructions.Length && end == original.Terminal)
                {
                    result[block.Id] = original;
                    continue;
                }
                Phi[] phis = [];
                if (block.Id == block.Owner && !original.Phis.IsEmpty)
                {
                    phis = new Phi[original.Phis.Length];
                    for (int i = 0; i < phis.Length; i++)
                    {
                        Phi phi = original.Phis[i];
                        var inputs = new List<PhiInput>();
                        foreach (int predecessor in predecessors[block.Id] ?? [])
                        {
                            int owner = blocks[predecessor].Owner;
                            bool found = false;
                            foreach (PhiInput input in phi.Inputs)
                                if (input.Predecessor == owner)
                                { inputs.Add(new(predecessor, input.Value)); found = true; break; }
                            if (!found) throw Errors.Create(ErrorCode.Graph);
                        }
                        phis[i] = new(phi.Result, CollectionsMarshal.AsSpan(inputs));
                    }
                }
                ReadOnlySpan<IrInstruction> slice = original.Instructions.Slice(block.First, block.Length);
                if (block.Comparison is { } comparison)
                {
                    if (scratch.Length <= block.Length) scratch = new IrInstruction[block.Length + 1];
                    slice.CopyTo(scratch);
                    scratch[block.Length] = comparison;
                    slice = scratch.AsSpan(0, block.Length + 1);
                }
                result[block.Id] = new(block.Id, phis, slice, end);
            }
            return RemoveDeadValues(RemoveUnreachableBlocks(new(source.Identity, source.Location, source.StateBytes, source.Entry,
                result, CollectionsMarshal.AsSpan(types), source.Fields, source.Accesses, source.Exits,
                source.Dependencies, source.Calls, source.Entries)));

            void Connect(int from, int to)
            {
                if (to < source.Blocks.Length && !source.Blocks[to].Phis.IsEmpty)
                    (predecessors[to] ??= []).Add(from);
            }
            static bool Barrier(IrOp op)
                => op is IrOp.Service or IrOp.LoadMemory or IrOp.StoreMemory or IrOp.BudgetGuard;
            bool Expand(Value value, int owner, int start)
                => analysis.SingleUse(value) && analysis.Local(value, owner, start);
            bool Compound(Value value, int owner, int start)
            {
                if (!Expand(value, owner, start) || analysis.Definition(value) is not { } instruction) return false;
                if (instruction.Op is IrOp.And or IrOp.Or)
                    return analysis.Boolean(instruction.A) && analysis.Boolean(instruction.B);
                if (instruction.Op == IrOp.Copy) return Compound(instruction.A, owner, start);
                return analysis.BooleanEquality(instruction, out Value operand, out _) && Compound(operand, owner, start);
            }
            PredicateBlock NewBlock(int owner, int first = 0)
            {
                var block = new PredicateBlock(blocks.Count, owner, first); blocks.Add(block); return block;
            }
            void Emit(Value value, PredicateBlock block, int yes, int no, int owner, int start)
            {
                if (analysis.Definition(value) is { Op: IrOp.Constant } constant)
                {
                    bool truth = constant.Immediate != 0 || constant.High != 0;
                    block.End = new(TerminalKind.Jump, truth ? yes : no, Limits.NoIndex, Value.None, ExitReason.None, Limits.NoIndex);
                    return;
                }
                if (Expand(value, owner, start) && analysis.Definition(value) is { } instruction)
                {
                    if (instruction.Op is IrOp.And or IrOp.Or &&
                        analysis.Boolean(instruction.A) && analysis.Boolean(instruction.B))
                    {
                        PredicateBlock right = NewBlock(owner);
                        Emit(instruction.A, block, instruction.Op == IrOp.And ? right.Id : yes,
                            instruction.Op == IrOp.And ? no : right.Id, owner, start);
                        Emit(instruction.B, right, yes, no, owner, start);
                        return;
                    }
                    if (instruction.Op == IrOp.Copy)
                    { Emit(instruction.A, block, yes, no, owner, start); return; }
                    if (analysis.BooleanEquality(instruction, out Value operand, out bool inverse))
                    { Emit(operand, block, inverse ? no : yes, inverse ? yes : no, owner, start); return; }
                    if (instruction.Op is IrOp.Equal or IrOp.LessSigned or IrOp.LessUnsigned)
                    {
                        var result = new Value(types.Count, instruction.Result.Type); types.Add(result.Type);
                        block.Comparison = instruction with { Result = result };
                        block.End = new(TerminalKind.Branch, yes, no, result, ExitReason.None, Limits.NoIndex);
                        return;
                    }
                }
                block.End = new(TerminalKind.Branch, yes, no, value, ExitReason.None, Limits.NoIndex);
            }
        }
    }
}
