using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{

    internal readonly record struct Value(int Id, DataType Type)
    {
        internal static Value None => new(-1, default);
        internal bool IsNone => Id < 0;
    }

    // Guard and BudgetGuard use Auxiliary as the exit-map index.
    // The map describes the state before this instruction's effects.
    // Guard tests A != 0; Immediate carries a nonzero ExitReason on failure.
    // BudgetGuard starts a group with Immediate approved cycles.
    // ChargeCycles consumes only cycles approved by that group's guard.
    // Every cycle in the IR control-flow graph must cross a BudgetGuard.
    // Memory operations use Immediate as the fault-map index and High as
    // the success-map index. The latter can contain the load result.
    // LoadState.A / StoreState.B may be a byte index into a bounded state span.
    // Immediate is then the span length; the verifier proves every access in bounds.
    internal readonly record struct IrInstruction(
        IrOp Op, Value Result, Value A, Value B, Value C,
        ulong Immediate = 0, ulong High = 0, int Auxiliary = 0);

    internal readonly record struct PhiInput(int Predecessor, Value Value);

    internal sealed class Phi
    {
        private readonly PhiInput[] _inputs;
        internal Value Result { get; }
        internal ReadOnlySpan<PhiInput> Inputs => _inputs;
        internal Phi(Value result, ReadOnlySpan<PhiInput> inputs)
        {
            Result = result;
            _inputs = inputs.ToArray();
        }
    }


    internal readonly record struct Terminal(
        TerminalKind Kind, int Taken, int NotTaken, Value Condition,
        ExitReason Reason, int ExitMap);

    internal readonly record struct StateBinding(int Field, Value Value);

    internal readonly record struct LocationBinding(LocationField Field, Value Value);

    internal sealed class ExitMap
    {
        private readonly StateBinding[] _bindings;
        private readonly LocationBinding[] _locationValues;
        internal ReadOnlySpan<LocationBinding> LocationValues => _locationValues;
        internal TranslationLocation Location { get; }
        internal ReadOnlySpan<StateBinding> Bindings => _bindings;
        internal bool EffectCommitted { get; }
        internal ExitMap(TranslationLocation location,
            ReadOnlySpan<StateBinding> bindings, bool effectCommitted,
            ReadOnlySpan<LocationBinding> locationValues = default)
        {
            Location = location;
            _bindings = bindings.ToArray();
            EffectCommitted = effectCommitted;
            _locationValues = locationValues.ToArray();
            var fields = new HashSet<LocationField>();
            foreach (LocationBinding binding in _locationValues)
                if (!Enum.IsDefined(binding.Field) || !fields.Add(binding.Field) ||
                    binding.Value.IsNone || binding.Value.Type !=
                        (binding.Field == LocationField.Continuation ? DataType.I32 : DataType.I64))
                    throw Errors.Create(ErrorCode.Graph);
        }

        internal Value Dynamic(LocationField field)
        {
            foreach (LocationBinding binding in _locationValues)
                if (binding.Field == field) return binding.Value;
            return Value.None;
        }
    }

    internal readonly record struct MemoryAccess(
        ulong Space, int Bytes, int Alignment, bool BigEndian, bool Signed,
        int ReadService = Limits.NoIndex, int WriteService = Limits.NoIndex);

    internal readonly record struct CodeDependency(
        ulong Space, ulong Address, ulong Length, ulong Generation,
        ulong ContentGeneration = 0)
    {
        internal void Validate()
        {
            if (Length == 0 || Address > ulong.MaxValue - (Length - 1))
                throw Errors.Create(ErrorCode.Code);
        }
    }

    internal sealed class IrBlock
    {
        private readonly Phi[] _phis;
        private readonly IrInstruction[] _instructions;
        internal int Id { get; }
        internal ReadOnlySpan<Phi> Phis => _phis;
        internal ReadOnlySpan<IrInstruction> Instructions => _instructions;
        internal Terminal Terminal { get; }
        internal IrBlock(int id, ReadOnlySpan<Phi> phis,
            ReadOnlySpan<IrInstruction> instructions, Terminal terminal)
        {
            Id = id;
            _phis = phis.ToArray();
            _instructions = instructions.ToArray();
            Terminal = terminal;
        }
    }

    internal readonly record struct RegionEntry(TranslationLocation Location, int Block);

    internal sealed class IrRegion
    {
        private readonly IrBlock[] _blocks;
        private readonly RegionEntry[] _entries;
        internal ReadOnlySpan<RegionEntry> Entries => _entries;
        private readonly DataType[] _types;
        private readonly StateField[] _fields;
        private readonly MemoryAccess[] _accesses;
        private readonly ExitMap[] _exits;
        private readonly CodeDependency[] _dependencies;
        private readonly ServiceCallSite[] _calls;
        internal TranslationIdentity Identity { get; }
        internal TranslationLocation Location { get; }
        internal int StateBytes { get; }
        internal int Entry { get; }
        internal ReadOnlySpan<IrBlock> Blocks => _blocks;
        internal ReadOnlySpan<DataType> Types => _types;
        internal ReadOnlySpan<StateField> Fields => _fields;
        internal ReadOnlySpan<MemoryAccess> Accesses => _accesses;
        internal ReadOnlySpan<ExitMap> Exits => _exits;
        internal ReadOnlySpan<CodeDependency> Dependencies => _dependencies;
        internal ReadOnlySpan<ServiceCallSite> Calls => _calls;

        internal IrRegion(TranslationIdentity identity, TranslationLocation location,
            int stateBytes, int entry, ReadOnlySpan<IrBlock> blocks,
            ReadOnlySpan<DataType> types, ReadOnlySpan<StateField> fields,
            ReadOnlySpan<MemoryAccess> accesses, ReadOnlySpan<ExitMap> exits,
            ReadOnlySpan<CodeDependency> dependencies, ReadOnlySpan<ServiceCallSite> calls,
            ReadOnlySpan<RegionEntry> entries = default)
        {
            Identity = identity;
            Location = location;
            StateBytes = stateBytes;
            Entry = entry;
            _blocks = blocks.ToArray();
            _types = types.ToArray();
            _fields = fields.ToArray();
            _accesses = accesses.ToArray();
            _exits = exits.ToArray();
            _dependencies = dependencies.ToArray();
            _calls = calls.ToArray();
            _entries = entries.ToArray();
        }
    }

    internal sealed class RegionBuilder
    {
        private sealed class BlockBuilder(int id)
        {
            internal readonly int Id = id;
            internal readonly List<Phi> Phis = [];
            internal readonly List<IrInstruction> Instructions = [];
            internal Terminal? Terminal;
        }

        private readonly TranslationIdentity _identity;
        private readonly TranslationLocation _location;
        private readonly int _stateBytes;
        private readonly StateField[] _fields;
        private readonly List<BlockBuilder> _blocks = [];
        private readonly List<DataType> _types = [];
        private readonly List<MemoryAccess> _accesses = [];
        private readonly List<ExitMap> _exits = [];
        private readonly List<CodeDependency> _dependencies = [];
        private readonly List<ServiceCallSite> _calls = [];
        private readonly List<RegionEntry> _entries = [];

        internal void AddEntry(TranslationLocation location, int block)
        {
            EnsureOpen();
            if ((uint)block >= (uint)_blocks.Count ||
                TranslationDomainKey.From(location) != TranslationDomainKey.From(_location) ||
                location.Pc == _location.Pc || _entries.Exists(entry => entry.Location == location))
                throw Errors.Create(ErrorCode.Graph);
            _entries.Add(new(location, block));
        }
        private int _current = -1;
        private bool _finished;

        internal RegionBuilder(TranslationIdentity identity, TranslationLocation location,
            int stateBytes, ReadOnlySpan<StateField> fields)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stateBytes);
            _identity = identity;
            _location = location;
            _stateBytes = stateBytes;
            _fields = fields.ToArray();
            for (int i = 0; i < _fields.Length; i++)
            {
                _fields[i].Validate(stateBytes);
                if (_fields[i].Id != i) throw Errors.Create(ErrorCode.State);
            }
        }

        internal int CreateBlock()
        {
            EnsureOpen();
            int id = _blocks.Count;
            _blocks.Add(new BlockBuilder(id));
            return id;
        }

        internal void SelectBlock(int id)
        {
            EnsureOpen();
            if ((uint)id >= (uint)_blocks.Count) throw Errors.Create(ErrorCode.Graph);
            _current = id;
        }

        internal Value Phi(DataType type, ReadOnlySpan<PhiInput> inputs)
        {
            BlockBuilder block = Current();
            if (block.Instructions.Count != 0) throw Errors.Create(ErrorCode.Graph);
            Value result = NewValue(type);
            block.Phis.Add(new Phi(result, inputs));
            return result;
        }

        internal void SetPhiInputs(int blockId, Value phi, ReadOnlySpan<PhiInput> inputs)
        {
            EnsureOpen();
            if ((uint)blockId >= (uint)_blocks.Count) throw Errors.Create(ErrorCode.Graph);
            BlockBuilder block = _blocks[blockId];
            for (int i = 0; i < block.Phis.Count; i++)
            {
                if (block.Phis[i].Result != phi) continue;
                block.Phis[i] = new Phi(phi, inputs);
                return;
            }
            throw Errors.Create(ErrorCode.Graph);
        }

        internal Value Emit(IrOp op, DataType type, Value? a = null,
            Value? b = null, Value? c = null, ulong immediate = 0,
            ulong high = 0, int auxiliary = 0)
        {
            BlockBuilder block = Current();
            Value result = NewValue(type);
            block.Instructions.Add(new(op, result, a ?? Value.None, b ?? Value.None,
                c ?? Value.None, immediate, high, auxiliary));
            return result;
        }

        internal void Effect(IrOp op, Value a, Value b, Value c,
            ulong immediate = 0, int auxiliary = 0, ulong high = 0)
            => Current().Instructions.Add(new(op, Value.None, a, b, c, immediate, high, auxiliary));

        internal Value Constant(DataType type, ulong low, ulong high = 0)
            => Emit(IrOp.Constant, type, Value.None, Value.None, Value.None, low, high);

        internal int AddMemoryAccess(MemoryAccess access)
        {
            EnsureOpen();
            int id = _accesses.Count;
            _accesses.Add(access);
            return id;
        }

        internal int AddExit(TranslationLocation location,
            ReadOnlySpan<StateBinding> bindings, bool effectCommitted,
            ReadOnlySpan<LocationBinding> locationValues = default)
        {
            EnsureOpen();
            int id = _exits.Count;
            _exits.Add(new ExitMap(location, bindings, effectCommitted, locationValues));
            return id;
        }

        internal Value Call(int service, ReadOnlySpan<Value> arguments,
            DataType? resultType, int faultExitMap, out int site)
        {
            EnsureOpen();
            site = _calls.Count;
            _calls.Add(new ServiceCallSite(service, arguments, faultExitMap, Limits.NoIndex));
            if (resultType is { } type)
                return Emit(IrOp.Service, type, auxiliary: site);
            Effect(IrOp.Service, Value.None, Value.None, Value.None, auxiliary: site);
            return Value.None;
        }

        // The returned SSA value can now appear in this after-call snapshot.
        internal void SetCallSuccessExit(int site, int successExitMap)
        {
            EnsureOpen();
            if ((uint)site >= (uint)_calls.Count || (uint)successExitMap >= (uint)_exits.Count)
                throw Errors.Create(ErrorCode.Service);
            ServiceCallSite call = _calls[site];
            _calls[site] = new(call.Service, call.Arguments, call.FaultExitMap, successExitMap);
        }

        internal void AddDependency(CodeDependency dependency)
        {
            EnsureOpen();
            dependency.Validate();
            _dependencies.Add(dependency);
        }

        internal void Jump(int target)
            => End(new(TerminalKind.Jump, target, -1, Value.None, ExitReason.None, -1));

        internal void Branch(Value condition, int taken, int notTaken)
            => End(new(TerminalKind.Branch, taken, notTaken, condition, ExitReason.None, -1));

        internal void Exit(ExitReason reason, int exitMap)
            => End(new(TerminalKind.Exit, -1, -1, Value.None, reason, exitMap));

        internal IrRegion Finish(int entry)
        {
            EnsureOpen();
            if ((uint)entry >= (uint)_blocks.Count) throw Errors.Create(ErrorCode.Graph);
            var blocks = new IrBlock[_blocks.Count];
            for (int i = 0; i < blocks.Length; i++)
            {
                BlockBuilder block = _blocks[i];
                Terminal terminal = block.Terminal ?? throw Errors.Create(ErrorCode.Graph);
                blocks[i] = new IrBlock(i, block.Phis.ToArray(),
                    block.Instructions.ToArray(), terminal);
            }
            var region = new IrRegion(_identity, _location, _stateBytes, entry,
                blocks, _types.ToArray(), _fields, _accesses.ToArray(),
                _exits.ToArray(), _dependencies.ToArray(), _calls.ToArray(), _entries.ToArray());
            var flow = new ControlFlow(region);
            flow.VerifyValues(region);
            _finished = true;
            return region;
        }

        private void End(Terminal terminal)
        {
            BlockBuilder block = Current();
            block.Terminal = terminal;
        }

        private Value NewValue(DataType type)
        {
            _ = Bytes(type);
            int id = _types.Count;
            _types.Add(type);
            return new(id, type);
        }

        private BlockBuilder Current()
        {
            EnsureOpen();
            if ((uint)_current >= (uint)_blocks.Count) throw Errors.Create(ErrorCode.Graph);
            BlockBuilder block = _blocks[_current];
            if (block.Terminal.HasValue) throw Errors.Create(ErrorCode.Graph);
            return block;
        }

        private void EnsureOpen()
            => ObjectDisposedException.ThrowIf(_finished, this);
    }
}
