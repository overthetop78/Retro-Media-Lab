using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000JitConstants;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using A = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrArithmetic;
using M = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000InstructionMetadata;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private readonly J.Builder _b;
        private readonly Cpu68000<TBus> _cpu;
        private readonly J.Key _key;
        private readonly M.Descriptor _descriptor;
        private readonly ushort _opcode;
        private readonly record struct RegisterReference(J.Value Index, int Constant = -1);

        internal PortableInstructionEmitter(Cpu68000<TBus> cpu, J.Key key)
        {
            _cpu = cpu;
            _key = key;
            _opcode = (ushort)(key.Mode >> N.OpcodeShift);
            _descriptor = M.Get(checked((uint)(key.Mode >> N.GroupShift)));
            _b = new J.Builder(key, N.StateBytes, floatingStatusObservable: false);
            _b.Checkpoint(key.Pc, 0);
        }

        private J.Value Const(uint value) => _b.Constant(value);
        private J.Value Binary(J.IrOp op, J.Value x, J.Value y)
            => _b.Binary(op, x, y, J.IrType.I32);
        private J.Value Add(J.Value x, J.Value y) => Binary(J.IrOp.Add, x, y);
        private J.Value Sub(J.Value x, J.Value y) => Binary(J.IrOp.Subtract, x, y);
        private J.Value And(J.Value x, uint mask) => Binary(J.IrOp.And, x, Const(mask));
        private J.Value Or(J.Value x, J.Value y) => Binary(J.IrOp.Or, x, y);
        private J.Value Xor(J.Value x, J.Value y) => Binary(J.IrOp.Xor, x, y);
        private J.Value ShiftLeft(J.Value x, uint count) => Binary(J.IrOp.ShiftLeft, x, Const(count));
        private J.Value ShiftRight(J.Value x, uint count) => Binary(J.IrOp.ShiftRight, x, Const(count));
        private J.Value Equal(J.Value x, uint value) => Binary(J.IrOp.Equal, x, Const(value));
        private J.Value NonZero(J.Value x) => Binary(J.IrOp.LessUnsigned, Const(0), x);
        private J.Value Not(J.Value x) => _b.Unary(J.IrOp.Not, x, J.IrType.I32);
        private J.Value Load(int offset) => _b.LoadState(offset, J.IrType.I32);
        private void Store(int offset, J.Value value) => _b.StoreState(offset, value);
        private J.Value Scratch(N.Temporary slot) => Load(N.Scratch(slot));
        private void Scratch(N.Temporary slot, J.Value value) => Store(N.Scratch(slot), value);
        private J.Value Ir => Load(N.Ir);
        private J.Value Pc => Load(N.Pc);
        private void SetPc(J.Value value) => Store(N.Pc, value);

        private RegisterReference FixedRegister(int index)
        {
            if ((uint)index >= N.RegisterCount) throw new ArgumentOutOfRangeException(nameof(index));
            return new(J.Value.None, index);
        }
        private RegisterReference OpcodeRegister(bool x, bool address = false)
        {
            J.Value index = And(ShiftRight(Ir, x ? 9u : 0u), N.DataRegisters - 1u);
            if (address) index = Add(index, Const(N.DataRegisters));
            return new(index);
        }
        private RegisterReference DataX => OpcodeRegister(x: true);
        private RegisterReference DataY => OpcodeRegister(x: false);
        private RegisterReference AddressX => OpcodeRegister(x: true, address: true);
        private RegisterReference AddressY => OpcodeRegister(x: false, address: true);
        private RegisterReference StackPointer => FixedRegister(N.RegisterCount - 1);
        private static J.Access RegisterAccess => new(N.RegisterSpace, sizeof(uint), sizeof(uint), J.ByteOrder.Little, false);
        private J.Value RegisterAddress(J.Value index)
            => _b.Unary(J.IrOp.ZeroExtend, ShiftLeft(index, 2), J.IrType.I64);
        private J.Value Read(RegisterReference register)
            => register.Constant >= 0
                ? Load(register.Constant * sizeof(uint))
                : _b.Read(RegisterAddress(register.Index), J.IrType.I32, RegisterAccess);
        private void Write(RegisterReference register, J.Value value)
        {
            if (register.Constant >= 0) Store(register.Constant * sizeof(uint), value);
            else _b.Write(RegisterAddress(register.Index), value, RegisterAccess);
        }
        private J.Value Read(RegisterReference register, int bits)
            => A.Truncate(_b, Read(register), bits);
        private void WriteSized(RegisterReference register, J.Value value, int bits)
            => Write(register, A.MergeRegister(_b, Read(register), value, bits));

        private A.Flags Flags => new(Load(N.Negative), Load(N.NotZero), Load(N.Overflow), Load(N.Carry));
        private void WriteFlags(A.Flags flags, bool extend)
        {
            Store(N.Negative, flags.Negative);
            Store(N.NotZero, flags.NotZero);
            Store(N.Overflow, flags.Overflow);
            Store(N.Carry, flags.Carry);
            if (extend) Store(N.Extend, flags.Carry);
        }
        private J.Value Condition(int condition) => A.Condition(_b, Flags, condition);
        private J.Value CallValue(N.Helper helper, params J.Value[] arguments)
            => _b.Call((int)helper, J.IrType.I32, arguments);
        private void Call(N.Helper helper, params J.Value[] arguments)
            => _b.Call((int)helper, null, arguments);
        private J.Value Immediate16() => CallValue(N.Helper.Immediate16);
        private J.Value Immediate32() => CallValue(N.Helper.Immediate32);
        private J.Value Immediate(int bits) => bits switch
        {
            C.ByteBits => And(Immediate16(), C.ByteMask),
            C.WordBits => Immediate16(),
            C.LongBits => Immediate32(),
            _ => throw new ArgumentOutOfRangeException(nameof(bits))
        };
        private void ChargeClocks(J.Value clocks) => Call(N.Helper.ChargeClocks, clocks);
        private void SkipRefresh() => Call(N.Helper.SkipRefresh);
    }
}
