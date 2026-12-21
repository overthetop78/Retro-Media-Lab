using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;
namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;
public partial class Cpu6502
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class PhaseEmitter
        {
            private static readonly Dynarec.StateField[] Fields = Enumerable.Range(0,
                (int)Cpu6502CompilationConstants.Word.Count)
                .Select(index => new Dynarec.StateField(index, index * sizeof(uint), Dynarec.DataType.I32)).ToArray();
            private readonly int _entry;
            private readonly Stack<int> _joins = new();
            private uint _chargedCycles;
            private Dynarec.Value Unary(Dynarec.IrOp operation, Dynarec.Value value, Dynarec.DataType type)
                => _b.Emit(operation, type, value);
            private Dynarec.Value BinaryValue(Dynarec.IrOp operation, Dynarec.Value left,
                Dynarec.Value right, Dynarec.DataType type) => _b.Emit(operation, type, left, right);
            private Dynarec.Value Choose(Dynarec.Value condition, Dynarec.Value taken, Dynarec.Value other)
                => _b.Emit(Dynarec.IrOp.Select, taken.Type, condition, taken, other);
            private Dynarec.Value LoadState(int offset, Dynarec.DataType type)
            {
                if ((offset & (sizeof(uint) - 1)) != 0 || offset < 0 ||
                    offset > Cpu6502CompilationConstants.StateBytes - (type == Dynarec.DataType.I64 ? sizeof(ulong) : sizeof(uint)))
                    throw new InvalidOperationException(Cpu6502CompilationConstants.StateError);
                Dynarec.Value low = _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I32, auxiliary: offset / sizeof(uint));
                if (type == Dynarec.DataType.I32) return low;
                if (type != Dynarec.DataType.I64) throw new InvalidOperationException(Cpu6502CompilationConstants.StateError);
                Dynarec.Value high = _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I32,
                    auxiliary: offset / sizeof(uint) + 1);
                return _b.Emit(Dynarec.IrOp.Or, type, Unary(Dynarec.IrOp.ZeroExtend, low, type),
                    _b.Emit(Dynarec.IrOp.ShiftLeft, type, Unary(Dynarec.IrOp.ZeroExtend, high, type),
                        _b.Constant(type, Cpu6502CompilationConstants.StateWordBits)));
            }
            private void StoreState(int offset, Dynarec.Value value)
                => _b.Effect(Dynarec.IrOp.StoreState, value, Dynarec.Value.None, Dynarec.Value.None,
                    auxiliary: checked(offset / sizeof(uint)));
            private void BeginIf(Dynarec.Value condition)
            {
                int taken = _b.CreateBlock(), next = _b.CreateBlock();
                _b.Branch(condition, taken, next);
                _joins.Push(next);
                _b.SelectBlock(taken);
            }
            private void EndIf()
            {
                int next = _joins.Pop();
                _b.Jump(next);
                _b.SelectBlock(next);
            }
            private void Charge(uint cycles)
            {
                uint additional = checked(cycles - _chargedCycles);
                if (additional != 0) _b.Effect(Dynarec.IrOp.ChargeCycles,
                    Dynarec.Value.None, Dynarec.Value.None, Dynarec.Value.None, immediate: additional);
            }
            private void Checkpoint(ulong address, uint cycles)
            {
                Charge(cycles);
                _chargedCycles = cycles;
            }
            private void Guard(Dynarec.Value condition, int snapshot, Dynarec.ExitReason reason, uint cycles)
            {
                int leave = _b.CreateBlock(), next = _b.CreateBlock();
                _b.Branch(condition, leave, next);
                _b.SelectBlock(leave);
                Charge(cycles);
                _b.Exit(reason, snapshot);
                _b.SelectBlock(next);
            }
            private Dynarec.Value CallService(int helper, Dynarec.DataType? type,
                ReadOnlySpan<Dynarec.Value> arguments, uint cycles = 0, bool writesState = true)
            {
                int before = _b.AddExit(_key, [], false), after = _b.AddExit(_key, [], true);
                Dynarec.Value value = _b.Call(helper, arguments, type, before, out int site);
                _b.SetCallSuccessExit(site, after);
                return value;
            }
            private Dynarec.Value ReadNativeMemory(Dynarec.Value address, Dynarec.DataType type,
                Dynarec.MemoryAccess access, uint cycles = 0)
            {
                int before = Destination(effectCommitted: false), after = _b.AddExit(_key, [], true);
                return _b.Emit(Dynarec.IrOp.LoadMemory, type, address, immediate: (ulong)before,
                    high: (ulong)after, auxiliary: _b.AddMemoryAccess(access));
            }
            private Dynarec.IrRegion FinishRegion(uint cycles, Dynarec.ExitReason reason)
            {
                Charge(cycles);
                _b.Exit(reason, Destination());
                if (_instructions is not null)
                    foreach (var instruction in _instructions.Take(EmittedInstructions))
                        _b.AddDependency(new(Cpu6502CompilationConstants.CodeSpace, instruction.Address, 1, instruction.Opcode));
                else
                    // Phase recipes depend on the immutable decode identity, not
                    // the current opcode byte. Keep their retirement address.
                    _b.AddDependency(new(Cpu6502CompilationConstants.CodeSpace, _key.Pc, 1,
                        Cpu6502CompilationConstants.PhaseDependencyGeneration));
                return _b.Finish(_entry);
            }
        }
    }
}
