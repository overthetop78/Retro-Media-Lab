using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static partial class RegionOptimizer
    {
        private readonly record struct Expression(IrOp Op, DataType Type,
            Value A, Value B, Value C, ulong Immediate, ulong High, int Auxiliary);

        private static IrRegion ForwardLocals(IrRegion source, ServiceSet? services, ControlFlow flow)
        {
            var bitcasts = new Value[source.Types.Length];
            Array.Fill(bitcasts, Value.None);
            var aliases = new Value[source.Types.Length];
            for (int i = 0; i < aliases.Length; i++) aliases[i] = new(i, source.Types[i]);
            var fieldOverlaps = new int[source.Fields.Length][];
            var spanOverlaps = new Dictionary<(int Field, int Bytes), int[]>();
            var rewritten = new IrInstruction[source.Blocks.Length][];
            var removed = new bool[source.Blocks.Length][];
            var exitStates = new Value[source.Blocks.Length][];
            foreach (int b in flow.ReversePostorder)
            {
                IrBlock block = source.Blocks[b];
                IrInstruction[] instructions = block.Instructions.ToArray();
                var dropped = new bool[instructions.Length];
                var state = new Value[source.Fields.Length];
                Array.Fill(state, Value.None);
                int[] predecessors = flow.Predecessors[b];
                if (!flow.IsExternalEntry(b) && predecessors.Length != 0)
                {
                    bool complete = true;
                    foreach (int predecessor in predecessors)
                        if (exitStates[predecessor] is null) { complete = false; break; }
                    // An unprocessed predecessor is a backedge. Do not infer a fact
                    // across it; the loop body can still forward facts from its header.
                    if (complete)
                    {
                        exitStates[predecessors[0]].CopyTo(state, 0);
                        for (int predecessor = 1; predecessor < predecessors.Length; predecessor++)
                            for (int field = 0; field < state.Length; field++)
                                if (Resolve(state[field]) != Resolve(exitStates[predecessors[predecessor]][field]))
                                    state[field] = Value.None;
                    }
                }
                // Only values cross CFG edges. Store elimination remains local,
                // so externally visible physical state is still published.
                var stores = new int[source.Fields.Length];
                Array.Fill(stores, Limits.NoIndex);
                var expressions = new Dictionary<Expression, Value>();
                for (int i = 0; i < instructions.Length; i++)
                {
                    IrInstruction instruction = instructions[i];
                    instruction = instruction with
                    { A = Resolve(instruction.A), B = Resolve(instruction.B), C = Resolve(instruction.C) };
                    if (instruction.Op == IrOp.LoadState && instruction.A.IsNone)
                    {
                        int field = instruction.Auxiliary;
                        if (!state[field].IsNone) Alias(state[field]);
                        else
                        {
                            Value bits = Value.None;
                            foreach (int candidate in OverlappingFields(field))
                            {
                                if (state[candidate].IsNone ||
                                    source.Fields[candidate].Offset != source.Fields[field].Offset ||
                                    !BitcastTypes(source.Fields[candidate].Type, instruction.Result.Type))
                                    continue;
                                bits = Resolve(state[candidate]);
                                break;
                            }
                            if (bits.IsNone) Observe(field);
                            else
                                instruction = new IrInstruction(IrOp.Bitcast, instruction.Result,
                                    bits, Value.None, Value.None);
                            state[field] = instruction.Result;
                        }
                    }
                    else if (instruction.Op == IrOp.LoadState)
                    {
                        foreach (int field in SpanFields(instruction.Auxiliary, checked((int)instruction.Immediate)))
                            stores[field] = Limits.NoIndex;
                    }
                    else if (instruction.Op == IrOp.StoreState && instruction.B.IsNone)
                    {
                        int field = instruction.Auxiliary;
                        if (stores[field] >= 0) dropped[stores[field]] = true;
                        Invalidate(field);
                        state[field] = instruction.A; stores[field] = i;
                    }
                    else if (instruction.Op == IrOp.StoreState)
                    {
                        foreach (int field in SpanFields(instruction.Auxiliary, checked((int)instruction.Immediate)))
                        { state[field] = Value.None; stores[field] = Limits.NoIndex; }
                    }
                    else if (instruction.Op is IrOp.Service or IrOp.LoadMemory or IrOp.StoreMemory)
                    {
                        // Faults and conditional exits can expose physical state.
                        // Keep preceding stores even when the helper preserves registers.
                        Array.Fill(stores, Limits.NoIndex);
                        ServiceEffects? effects = null;
                        if (services is not null)
                        {
                            int service;
                            if (instruction.Op == IrOp.Service)
                                service = source.Calls[instruction.Auxiliary].Service;
                            else
                            {
                                MemoryAccess access = source.Accesses[instruction.Auxiliary];
                                service = instruction.Op == IrOp.LoadMemory
                                    ? access.ReadService : access.WriteService;
                            }
                            if (service >= 0) effects = services.Get(service).Effects;
                            else continue;
                        }
                        if (effects is null || effects.Writes.All)
                            Array.Fill(state, Value.None);
                        else
                            foreach (int field in effects.Writes.Fields)
                                Invalidate(field);
                    }
                    else if (instruction.Op is IrOp.Guard or IrOp.BudgetGuard)
                    {
                        // A conditional exit may expose physical state omitted from its explicit map.
                        Array.Fill(stores, Limits.NoIndex);
                    }
                    else if (instruction.Op == IrOp.Copy)
                        Alias(instruction.A);
                    else if (!instruction.Result.IsNone && CanReuseValue(instruction.Op))
                    {
                        Value first = instruction.A, second = instruction.B;
                        if (Commutative(instruction.Op) && first.Id > second.Id) (first, second) = (second, first);
                        var key = new Expression(instruction.Op, instruction.Result.Type,
                            first, second, instruction.C, instruction.Immediate, instruction.High, instruction.Auxiliary);
                        if (expressions.TryGetValue(key, out Value previous)) Alias(Resolve(previous));
                        else expressions.Add(key, instruction.Result);
                    }
                    if (instruction.Op == IrOp.Bitcast)
                    {
                        Value first = Resolve(instruction.A);
                        Value original = bitcasts[first.Id];
                        if (!original.IsNone && Resolve(original).Type == instruction.Result.Type)
                            Alias(Resolve(original));
                        else bitcasts[instruction.Result.Id] = first;
                    }
                    instructions[i] = instruction;

                    void Alias(Value previous)
                    {
                        previous = Resolve(previous);
                        if (previous.Type != instruction.Result.Type) throw Errors.Create(ErrorCode.Graph);
                        aliases[instruction.Result.Id] = previous;
                        instruction = new IrInstruction(IrOp.Copy, instruction.Result,
                            previous, Value.None, Value.None);
                    }
                }
                rewritten[b] = instructions; removed[b] = dropped;
                exitStates[b] = state;

                void Observe(int field)
                {
                    foreach (int f in OverlappingFields(field))
                        stores[f] = Limits.NoIndex;
                }
                void Invalidate(int field)
                {
                    foreach (int f in OverlappingFields(field))
                    { state[f] = Value.None; stores[f] = Limits.NoIndex; }
                }
            }
            var blocks = new IrBlock[source.Blocks.Length];
            for (int b = 0; b < blocks.Length; b++)
            {
                IrBlock block = source.Blocks[b];
                if (block.Phis.IsEmpty && block.Instructions.IsEmpty && block.Terminal.Kind != TerminalKind.Branch)
                {
                    blocks[b] = block;
                    continue;
                }
                var phis = new Phi[block.Phis.Length];
                for (int i = 0; i < phis.Length; i++)
                {
                    Phi phi = block.Phis[i];
                    PhiInput[] inputs = phi.Inputs.ToArray();
                    for (int j = 0; j < inputs.Length; j++) inputs[j] = inputs[j] with { Value = Resolve(inputs[j].Value) };
                    phis[i] = new(phi.Result, inputs);
                }
                // Compact the private copy in place. The block constructor snapshots only the live prefix.
                IrInstruction[] live = rewritten[b];
                int count = 0;
                for (int i = 0; i < live.Length; i++)
                {
                    if (removed[b][i]) continue;
                    IrInstruction instruction = live[i];
                    live[count++] = instruction with
                    { A = Resolve(instruction.A), B = Resolve(instruction.B), C = Resolve(instruction.C) };
                }
                blocks[b] = new(block.Id, phis, live.AsSpan(0, count),
                    block.Terminal with { Condition = Resolve(block.Terminal.Condition) });
            }
            var exits = new ExitMap[source.Exits.Length];
            for (int i = 0; i < exits.Length; i++)
            {
                ExitMap map = source.Exits[i];
                StateBinding[] fields = map.Bindings.ToArray();
                LocationBinding[] locations = map.LocationValues.ToArray();
                for (int j = 0; j < fields.Length; j++) fields[j] = fields[j] with { Value = Resolve(fields[j].Value) };
                for (int j = 0; j < locations.Length; j++) locations[j] = locations[j] with { Value = Resolve(locations[j].Value) };
                exits[i] = new(map.Location, fields, map.EffectCommitted, locations);
            }
            var calls = new ServiceCallSite[source.Calls.Length];
            for (int i = 0; i < calls.Length; i++)
            {
                ServiceCallSite site = source.Calls[i];
                Value[] arguments = site.Arguments.ToArray();
                for (int j = 0; j < arguments.Length; j++) arguments[j] = Resolve(arguments[j]);
                calls[i] = new(site.Service, arguments, site.FaultExitMap, site.SuccessExitMap);
            }
            return new(source.Identity, source.Location, source.StateBytes, source.Entry,
                blocks, source.Types, source.Fields, source.Accesses, exits, source.Dependencies, calls, source.Entries);

            Value Resolve(Value value)
            {
                if (value.IsNone) return value;
                while (aliases[value.Id] != value) value = aliases[value.Id];
                return value;
            }

            int[] SpanFields(int field, int bytes)
            {
                if (spanOverlaps.TryGetValue((field, bytes), out int[]? cached)) return cached;
                var matches = new List<int>();
                int start = source.Fields[field].Offset;
                for (int candidate = 0; candidate < source.Fields.Length; candidate++)
                {
                    StateField other = source.Fields[candidate];
                    if (other.Offset < (long)start + bytes && start < (long)other.Offset + Bytes(other.Type))
                        matches.Add(candidate);
                }
                return spanOverlaps[(field, bytes)] = matches.ToArray();
            }

            int[] OverlappingFields(int field)
            {
                if (fieldOverlaps[field] is { } cached) return cached;
                var matches = new List<int>();
                StateField selected = source.Fields[field];
                for (int candidate = 0; candidate < source.Fields.Length; candidate++)
                    if (Overlap(selected, source.Fields[candidate])) matches.Add(candidate);
                return fieldOverlaps[field] = matches.ToArray();
            }
        }

        private static bool Overlap(StateField first, StateField second)
            => first.Offset < (long)second.Offset + Bytes(second.Type) &&
                second.Offset < (long)first.Offset + Bytes(first.Type);
        private static bool Commutative(IrOp operation)
            => operation is IrOp.Add or IrOp.Multiply or IrOp.And or IrOp.Or or IrOp.Xor
                or IrOp.Equal or IrOp.VectorAnd or IrOp.VectorOr or IrOp.VectorXor;
        private static bool CanReuseValue(IrOp operation)
            => operation is IrOp.Add or IrOp.Subtract or IrOp.Multiply or IrOp.And or IrOp.Or or IrOp.Xor
                or IrOp.Not or IrOp.Negate or IrOp.ShiftLeft or IrOp.ShiftRight or IrOp.ShiftArithmetic
                or IrOp.RotateRight or IrOp.Equal or IrOp.LessSigned or IrOp.LessUnsigned or IrOp.Select
                or IrOp.ZeroExtend or IrOp.SignExtend or IrOp.Truncate or IrOp.Bitcast
                or IrOp.VectorAnd or IrOp.VectorOr or IrOp.VectorXor;
    }
}
