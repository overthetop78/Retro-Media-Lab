using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{

    internal readonly record struct Value(int Id, DataType Type)
    {
        internal static Value None => new(Limits.NoIndex, default);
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
}
