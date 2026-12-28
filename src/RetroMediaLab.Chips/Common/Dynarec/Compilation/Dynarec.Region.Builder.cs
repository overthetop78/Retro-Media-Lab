using System;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{

    internal sealed partial class RegionBuilder
    {
        internal void AddEntry(TranslationLocation location, int block)
        {
            EnsureOpen();
            if ((uint)block >= (uint)_blocks.Count ||
                TranslationDomainKey.From(location) != TranslationDomainKey.From(_location) ||
                location.Pc == _location.Pc)
                throw Errors.Create(ErrorCode.Graph);
            foreach (RegionEntry entry in _entries)
                if (entry.Location == location) throw Errors.Create(ErrorCode.Graph);
            _entries.Add(new(location, block));
        }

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
            _blocks.Add(new BlockBuilder());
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
            _calls[site] = call.WithSuccessExit(successExitMap);
        }

        internal void AddDependency(CodeDependency dependency)
        {
            EnsureOpen();
            dependency.Validate();
            _dependencies.Add(dependency);
        }

        internal void Jump(int target)
            => End(new(TerminalKind.Jump, target, Limits.NoIndex, Value.None, ExitReason.None, Limits.NoIndex));

        internal void Branch(Value condition, int taken, int notTaken)
            => End(new(TerminalKind.Branch, taken, notTaken, condition, ExitReason.None, Limits.NoIndex));

        internal void Exit(ExitReason reason, int exitMap)
            => End(new(TerminalKind.Exit, Limits.NoIndex, Limits.NoIndex, Value.None, reason, exitMap));

        internal IrRegion Finish(int entry)
        {
            EnsureOpen();
            if ((uint)entry >= (uint)_blocks.Count) throw Errors.Create(ErrorCode.Graph);
            var blocks = new IrBlock[_blocks.Count];
            for (int i = 0; i < blocks.Length; i++)
            {
                BlockBuilder block = _blocks[i];
                Terminal terminal = block.Terminal ?? throw Errors.Create(ErrorCode.Graph);
                blocks[i] = new IrBlock(i, CollectionsMarshal.AsSpan(block.Phis),
                    CollectionsMarshal.AsSpan(block.Instructions), terminal);
            }
            var region = new IrRegion(_identity, _location, _stateBytes, entry,
                blocks, CollectionsMarshal.AsSpan(_types), _fields, CollectionsMarshal.AsSpan(_accesses),
                CollectionsMarshal.AsSpan(_exits), CollectionsMarshal.AsSpan(_dependencies),
                CollectionsMarshal.AsSpan(_calls), CollectionsMarshal.AsSpan(_entries));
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
