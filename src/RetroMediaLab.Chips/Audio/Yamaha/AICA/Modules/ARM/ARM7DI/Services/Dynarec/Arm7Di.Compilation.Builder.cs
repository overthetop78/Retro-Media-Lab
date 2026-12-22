using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Arm7DiCompilationConstants = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7DiCompilationConstants;
using Arm7Register = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private sealed partial class PortableInstructionEmitter
    {
        private readonly Dynarec.RegionBuilder _b;
        private readonly Dynarec.TranslationLocation _key;
        private uint _opcode;
        private readonly uint[] _opcodes;
        private readonly uint _ramMask;
        private int _instructionExit;
        private readonly int _entry;
        private readonly Stack<int> _joins = new();
        private bool _ended;
        private static readonly Dynarec.StateField[] Fields = CreateFields();

        private static Dynarec.StateField[] CreateFields()
        {
            var fields = new List<Dynarec.StateField>();
            for (int word = 0; word < Arm7DiCompilationConstants.StateWords; word++)
            {
                bool wide = word is Arm7DiCompilationConstants.ModeWord or Arm7DiCompilationConstants.VariantWord;
                fields.Add(new(fields.Count, word * sizeof(uint),
                    wide ? Dynarec.DataType.I64 : Dynarec.DataType.I32));
                if (wide) word++;
            }
            return fields.ToArray();
        }

        internal static Dynarec.FieldSet ServiceFields(IEnumerable<int> words)
            => new(false, words.Select(word => Field(
                word * sizeof(uint),
                word is Arm7DiCompilationConstants.ModeWord or
                    Arm7DiCompilationConstants.VariantWord
                    ? Dynarec.DataType.I64 : Dynarec.DataType.I32))
                .Distinct().ToArray());

        private static int Field(int offset, Dynarec.DataType type)
        {
            for (int field = 0; field < Fields.Length; field++)
                if (Fields[field].Offset == offset && Fields[field].Type == type) return field;
            throw new InvalidOperationException(Arm7DiCompilationConstants.StateError);
        }

        private Dynarec.Value LoadState(int offset, Dynarec.DataType type)
            => _b.Emit(Dynarec.IrOp.LoadState, type, auxiliary: Field(offset, type));
        private void StoreState(int offset, Dynarec.Value value)
            => _b.Effect(Dynarec.IrOp.StoreState, value, Dynarec.Value.None,
                Dynarec.Value.None, auxiliary: Field(offset, value.Type));
        private Dynarec.Value Constant(uint value) => _b.Constant(Dynarec.DataType.I32, value);
        private Dynarec.Value Constant(ulong value) => _b.Constant(Dynarec.DataType.I64, value);
        private Dynarec.Value EmitBinary(Dynarec.IrOp operation, Dynarec.Value first,
            Dynarec.Value second, Dynarec.DataType type) => _b.Emit(operation, type, first, second);
        private Dynarec.Value EmitUnary(Dynarec.IrOp operation, Dynarec.Value value,
            Dynarec.DataType type) => _b.Emit(operation, type, value);
        private Dynarec.Value Choose(Dynarec.Value condition, Dynarec.Value taken,
            Dynarec.Value other) => _b.Emit(Dynarec.IrOp.Select, taken.Type, condition, taken, other);

        private int Snapshot(bool committed)
            => _b.AddExit(_key, [], committed,
            [
                new(Dynarec.LocationField.Pc, EmitUnary(Dynarec.IrOp.ZeroExtend,
                    LoadWord(Arm7DiCompilationConstants.FetchWord), Dynarec.DataType.I64)),
                new(Dynarec.LocationField.Mode, LoadState(Arm7DiCompilationConstants.ModeWord * sizeof(uint), Dynarec.DataType.I64)),
                new(Dynarec.LocationField.Variant, LoadState(Arm7DiCompilationConstants.VariantWord * sizeof(uint), Dynarec.DataType.I64))
            ]);

        private void BeginIf(Dynarec.Value condition)
        {
            int taken = _b.CreateBlock();
            int join = _b.CreateBlock();
            _b.Branch(condition, taken, join);
            _b.SelectBlock(taken);
            _ended = false;
            _joins.Push(join);
        }
        private void EndIf()
        {
            int join = _joins.Pop();
            if (!_ended) _b.Jump(join);
            _b.SelectBlock(join);
            _ended = false;
        }

        private Dynarec.Value Service(Arm7DiCompilationConstants.Helper helper, Dynarec.DataType? type,
            ReadOnlySpan<Dynarec.Value> arguments)
        {
            int before = Snapshot(false);
            int after = Snapshot(true);
            Dynarec.Value result = _b.Call((int)helper, arguments, type, before, out int site);
            _b.SetCallSuccessExit(site, after);
            return result;
        }
        internal PortableInstructionEmitter(Dynarec.TranslationLocation key, uint[] opcodes, uint ramMask)
        {
            _key = key;
            _opcodes = opcodes;
            _ramMask = ramMask;
            _b = new(PortableFrontend.FrontendIdentity, key, Arm7DiCompilationConstants.StateBytes, Fields);
            _entry = _b.CreateBlock();
            _b.SelectBlock(_entry);
        }
        private Dynarec.Value U(uint value) => Constant(value);
        private Dynarec.Value Binary(Dynarec.IrOp operation, Dynarec.Value first, Dynarec.Value second)
            => EmitBinary(operation, first, second, Dynarec.DataType.I32);
        private Dynarec.Value Add(Dynarec.Value first, Dynarec.Value second) => Binary(Dynarec.IrOp.Add, first, second);
        private Dynarec.Value Sub(Dynarec.Value first, Dynarec.Value second) => Binary(Dynarec.IrOp.Subtract, first, second);
        private Dynarec.Value And(Dynarec.Value first, uint mask) => Binary(Dynarec.IrOp.And, first, U(mask));
        private Dynarec.Value Or(Dynarec.Value first, Dynarec.Value second) => Binary(Dynarec.IrOp.Or, first, second);
        private Dynarec.Value Xor(Dynarec.Value first, Dynarec.Value second) => Binary(Dynarec.IrOp.Xor, first, second);
        private Dynarec.Value Not(Dynarec.Value value) => EmitUnary(Dynarec.IrOp.Not, value, Dynarec.DataType.I32);
        private Dynarec.Value Equal(Dynarec.Value value, uint other) => Binary(Dynarec.IrOp.Equal, value, U(other));
        private Dynarec.Value NonZero(Dynarec.Value value) => Binary(Dynarec.IrOp.LessUnsigned, U(0), value);
        private Dynarec.Value LoadWord(int word) => LoadState(word * sizeof(uint), Dynarec.DataType.I32);
        private void StoreWord(int word, Dynarec.Value value) => StoreState(word * sizeof(uint), value);
        private Dynarec.Value Register(int register) => LoadWord(register);
        private Dynarec.Value Register(Arm7Register register) => LoadWord((int)register);
        private void Register(int register, Dynarec.Value value) => StoreWord(register, value);
        private void Register(Arm7Register register, Dynarec.Value value) => StoreWord((int)register, value);
        private Dynarec.Value Flags => Register(Arm7Register.RN_PSR_FLAGS);
        private Dynarec.Value CarryIn => NonZero(And(Flags, Arm7DiCompilationConstants.Carry));
        private void Charge(uint clocks) => Charge(U(clocks));
        private void Charge(Dynarec.Value clocks) => Register(Arm7Register.CYCL_CNT, Sub(Register(Arm7Register.CYCL_CNT), clocks));
        private Dynarec.Value CallValue(Arm7DiCompilationConstants.Helper helper, params Dynarec.Value[] arguments)
            => Service(helper, Dynarec.DataType.I32, arguments);
        private void Call(Arm7DiCompilationConstants.Helper helper, params Dynarec.Value[] arguments)
            => Service(helper, null, arguments);
        private Dynarec.Value ShiftLeft(Dynarec.Value value, Dynarec.Value count) => Binary(Dynarec.IrOp.ShiftLeft, value, count);
        private Dynarec.Value ShiftRight(Dynarec.Value value, Dynarec.Value count) => Binary(Dynarec.IrOp.ShiftRight, value, count);
        private Dynarec.Value ShiftArithmetic(Dynarec.Value value, Dynarec.Value count) => Binary(Dynarec.IrOp.ShiftArithmetic, value, count);
        private Dynarec.Value RotateRight(Dynarec.Value value, Dynarec.Value count) => Binary(Dynarec.IrOp.RotateRight, value, count);
        private Dynarec.Value Condition()
        {
            Dynarec.Value flags = Flags;
            Dynarec.Value negative = NonZero(And(flags, Arm7DiCompilationConstants.Negative)), z = NonZero(And(flags, Arm7DiCompilationConstants.Zero));
            Dynarec.Value c = NonZero(And(flags, Arm7DiCompilationConstants.Carry)), v = NonZero(And(flags, Arm7DiCompilationConstants.Overflow));
            Dynarec.Value nvEqual = Binary(Dynarec.IrOp.Equal, negative, v);
            return (_opcode >> 28) switch
            {
                0 => z, 1 => Equal(z, 0), 2 => c, 3 => Equal(c, 0),
                4 => negative, 5 => Equal(negative, 0), 6 => v, 7 => Equal(v, 0),
                8 => Binary(Dynarec.IrOp.And, c, Equal(z, 0)),
                9 => Or(Equal(c, 0), z),
                10 => nvEqual, 11 => Equal(nvEqual, 0),
                12 => Binary(Dynarec.IrOp.And, Equal(z, 0), nvEqual),
                13 => Or(z, Equal(nvEqual, 0)),
                14 => U(1), _ => U(0)
            };
        }
        private void WriteNz(Dynarec.Value result)
        {
            Dynarec.Value nz = Or(And(result, Arm7DiCompilationConstants.Negative), Choose(Equal(result, 0), U(Arm7DiCompilationConstants.Zero), U(0)));
            Register(Arm7Register.RN_PSR_FLAGS, Or(And(Flags, ~(Arm7DiCompilationConstants.Negative | Arm7DiCompilationConstants.Zero)), nz));
        }
        private void WriteLogicalFlags(Dynarec.Value result, Dynarec.Value carry)
        {
            Dynarec.Value nz = Or(And(result, Arm7DiCompilationConstants.Negative), Choose(Equal(result, 0), U(Arm7DiCompilationConstants.Zero), U(0)));
            Register(Arm7Register.RN_PSR_FLAGS, Or(And(Flags, ~(Arm7DiCompilationConstants.Negative | Arm7DiCompilationConstants.Zero | Arm7DiCompilationConstants.Carry)),
                Or(nz, Choose(carry, U(Arm7DiCompilationConstants.Carry), U(0)))));
        }
        private void WriteArithmeticFlags(Dynarec.Value result, Dynarec.Value carry, Dynarec.Value overflow)
        {
            Dynarec.Value nz = Or(And(result, Arm7DiCompilationConstants.Negative), Choose(Equal(result, 0), U(Arm7DiCompilationConstants.Zero), U(0)));
            Register(Arm7Register.RN_PSR_FLAGS, Or(And(Flags, ~Arm7DiCompilationConstants.FlagsMask), Or(nz,
                Or(Choose(carry, U(Arm7DiCompilationConstants.Carry), U(0)), Choose(overflow, U(Arm7DiCompilationConstants.Overflow), U(0))))));
        }
        private void Complete()
        {
            StoreWord(Arm7DiCompilationConstants.PointWord, U((uint)Arm7DiCompilationConstants.Point.Complete));
            StoreState(Arm7DiCompilationConstants.ModeWord * sizeof(uint),
                Constant((ulong)Arm7DiCompilationConstants.Point.Complete | ((ulong)_opcode << Arm7DiCompilationConstants.PointBits)));
            _b.Effect(Dynarec.IrOp.ChargeCycles, Dynarec.Value.None, Dynarec.Value.None,
                Dynarec.Value.None, immediate: Arm7DiCompilationConstants.InstructionBudget);
            _b.Jump(_instructionExit);
            _ended = true;
        }
    }
}
