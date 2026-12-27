using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static partial class RegionOptimizer
    {
        private sealed class PredicateBlock(int id, int owner)
        {
            internal readonly int Id = id, Owner = owner;
            internal readonly List<IrInstruction> Instructions = [];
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
            var types = new List<DataType>(source.Types.ToArray());
            var blocks = new List<PredicateBlock>();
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
                        PredicateBlock next = NewBlock(original.Id), leave = NewBlock(original.Id);
                        Emit(instruction.A, current, next.Id, leave.Id, original.Id, start);
                        leave.End = new(TerminalKind.Exit, Limits.NoIndex, Limits.NoIndex, Value.None,
                            (ExitReason)instruction.Immediate, instruction.Auxiliary);
                        current = next;
                    }
                    else current.Instructions.Add(instruction);
                    if (Barrier(instruction.Op)) start = i + 1;
                }
                Terminal terminal = original.Terminal;
                if (terminal.Kind == TerminalKind.Branch && Compound(terminal.Condition, original.Id, start))
                    Emit(terminal.Condition, current, terminal.Taken, terminal.NotTaken, original.Id, start);
                else current.End = terminal;
            }
            var predecessors = new List<int>[blocks.Count];
            for (int i = 0; i < predecessors.Length; i++) predecessors[i] = [];
            foreach (PredicateBlock block in blocks)
            {
                Terminal end = block.End ?? throw Errors.Create(ErrorCode.Graph);
                if (end.Kind != TerminalKind.Exit) predecessors[end.Taken].Add(block.Id);
                if (end.Kind == TerminalKind.Branch && end.NotTaken != end.Taken)
                    predecessors[end.NotTaken].Add(block.Id);
            }
            var result = new IrBlock[blocks.Count];
            foreach (PredicateBlock block in blocks)
            {
                Phi[] phis = [];
                if (block.Id < source.Blocks.Length)
                {
                    IrBlock original = source.Blocks[block.Id];
                    phis = new Phi[original.Phis.Length];
                    for (int i = 0; i < phis.Length; i++)
                    {
                        Phi phi = original.Phis[i];
                        var inputs = new List<PhiInput>();
                        foreach (int predecessor in predecessors[block.Id])
                        {
                            int owner = blocks[predecessor].Owner;
                            bool found = false;
                            foreach (PhiInput input in phi.Inputs)
                                if (input.Predecessor == owner)
                                { inputs.Add(new(predecessor, input.Value)); found = true; break; }
                            if (!found) throw Errors.Create(ErrorCode.Graph);
                        }
                        phis[i] = new(phi.Result, inputs.ToArray());
                    }
                }
                result[block.Id] = new(block.Id, phis, block.Instructions.ToArray(), block.End!.Value);
            }
            return RemoveDeadValues(RemoveUnreachableBlocks(new(source.Identity, source.Location, source.StateBytes, source.Entry,
                result, types.ToArray(), source.Fields, source.Accesses, source.Exits,
                source.Dependencies, source.Calls, source.Entries)));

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
            PredicateBlock NewBlock(int owner)
            {
                var block = new PredicateBlock(blocks.Count, owner); blocks.Add(block); return block;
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
                        block.Instructions.Add(instruction with { Result = result });
                        block.End = new(TerminalKind.Branch, yes, no, result, ExitReason.None, Limits.NoIndex);
                        return;
                    }
                }
                block.End = new(TerminalKind.Branch, yes, no, value, ExitReason.None, Limits.NoIndex);
            }
        }
    }
}
