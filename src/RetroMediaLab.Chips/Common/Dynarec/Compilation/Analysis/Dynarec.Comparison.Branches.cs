using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    // Only adjacent, single-use comparisons can lose their materialized result.
    // The operands therefore remain live at the same IR position as before.
    private sealed class ComparisonBranches
    {
        private readonly Dictionary<int, IrInstruction> _comparisons = [];
        internal ComparisonBranches(IrRegion region, int maximumBytes)
        {
            var analysis = new PredicateAnalysis(region);
            foreach (IrBlock block in region.Blocks)
            {
                IrInstruction? previous = null;
                foreach (IrInstruction instruction in block.Instructions)
                {
                    if (instruction.Op == IrOp.Constant) continue;
                    if (instruction.Op == IrOp.Guard) Candidate(instruction.A, previous);
                    previous = instruction;
                }
                if (block.Terminal.Kind == TerminalKind.Branch) Candidate(block.Terminal.Condition, previous);
            }
            void Candidate(Value condition, IrInstruction? previous)
            {
                if (previous is not { Op: IrOp.Equal or IrOp.LessSigned or IrOp.LessUnsigned } comparison ||
                    comparison.Result != condition || !analysis.SingleUse(condition) ||
                    Bytes(comparison.A.Type) > maximumBytes) return;
                _comparisons.Add(condition.Id, comparison);
            }
        }
        internal bool Folded(Value value) => !value.IsNone && _comparisons.ContainsKey(value.Id);
        internal bool TryGet(Value value, out IrInstruction comparison)
            => _comparisons.TryGetValue(value.Id, out comparison);
    }
}
