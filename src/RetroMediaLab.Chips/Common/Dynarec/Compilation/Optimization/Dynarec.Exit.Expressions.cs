using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static partial class RegionOptimizer
    {
        private static IrRegion SinkExitExpressions(IrRegion source)
        {
            var analysis = new PredicateAnalysis(source);
            var predecessors = new List<int>[source.Blocks.Length];
            for (int i = 0; i < predecessors.Length; i++) predecessors[i] = [];
            foreach (IrBlock block in source.Blocks)
            {
                Terminal end = block.Terminal;
                if (end.Kind != TerminalKind.Exit) predecessors[end.Taken].Add(block.Id);
                if (end.Kind == TerminalKind.Branch && end.NotTaken != end.Taken)
                    predecessors[end.NotTaken].Add(block.Id);
            }
            var moved = new bool[source.Types.Length];
            var schedules = new List<IrInstruction>?[source.Blocks.Length];
            int movedCount = 0;
            Stack<int>? pendingBlocks = null;
            HashSet<int>? visitedBlocks = null;
            foreach (IrBlock block in source.Blocks)
            {
                if (block.Terminal.Kind != TerminalKind.Exit || !block.Instructions.IsEmpty) continue;
                ExitMap map = source.Exits[block.Terminal.ExitMap];
                foreach (StateBinding binding in map.Bindings) Sink(binding.Value, block.Id);
                foreach (LocationBinding binding in map.LocationValues) Sink(binding.Value, block.Id);
            }
            if (movedCount == 0) return source;
            var blocks = source.Blocks.ToArray();
            var instructions = new List<IrInstruction>();
            foreach (IrBlock block in source.Blocks)
            {
                instructions.Clear();
                foreach (IrInstruction instruction in block.Instructions)
                    if (instruction.Result.IsNone || !moved[instruction.Result.Id]) instructions.Add(instruction);
                if (schedules[block.Id] is { } schedule) instructions.AddRange(schedule);
                else if (instructions.Count == block.Instructions.Length) continue;
                blocks[block.Id] = new(block.Id, block.Phis, CollectionsMarshal.AsSpan(instructions), block.Terminal);
            }
            return RemoveDeadValues(new(source.Identity, source.Location, source.StateBytes, source.Entry,
                blocks, source.Types, source.Fields, source.Accesses, source.Exits,
                source.Dependencies, source.Calls, source.Entries));

            void Sink(Value value, int target)
            {
                if (value.IsNone || value.Type is not (DataType.I8 or DataType.I16 or DataType.I32 or DataType.I64) || moved[value.Id] ||
                    !analysis.SingleUse(value) || analysis.Definition(value) is not { } instruction ||
                    analysis.BlockOf(value) == target) return;
                if (instruction.Op == IrOp.LoadState)
                {
                    if (!StateUnchanged(value, target)) return;
                }
                else if (instruction.Op != IrOp.Copy && !CanReuseValue(instruction.Op)) return;
                Sink(instruction.A, target); Sink(instruction.B, target); Sink(instruction.C, target);
                moved[value.Id] = true; movedCount++;
                (schedules[target] ??= []).Add(instruction);
            }
            bool StateUnchanged(Value value, int target)
            {
                int definition = analysis.BlockOf(value);
                Stack<int> pending = pendingBlocks ??= new Stack<int>();
                HashSet<int> visited = visitedBlocks ??= new HashSet<int>();
                pending.Clear();
                visited.Clear();
                pending.Push(target);
                while (pending.TryPop(out int block))
                {
                    if (!visited.Add(block)) continue;
                    ReadOnlySpan<IrInstruction> instructions = source.Blocks[block].Instructions;
                    int first = block == definition ? analysis.PositionOf(value) + 1 : 0;
                    for (int i = first; i < instructions.Length; i++)
                        if (instructions[i].Op is IrOp.StoreState or IrOp.LoadMemory or IrOp.StoreMemory or IrOp.Service)
                            return false;
                    if (block == definition) continue;
                    if (predecessors[block].Count == 0) return false;
                    foreach (int previous in predecessors[block]) pending.Push(previous);
                }
                return true;
            }
        }
    }
}
