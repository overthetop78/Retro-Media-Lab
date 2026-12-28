using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Arithmetic = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationArithmetic;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        internal static readonly Dynarec.TranslationIdentity FrontendIdentity = new(
            new Guid(C68kConstants.FrontendId), C68kConstants.FrontendRevision,
            C68kConstants.StateRevision, C68kConstants.HelperRevision);
        private readonly Dynarec.RegionBuilder _b;
        private readonly Dynarec.TranslationLocation _key;
        private readonly ushort _opcode;
        private readonly ushort _tag;
        private readonly int _entry;
        private readonly Stack<int> _joins = new();
        private bool _ended;
        private readonly bool _useReadWindow;

        internal PortableInstructionEmitter(NativeScalarLayout layout, Dynarec.TranslationLocation key, bool useReadWindow)
        {
            _key = key;
            _useReadWindow = useReadWindow;
            _opcode = checked((ushort)(key.Pc >> C68kConstants.InstructionAlignmentShift));
            _tag = C68kOpcodeTags.Value[_opcode];
            var fields = new Dynarec.StateField[(int)C68kConstants.Word.Count];
            for (int index = 0; index < fields.Length; index++)
            {
                var field = (C68kConstants.Word)index;
                fields[index] = new(index, layout[field],
                    field is C68kConstants.Word.Mode or C68kConstants.Word.Variant
                        ? Dynarec.DataType.I64 : Dynarec.DataType.I32);
            }
            _b = new(FrontendIdentity, key, layout.StateBytes, fields);
            _entry = _b.CreateBlock();
            _b.SelectBlock(_entry);
            _b.Effect(Dynarec.IrOp.BudgetGuard, Dynarec.Value.None, Dynarec.Value.None,
                Dynarec.Value.None, immediate: C68kConstants.BodyBudget, auxiliary: _b.AddExit(_key, [], false));
        }
        private Dynarec.Value Constant(ulong value) => _b.Constant(Dynarec.DataType.I64, value);
        private Dynarec.Value Unary(Dynarec.IrOp op, Dynarec.Value value, Dynarec.DataType type)
            => _b.Emit(op, type, value);
        private Dynarec.Value EmitBinary(Dynarec.IrOp op, Dynarec.Value first, Dynarec.Value second, Dynarec.DataType type)
            => _b.Emit(op, type, first, second);
        private Dynarec.Value Choose(Dynarec.Value condition, Dynarec.Value taken, Dynarec.Value other)
            => _b.Emit(Dynarec.IrOp.Select, taken.Type, condition, taken, other);
        private Dynarec.Value LoadWide(C68kConstants.Word field)
            => _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I64, auxiliary: (int)field);
        private Dynarec.Value ReadMemory(Dynarec.Value address, Dynarec.DataType type, Dynarec.MemoryAccess access)
        {
            int before = _b.AddExit(_key, [], false);
            int after = _b.AddExit(_key, [], true);
            return _b.Emit(Dynarec.IrOp.LoadMemory, type, address,
                immediate: (ulong)before, high: (ulong)after, auxiliary: _b.AddMemoryAccess(access));
        }
        private void WriteMemory(Dynarec.Value address, Dynarec.Value value, Dynarec.MemoryAccess access)
        {
            int before = _b.AddExit(_key, [], false);
            int after = _b.AddExit(_key, [], true);
            _b.Effect(Dynarec.IrOp.StoreMemory, address, value, Dynarec.Value.None,
                immediate: (ulong)before, high: (ulong)after, auxiliary: _b.AddMemoryAccess(access));
        }
        private Dynarec.Value CallService(C68kConstants.Helper helper,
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
            _ended = false;
        }
        private void EndIf()
        {
            int other = _joins.Pop();
            if (!_ended) _b.Jump(other);
            _b.SelectBlock(other);
            _ended = false;
        }


        private Dynarec.Value U(uint value) => _b.Constant(Dynarec.DataType.I32, value);
        private Dynarec.Value B(Dynarec.IrOp op, Dynarec.Value x, Dynarec.Value y)
            => _b.Emit(op, Dynarec.DataType.I32, x, y);
        private Dynarec.Value Add(Dynarec.Value x, Dynarec.Value y) => B(Dynarec.IrOp.Add, x, y);
        private Dynarec.Value Sub(Dynarec.Value x, Dynarec.Value y) => B(Dynarec.IrOp.Subtract, x, y);
        private Dynarec.Value And(Dynarec.Value x, uint mask) => B(Dynarec.IrOp.And, x, U(mask));
        private Dynarec.Value Or(Dynarec.Value x, Dynarec.Value y) => B(Dynarec.IrOp.Or, x, y);
        private Dynarec.Value Xor(Dynarec.Value x, Dynarec.Value y) => B(Dynarec.IrOp.Xor, x, y);
        private Dynarec.Value Shl(Dynarec.Value value, uint count) => B(Dynarec.IrOp.ShiftLeft, value, U(count));
        private Dynarec.Value Shr(Dynarec.Value value, uint count) => B(Dynarec.IrOp.ShiftRight, value, U(count));
        private Dynarec.Value Equal(Dynarec.Value value, uint other) => B(Dynarec.IrOp.Equal, value, U(other));
        private Dynarec.Value NonZero(Dynarec.Value value) => B(Dynarec.IrOp.LessUnsigned, U(0), value);
        private Dynarec.Value Not(Dynarec.Value value) => Unary(Dynarec.IrOp.Not, value, Dynarec.DataType.I32);
        private Dynarec.Value Load(C68kConstants.Word field) => _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I32, auxiliary: (int)field);
        private void Store(C68kConstants.Word field, Dynarec.Value value) => _b.Effect(Dynarec.IrOp.StoreState, value, Dynarec.Value.None, Dynarec.Value.None, auxiliary: (int)field);
        private Dynarec.Value Pc => Load(C68kConstants.Word.ExecutionPc);
        private Dynarec.Value Cycles => Load(C68kConstants.Word.ExecutionCycles);
        private void SetPc(Dynarec.Value value) => Store(C68kConstants.Word.ExecutionPc, value);
        private Dynarec.Value CallValue(C68kConstants.Helper helper, params Dynarec.Value[] arguments)
            => CallService(helper, Dynarec.DataType.I32, arguments);
        private void Call(C68kConstants.Helper helper, params Dynarec.Value[] arguments)
            => CallService(helper, null, arguments);

        private static Dynarec.MemoryAccess RegisterAccess(bool address)
            => new(address ? C68kConstants.AddressRegisterSpace : C68kConstants.DataRegisterSpace,
                sizeof(uint), sizeof(uint), false, false,
                (int)(address ? C68kConstants.Helper.ReadAddressRegister : C68kConstants.Helper.ReadDataRegister),
                (int)(address ? C68kConstants.Helper.WriteAddressRegister : C68kConstants.Helper.WriteDataRegister));
        private Dynarec.Value RegisterPointer(Dynarec.Value index)
            => Unary(Dynarec.IrOp.ZeroExtend, Shl(index, 2), Dynarec.DataType.I64);
        private Dynarec.Value ReadRegister(bool address, int index)
            => ReadMemory(Constant(checked((ulong)index * sizeof(uint))), Dynarec.DataType.I32, RegisterAccess(address));
        private void WriteRegister(bool address, int index, Dynarec.Value value)
            => WriteMemory(Constant(checked((ulong)index * sizeof(uint))), value, RegisterAccess(address));
        private Dynarec.Value ReadRegister(bool address, int index, int bits)
            => M68000Arithmetic.Truncate(_b, ReadRegister(address, index), bits);
        private void WriteRegisterSized(bool address, int index, Dynarec.Value value, int bits)
            => WriteRegister(address, index, M68000Arithmetic.MergeRegister(_b, ReadRegister(address, index), value, bits));
        private Dynarec.Value ReadIndexedRegister(Dynarec.Value extension)
        {
            Dynarec.Value index = And(Shr(extension, 12), 7);
            Dynarec.Value pointer = RegisterPointer(index);
            Dynarec.Value data = ReadMemory(pointer, Dynarec.DataType.I32, RegisterAccess(address: false));
            Dynarec.Value address = ReadMemory(pointer, Dynarec.DataType.I32, RegisterAccess(address: true));
            Dynarec.Value value = Choose(NonZero(And(extension, 0x8000)), address, data);
            return Choose(NonZero(And(extension, 0x0800)), value, M68000Arithmetic.SignExtend(_b, value, M68000Constants.WordBits));
        }

        private void PreIo() => Store(C68kConstants.Word.CycleIo, Cycles);
        private void PostIo() => Store(C68kConstants.Word.ExecutionCycles, Load(C68kConstants.Word.CycleIo));
        private M68000Arithmetic.Flags Flags => new(Load(C68kConstants.Word.Negative), Load(C68kConstants.Word.NotZero),
            Load(C68kConstants.Word.Overflow), Load(C68kConstants.Word.Carry));
        private Dynarec.Value Condition(int condition) => M68000Arithmetic.Condition(_b, Flags, condition);
        private void WriteArithmeticFlags(M68000Arithmetic.Flags flags, bool extend)
        {
            Store(C68kConstants.Word.NotZero, flags.NotZero);
            Store(C68kConstants.Word.Carry, flags.Carry);
            if (extend) Store(C68kConstants.Word.Extend, flags.Carry);
            Store(C68kConstants.Word.Overflow, flags.Overflow);
            Store(C68kConstants.Word.Negative, flags.Negative);
        }
        private void WriteLogicalFlags(Dynarec.Value result, int bits)
        {
            Store(C68kConstants.Word.Carry, U(0));
            Store(C68kConstants.Word.Overflow, U(0));
            Store(C68kConstants.Word.NotZero, result);
            Store(C68kConstants.Word.Negative, Shr(result, (uint)(bits - M68000Constants.ByteBits)));
        }

        private int Destination()
            => _b.AddExit(new(0, 0, 0, 0), [], true,
            [
                new(Dynarec.LocationField.Pc, Unary(Dynarec.IrOp.ZeroExtend,
                    Sub(Pc, Load(C68kConstants.Word.FetchBias)), Dynarec.DataType.I64)),
                new(Dynarec.LocationField.Mode, LoadWide(C68kConstants.Word.Mode)),
                new(Dynarec.LocationField.Variant, LoadWide(C68kConstants.Word.Variant))
            ]);

        private void Complete(OpcodeExit exit)
        {
            Store(C68kConstants.Word.Exit, U((uint)exit));
            Store(C68kConstants.Word.Point, U((uint)C68kConstants.Point.Complete));
            Store(C68kConstants.Word.Mode, Constant((ulong)C68kConstants.Point.Complete));
            Store(C68kConstants.Word.Variant, Constant(_key.Variant));
            _b.Effect(Dynarec.IrOp.ChargeCycles, Dynarec.Value.None, Dynarec.Value.None, Dynarec.Value.None, immediate: C68kConstants.BodyBudget);
            _b.Exit(Dynarec.ExitReason.Stop, Destination());
            _ended = true;
        }
        private void Ret(Dynarec.Value clocks)
        {
            Dynarec.Value remaining = Sub(Cycles, clocks);
            Store(C68kConstants.Word.ExecutionCycles, remaining);
            Dynarec.Value next = B(Dynarec.IrOp.LessSigned, U(0), remaining);
            BeginIf(next);
            DispatchNext();
            EndIf();
            Complete(OpcodeExit.End);
        }
        private void Ret()
        {
            if (!C68kOpcodeMetadata.TryGetRetCycles(_tag, out int clocks))
                throw new InvalidOperationException(C68kConstants.StateError);
            Ret(U(checked((uint)clocks)));
        }
        private void EndWithFixedDebit()
        {
            if (!C68kOpcodeMetadata.TryGetEndDebit(_tag, out int clocks))
                throw new InvalidOperationException(C68kConstants.StateError);
            Store(C68kConstants.Word.ExecutionCycles, Sub(Cycles, U(checked((uint)clocks))));
            Complete(OpcodeExit.End);
        }
        private bool TryEmitFaultStub()
        {
            if (!C68kOpcodeMetadata.IsFaultStub(_tag)) return false;
            Store(C68kConstants.Word.Status, Or(Load(C68kConstants.Word.Status), U(Faulted)));
            Store(C68kConstants.Word.ExecutionCycles, U(0));
            Complete(OpcodeExit.ReallyEnd);
            return true;
        }
    }
}
