using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static partial class RegionOptimizer
    {
        internal static IrRegion Optimize(IrRegion source, ServiceSet? services)
        {
            var flow = new ControlFlow(source);
            flow.VerifyValues(source);
            source = ForwardLocals(source, services, flow);
            var facts = new Fact[source.Types.Length];
            var rewrite = new bool[source.Blocks.Length];
            bool changed;
            do
            {
                changed = false;
                foreach (IrBlock block in source.Blocks)
                {
                    foreach (Phi phi in block.Phis)
                    {
                        if (facts[phi.Result.Id].Known || phi.Inputs.IsEmpty) continue;
                        Fact candidate = facts[phi.Inputs[0].Value.Id];
                        if (!candidate.Known) continue;
                        bool equal = true;
                        foreach (PhiInput input in phi.Inputs)
                        {
                            if (facts[input.Value.Id] == candidate) continue;
                            equal = false;
                            break;
                        }
                        if (!equal) continue;
                        facts[phi.Result.Id] = candidate;
                        rewrite[block.Id] = true;
                        changed = true;
                    }
                    foreach (IrInstruction instruction in block.Instructions)
                    {
                        if (instruction.Result.IsNone || facts[instruction.Result.Id].Known) continue;
                        if (!Fold(instruction, facts, out Fact result)) continue;
                        facts[instruction.Result.Id] = result;
                        if (instruction.Op != IrOp.Constant) rewrite[block.Id] = true;
                        changed = true;
                    }
                }
            } while (changed);

            bool controlChanged = false;
            IrBlock[]? blocks = null;
            var phis = new List<Phi>();
            var instructions = new List<IrInstruction>();
            foreach (IrBlock block in source.Blocks)
            {
                Terminal terminal = block.Terminal;
                if (terminal.Kind == TerminalKind.Branch && facts[terminal.Condition.Id].Known)
                {
                    int target = facts[terminal.Condition.Id].Low != 0 ? terminal.Taken : terminal.NotTaken;
                    terminal = new(TerminalKind.Jump, target, Limits.NoIndex, Value.None,
                        ExitReason.None, Limits.NoIndex);
                    controlChanged = true;
                }
                else if (!rewrite[block.Id]) continue;

                blocks ??= source.Blocks.ToArray();
                phis.Clear();
                instructions.Clear();
                foreach (Phi phi in block.Phis)
                {
                    Fact fact = facts[phi.Result.Id];
                    if (fact.Known) instructions.Add(Constant(phi.Result, fact));
                    else phis.Add(phi);
                }
                foreach (IrInstruction instruction in block.Instructions)
                    instructions.Add(!instruction.Result.IsNone && facts[instruction.Result.Id].Known
                        ? Constant(instruction.Result, facts[instruction.Result.Id]) : instruction);
                blocks[block.Id] = new(block.Id, CollectionsMarshal.AsSpan(phis),
                    CollectionsMarshal.AsSpan(instructions), terminal);
            }
            IrRegion folded = blocks is null ? source : Rebuild(source, blocks);
            if (controlChanged) folded = RemoveUnreachableBlocks(folded);
            IrRegion resultRegion = RemoveDeadValues(folded);
            IrRegion predicates = LowerBooleanPredicates(resultRegion);
            if (controlChanged || !ReferenceEquals(predicates, resultRegion))
                flow = new ControlFlow(predicates);
            resultRegion = predicates;
            flow.VerifyValues(resultRegion);
            IrRegion snapshots = SinkExitExpressions(resultRegion);
            if (!ReferenceEquals(snapshots, resultRegion)) flow.VerifyValues(snapshots);
            return snapshots;
        }

        private static bool Pure(IrOp operation) => operation is
            IrOp.Constant or IrOp.Copy or IrOp.Add or IrOp.Subtract or IrOp.Multiply or
            IrOp.And or IrOp.Or or IrOp.Xor or IrOp.Not or IrOp.Negate or
            IrOp.ShiftLeft or IrOp.ShiftRight or IrOp.ShiftArithmetic or IrOp.RotateRight or
            IrOp.Equal or IrOp.LessSigned or IrOp.LessUnsigned or IrOp.Select or
            IrOp.ZeroExtend or IrOp.SignExtend or IrOp.Truncate or IrOp.Bitcast or IrOp.LoadState or
            IrOp.VectorAnd or IrOp.VectorOr or IrOp.VectorXor;

        private static IrRegion Rebuild(IrRegion source, IrBlock[] blocks)
            => new(source.Identity, source.Location, source.StateBytes, source.Entry,
                blocks, source.Types, source.Fields, source.Accesses, source.Exits,
                source.Dependencies, source.Calls, source.Entries);
    }
}
