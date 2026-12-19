using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI.Arm7JitConstants;
using R = RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI;

internal static unsafe partial class Arm7Di
{
    private sealed partial class PortableInstructionEmitter
    {
        private readonly J.Builder _b;
        private readonly J.Key _key;
        private readonly uint _opcode;
        internal PortableInstructionEmitter(J.Key key)
        {
            _key = key;
            _opcode = (uint)(key.Mode >> N.PointBits);
            _b = new J.Builder(key, N.StateBytes, floatingStatusObservable: false);
            _b.Checkpoint(key.Pc, 0);
        }
        private J.Value U(uint value) => _b.Constant(value);
        private J.Value Binary(J.IrOp operation, J.Value first, J.Value second)
            => _b.Binary(operation, first, second, J.IrType.I32);
        private J.Value Add(J.Value first, J.Value second) => Binary(J.IrOp.Add, first, second);
        private J.Value Sub(J.Value first, J.Value second) => Binary(J.IrOp.Subtract, first, second);
        private J.Value And(J.Value first, uint mask) => Binary(J.IrOp.And, first, U(mask));
        private J.Value Or(J.Value first, J.Value second) => Binary(J.IrOp.Or, first, second);
        private J.Value Xor(J.Value first, J.Value second) => Binary(J.IrOp.Xor, first, second);
        private J.Value Not(J.Value value) => _b.Unary(J.IrOp.Not, value, J.IrType.I32);
        private J.Value Equal(J.Value value, uint other) => Binary(J.IrOp.Equal, value, U(other));
        private J.Value NonZero(J.Value value) => Binary(J.IrOp.LessUnsigned, U(0), value);
        private J.Value LoadWord(int word) => _b.LoadState(word * sizeof(uint), J.IrType.I32);
        private void StoreWord(int word, J.Value value) => _b.StoreState(word * sizeof(uint), value);
        private J.Value Register(int register) => LoadWord(register);
        private J.Value Register(R register) => LoadWord((int)register);
        private void Register(int register, J.Value value) => StoreWord(register, value);
        private void Register(R register, J.Value value) => StoreWord((int)register, value);
        private J.Value Flags => Register(R.RN_PSR_FLAGS);
        private J.Value CarryIn => NonZero(And(Flags, N.Carry));
        private void Charge(uint clocks) => Charge(U(clocks));
        private void Charge(J.Value clocks) => Register(R.CYCL_CNT, Sub(Register(R.CYCL_CNT), clocks));
        private J.Value CallValue(N.Helper helper, params J.Value[] arguments)
            => _b.Call((int)helper, J.IrType.I32, arguments);
        private void Call(N.Helper helper, params J.Value[] arguments)
            => _b.Call((int)helper, null, arguments);
        private J.Value ShiftLeft(J.Value value, J.Value count) => Binary(J.IrOp.ShiftLeft, value, count);
        private J.Value ShiftRight(J.Value value, J.Value count) => Binary(J.IrOp.ShiftRight, value, count);
        private J.Value ShiftArithmetic(J.Value value, J.Value count) => Binary(J.IrOp.ShiftArithmetic, value, count);
        private J.Value RotateRight(J.Value value, J.Value count) => Binary(J.IrOp.RotateRight, value, count);
        private J.Value Condition()
        {
            J.Value flags = Flags;
            J.Value n = NonZero(And(flags, N.Negative)), z = NonZero(And(flags, N.Zero));
            J.Value c = NonZero(And(flags, N.Carry)), v = NonZero(And(flags, N.Overflow));
            J.Value nvEqual = Binary(J.IrOp.Equal, n, v);
            return (_opcode >> 28) switch
            {
                0 => z, 1 => Equal(z, 0), 2 => c, 3 => Equal(c, 0),
                4 => n, 5 => Equal(n, 0), 6 => v, 7 => Equal(v, 0),
                8 => Binary(J.IrOp.And, c, Equal(z, 0)),
                9 => Or(Equal(c, 0), z),
                10 => nvEqual, 11 => Equal(nvEqual, 0),
                12 => Binary(J.IrOp.And, Equal(z, 0), nvEqual),
                13 => Or(z, Equal(nvEqual, 0)),
                14 => U(1), _ => U(0)
            };
        }
        private void WriteNz(J.Value result)
        {
            J.Value nz = Or(And(result, N.Negative), _b.Choose(Equal(result, 0), U(N.Zero), U(0)));
            Register(R.RN_PSR_FLAGS, Or(And(Flags, ~(N.Negative | N.Zero)), nz));
        }
        private void WriteLogicalFlags(J.Value result, J.Value carry)
        {
            J.Value nz = Or(And(result, N.Negative), _b.Choose(Equal(result, 0), U(N.Zero), U(0)));
            Register(R.RN_PSR_FLAGS, Or(And(Flags, ~(N.Negative | N.Zero | N.Carry)),
                Or(nz, _b.Choose(carry, U(N.Carry), U(0)))));
        }
        private void WriteArithmeticFlags(J.Value result, J.Value carry, J.Value overflow)
        {
            J.Value nz = Or(And(result, N.Negative), _b.Choose(Equal(result, 0), U(N.Zero), U(0)));
            Register(R.RN_PSR_FLAGS, Or(And(Flags, ~N.FlagsMask), Or(nz,
                Or(_b.Choose(carry, U(N.Carry), U(0)), _b.Choose(overflow, U(N.Overflow), U(0))))));
        }
        private J.Destination Destination()
            => new(_b.Unary(J.IrOp.ZeroExtend, LoadWord(N.FetchWord), J.IrType.I64),
                _b.LoadState(N.ModeWord * sizeof(uint), J.IrType.I64),
                _b.LoadState(N.VariantWord * sizeof(uint), J.IrType.I64));
        private void Complete()
        {
            StoreWord(N.PointWord, U((uint)N.Point.Complete));
            _b.StoreState(N.ModeWord * sizeof(uint), _b.Constant((ulong)N.Point.Complete | ((ulong)_opcode << N.PointBits)));
            _b.Guard(U(1), Destination(), J.Exit.Stopped, 0);
        }
    }
}
