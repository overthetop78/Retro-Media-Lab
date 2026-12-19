using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using A = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrArithmetic;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kJitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private readonly J.Builder _b;
        private readonly NativeScalarLayout _layout;
        private readonly J.Key _key;
        private readonly ushort _opcode;
        private readonly ushort _tag;

        internal PortableInstructionEmitter(NativeScalarLayout layout, J.Key key)
        {
            _layout = layout;
            _key = key;
            _opcode = (ushort)(key.Mode >> N.PointBits);
            _tag = JitOpcodeTags.Value[_opcode];
            _b = new J.Builder(key, layout.StateBytes, floatingStatusObservable: false);
            _b.Checkpoint(key.Pc, 0);
        }

        private J.Value U(uint value) => _b.Constant(value);
        private J.Value B(J.IrOp op, J.Value x, J.Value y)
            => _b.Binary(op, x, y, J.IrType.I32);
        private J.Value Add(J.Value x, J.Value y) => B(J.IrOp.Add, x, y);
        private J.Value Sub(J.Value x, J.Value y) => B(J.IrOp.Subtract, x, y);
        private J.Value And(J.Value x, uint mask) => B(J.IrOp.And, x, U(mask));
        private J.Value Or(J.Value x, J.Value y) => B(J.IrOp.Or, x, y);
        private J.Value Xor(J.Value x, J.Value y) => B(J.IrOp.Xor, x, y);
        private J.Value Shl(J.Value value, uint count) => B(J.IrOp.ShiftLeft, value, U(count));
        private J.Value Shr(J.Value value, uint count) => B(J.IrOp.ShiftRight, value, U(count));
        private J.Value Equal(J.Value value, uint other) => B(J.IrOp.Equal, value, U(other));
        private J.Value NonZero(J.Value value) => B(J.IrOp.LessUnsigned, U(0), value);
        private J.Value Not(J.Value value) => _b.Unary(J.IrOp.Not, value, J.IrType.I32);
        private J.Value Load(N.Word field) => _b.LoadState(_layout[field], J.IrType.I32);
        private void Store(N.Word field, J.Value value) => _b.StoreState(_layout[field], value);
        private J.Value Pc => Load(N.Word.ExecutionPc);
        private J.Value Cycles => Load(N.Word.ExecutionCycles);
        private void SetPc(J.Value value) => Store(N.Word.ExecutionPc, value);
        private J.Value CallValue(N.Helper helper, params J.Value[] arguments)
            => _b.Call((int)helper, J.IrType.I32, arguments);
        private void Call(N.Helper helper, params J.Value[] arguments)
            => _b.Call((int)helper, null, arguments);

        private static J.Access RegisterAccess(bool address)
            => new(address ? N.AddressRegisterSpace : N.DataRegisterSpace,
                sizeof(uint), sizeof(uint), J.ByteOrder.Little, false);
        private J.Value RegisterPointer(J.Value index)
            => _b.Unary(J.IrOp.ZeroExtend, Shl(index, 2), J.IrType.I64);
        private J.Value ReadRegister(bool address, int index)
            => _b.Read(_b.Constant(checked((ulong)index * sizeof(uint))), J.IrType.I32, RegisterAccess(address));
        private void WriteRegister(bool address, int index, J.Value value)
            => _b.Write(_b.Constant(checked((ulong)index * sizeof(uint))), value, RegisterAccess(address));
        private J.Value ReadRegister(bool address, int index, int bits)
            => A.Truncate(_b, ReadRegister(address, index), bits);
        private void WriteRegisterSized(bool address, int index, J.Value value, int bits)
            => WriteRegister(address, index, A.MergeRegister(_b, ReadRegister(address, index), value, bits));
        private J.Value ReadIndexedRegister(J.Value extension)
        {
            J.Value index = And(Shr(extension, 12), 7);
            J.Value pointer = RegisterPointer(index);
            J.Value data = _b.Read(pointer, J.IrType.I32, RegisterAccess(address: false));
            J.Value address = _b.Read(pointer, J.IrType.I32, RegisterAccess(address: true));
            J.Value value = _b.Choose(NonZero(And(extension, 0x8000)), address, data);
            return _b.Choose(NonZero(And(extension, 0x0800)), value, A.SignExtend(_b, value, C.WordBits));
        }

        private void PreIo() => Store(N.Word.CycleIo, Cycles);
        private void PostIo() => Store(N.Word.ExecutionCycles, Load(N.Word.CycleIo));
        private A.Flags Flags => new(Load(N.Word.Negative), Load(N.Word.NotZero),
            Load(N.Word.Overflow), Load(N.Word.Carry));
        private J.Value Condition(int condition) => A.Condition(_b, Flags, condition);
        private void WriteArithmeticFlags(A.Flags flags, bool extend)
        {
            Store(N.Word.NotZero, flags.NotZero);
            Store(N.Word.Carry, flags.Carry);
            if (extend) Store(N.Word.Extend, flags.Carry);
            Store(N.Word.Overflow, flags.Overflow);
            Store(N.Word.Negative, flags.Negative);
        }
        private void WriteLogicalFlags(J.Value result, int bits)
        {
            Store(N.Word.Carry, U(0));
            Store(N.Word.Overflow, U(0));
            Store(N.Word.NotZero, result);
            Store(N.Word.Negative, Shr(result, (uint)(bits - C.ByteBits)));
        }

        private J.Destination Destination()
            => new(_b.Unary(J.IrOp.ZeroExtend, Sub(Pc, Load(N.Word.FetchBias)), J.IrType.I64),
                _b.LoadState(_layout[N.Word.Mode], J.IrType.I64),
                _b.LoadState(_layout[N.Word.Variant], J.IrType.I64));
        private void Complete(OpcodeExit exit) => Complete(U((uint)exit));
        private void Complete(J.Value exit)
        {
            Store(N.Word.Exit, exit);
            Store(N.Word.Point, U((uint)N.Point.Complete));
            ulong mode = (uint)N.Point.Complete | ((ulong)_opcode << N.PointBits);
            _b.StoreState(_layout[N.Word.Mode], _b.Constant(mode));
            _b.StoreState(_layout[N.Word.Variant], _b.Constant(0UL));
            _b.Guard(U(1), Destination(), J.Exit.Stopped, 0);
        }
        private void Ret(J.Value clocks)
        {
            J.Value remaining = Sub(Cycles, clocks);
            Store(N.Word.ExecutionCycles, remaining);
            J.Value next = B(J.IrOp.LessSigned, U(0), remaining);
            Complete(_b.Choose(next, U((uint)OpcodeExit.Next), U((uint)OpcodeExit.End)));
        }
        private void Ret()
        {
            if (!C68kOpcodeMetadata.TryGetRetCycles(_tag, out int clocks))
                throw new InvalidOperationException(N.StateError);
            Ret(U(checked((uint)clocks)));
        }
        private void EndWithFixedDebit()
        {
            if (!C68kOpcodeMetadata.TryGetEndDebit(_tag, out int clocks))
                throw new InvalidOperationException(N.StateError);
            Store(N.Word.ExecutionCycles, Sub(Cycles, U(checked((uint)clocks))));
            Complete(OpcodeExit.End);
        }
        private bool TryEmitFaultStub()
        {
            if (!C68kOpcodeMetadata.IsFaultStub(_tag)) return false;
            Store(N.Word.Status, Or(Load(N.Word.Status), U(Faulted)));
            Store(N.Word.ExecutionCycles, U(0));
            Complete(OpcodeExit.ReallyEnd);
            return true;
        }
    }
}
