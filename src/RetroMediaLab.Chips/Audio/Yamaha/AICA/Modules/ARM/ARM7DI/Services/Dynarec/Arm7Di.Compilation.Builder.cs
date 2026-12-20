using JitApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Arm7JitConstants = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7JitConstants;
using Arm7Register = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal static unsafe partial class Arm7Di
{
    private sealed partial class PortableInstructionEmitter
    {
        private readonly JitApi.Builder _b;
        private readonly JitApi.Key _key;
        private readonly uint _opcode;
        internal PortableInstructionEmitter(JitApi.Key key)
        {
            _key = key;
            _opcode = (uint)(key.Mode >> Arm7JitConstants.PointBits);
            _b = new JitApi.Builder(key, Arm7JitConstants.StateBytes, floatingStatusObservable: false);
            _b.Checkpoint(key.Pc, 0);
        }
        private JitApi.Value U(uint value) => _b.Constant(value);
        private JitApi.Value Binary(JitApi.IrOp operation, JitApi.Value first, JitApi.Value second)
            => _b.Binary(operation, first, second, JitApi.IrType.I32);
        private JitApi.Value Add(JitApi.Value first, JitApi.Value second) => Binary(JitApi.IrOp.Add, first, second);
        private JitApi.Value Sub(JitApi.Value first, JitApi.Value second) => Binary(JitApi.IrOp.Subtract, first, second);
        private JitApi.Value And(JitApi.Value first, uint mask) => Binary(JitApi.IrOp.And, first, U(mask));
        private JitApi.Value Or(JitApi.Value first, JitApi.Value second) => Binary(JitApi.IrOp.Or, first, second);
        private JitApi.Value Xor(JitApi.Value first, JitApi.Value second) => Binary(JitApi.IrOp.Xor, first, second);
        private JitApi.Value Not(JitApi.Value value) => _b.Unary(JitApi.IrOp.Not, value, JitApi.IrType.I32);
        private JitApi.Value Equal(JitApi.Value value, uint other) => Binary(JitApi.IrOp.Equal, value, U(other));
        private JitApi.Value NonZero(JitApi.Value value) => Binary(JitApi.IrOp.LessUnsigned, U(0), value);
        private JitApi.Value LoadWord(int word) => _b.LoadState(word * sizeof(uint), JitApi.IrType.I32);
        private void StoreWord(int word, JitApi.Value value) => _b.StoreState(word * sizeof(uint), value);
        private JitApi.Value Register(int register) => LoadWord(register);
        private JitApi.Value Register(Arm7Register register) => LoadWord((int)register);
        private void Register(int register, JitApi.Value value) => StoreWord(register, value);
        private void Register(Arm7Register register, JitApi.Value value) => StoreWord((int)register, value);
        private JitApi.Value Flags => Register(Arm7Register.RN_PSR_FLAGS);
        private JitApi.Value CarryIn => NonZero(And(Flags, Arm7JitConstants.Carry));
        private void Charge(uint clocks) => Charge(U(clocks));
        private void Charge(JitApi.Value clocks) => Register(Arm7Register.CYCL_CNT, Sub(Register(Arm7Register.CYCL_CNT), clocks));
        private JitApi.Value CallValue(Arm7JitConstants.Helper helper, params JitApi.Value[] arguments)
            => _b.Call((int)helper, JitApi.IrType.I32, arguments);
        private void Call(Arm7JitConstants.Helper helper, params JitApi.Value[] arguments)
            => _b.Call((int)helper, null, arguments);
        private JitApi.Value ShiftLeft(JitApi.Value value, JitApi.Value count) => Binary(JitApi.IrOp.ShiftLeft, value, count);
        private JitApi.Value ShiftRight(JitApi.Value value, JitApi.Value count) => Binary(JitApi.IrOp.ShiftRight, value, count);
        private JitApi.Value ShiftArithmetic(JitApi.Value value, JitApi.Value count) => Binary(JitApi.IrOp.ShiftArithmetic, value, count);
        private JitApi.Value RotateRight(JitApi.Value value, JitApi.Value count) => Binary(JitApi.IrOp.RotateRight, value, count);
        private JitApi.Value Condition()
        {
            JitApi.Value flags = Flags;
            JitApi.Value Arm7JitConstants = NonZero(And(flags, Arm7JitConstants.Negative)), z = NonZero(And(flags, Arm7JitConstants.Zero));
            JitApi.Value c = NonZero(And(flags, Arm7JitConstants.Carry)), v = NonZero(And(flags, Arm7JitConstants.Overflow));
            JitApi.Value nvEqual = Binary(JitApi.IrOp.Equal, Arm7JitConstants, v);
            return (_opcode >> 28) switch
            {
                0 => z, 1 => Equal(z, 0), 2 => c, 3 => Equal(c, 0),
                4 => Arm7JitConstants, 5 => Equal(Arm7JitConstants, 0), 6 => v, 7 => Equal(v, 0),
                8 => Binary(JitApi.IrOp.And, c, Equal(z, 0)),
                9 => Or(Equal(c, 0), z),
                10 => nvEqual, 11 => Equal(nvEqual, 0),
                12 => Binary(JitApi.IrOp.And, Equal(z, 0), nvEqual),
                13 => Or(z, Equal(nvEqual, 0)),
                14 => U(1), _ => U(0)
            };
        }
        private void WriteNz(JitApi.Value result)
        {
            JitApi.Value nz = Or(And(result, Arm7JitConstants.Negative), _b.Choose(Equal(result, 0), U(Arm7JitConstants.Zero), U(0)));
            Register(Arm7Register.RN_PSR_FLAGS, Or(And(Flags, ~(Arm7JitConstants.Negative | Arm7JitConstants.Zero)), nz));
        }
        private void WriteLogicalFlags(JitApi.Value result, JitApi.Value carry)
        {
            JitApi.Value nz = Or(And(result, Arm7JitConstants.Negative), _b.Choose(Equal(result, 0), U(Arm7JitConstants.Zero), U(0)));
            Register(Arm7Register.RN_PSR_FLAGS, Or(And(Flags, ~(Arm7JitConstants.Negative | Arm7JitConstants.Zero | Arm7JitConstants.Carry)),
                Or(nz, _b.Choose(carry, U(Arm7JitConstants.Carry), U(0)))));
        }
        private void WriteArithmeticFlags(JitApi.Value result, JitApi.Value carry, JitApi.Value overflow)
        {
            JitApi.Value nz = Or(And(result, Arm7JitConstants.Negative), _b.Choose(Equal(result, 0), U(Arm7JitConstants.Zero), U(0)));
            Register(Arm7Register.RN_PSR_FLAGS, Or(And(Flags, ~Arm7JitConstants.FlagsMask), Or(nz,
                Or(_b.Choose(carry, U(Arm7JitConstants.Carry), U(0)), _b.Choose(overflow, U(Arm7JitConstants.Overflow), U(0))))));
        }
        private JitApi.Destination Destination()
            => new(_b.Unary(JitApi.IrOp.ZeroExtend, LoadWord(Arm7JitConstants.FetchWord), JitApi.IrType.I64),
                _b.LoadState(Arm7JitConstants.ModeWord * sizeof(uint), JitApi.IrType.I64),
                _b.LoadState(Arm7JitConstants.VariantWord * sizeof(uint), JitApi.IrType.I64));
        private void Complete()
        {
            StoreWord(Arm7JitConstants.PointWord, U((uint)Arm7JitConstants.Point.Complete));
            _b.StoreState(Arm7JitConstants.ModeWord * sizeof(uint), _b.Constant((ulong)Arm7JitConstants.Point.Complete | ((ulong)_opcode << Arm7JitConstants.PointBits)));
            _b.Guard(U(1), Destination(), JitApi.Exit.Stopped, 0);
        }
    }
}
