using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static partial class RegionOptimizer
    {
        private static IrRegion RemoveUnreachableBlocks(IrRegion region)
        {
            int count = region.Blocks.Length;
            var reachable = new bool[count];
            var pending = new Stack<int>();
            pending.Push(region.Entry);
            foreach (RegionEntry entry in region.Entries) pending.Push(entry.Block);
            while (pending.TryPop(out int id))
            {
                if (reachable[id]) continue;
                reachable[id] = true;
                Terminal end = region.Blocks[id].Terminal;
                if (end.Kind != TerminalKind.Exit) pending.Push(end.Taken);
                if (end.Kind == TerminalKind.Branch) pending.Push(end.NotTaken);
            }

            var ids = new int[count];
            Array.Fill(ids, Limits.NoIndex);
            int remaining = 0;
            for (int id = 0; id < count; id++)
                if (reachable[id]) ids[id] = remaining++;

            var blocks = new IrBlock[remaining];
            for (int id = 0; id < count; id++)
            {
                if (!reachable[id]) continue;
                IrBlock source = region.Blocks[id];
                var phis = new List<Phi>();
                foreach (Phi phi in source.Phis)
                {
                    var inputs = new List<PhiInput>();
                    foreach (PhiInput input in phi.Inputs)
                    {
                        if (!reachable[input.Predecessor]) continue;
                        Terminal predecessor = region.Blocks[input.Predecessor].Terminal;
                        bool connects = predecessor.Kind != TerminalKind.Exit &&
                            predecessor.Taken == id ||
                            predecessor.Kind == TerminalKind.Branch && predecessor.NotTaken == id;
                        if (connects) inputs.Add(new(ids[input.Predecessor], input.Value));
                    }
                    if (inputs.Count == 0) throw Errors.Create(ErrorCode.Graph);
                    phis.Add(new(phi.Result, inputs.ToArray()));
                }
                Terminal end = source.Terminal;
                if (end.Kind == TerminalKind.Jump)
                    end = end with { Taken = ids[end.Taken] };
                else if (end.Kind == TerminalKind.Branch)
                    end = end with { Taken = ids[end.Taken], NotTaken = ids[end.NotTaken] };
                int destination = ids[id];
                blocks[destination] = new(destination, phis.ToArray(), source.Instructions, end);
            }
            RegionEntry[] entries = region.Entries.ToArray();
            for (int i = 0; i < entries.Length; i++)
                entries[i] = entries[i] with { Block = ids[entries[i].Block] };
            return new(region.Identity, region.Location, region.StateBytes, ids[region.Entry],
                blocks, region.Types, region.Fields, region.Accesses, region.Exits,
                region.Dependencies, region.Calls, entries);
        }
    }
}
