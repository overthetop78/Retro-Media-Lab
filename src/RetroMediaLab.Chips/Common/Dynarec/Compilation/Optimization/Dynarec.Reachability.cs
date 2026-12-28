using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static partial class RegionOptimizer
    {
        private static IrRegion RemoveUnreachableBlocks(IrRegion region)
        {
            int count = region.Blocks.Length;
            var reachable = new bool[count];
            bool hasPhis = false;
            int reached = 0;
            var pending = new Stack<int>();
            pending.Push(region.Entry);
            foreach (RegionEntry entry in region.Entries) pending.Push(entry.Block);
            while (pending.TryPop(out int id))
            {
                if (reachable[id]) continue;
                reachable[id] = true;
                reached++;
                hasPhis |= !region.Blocks[id].Phis.IsEmpty;
                Terminal end = region.Blocks[id].Terminal;
                if (end.Kind != TerminalKind.Exit) pending.Push(end.Taken);
                if (end.Kind == TerminalKind.Branch) pending.Push(end.NotTaken);
            }

            // A folded edge can disappear even if its destination remains reachable.
            if (reached == count && !hasPhis) return region;
            var ids = new int[count];
            Array.Fill(ids, Limits.NoIndex);
            int remaining = 0;
            for (int id = 0; id < count; id++)
                if (reachable[id]) ids[id] = remaining++;

            var blocks = new IrBlock[remaining];
            var phis = new List<Phi>();
            var inputs = new List<PhiInput>();
            for (int id = 0; id < count; id++)
            {
                if (!reachable[id]) continue;
                IrBlock source = region.Blocks[id];
                phis.Clear();
                foreach (Phi phi in source.Phis)
                {
                    inputs.Clear();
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
                    phis.Add(new(phi.Result, CollectionsMarshal.AsSpan(inputs)));
                }
                Terminal end = source.Terminal;
                if (end.Kind == TerminalKind.Jump)
                    end = end with { Taken = ids[end.Taken] };
                else if (end.Kind == TerminalKind.Branch)
                    end = end with { Taken = ids[end.Taken], NotTaken = ids[end.NotTaken] };
                int destination = ids[id];
                blocks[destination] = destination == id && source.Phis.IsEmpty && end == source.Terminal
                    ? source
                    : new(destination, CollectionsMarshal.AsSpan(phis), source.Instructions, end);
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
