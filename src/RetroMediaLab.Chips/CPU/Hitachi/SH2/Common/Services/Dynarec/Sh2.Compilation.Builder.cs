using Contracts = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh2CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Sh2CompilationConstants;
using InstructionKind = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Enums.Sh2InstructionKind;
namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;
internal partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private readonly Dynarec.RegionBuilder _b;
        private readonly Dynarec.TranslationLocation _key;
        private readonly ulong _words;
        private readonly int _length;
        private int _index;
        private ushort _opcode;
        private readonly Dynarec.Value _instructionAddress;
        private InstructionKind _kind;
        private readonly int _entry;
        private readonly Stack<int> _joins = new();
        private bool _ended;

        internal PortableInstructionEmitter(PortableStateLayout layout, Dynarec.TranslationLocation key, ulong words, int length)
        {
            _key = key;
            _words = words;
            _length = length;
            var fields = new Dynarec.StateField[(int)Sh2CompilationConstants.Word.Count];
            for (int index = 0; index < fields.Length; index++)
            {
                var field = (Sh2CompilationConstants.Word)index;
                bool wide = field is Sh2CompilationConstants.Word.Accumulator
                    or Sh2CompilationConstants.Word.Cycles or Sh2CompilationConstants.Word.BusDeadline
                    or Sh2CompilationConstants.Word.ExecutionEnd or Sh2CompilationConstants.Word.Words
                    or Sh2CompilationConstants.Word.Mode or Sh2CompilationConstants.Word.Variant;
                fields[index] = new(index, layout[field], wide ? Dynarec.DataType.I64 : Dynarec.DataType.I32);
            }
            var identity = new Dynarec.TranslationIdentity(new Guid(Sh2CompilationConstants.FrontendId),
                Sh2CompilationConstants.FrontendRevision, layout.Revision, Sh2CompilationConstants.HelperRevision);
            _b = new(identity, key, layout.StateBytes, fields);
            _entry = _b.CreateBlock();
            _b.SelectBlock(_entry);
            _instructionAddress = Wide(Load(Sh2CompilationConstants.Word.FetchAddress), false);
            _b.Effect(Dynarec.IrOp.BudgetGuard, Dynarec.Value.None, Dynarec.Value.None,
                Dynarec.Value.None, immediate: (ulong)_length, auxiliary: Destination(false));
        }
        private int Rn => (_opcode >> 8) & (Sh2CompilationConstants.RegisterCount - 1);
        private int Rm => (_opcode >> 4) & (Sh2CompilationConstants.RegisterCount - 1);
        private Dynarec.Value U(uint value) => _b.Constant(Dynarec.DataType.I32, value);
        private Dynarec.Value Constant(ulong value) => _b.Constant(Dynarec.DataType.I64, value);
        private Dynarec.Value EmitBinary(Dynarec.IrOp op, Dynarec.Value first, Dynarec.Value second, Dynarec.DataType type)
            => _b.Emit(op, type, first, second);
        private Dynarec.Value Unary(Dynarec.IrOp op, Dynarec.Value value, Dynarec.DataType type)
            => _b.Emit(op, type, value);
        private Dynarec.Value Choose(Dynarec.Value condition, Dynarec.Value taken, Dynarec.Value other)
            => _b.Emit(Dynarec.IrOp.Select, taken.Type, condition, taken, other);
        private Dynarec.Value Binary(Dynarec.IrOp op, Dynarec.Value first, Dynarec.Value second)
            => EmitBinary(op, first, second, Dynarec.DataType.I32);
        private Dynarec.Value Add(Dynarec.Value first, Dynarec.Value second) => Binary(Dynarec.IrOp.Add, first, second);
        private Dynarec.Value Sub(Dynarec.Value first, Dynarec.Value second) => Binary(Dynarec.IrOp.Subtract, first, second);
        private Dynarec.Value And(Dynarec.Value value, uint mask) => Binary(Dynarec.IrOp.And, value, U(mask));
        private Dynarec.Value Or(Dynarec.Value first, Dynarec.Value second) => Binary(Dynarec.IrOp.Or, first, second);
        private Dynarec.Value Xor(Dynarec.Value first, Dynarec.Value second) => Binary(Dynarec.IrOp.Xor, first, second);
        private Dynarec.Value Equal(Dynarec.Value value, uint other) => Binary(Dynarec.IrOp.Equal, value, U(other));
        private Dynarec.Value NonZero(Dynarec.Value value) => Binary(Dynarec.IrOp.LessUnsigned, U(0), value);
        private Dynarec.Value Not(Dynarec.Value value) => Unary(Dynarec.IrOp.Not, value, Dynarec.DataType.I32);
        private Dynarec.Value Shl(Dynarec.Value value, uint count) => Binary(Dynarec.IrOp.ShiftLeft, value, U(count));
        private Dynarec.Value Shr(Dynarec.Value value, uint count) => Binary(Dynarec.IrOp.ShiftRight, value, U(count));
        private Dynarec.Value Load(Sh2CompilationConstants.Word field)
            => _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I32, auxiliary: (int)field);
        private void Store(Sh2CompilationConstants.Word field, Dynarec.Value value)
            => _b.Effect(Dynarec.IrOp.StoreState, value, Dynarec.Value.None, Dynarec.Value.None, auxiliary: (int)field);
        private Dynarec.Value Accumulator => LoadWide(Sh2CompilationConstants.Word.Accumulator);
        private void StoreAccumulator(Dynarec.Value value) => Store(Sh2CompilationConstants.Word.Accumulator, value);
        private Dynarec.Value Low32(Dynarec.Value value) => Unary(Dynarec.IrOp.Truncate, value, Dynarec.DataType.I32);
        private Dynarec.Value Wide(Dynarec.Value value, bool signed)
            => Unary(signed ? Dynarec.IrOp.SignExtend : Dynarec.IrOp.ZeroExtend, value, Dynarec.DataType.I64);
        private Dynarec.Value AccumulatorLow => Low32(Accumulator);
        private Dynarec.Value AccumulatorHigh => Low32(EmitBinary(Dynarec.IrOp.ShiftRight, Accumulator, U(Sh2CompilationConstants.RegisterBits), Dynarec.DataType.I64));
        private void StoreAccumulatorParts(Dynarec.Value high, Dynarec.Value low)
            => StoreAccumulator(EmitBinary(Dynarec.IrOp.Or,
                EmitBinary(Dynarec.IrOp.ShiftLeft, Wide(high, false), U(Sh2CompilationConstants.RegisterBits), Dynarec.DataType.I64),
                Wide(low, false), Dynarec.DataType.I64));
        private static Dynarec.MemoryAccess RequiredViewAccess(ulong space, int bytes, bool bigEndian)
            => new(space, bytes, 1, bigEndian, false,
                (int)(bytes <= sizeof(uint) ? Sh2CompilationConstants.Helper.ReadMemoryFault32
                    : Sh2CompilationConstants.Helper.ReadMemoryFault64),
                (int)Sh2CompilationConstants.Helper.WriteMemoryFault32);
        private Dynarec.Value ReadMemory(Dynarec.Value address, Dynarec.DataType type, Dynarec.MemoryAccess access)
        {
            int before = InstructionExit(false);
            int after = InstructionExit(true);
            return _b.Emit(Dynarec.IrOp.LoadMemory, type, address,
                immediate: (ulong)before, high: (ulong)after, auxiliary: _b.AddMemoryAccess(access));
        }
        private void WriteMemory(Dynarec.Value address, Dynarec.Value value, Dynarec.MemoryAccess access)
        {
            int before = InstructionExit(false);
            int after = InstructionExit(true);
            _b.Effect(Dynarec.IrOp.StoreMemory, address, value, Dynarec.Value.None,
                immediate: (ulong)before, high: (ulong)after, auxiliary: _b.AddMemoryAccess(access));
        }
        private Dynarec.Value Register(int index)
            => Load(Sh2CompilationConstants.Word.Register0 + index);
        private void Register(int index, Dynarec.Value value)
            => Store(Sh2CompilationConstants.Word.Register0 + index, value);
        private Dynarec.Value StatusBit(int bit) => And(Shr(Load(Sh2CompilationConstants.Word.Status), (uint)bit), 1);
        private void StatusBit(int bit, Dynarec.Value value)
            => Store(Sh2CompilationConstants.Word.Status, Or(And(Load(Sh2CompilationConstants.Word.Status), ~(1u << bit)), Shl(And(value, 1), (uint)bit)));
        private Dynarec.Value T => StatusBit(0);
        private void SetT(Dynarec.Value value) => StatusBit(0, value);
        private Dynarec.Value Pc => Load(Sh2CompilationConstants.Word.ProgramCounter);
        private Dynarec.Value CallValue(Sh2CompilationConstants.Helper helper, params Dynarec.Value[] arguments)
            => CallService(helper, Dynarec.DataType.I32, arguments);
        private void Call(Sh2CompilationConstants.Helper helper, params Dynarec.Value[] arguments)
            => CallService(helper, null, arguments);
        private Dynarec.Value CallService(Sh2CompilationConstants.Helper helper,
            Dynarec.DataType? type, ReadOnlySpan<Dynarec.Value> arguments)
        {
            int before = InstructionExit(false);
            Dynarec.Value result = _b.Call((int)helper, arguments, type, before, out int site);
            _b.SetCallSuccessExit(site, InstructionExit(true));
            return result;
        }
        private void Charge(uint clocks) => Charge(U(clocks));

        private void Charge(Dynarec.Value clocks)
        {
            if (!HasProfile(Sh2CompilationConstants.DeferredClockProfile))
            {
                Call(Sh2CompilationConstants.Helper.Charge, clocks);
                return;
            }

            // Match step(): an event on the last clock must see the branch
            // before a delay slot, an interrupt check or another fetch.
            var until = WideAdd(LoadWide(Sh2CompilationConstants.Word.Cycles), Wide(clocks, false));
            int local = _b.CreateBlock(), sync = _b.CreateBlock(), done = _b.CreateBlock();
            _b.Branch(WideLess(until, LoadWide(Sh2CompilationConstants.Word.BusDeadline)), local, sync);
            _b.SelectBlock(local);
            DeferClocks(until, clocks);
            _b.Jump(done);
            _b.SelectBlock(sync);
            Call(Sh2CompilationConstants.Helper.Charge, clocks);
            _b.Jump(done);
            _b.SelectBlock(done);
        }

        private void DeferClocks(Dynarec.Value until, Dynarec.Value clocks)
        {
            Store(Sh2CompilationConstants.Word.Cycles, until);
            Store(Sh2CompilationConstants.Word.PendingClocks,
                Add(Load(Sh2CompilationConstants.Word.PendingClocks), clocks));
        }

        private int InstructionExit(bool committed)
            => _b.AddExit(_key, [], committed, [new(Dynarec.LocationField.Pc, _instructionAddress)]);
        private int Destination(bool committed = true)
            => _b.AddExit(new(0, 0, 0, 0), [], committed,
            [
                new(Dynarec.LocationField.Pc, _instructionAddress),
                new(Dynarec.LocationField.Mode, LoadWide(Sh2CompilationConstants.Word.Mode)),
                new(Dynarec.LocationField.Variant, LoadWide(Sh2CompilationConstants.Word.Variant))
            ]);
        private void BeginIf(Dynarec.Value condition)
        {
            int taken = _b.CreateBlock();
            int other = _b.CreateBlock();
            _b.Branch(condition, taken, other);
            _joins.Push(other);
            _b.SelectBlock(taken);
            _ended = false;
        }
        private void EndIf()
        {
            int other = _joins.Pop();
            if (!_ended) _b.Jump(other);
            _b.SelectBlock(other);
            _ended = false;
        }
        private void Complete()
        {
            if (_index + 1 < _length)
            {
                _ended = true;
                return;
            }
            _b.Effect(Dynarec.IrOp.ChargeCycles, Dynarec.Value.None, Dynarec.Value.None,
                Dynarec.Value.None, immediate: (ulong)_length);
            if (HasProfile(Sh2CompilationConstants.ChainedReadProfile) && _kind != InstructionKind.Sleep)
            {
                BeginIf(Both(Load(Sh2CompilationConstants.Word.ChainEnabled), WideLess(
                    LoadWide(Sh2CompilationConstants.Word.Cycles), LoadWide(Sh2CompilationConstants.Word.ExecutionEnd))));
                DispatchAdvance();
                _ended = true;
                EndIf();
            }
            AdvanceThroughBus();
        }

        private void AdvanceThroughBus()
        {
            Dynarec.Value advance = CallValue(Sh2CompilationConstants.Helper.AdvanceInstruction);
            BeginIf(NonZero(advance));
            DispatchFetchedInstruction();
            _ended = true;
            EndIf();
            _b.Exit(Dynarec.ExitReason.Stop, Destination());
            _ended = true;
        }
    }
}
