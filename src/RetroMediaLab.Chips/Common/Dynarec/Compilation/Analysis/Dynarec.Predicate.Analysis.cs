using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    private sealed class PredicateAnalysis
    {
        private readonly IrInstruction?[] _definitions;
        private readonly int[] _blocks, _positions, _uses;
        private readonly BooleanKnowledge[] _boolean;
        internal PredicateAnalysis(IrRegion region)
        {
            _definitions = new IrInstruction?[region.Types.Length];
            _blocks = new int[region.Types.Length];
            _positions = new int[region.Types.Length];
            _uses = new int[region.Types.Length];
            _boolean = new BooleanKnowledge[region.Types.Length];
            foreach (IrBlock block in region.Blocks)
            {
                foreach (Phi phi in block.Phis)
                    foreach (PhiInput input in phi.Inputs) Use(input.Value);
                for (int i = 0; i < block.Instructions.Length; i++)
                {
                    IrInstruction instruction = block.Instructions[i];
                    if (!instruction.Result.IsNone)
                    {
                        _definitions[instruction.Result.Id] = instruction;
                        _blocks[instruction.Result.Id] = block.Id;
                        _positions[instruction.Result.Id] = i;
                    }
                    Use(instruction.A); Use(instruction.B); Use(instruction.C);
                    if (instruction.Op is IrOp.Guard or IrOp.BudgetGuard) Exit(instruction.Auxiliary);
                    if (instruction.Op is IrOp.LoadMemory or IrOp.StoreMemory)
                    { Exit((int)instruction.Immediate); Exit((int)instruction.High); }
                    if (instruction.Op == IrOp.Service)
                    {
                        ServiceCallSite call = region.Calls[instruction.Auxiliary];
                        foreach (Value argument in call.Arguments) Use(argument);
                        Exit(call.FaultExitMap); Exit(call.SuccessExitMap);
                    }
                }
                if (block.Terminal.Kind == TerminalKind.Branch) Use(block.Terminal.Condition);
                if (block.Terminal.Kind == TerminalKind.Exit) Exit(block.Terminal.ExitMap);
            }
            void Use(Value value) { if (!value.IsNone) _uses[value.Id]++; }
            void Exit(int index)
            {
                ExitMap map = region.Exits[index];
                foreach (StateBinding binding in map.Bindings) Use(binding.Value);
                foreach (LocationBinding binding in map.LocationValues) Use(binding.Value);
            }
        }
        internal IrInstruction? Definition(Value value) => _definitions[value.Id];
        internal bool SingleUse(Value value) => _uses[value.Id] == 1;
        internal int BlockOf(Value value) => _blocks[value.Id];
        internal int PositionOf(Value value) => _positions[value.Id];
        internal bool Local(Value value, int block, int start)
            => _definitions[value.Id] is not null && _blocks[value.Id] == block && _positions[value.Id] >= start;
        internal bool ConstantBoolean(Value value, out bool truth)
        {
            if (_definitions[value.Id] is { Op: IrOp.Constant, High: 0 } constant && constant.Immediate <= 1)
            { truth = constant.Immediate != 0; return true; }
            truth = false; return false;
        }
        internal bool Boolean(Value value)
        {
            if (value.IsNone) return false;
            if (_boolean[value.Id] != BooleanKnowledge.Unknown)
                return _boolean[value.Id] == BooleanKnowledge.Boolean;
            bool result = false;
            if (_definitions[value.Id] is { } instruction)
                result = instruction.Op switch
                {
                    IrOp.Constant => instruction.High == 0 && instruction.Immediate <= 1,
                    IrOp.Equal or IrOp.LessSigned or IrOp.LessUnsigned => true,
                    IrOp.And or IrOp.Or or IrOp.Xor => Boolean(instruction.A) && Boolean(instruction.B),
                    IrOp.Copy => Boolean(instruction.A),
                    _ => false
                };
            _boolean[value.Id] = result ? BooleanKnowledge.Boolean : BooleanKnowledge.NonBoolean;
            return result;
        }
        internal bool BooleanEquality(IrInstruction instruction, out Value operand, out bool inverse)
        {
            operand = Value.None; inverse = false;
            if (instruction.Op != IrOp.Equal) return false;
            if (ConstantBoolean(instruction.B, out bool right) && Boolean(instruction.A))
            { operand = instruction.A; inverse = !right; return true; }
            if (ConstantBoolean(instruction.A, out bool left) && Boolean(instruction.B))
            { operand = instruction.B; inverse = !left; return true; }
            return false;
        }
    }
}
