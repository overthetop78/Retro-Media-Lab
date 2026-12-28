using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000NativeConstants;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using M68000Arithmetic = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationArithmetic;
using M68000Metadata = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000InstructionMetadata;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private static readonly Dynarec.StateField[] EmitterFields = CreateFields();
        private static class ProtectedLayout
        {
            // One indexed span after the scalar fields. It is not part of the guest context.
            internal static readonly Dynarec.StateField[] Fields =
            [
                .. EmitterFields,
                new(EmitterFields.Length, M68000NativeConstants.StateBytes, Dynarec.DataType.I32)
            ];
        }
        private readonly Dynarec.RegionBuilder _b;
        private readonly Cpu68000<TBus> _cpu;
        private readonly Dynarec.TranslationLocation _key;
        private readonly M68000Metadata.Descriptor _descriptor;
        private readonly ushort _group;
        private readonly int _entry;
        private readonly Stack<int> _joins = new();
        private readonly record struct RegisterReference(Dynarec.Value ByteOffset, int Constant = -1);

        private static Dynarec.StateField[] CreateFields()
        {
            var fields = new List<Dynarec.StateField>();
            for (int word = 0; word < M68000NativeConstants.StorageWords; word++)
            {
                int offset = word * sizeof(uint);
                bool wide = offset == M68000NativeConstants.ModeOffset ||
                    offset == M68000NativeConstants.VariantOffset ||
                    offset == M68000NativeConstants.NativeEntriesOffset;
                fields.Add(new(fields.Count, offset, wide ? Dynarec.DataType.I64 : Dynarec.DataType.I32));
                if (wide) word++;
            }
            return fields.ToArray();
        }
        private static int Field(int offset, Dynarec.DataType type)
        {
            for (int index = 0; index < EmitterFields.Length; index++)
                if (EmitterFields[index].Offset == offset && EmitterFields[index].Type == type) return index;
            throw new InvalidOperationException(M68000NativeConstants.StateError);
        }
        internal PortableInstructionEmitter(Cpu68000<TBus> cpu, Dynarec.TranslationLocation key)
        {
            _cpu = cpu;
            _key = key;
            _group = checked((ushort)(key.Pc >> M68000NativeConstants.InstructionAlignmentShift));
            _descriptor = M68000Metadata.Get(_group);
            var identity = new Dynarec.TranslationIdentity(new Guid(M68000NativeConstants.FrontendId),
                M68000NativeConstants.FrontendRevision, M68000NativeConstants.StateRevision,
                M68000NativeConstants.HelperRevision);
            _b = new(identity, key, cpu.JitStateBytes,
                cpu._bus is ICpu68000ProtectedMemoryBus ? ProtectedLayout.Fields : EmitterFields);
            _entry = _b.CreateBlock();
            _b.SelectBlock(_entry);
            _b.Effect(Dynarec.IrOp.BudgetGuard, Dynarec.Value.None, Dynarec.Value.None,
                Dynarec.Value.None, immediate: M68000NativeConstants.BodyBudget, auxiliary: CurrentDestination(false));
            Dynarec.Value entries = LoadWide(M68000NativeConstants.NativeEntriesOffset);
            Dynarec.Value nextEntry = EmitBinary(Dynarec.IrOp.Add, entries,
                _b.Constant(Dynarec.DataType.I64, 1), Dynarec.DataType.I64);
            _b.Effect(Dynarec.IrOp.StoreState, nextEntry, Dynarec.Value.None,
                Dynarec.Value.None, auxiliary: Field(M68000NativeConstants.NativeEntriesOffset, Dynarec.DataType.I64));
        }
        private Dynarec.Value Unary(Dynarec.IrOp op, Dynarec.Value value, Dynarec.DataType type)
            => _b.Emit(op, type, value);
        private Dynarec.Value EmitBinary(Dynarec.IrOp op, Dynarec.Value first, Dynarec.Value second, Dynarec.DataType type)
            => _b.Emit(op, type, first, second);
        private Dynarec.Value Choose(Dynarec.Value condition, Dynarec.Value taken, Dynarec.Value other)
            => _b.Emit(Dynarec.IrOp.Select, taken.Type, condition, taken, other);
        private Dynarec.Value LoadWide(int offset)
            => _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I64, auxiliary: Field(offset, Dynarec.DataType.I64));
        private Dynarec.Value ReadNativeMemory(Dynarec.Value address, Dynarec.DataType type, Dynarec.MemoryAccess access)
        {
            if (access.Space == M68000NativeConstants.RegisterSpace)
                return ReadNativeMemoryRaw(address, type, access);
            if (type != Dynarec.DataType.I32) throw new InvalidOperationException(M68000NativeConstants.MemoryError);
            Dynarec.Value direct = Scratch(M68000NativeConstants.Temporary.WindowReady);
            BeginIf(direct);
            Scratch(M68000NativeConstants.Temporary.MemoryValue, ReadNativeMemoryRaw(address, type, access));
            EndIf();
            BeginIf(Equal(direct, 0));
            Scratch(M68000NativeConstants.Temporary.MemoryValue,
                CallService((M68000NativeConstants.Helper)access.ReadService, type, [address]));
            EndIf();
            return Scratch(M68000NativeConstants.Temporary.MemoryValue);
        }
        private Dynarec.Value ReadNativeMemoryRaw(Dynarec.Value address, Dynarec.DataType type, Dynarec.MemoryAccess access)
        {
            int before = _b.AddExit(_key, [], false);
            int after = _b.AddExit(_key, [], true);
            return _b.Emit(Dynarec.IrOp.LoadMemory, type, address,
                immediate: (ulong)before, high: (ulong)after, auxiliary: _b.AddMemoryAccess(access));
        }
        private void WriteNativeMemory(Dynarec.Value address, Dynarec.Value value, Dynarec.MemoryAccess access)
        {
            if (access.Space == M68000NativeConstants.RegisterSpace)
            {
                WriteNativeMemoryRaw(address, value, access);
                return;
            }
            Dynarec.Value direct = Scratch(M68000NativeConstants.Temporary.WindowReady);
            BeginIf(direct);
            if (_cpu._bus is ICpu68000ProtectedMemoryBus)
            {
                var physical = Unary(Dynarec.IrOp.Truncate, address, Dynarec.DataType.I32);
                var index = And(ShiftRight(physical, M68000NativeConstants.WriteLimitIndexShift),
                    M68000NativeConstants.WriteLimitBytes - sizeof(uint));
                var minimum = _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I32, index,
                    immediate: M68000NativeConstants.WriteLimitBytes, auxiliary: EmitterFields.Length);
                var logical = access.Bytes == sizeof(byte) ? Xor(physical, Const(1)) : physical;
                var offset = And(logical, M68000NativeConstants.BankBytes - 1);
                BeginIf(Equal(Binary(Dynarec.IrOp.LessUnsigned, offset, minimum), 0));
                WriteNativeMemoryRaw(address, value, access);
                EndIf();
            }
            else WriteNativeMemoryRaw(address, value, access);
            EndIf();
            BeginIf(Equal(direct, 0));
            CallService((M68000NativeConstants.Helper)access.WriteService, null, [address, value]);
            EndIf();
        }
        private void WriteNativeMemoryRaw(Dynarec.Value address, Dynarec.Value value, Dynarec.MemoryAccess access)
        {
            int before = _b.AddExit(_key, [], false);
            int after = _b.AddExit(_key, [], true);
            _b.Effect(Dynarec.IrOp.StoreMemory, address, value, Dynarec.Value.None,
                immediate: (ulong)before, high: (ulong)after, auxiliary: _b.AddMemoryAccess(access));
        }
        private Dynarec.Value CallService(M68000NativeConstants.Helper helper,
            Dynarec.DataType? type, ReadOnlySpan<Dynarec.Value> arguments)
        {
            int before = _b.AddExit(_key, [], false);
            int after = _b.AddExit(_key, [], true);
            Dynarec.Value result = _b.Call((int)helper, arguments, type, before, out int site);
            _b.SetCallSuccessExit(site, after);
            return result;
        }
        private void BeginIf(Dynarec.Value condition)
        {
            int taken = _b.CreateBlock();
            int other = _b.CreateBlock();
            _b.Branch(condition, taken, other);
            _joins.Push(other);
            _b.SelectBlock(taken);
        }
        private void EndIf()
        {
            int other = _joins.Pop();
            _b.Jump(other);
            _b.SelectBlock(other);
        }
        private void ExitWhen(Dynarec.Value condition, int snapshot, Dynarec.ExitReason reason)
        {
            int exit = _b.CreateBlock();
            int next = _b.CreateBlock();
            _b.Branch(condition, exit, next);
            _b.SelectBlock(exit);
            _b.Exit(reason, snapshot);
            _b.SelectBlock(next);
        }


        private Dynarec.Value Const(uint value) => _b.Constant(Dynarec.DataType.I32, value);
        private Dynarec.Value Binary(Dynarec.IrOp op, Dynarec.Value x, Dynarec.Value y)
            => _b.Emit(op, Dynarec.DataType.I32, x, y);
        private Dynarec.Value Add(Dynarec.Value x, Dynarec.Value y) => Binary(Dynarec.IrOp.Add, x, y);
        private Dynarec.Value Sub(Dynarec.Value x, Dynarec.Value y) => Binary(Dynarec.IrOp.Subtract, x, y);
        private Dynarec.Value And(Dynarec.Value x, uint mask) => Binary(Dynarec.IrOp.And, x, Const(mask));
        private Dynarec.Value Or(Dynarec.Value x, Dynarec.Value y) => Binary(Dynarec.IrOp.Or, x, y);
        private Dynarec.Value Xor(Dynarec.Value x, Dynarec.Value y) => Binary(Dynarec.IrOp.Xor, x, y);
        private Dynarec.Value ShiftLeft(Dynarec.Value x, uint count) => Binary(Dynarec.IrOp.ShiftLeft, x, Const(count));
        private Dynarec.Value ShiftRight(Dynarec.Value x, uint count) => Binary(Dynarec.IrOp.ShiftRight, x, Const(count));
        private Dynarec.Value Equal(Dynarec.Value x, uint value) => Binary(Dynarec.IrOp.Equal, x, Const(value));
        private Dynarec.Value NonZero(Dynarec.Value x) => Binary(Dynarec.IrOp.LessUnsigned, Const(0), x);
        private Dynarec.Value Not(Dynarec.Value x) => Unary(Dynarec.IrOp.Not, x, Dynarec.DataType.I32);
        private Dynarec.Value Load(int offset) => _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I32, auxiliary: Field(offset, Dynarec.DataType.I32));
        private void Store(int offset, Dynarec.Value value) => _b.Effect(Dynarec.IrOp.StoreState, value, Dynarec.Value.None, Dynarec.Value.None, auxiliary: Field(offset, value.Type));
        private Dynarec.Value Scratch(M68000NativeConstants.Temporary slot) => Load(M68000NativeConstants.Scratch(slot));
        private void Scratch(M68000NativeConstants.Temporary slot, Dynarec.Value value) => Store(M68000NativeConstants.Scratch(slot), value);
        private Dynarec.Value Ir => Load(M68000NativeConstants.Ir);
        private Dynarec.Value Pc => Load(M68000NativeConstants.Pc);
        private void SetPc(Dynarec.Value value) => Store(M68000NativeConstants.Pc, value);

        private RegisterReference FixedRegister(int index)
        {
            if ((uint)index >= M68000NativeConstants.RegisterCount) throw new ArgumentOutOfRangeException(nameof(index));
            return new(Dynarec.Value.None, index);
        }
        private RegisterReference OpcodeRegister(bool x, bool address = false)
        {
            // Fields 11..9 and 2..0 select a register in the D0..D7 or A0..A7 array.
            var offset = And(x ? ShiftRight(Ir, 7) : ShiftLeft(Ir, 2),
                (M68000NativeConstants.DataRegisters - 1u) * sizeof(uint));
            if (address) offset = Or(offset, Const(M68000NativeConstants.DataRegisters * sizeof(uint)));
            return new(offset);
        }
        private RegisterReference DataX => OpcodeRegister(x: true);
        private RegisterReference DataY => OpcodeRegister(x: false);
        private RegisterReference AddressX => OpcodeRegister(x: true, address: true);
        private RegisterReference AddressY => OpcodeRegister(x: false, address: true);
        private RegisterReference StackPointer => FixedRegister(M68000NativeConstants.RegisterCount - 1);
        private static Dynarec.MemoryAccess RegisterAccess => new(M68000NativeConstants.RegisterSpace, sizeof(uint), sizeof(uint), false, false,
            (int)M68000NativeConstants.Helper.MemoryReadRegister, (int)M68000NativeConstants.Helper.MemoryWriteRegister);
        private Dynarec.Value RegisterAddress(RegisterReference register)
            => register.Constant >= 0
                ? _b.Constant(Dynarec.DataType.I64, (ulong)register.Constant * sizeof(uint))
                : Unary(Dynarec.IrOp.ZeroExtend, register.ByteOffset, Dynarec.DataType.I64);
        private Dynarec.Value Read(RegisterReference register)
        {
            if (!_cpu._useNativeGuestRegisters)
                return ReadNativeMemory(RegisterAddress(register), Dynarec.DataType.I32, RegisterAccess);
            return register.Constant >= 0
                ? Load(register.Constant * sizeof(uint))
                : _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I32, register.ByteOffset,
                    immediate: M68000NativeConstants.RegisterBytes, auxiliary: 0);
        }
        private void Write(RegisterReference register, Dynarec.Value value)
        {
            if (!_cpu._useNativeGuestRegisters)
                WriteNativeMemory(RegisterAddress(register), value, RegisterAccess);
            else if (register.Constant >= 0)
                Store(register.Constant * sizeof(uint), value);
            else
                _b.Effect(Dynarec.IrOp.StoreState, value, register.ByteOffset, Dynarec.Value.None,
                    immediate: M68000NativeConstants.RegisterBytes, auxiliary: 0);
        }
        private Dynarec.Value Read(RegisterReference register, int bits)
            => M68000Arithmetic.Truncate(_b, Read(register), bits);
        private void WriteSized(RegisterReference register, Dynarec.Value value, int bits)
            => Write(register, M68000Arithmetic.MergeRegister(_b, Read(register), value, bits));

        private M68000Arithmetic.Flags Flags => new(Load(M68000NativeConstants.Negative), Load(M68000NativeConstants.NotZero), Load(M68000NativeConstants.Overflow), Load(M68000NativeConstants.Carry));
        private void WriteFlags(M68000Arithmetic.Flags flags, bool extend)
        {
            Store(M68000NativeConstants.Negative, flags.Negative);
            Store(M68000NativeConstants.NotZero, flags.NotZero);
            Store(M68000NativeConstants.Overflow, flags.Overflow);
            Store(M68000NativeConstants.Carry, flags.Carry);
            if (extend) Store(M68000NativeConstants.Extend, flags.Carry);
        }
        private Dynarec.Value Condition(int condition) => M68000Arithmetic.Condition(_b, Flags, condition);
        private Dynarec.Value CallValue(M68000NativeConstants.Helper helper, params Dynarec.Value[] arguments)
            => CallService(helper, Dynarec.DataType.I32, arguments);
        private void Call(M68000NativeConstants.Helper helper, params Dynarec.Value[] arguments)
            => CallService(helper, null, arguments);
        private Dynarec.Value Immediate(int bits) => bits switch
        {
            M68000Constants.ByteBits => And(Immediate16(), M68000Constants.ByteMask),
            M68000Constants.WordBits => Immediate16(),
            M68000Constants.LongBits => Immediate32(),
            _ => throw new ArgumentOutOfRangeException(nameof(bits))
        };
        private void ChargeClocks(Dynarec.Value clocks)
        {
            // The ratio may change without discarding already translated instructions.
            var scaled = Scratch(M68000NativeConstants.Temporary.ScaledClock);
            BeginIf(Equal(scaled, 0));
            var delta = _cpu.MUL == 1 ? clocks : Binary(Dynarec.IrOp.Multiply, clocks, Const((uint)_cpu.MUL));
            Store(M68000NativeConstants.Cycles, Add(Load(M68000NativeConstants.Cycles), delta));
            EndIf();
            BeginIf(scaled);
            Call(M68000NativeConstants.Helper.ChargeClocks, clocks);
            EndIf();
        }
        private void SkipRefresh() => Call(M68000NativeConstants.Helper.SkipRefresh);
    }
}
