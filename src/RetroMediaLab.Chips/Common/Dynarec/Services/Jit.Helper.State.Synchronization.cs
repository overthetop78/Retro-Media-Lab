namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static class HelperStateSynchronization
    {
        internal const int Clean = 0;
        internal const int Dirty = 1;

        internal static bool[] Analyze(IrBlock block)
        {
            var dirtyAtCall = new bool[block.Instructions.Length];
            bool dirty = true; // Entry may arrive from another native block.
            int conditionalDepth = 0;
            for (int position = 0; position < block.Instructions.Length; position++)
            {
                Instruction node = block.Instructions[position];
                switch (node.Op)
                {
                    case IrOp.StoreState:
                    case IrOp.ReadMemory:
                    case IrOp.WriteMemory:
                        dirty = true;
                        break;
                    case IrOp.If:
                        conditionalDepth++;
                        dirty = true;
                        break;
                    case IrOp.EndIf:
                        conditionalDepth--;
                        dirty = true;
                        break;
                    case IrOp.Call:
                        dirtyAtCall[position] = dirty;
                        // A read-only helper may import only the fields it reads.
                        // Only an unconditional writable/exporting helper consumes dirt.
                        if (conditionalDepth == 0 &&
                            (block.Calls[node.Auxiliary].StateEffects & HelperStateEffects.Write) != 0)
                            dirty = false;
                        break;
                }
            }
            return dirtyAtCall;
        }
    }
}
