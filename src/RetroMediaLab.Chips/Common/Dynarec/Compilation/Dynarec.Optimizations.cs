using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static partial class RegionOptimizer
    {
        private readonly record struct Fact(bool Known, ulong Low, ulong High);
        private readonly record struct Definition(bool Valid, int Block, int Position,
            bool Phi, bool Removable);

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
                var phis = new Phi[block.Phis.Length];
                for (int i = 0; i < phis.Length; i++)
                {
                    Phi phi = block.Phis[i];
                    PhiInput[] inputs = phi.Inputs.ToArray();
                    for (int j = 0; j < inputs.Length; j++) inputs[j] = inputs[j] with { Value = Resolve(inputs[j].Value) };
                    phis[i] = new(phi.Result, inputs);
                }
                var instructions = new List<IrInstruction>(rewritten[b].Length);
                for (int i = 0; i < rewritten[b].Length; i++)
                {
                    if (removed[b][i]) continue;
                    IrInstruction instruction = rewritten[b][i];
                    instructions.Add(instruction with
                    { A = Resolve(instruction.A), B = Resolve(instruction.B), C = Resolve(instruction.C) });
                }
                blocks[b] = new(block.Id, phis, instructions.ToArray(),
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

        internal static IrRegion Optimize(IrRegion source, ServiceSet? services, out ControlFlow flow)
        {
            flow = new ControlFlow(source);
            flow.VerifyValues(source);
            source = ForwardLocals(source, services, flow);
            var facts = new Fact[source.Types.Length];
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
                            equal &= facts[input.Value.Id] == candidate;
                        if (!equal) continue;
                        facts[phi.Result.Id] = candidate;
                        changed = true;
                    }
                    foreach (IrInstruction instruction in block.Instructions)
                    {
                        if (instruction.Result.IsNone || facts[instruction.Result.Id].Known) continue;
                        if (!Fold(instruction, facts, out Fact result)) continue;
                        facts[instruction.Result.Id] = result;
                        changed = true;
                    }
                }
            } while (changed);

            bool controlChanged = false;
            var blocks = new IrBlock[source.Blocks.Length];
            for (int b = 0; b < blocks.Length; b++)
            {
                IrBlock block = source.Blocks[b];
                var phis = new List<Phi>();
                var instructions = new List<IrInstruction>();
                foreach (Phi phi in block.Phis)
                {
                    Fact fact = facts[phi.Result.Id];
                    if (fact.Known) instructions.Add(Constant(phi.Result, fact));
                    else phis.Add(phi);
                }
                foreach (IrInstruction instruction in block.Instructions)
                    instructions.Add(!instruction.Result.IsNone && facts[instruction.Result.Id].Known
                        ? Constant(instruction.Result, facts[instruction.Result.Id]) : instruction);
                Terminal terminal = block.Terminal;
                if (terminal.Kind == TerminalKind.Branch && facts[terminal.Condition.Id].Known)
                {
                    int target = facts[terminal.Condition.Id].Low != 0 ? terminal.Taken : terminal.NotTaken;
                    terminal = new(TerminalKind.Jump, target, Limits.NoIndex, Value.None,
                        ExitReason.None, Limits.NoIndex);
                    controlChanged = true;
                }
                blocks[b] = new(block.Id, phis.ToArray(), instructions.ToArray(), terminal);
            }
            IrRegion folded = Rebuild(source, blocks);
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
            return new(region.Identity, region.Location, region.StateBytes, ids[region.Entry],
                blocks, region.Types, region.Fields, region.Accesses, region.Exits,
                region.Dependencies, region.Calls,
                region.Entries.ToArray().Select(entry => entry with { Block = ids[entry.Block] }).ToArray());
        }

        private static IrInstruction Constant(Value result, Fact fact)
            => new(IrOp.Constant, result, Value.None, Value.None, Value.None, fact.Low, fact.High);

        private static bool Fold(IrInstruction instruction, Fact[] facts, out Fact result)
        {
            result = default;
            if (instruction.Op == IrOp.Constant)
            {
                result = new(true, instruction.Immediate, instruction.High);
                return true;
            }
            Fact a = instruction.A.IsNone ? default : facts[instruction.A.Id];
            Fact b = instruction.B.IsNone ? default : facts[instruction.B.Id];
            Fact c = instruction.C.IsNone ? default : facts[instruction.C.Id];
            if (!a.Known) return false;
            if (instruction.Op == IrOp.Copy)
            {
                result = a;
                return true;
            }
            if (instruction.Op == IrOp.Select)
            {
                result = a.Low != 0 ? b : c;
                return result.Known;
            }
            int bits = IntegerBits(instruction.Result.Type);
            if (bits == 0) return false;
            ulong mask = Mask(bits);
            int inputBits = IntegerBits(instruction.A.Type);
            if (inputBits == 0) return false;
            ulong x = a.Low & Mask(inputBits);
            ulong y = b.Low;
            ulong value;
            switch (instruction.Op)
            {
                case IrOp.Not: value = ~x; break;
                case IrOp.Negate: value = unchecked(0UL - x); break;
                case IrOp.ZeroExtend:
                case IrOp.Truncate: value = x; break;
                case IrOp.SignExtend: value = unchecked((ulong)Signed(x, inputBits)); break;
                default:
                    if (!b.Known) return false;
                    y &= Mask(IntegerBits(instruction.B.Type));
                    int count = (int)(y & (uint)(inputBits - 1));
                    switch (instruction.Op)
                    {
                        case IrOp.Add: value = unchecked(x + y); break;
                        case IrOp.Subtract: value = unchecked(x - y); break;
                        case IrOp.Multiply: value = unchecked(x * y); break;
                        case IrOp.And: value = x & y; break;
                        case IrOp.Or: value = x | y; break;
                        case IrOp.Xor: value = x ^ y; break;
                        case IrOp.ShiftLeft: value = x << count; break;
                        case IrOp.ShiftRight: value = x >> count; break;
                        case IrOp.ShiftArithmetic: value = unchecked((ulong)(Signed(x, inputBits) >> count)); break;
                        case IrOp.RotateRight:
                            value = count == 0 ? x : (x >> count) | (x << (inputBits - count));
                            break;
                        case IrOp.Equal: value = x == y ? 1UL : 0; break;
                        case IrOp.LessUnsigned: value = x < y ? 1UL : 0; break;
                        case IrOp.LessSigned: value = Signed(x, inputBits) < Signed(y, inputBits) ? 1UL : 0; break;
                        default: return false;
                    }
                    break;
            }
            result = new(true, value & mask, 0);
            return true;
        }

        private static IrRegion RemoveDeadValues(IrRegion region)
        {
            int count = region.Types.Length;
            var uses = new int[count];
            var definitions = new Definition[count];
            var keepInstructions = new bool[region.Blocks.Length][];
            var keepPhis = new bool[region.Blocks.Length][];
            for (int b = 0; b < region.Blocks.Length; b++)
            {
                IrBlock block = region.Blocks[b];
                keepInstructions[b] = new bool[block.Instructions.Length];
                keepPhis[b] = new bool[block.Phis.Length];
                Array.Fill(keepInstructions[b], true);
                Array.Fill(keepPhis[b], true);
                for (int i = 0; i < block.Phis.Length; i++)
                {
                    Phi phi = block.Phis[i];
                    definitions[phi.Result.Id] = new(true, b, i, true, true);
                    foreach (PhiInput input in phi.Inputs) Use(input.Value);
                }
                for (int i = 0; i < block.Instructions.Length; i++)
                {
                    IrInstruction instruction = block.Instructions[i];
                    if (!instruction.Result.IsNone)
                        definitions[instruction.Result.Id] = new(true, b, i, false, Pure(instruction.Op));
                    Use(instruction.A); Use(instruction.B); Use(instruction.C);
                    if (instruction.Op is IrOp.Guard or IrOp.BudgetGuard) Exit(instruction.Auxiliary);
                    if (instruction.Op is IrOp.LoadMemory or IrOp.StoreMemory)
                    {
                        Exit((int)instruction.Immediate);
                        Exit((int)instruction.High);
                    }
                    if (instruction.Op == IrOp.Service)
                    {
                        ServiceCallSite call = region.Calls[instruction.Auxiliary];
                        foreach (Value argument in call.Arguments) Use(argument);
                        Exit(call.FaultExitMap);
                        Exit(call.SuccessExitMap);
                    }
                }
                if (block.Terminal.Kind == TerminalKind.Branch) Use(block.Terminal.Condition);
                if (block.Terminal.Kind == TerminalKind.Exit) Exit(block.Terminal.ExitMap);
            }
            var work = new Queue<int>();
            for (int i = 0; i < count; i++)
                if (definitions[i].Valid && definitions[i].Removable && uses[i] == 0) work.Enqueue(i);
            while (work.TryDequeue(out int value))
            {
                Definition definition = definitions[value];
                if (definition.Phi)
                {
                    if (!keepPhis[definition.Block][definition.Position]) continue;
                    keepPhis[definition.Block][definition.Position] = false;
                    foreach (PhiInput input in region.Blocks[definition.Block].Phis[definition.Position].Inputs)
                        Drop(input.Value);
                }
                else
                {
                    if (!keepInstructions[definition.Block][definition.Position]) continue;
                    keepInstructions[definition.Block][definition.Position] = false;
                    IrInstruction instruction = region.Blocks[definition.Block].Instructions[definition.Position];
                    Drop(instruction.A); Drop(instruction.B); Drop(instruction.C);
                }
            }
            var blocks = new IrBlock[region.Blocks.Length];
            for (int b = 0; b < blocks.Length; b++)
            {
                IrBlock block = region.Blocks[b];
                var phis = new List<Phi>();
                var instructions = new List<IrInstruction>();
                for (int i = 0; i < block.Phis.Length; i++)
                    if (keepPhis[b][i]) phis.Add(block.Phis[i]);
                for (int i = 0; i < block.Instructions.Length; i++)
                    if (keepInstructions[b][i]) instructions.Add(block.Instructions[i]);
                blocks[b] = new(block.Id, phis.ToArray(), instructions.ToArray(), block.Terminal);
            }
            return Rebuild(region, blocks);

            void Use(Value value)
            {
                if (!value.IsNone) uses[value.Id] = checked(uses[value.Id] + 1);
            }
            void Exit(int index)
            {
                foreach (StateBinding binding in region.Exits[index].Bindings) Use(binding.Value);
                foreach (LocationBinding binding in region.Exits[index].LocationValues) Use(binding.Value);
            }
            void Drop(Value value)
            {
                if (value.IsNone) return;
                int id = value.Id;
                if (--uses[id] == 0 && definitions[id].Valid && definitions[id].Removable)
                    work.Enqueue(id);
            }
        }

        private static bool Pure(IrOp operation) => operation is
            IrOp.Constant or IrOp.Copy or IrOp.Add or IrOp.Subtract or IrOp.Multiply or
            IrOp.And or IrOp.Or or IrOp.Xor or IrOp.Not or IrOp.Negate or
            IrOp.ShiftLeft or IrOp.ShiftRight or IrOp.ShiftArithmetic or IrOp.RotateRight or
            IrOp.Equal or IrOp.LessSigned or IrOp.LessUnsigned or IrOp.Select or
            IrOp.ZeroExtend or IrOp.SignExtend or IrOp.Truncate or IrOp.Bitcast or IrOp.LoadState or
            IrOp.VectorAnd or IrOp.VectorOr or IrOp.VectorXor;

        private static int IntegerBits(DataType type) => type switch
        {
            DataType.I8 => sizeof(byte) * Limits.ByteBits,
            DataType.I16 => sizeof(ushort) * Limits.ByteBits,
            DataType.I32 => sizeof(uint) * Limits.ByteBits,
            DataType.I64 => sizeof(ulong) * Limits.ByteBits,
            _ => 0
        };
        private static ulong Mask(int bits)
            => bits == Limits.AddressBits ? ulong.MaxValue : (1UL << bits) - 1;
        private static long Signed(ulong value, int bits)
            => unchecked((long)(value << (Limits.AddressBits - bits))) >> (Limits.AddressBits - bits);
        private static IrRegion Rebuild(IrRegion source, IrBlock[] blocks)
            => new(source.Identity, source.Location, source.StateBytes, source.Entry,
                blocks, source.Types, source.Fields, source.Accesses, source.Exits,
                source.Dependencies, source.Calls, source.Entries);
    }
}
