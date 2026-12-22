using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    private static bool BitcastTypes(DataType first, DataType second)
        => (first, second) is (DataType.I32, DataType.F32) or (DataType.F32, DataType.I32)
            or (DataType.I64, DataType.F64) or (DataType.F64, DataType.I64);

    internal sealed class CompiledRegionImage
    {
        internal IrRegion Region { get; }
        internal NativeImage Image { get; }
        internal int SpillBytes { get; }
        internal CompiledRegionImage(IrRegion region, NativeImage image, int spillBytes)
            => (Region, Image, SpillBytes) = (region, image, spillBytes);
    }

    internal readonly record struct FrameAction(
        int CodeOffset, FrameActionKind Kind, int Register, int Bytes, int StackOffset,
        int OtherRegister = Limits.NoIndex);

    internal readonly record struct NativeEntry(TranslationLocation Location, int Offset);

    internal sealed class NativeImage
    {
        private readonly Func<nint, byte[]> _finish;
        private readonly NativeEntry[] _entries;
        internal ReadOnlySpan<NativeEntry> Entries => _entries;
        private readonly FrameAction[] _frame;
        private readonly FrameAction[] _epilogue;
        internal HostLayoutKey Layout { get; }
        internal int Bytes { get; }
        internal int PrologueBytes { get; }
        internal int EpilogueOffset { get; }
        internal int StackBytes { get; }
        internal ReadOnlySpan<FrameAction> Frame => _frame;
        internal ReadOnlySpan<FrameAction> Epilogue => _epilogue;

        internal NativeImage(HostLayout layout, int bytes, int prologueBytes, int epilogueOffset,
            int stackBytes, ReadOnlySpan<FrameAction> frame, Func<nint, byte[]> finish,
            ReadOnlySpan<FrameAction> epilogue = default,
            ReadOnlySpan<NativeEntry> entries = default)
        {
            Layout = layout.Key;
            Bytes = bytes;
            PrologueBytes = prologueBytes;
            EpilogueOffset = epilogueOffset;
            StackBytes = stackBytes;
            _frame = frame.ToArray();
            _epilogue = epilogue.ToArray();
            _entries = entries.ToArray();
            _finish = finish;
        }

        internal byte[] Finish(nint address) => _finish(address);
    }

    internal sealed class ControlFlow
    {
        internal int[][] Predecessors { get; }
        private readonly int[] _reversePostorder;
        private readonly HashSet<int> _externalEntries;
        internal ReadOnlySpan<int> ReversePostorder => _reversePostorder.AsSpan(1);
        internal bool IsExternalEntry(int block) => _externalEntries.Contains(block);
        private readonly int[] _dominatorStart;
        private readonly int[] _dominatorEnd;

        internal ControlFlow(IrRegion region)
        {
            int count = region.Blocks.Length;
            if (count == 0 || (uint)region.Entry >= (uint)count)
                throw Errors.Create(ErrorCode.Graph);
            int root = count;
            int nodes = count + 1;
            var incoming = new List<int>[nodes];
            for (int i = 0; i < nodes; i++) incoming[i] = [];
            var roots = new HashSet<int>();
            _externalEntries = roots;
            AddRoot(region.Entry);
            var locations = new HashSet<TranslationLocation> { region.Location };
            foreach (RegionEntry entry in region.Entries)
            {
                if (TranslationDomainKey.From(entry.Location) != TranslationDomainKey.From(region.Location) ||
                    !locations.Add(entry.Location))
                    throw Errors.Create(ErrorCode.Graph);
                AddRoot(entry.Block);
            }
            for (int i = 0; i < count; i++)
            {
                IrBlock block = region.Blocks[i];
                if (block.Id != i) throw Errors.Create(ErrorCode.Graph);
                Terminal end = block.Terminal;
                switch (end.Kind)
                {
                    case TerminalKind.Jump: Edge(i, end.Taken); break;
                    case TerminalKind.Branch: Edge(i, end.Taken); Edge(i, end.NotTaken); break;
                    case TerminalKind.Exit:
                        if ((uint)end.ExitMap >= (uint)region.Exits.Length) throw Errors.Create(ErrorCode.Graph);
                        break;
                    default: throw Errors.Create(ErrorCode.Graph);
                }
            }

            // A virtual root reaches all externally callable entries. Values from
            // another entry must not dominate uses reached through an internal entry.
            var visited = new bool[nodes];
            var nextSuccessor = new int[nodes];
            var reversePostorder = new int[nodes];
            var path = new Stack<int>();
            int orderStart = nodes;
            visited[root] = true;
            path.Push(root);
            while (path.Count != 0)
            {
                int block = path.Peek(), edge = nextSuccessor[block]++;
                int successor;
                if (block == root)
                {
                    if (edge == 0) successor = region.Entry;
                    else if (edge <= region.Entries.Length) successor = region.Entries[edge - 1].Block;
                    else { path.Pop(); reversePostorder[--orderStart] = block; continue; }
                }
                else
                {
                    Terminal end = region.Blocks[block].Terminal;
                    if (edge == 0 && end.Kind != TerminalKind.Exit) successor = end.Taken;
                    else if (edge == 1 && end.Kind == TerminalKind.Branch) successor = end.NotTaken;
                    else { path.Pop(); reversePostorder[--orderStart] = block; continue; }
                }
                if (!visited[successor]) { visited[successor] = true; path.Push(successor); }
            }
            if (orderStart != 0) throw Errors.Create(ErrorCode.Graph);
            _reversePostorder = reversePostorder;

            Predecessors = new int[count][];
            for (int i = 0; i < count; i++)
                Predecessors[i] = incoming[i].FindAll(value => value != root).ToArray();
            var rank = new int[nodes];
            var immediate = new int[nodes];
            Array.Fill(immediate, Limits.NoIndex);
            for (int i = 0; i < nodes; i++) rank[reversePostorder[i]] = i;
            immediate[root] = root;
            bool changed;
            do
            {
                changed = false;
                for (int position = 1; position < nodes; position++)
                {
                    int block = reversePostorder[position], candidate = Limits.NoIndex;
                    foreach (int predecessor in incoming[block])
                    {
                        if (immediate[predecessor] == Limits.NoIndex) continue;
                        candidate = candidate == Limits.NoIndex ? predecessor : Intersect(candidate, predecessor);
                    }
                    if (candidate == Limits.NoIndex || immediate[block] == candidate) continue;
                    immediate[block] = candidate; changed = true;
                }
            } while (changed);

            var firstChild = new int[nodes];
            var nextSibling = new int[nodes];
            Array.Fill(firstChild, Limits.NoIndex);
            Array.Fill(nextSibling, Limits.NoIndex);
            for (int block = 0; block < count; block++)
            {
                int parent = immediate[block];
                if (parent == Limits.NoIndex) throw Errors.Create(ErrorCode.Graph);
                nextSibling[block] = firstChild[parent]; firstChild[parent] = block;
            }
            _dominatorStart = new int[nodes]; _dominatorEnd = new int[nodes];
            int timestamp = 0;
            path.Push(root);
            while (path.TryPop(out int node))
            {
                if (node < 0) { _dominatorEnd[~node] = timestamp; continue; }
                _dominatorStart[node] = timestamp++;
                path.Push(~node);
                for (int child = firstChild[node]; child != Limits.NoIndex; child = nextSibling[child])
                    path.Push(child);
            }

            void AddRoot(int block)
            {
                if ((uint)block >= (uint)count || !region.Blocks[block].Phis.IsEmpty || !roots.Add(block))
                    throw Errors.Create(ErrorCode.Graph);
                incoming[block].Add(root);
            }
            int Intersect(int first, int second)
            {
                while (first != second)
                {
                    while (rank[first] > rank[second]) first = immediate[first];
                    while (rank[second] > rank[first]) second = immediate[second];
                }
                return first;
            }
            void Edge(int source, int destination)
            {
                if ((uint)destination >= (uint)count) throw Errors.Create(ErrorCode.Graph);
                if (!incoming[destination].Contains(source)) incoming[destination].Add(source);
            }
        }

        internal bool Dominates(int definition, int use)
            => _dominatorStart[definition] <= _dominatorStart[use] &&
                _dominatorEnd[use] <= _dominatorEnd[definition];

        private static void VerifyOperations(IrRegion region)
        {
            AddressBits? stateBits = null;
            void StateIndex(Value index, StateField field, ulong span)
            {
                Require(!index.IsNone && index.Type == DataType.I32 &&
                    (uint)index.Id < (uint)region.Types.Length && region.Types[index.Id] == index.Type);
                Require(span >= (ulong)Bytes(field.Type) &&
                    span <= (ulong)(region.StateBytes - field.Offset) &&
                    (stateBits ??= new AddressBits(region)).Maximum(index) <= span - (ulong)Bytes(field.Type));
            }
            for (int field = 0; field < region.Fields.Length; field++)
            {
                Require(region.Fields[field].Id == field);
                region.Fields[field].Validate(region.StateBytes);
            }
            foreach (IrBlock block in region.Blocks)
            {
                foreach (IrInstruction instruction in block.Instructions)
                {
                    Value r = instruction.Result, a = instruction.A,
                        b = instruction.B, c = instruction.C;
                    switch (instruction.Op)
                    {
                        case IrOp.Constant:
                            Require(!r.IsNone && a.IsNone && b.IsNone && c.IsNone);
                            Require(r.Type == DataType.V128 || instruction.High == 0);
                            int bytes = Bytes(r.Type);
                            if (bytes < sizeof(ulong))
                                Require((instruction.Immediate >> (bytes * Limits.ByteBits)) == 0);
                            break;
                        case IrOp.Copy:
                            Require(!r.IsNone && !a.IsNone && r.Type == a.Type && b.IsNone && c.IsNone);
                            break;
                        case IrOp.Bitcast:
                            Require(!r.IsNone && !a.IsNone && b.IsNone && c.IsNone &&
                                BitcastTypes(r.Type, a.Type));
                            break;
                        case IrOp.Not:
                        case IrOp.Negate:
                            Require(!r.IsNone && !a.IsNone && Integer(r.Type) &&
                                a.Type == r.Type && b.IsNone && c.IsNone);
                            break;
                        case IrOp.Add:
                        case IrOp.Subtract:
                        case IrOp.Multiply:
                        case IrOp.And:
                        case IrOp.Or:
                        case IrOp.Xor:
                            Require(Binary(r, a, b, c) && Integer(r.Type));
                            break;
                        case IrOp.ShiftLeft:
                        case IrOp.ShiftRight:
                        case IrOp.ShiftArithmetic:
                        case IrOp.RotateRight:
                            Require(!r.IsNone && !a.IsNone && !b.IsNone && c.IsNone &&
                                Integer(r.Type) && Integer(b.Type) && r.Type == a.Type);
                            break;
                        case IrOp.Equal:
                        case IrOp.LessSigned:
                        case IrOp.LessUnsigned:
                            Require(!r.IsNone && r.Type == DataType.I32 && !a.IsNone &&
                                !b.IsNone && a.Type == b.Type && Integer(a.Type) && c.IsNone);
                            break;
                        case IrOp.Select:
                            Require(!r.IsNone && !a.IsNone && a.Type == DataType.I32 &&
                                !b.IsNone && !c.IsNone && b.Type == r.Type && c.Type == r.Type);
                            break;
                        case IrOp.SignExtend:
                        case IrOp.ZeroExtend:
                        case IrOp.Truncate:
                            Require(!r.IsNone && !a.IsNone && Integer(r.Type) && Integer(a.Type) &&
                                b.IsNone && c.IsNone && (instruction.Op == IrOp.Truncate
                                    ? Bytes(r.Type) <= Bytes(a.Type) : Bytes(r.Type) >= Bytes(a.Type)));
                            break;
                        case IrOp.LoadState:
                            Require((uint)instruction.Auxiliary < (uint)region.Fields.Length);
                            Require(!r.IsNone && r.Type == region.Fields[instruction.Auxiliary].Type &&
                                b.IsNone && c.IsNone);
                            if (!a.IsNone) StateIndex(a, region.Fields[instruction.Auxiliary], instruction.Immediate);
                            break;
                        case IrOp.StoreState:
                            Require((uint)instruction.Auxiliary < (uint)region.Fields.Length);
                            Require(r.IsNone && !a.IsNone && a.Type == region.Fields[instruction.Auxiliary].Type &&
                                c.IsNone);
                            if (!b.IsNone) StateIndex(b, region.Fields[instruction.Auxiliary], instruction.Immediate);
                            break;
                        case IrOp.LoadMemory:
                        case IrOp.StoreMemory:
                            Require((uint)instruction.Auxiliary < (uint)region.Accesses.Length);
                            MemoryAccess access = region.Accesses[instruction.Auxiliary];
                            Require(!a.IsNone && Integer(a.Type) && c.IsNone &&
                                access.Bytes is 1 or 2 or 4 or 8 or 16 && access.Alignment > 0 &&
                                (access.Alignment & (access.Alignment - 1)) == 0);
                            bool load = instruction.Op == IrOp.LoadMemory;
                            Value value = load ? r : b;
                            Require(!value.IsNone && (load ? b.IsNone : r.IsNone));
                            Require(Integer(value.Type)
                                ? access.Bytes <= Bytes(value.Type) : access.Bytes == Bytes(value.Type));
                            Require(!load || !access.Signed || Integer(value.Type));
                            Require(instruction.Immediate < (ulong)region.Exits.Length &&
                                instruction.High < (ulong)region.Exits.Length);
                            Require(!region.Exits[(int)instruction.Immediate].EffectCommitted &&
                                region.Exits[(int)instruction.High].EffectCommitted);
                            break;
                        case IrOp.FloatAdd:
                        case IrOp.FloatSubtract:
                        case IrOp.FloatMultiply:
                        case IrOp.FloatDivide:
                            Require(Binary(r, a, b, c) && Floating(r.Type));
                            break;
                        case IrOp.FloatMultiplyAdd:
                            Require(!r.IsNone && !a.IsNone && !b.IsNone && !c.IsNone &&
                                Floating(r.Type) && r.Type == a.Type &&
                                r.Type == b.Type && r.Type == c.Type);
                            break;
                        case IrOp.FloatSqrt:
                            Require(!r.IsNone && !a.IsNone && r.Type == a.Type &&
                                Floating(r.Type) && b.IsNone && c.IsNone);
                            break;
                        case IrOp.VectorAnd:
                        case IrOp.VectorOr:
                        case IrOp.VectorXor:
                            Require(Binary(r, a, b, c) && r.Type == DataType.V128);
                            break;
                        case IrOp.ReadFloatingStatus:
                            Require(!r.IsNone && r.Type == DataType.I32 &&
                                a.IsNone && b.IsNone && c.IsNone);
                            break;
                        case IrOp.ClearFloatingStatus:
                            Require(r.IsNone && a.IsNone && b.IsNone && c.IsNone);
                            break;
                        case IrOp.Service:
                            Require(a.IsNone && b.IsNone && c.IsNone);
                            Require((uint)instruction.Auxiliary < (uint)region.Calls.Length);
                            break;
                        case IrOp.Guard:
                            Require(r.IsNone && !a.IsNone && a.Type == DataType.I32 && b.IsNone && c.IsNone);
                            break;
                        case IrOp.BudgetGuard:
                        case IrOp.ChargeCycles:
                            Require(r.IsNone && a.IsNone && b.IsNone && c.IsNone);
                            break;
                        default:
                            throw Errors.Create(ErrorCode.Graph);
                    }
                }
                if (block.Terminal.Kind == TerminalKind.Branch)
                    Require(!block.Terminal.Condition.IsNone && block.Terminal.Condition.Type == DataType.I32);
            }
            foreach (ExitMap map in region.Exits)
            {
                var seen = new HashSet<int>();
                foreach (StateBinding binding in map.Bindings)
                    Require(seen.Add(binding.Field));
            }

            static bool Integer(DataType type)
                => type is DataType.I8 or DataType.I16 or DataType.I32 or DataType.I64;
            static bool Floating(DataType type) => type is DataType.F32 or DataType.F64;
            static bool Binary(Value r, Value a, Value b, Value c)
                => !r.IsNone && !a.IsNone && !b.IsNone && c.IsNone &&
                    r.Type == a.Type && r.Type == b.Type;
            static void Require(bool valid)
            {
                if (!valid) throw Errors.Create(ErrorCode.Graph);
            }
        }

        internal void VerifyValues(IrRegion region)
        {
            VerifyOperations(region);
            var blocks = new int[region.Types.Length];
            var positions = new int[blocks.Length];
            Array.Fill(blocks, Limits.NoIndex);
            for (int b = 0; b < region.Blocks.Length; b++)
            {
                IrBlock block = region.Blocks[b];
                foreach (Phi phi in block.Phis) Define(phi.Result, b, Limits.NoIndex);
                for (int i = 0; i < block.Instructions.Length; i++)
                {
                    Value result = block.Instructions[i].Result;
                    if (!result.IsNone) Define(result, b, i);
                }
            }
            for (int b = 0; b < region.Blocks.Length; b++)
            {
                IrBlock block = region.Blocks[b];
                foreach (Phi phi in block.Phis)
                {
                    if (phi.Inputs.Length != Predecessors[b].Length)
                        throw Errors.Create(ErrorCode.Graph);
                    var seen = new HashSet<int>();
                    foreach (PhiInput input in phi.Inputs)
                    {
                        if (Array.IndexOf(Predecessors[b], input.Predecessor) < 0 ||
                            !seen.Add(input.Predecessor) ||
                            input.Value.Type != phi.Result.Type)
                            throw Errors.Create(ErrorCode.Graph);
                        Use(input.Value, input.Predecessor,
                            region.Blocks[input.Predecessor].Instructions.Length);
                    }
                }
                for (int i = 0; i < block.Instructions.Length; i++)
                {
                    IrInstruction instruction = block.Instructions[i];
                    Optional(instruction.A, b, i);
                    Optional(instruction.B, b, i);
                    Optional(instruction.C, b, i);
                    if (instruction.Op == IrOp.Service)
                    {
                        if ((uint)instruction.Auxiliary >= (uint)region.Calls.Length)
                            throw Errors.Create(ErrorCode.Service);
                        ServiceCallSite call = region.Calls[instruction.Auxiliary];
                        foreach (Value argument in call.Arguments) Use(argument, b, i);
                        if ((uint)call.FaultExitMap >= (uint)region.Exits.Length)
                            throw Errors.Create(ErrorCode.Service);
                        foreach (StateBinding binding in region.Exits[call.FaultExitMap].Bindings)
                        {
                            if ((uint)binding.Field >= (uint)region.Fields.Length ||
                                region.Fields[binding.Field].Type != binding.Value.Type)
                                throw Errors.Create(ErrorCode.Graph);
                            Use(binding.Value, b, i);
                        }
                        foreach (LocationBinding binding in region.Exits[call.FaultExitMap].LocationValues)
                            Use(binding.Value, b, i);
                        if ((uint)call.SuccessExitMap >= (uint)region.Exits.Length)
                            throw Errors.Create(ErrorCode.Service);
                        foreach (StateBinding binding in region.Exits[call.SuccessExitMap].Bindings)
                        {
                            if ((uint)binding.Field >= (uint)region.Fields.Length ||
                                region.Fields[binding.Field].Type != binding.Value.Type)
                                throw Errors.Create(ErrorCode.Graph);
                            Use(binding.Value, b, i + 1);
                        }
                        foreach (LocationBinding binding in region.Exits[call.SuccessExitMap].LocationValues)
                            Use(binding.Value, b, i + 1);
                    }
                    if (instruction.Op is IrOp.LoadMemory or IrOp.StoreMemory)
                    {
                        Snapshot((int)instruction.Immediate, b, i);
                        Snapshot((int)instruction.High, b, i + 1);
                    }
                    if (instruction.Op is IrOp.Guard or IrOp.BudgetGuard)
                    {
                        if ((uint)instruction.Auxiliary >= (uint)region.Exits.Length)
                            throw Errors.Create(ErrorCode.Graph);
                        foreach (StateBinding binding in region.Exits[instruction.Auxiliary].Bindings)
                        {
                            if ((uint)binding.Field >= (uint)region.Fields.Length ||
                                region.Fields[binding.Field].Type != binding.Value.Type)
                                throw Errors.Create(ErrorCode.Graph);
                            Use(binding.Value, b, i);
                        }
                        foreach (LocationBinding binding in region.Exits[instruction.Auxiliary].LocationValues)
                            Use(binding.Value, b, i);
                    }
                }
                Terminal end = block.Terminal;
                int after = block.Instructions.Length;
                if (end.Kind == TerminalKind.Branch) Use(end.Condition, b, after);
                if (end.Kind == TerminalKind.Exit)
                    foreach (StateBinding binding in region.Exits[end.ExitMap].Bindings)
                    {
                        if ((uint)binding.Field >= (uint)region.Fields.Length ||
                            region.Fields[binding.Field].Type != binding.Value.Type)
                            throw Errors.Create(ErrorCode.Graph);
                        Use(binding.Value, b, after);
                    }
                if (end.Kind == TerminalKind.Exit)
                    foreach (LocationBinding binding in region.Exits[end.ExitMap].LocationValues)
                        Use(binding.Value, b, after);
            }

            void Snapshot(int mapIndex, int block, int position)
            {
                foreach (StateBinding binding in region.Exits[mapIndex].Bindings)
                {
                    if ((uint)binding.Field >= (uint)region.Fields.Length ||
                        region.Fields[binding.Field].Type != binding.Value.Type)
                        throw Errors.Create(ErrorCode.Graph);
                    Use(binding.Value, block, position);
                }
                foreach (LocationBinding binding in region.Exits[mapIndex].LocationValues)
                    Use(binding.Value, block, position);
            }

            void Define(Value value, int block, int position)
            {
                Validate(value);
                if (blocks[value.Id] != Limits.NoIndex)
                    throw Errors.Create(ErrorCode.Graph);
                blocks[value.Id] = block;
                positions[value.Id] = position;
            }
            void Optional(Value value, int block, int position)
            {
                if (!value.IsNone) Use(value, block, position);
            }
            void Use(Value value, int block, int position)
            {
                Validate(value);
                int definition = blocks[value.Id];
                if (definition == Limits.NoIndex || !Dominates(definition, block) ||
                    (definition == block && positions[value.Id] >= position))
                    throw Errors.Create(ErrorCode.Graph);
            }
            void Validate(Value value)
            {
                if ((uint)value.Id >= (uint)region.Types.Length ||
                    region.Types[value.Id] != value.Type)
                    throw Errors.Create(ErrorCode.Graph);
            }
        }
    }
}
