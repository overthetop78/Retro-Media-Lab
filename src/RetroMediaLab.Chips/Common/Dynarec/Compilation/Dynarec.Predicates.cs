using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    private sealed class PredicateAnalysis
    {
        private readonly IrInstruction?[] _definitions;
        private readonly int[] _blocks, _positions, _uses;
        private readonly sbyte[] _boolean;
        internal PredicateAnalysis(IrRegion region)
        {
            _definitions = new IrInstruction?[region.Types.Length];
            _blocks = new int[region.Types.Length];
            _positions = new int[region.Types.Length];
            _uses = new int[region.Types.Length];
            _boolean = new sbyte[region.Types.Length];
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
            if (_boolean[value.Id] != 0) return _boolean[value.Id] > 0;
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
            _boolean[value.Id] = result ? (sbyte)1 : (sbyte)-1;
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
                        leave.End = new(TerminalKind.Exit, -1, -1, Value.None,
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
                    block.End = new(TerminalKind.Jump, truth ? yes : no, -1, Value.None, ExitReason.None, -1);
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
                        block.End = new(TerminalKind.Branch, yes, no, result, ExitReason.None, -1);
                        return;
                    }
                }
                block.End = new(TerminalKind.Branch, yes, no, value, ExitReason.None, -1);
            }
        }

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
            foreach (IrBlock block in source.Blocks)
            {
                if (block.Terminal.Kind != TerminalKind.Exit || !block.Instructions.IsEmpty) continue;
                ExitMap map = source.Exits[block.Terminal.ExitMap];
                foreach (StateBinding binding in map.Bindings) Sink(binding.Value, block.Id);
                foreach (LocationBinding binding in map.LocationValues) Sink(binding.Value, block.Id);
            }
            if (movedCount == 0) return source;
            var blocks = new IrBlock[source.Blocks.Length];
            foreach (IrBlock block in source.Blocks)
            {
                var instructions = new List<IrInstruction>();
                foreach (IrInstruction instruction in block.Instructions)
                    if (instruction.Result.IsNone || !moved[instruction.Result.Id]) instructions.Add(instruction);
                if (schedules[block.Id] is { } schedule) instructions.AddRange(schedule);
                blocks[block.Id] = new(block.Id, block.Phis, instructions.ToArray(), block.Terminal);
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
                var pending = new Stack<int>(); pending.Push(target);
                var visited = new HashSet<int>();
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
