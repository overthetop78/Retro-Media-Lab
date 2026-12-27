using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    // Physical layout only: keep a successor contiguous and postpone exit blocks.
    private static int[] NativeBlockOrder(IrRegion region)
    {
        var order = new List<int>(region.Blocks.Length);
        var emitted = new bool[region.Blocks.Length];
        var pending = new Stack<int>();
        Visit(region.Entry);
        for (int id = 0; id < region.Blocks.Length; id++) Visit(id);
        return order.ToArray();

        void Visit(int first)
        {
            pending.Push(first);
            while (pending.TryPop(out int id))
            {
                if (emitted[id]) continue;
                emitted[id] = true; order.Add(id);
                Terminal end = region.Blocks[id].Terminal;
                if (end.Kind == TerminalKind.Jump) pending.Push(end.Taken);
                else if (end.Kind == TerminalKind.Branch)
                {
                    bool preferTaken = region.Blocks[end.Taken].Terminal.Kind != TerminalKind.Exit ||
                        region.Blocks[end.NotTaken].Terminal.Kind == TerminalKind.Exit;
                    pending.Push(preferTaken ? end.NotTaken : end.Taken);
                    pending.Push(preferTaken ? end.Taken : end.NotTaken);
                }
            }
        }
    }
}
