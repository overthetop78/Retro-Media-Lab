using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class RegionBudgetPlan
    {
        private readonly int[] _offsets;
        private readonly ulong[] _credits;
        internal ulong At(int block, int instruction) => _credits[checked(_offsets[block] + instruction)];

        internal RegionBudgetPlan(IrRegion region,
            ExecutionTimingModel timingModel = ExecutionTimingModel.RuntimeBudget)
        {
            _offsets = new int[region.Blocks.Length];
            int count = 0;
            for (int b = 0; b < region.Blocks.Length; b++)
            {
                _offsets[b] = count;
                count = checked(count + region.Blocks[b].Instructions.Length + 1);
            }
            var guards = new bool[count];
            var instructions = new IrInstruction?[count];
            var edges = new List<int>[count];
            var incoming = new int[count];
            _credits = new ulong[count];
            Array.Fill(_credits, ulong.MaxValue);
            for (int i = 0; i < count; i++) edges[i] = [];
            int guardCount = 0;
            for (int b = 0; b < region.Blocks.Length; b++)
                for (int i = 0; i < region.Blocks[b].Instructions.Length; i++)
                {
                    IrInstruction instruction = region.Blocks[b].Instructions[i];
                    int node = _offsets[b] + i;
                    instructions[node] = instruction;
                    if (instruction.Op == IrOp.BudgetGuard)
                    {
                        if (instruction.Immediate > long.MaxValue) throw Errors.Create(ErrorCode.Graph);
                        guards[node] = true;
                        guardCount++;
                        _credits[node + 1] = instruction.Immediate;
                    }
                }
            ulong entryCredit = timingModel == ExecutionTimingModel.GuestCounter
                ? (ulong)long.MaxValue : 0;
            _credits[_offsets[region.Entry]] = entryCredit;
            foreach (RegionEntry entry in region.Entries) _credits[_offsets[entry.Block]] = entryCredit;
            for (int b = 0; b < region.Blocks.Length; b++)
            {
                IrBlock block = region.Blocks[b];
                for (int i = 0; i < block.Instructions.Length; i++)
                    Edge(_offsets[b] + i, _offsets[b] + i + 1);
                int terminal = _offsets[b] + block.Instructions.Length;
                if (block.Terminal.Kind != TerminalKind.Exit)
                    Edge(terminal, _offsets[block.Terminal.Taken]);
                if (block.Terminal.Kind == TerminalKind.Branch)
                    Edge(terminal, _offsets[block.Terminal.NotTaken]);
            }
            var work = new Queue<int>();
            for (int i = 0; i < count; i++)
                if (!guards[i] && incoming[i] == 0) work.Enqueue(i);
            int visited = 0;
            while (work.TryDequeue(out int node))
            {
                visited++;
                ulong credit = _credits[node];
                if (credit == ulong.MaxValue) throw Errors.Create(ErrorCode.Graph);
                if (instructions[node] is { Op: IrOp.ChargeCycles } charge)
                {
                    if (charge.Immediate > credit) throw Errors.Create(ErrorCode.Graph);
                    credit -= charge.Immediate;
                }
                foreach (int target in edges[node])
                {
                    _credits[target] = Math.Min(_credits[target], credit);
                    if (--incoming[target] == 0) work.Enqueue(target);
                }
            }
            if (visited != count - guardCount) throw Errors.Create(ErrorCode.Graph);

            void Edge(int source, int target)
            {
                if (guards[source] || guards[target] || edges[source].Contains(target)) return;
                edges[source].Add(target);
                incoming[target] = checked(incoming[target] + 1);
            }
        }
    }
}
