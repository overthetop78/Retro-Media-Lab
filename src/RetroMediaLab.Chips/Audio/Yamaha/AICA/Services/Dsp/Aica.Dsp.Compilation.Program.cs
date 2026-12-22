using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaDsp
{
    private sealed class PortableEmitter
    {
        private readonly Dynarec.RegionBuilder _builder;
        private readonly Dynarec.TranslationLocation _key;
        private readonly ulong _generation;
        private readonly int _entry;
        private int _step;
        private static int StateOffset(string name) => Marshal.OffsetOf<DspState>(name).ToInt32();
        private static int DataOffset(string name) => Marshal.OffsetOf<AicaDspData>(name).ToInt32();
        private static readonly Dynarec.StateField[] Fields = CreateFields();

        private static Dynarec.StateField[] CreateFields()
        {
            int bytes = StateOffset(nameof(DspState.Stopped));
            var fields = new Dynarec.StateField[bytes / sizeof(uint)];
            for (int field = 0; field < fields.Length; field++)
                fields[field] = new(field, field * sizeof(uint), Dynarec.DataType.I32);
            return fields;
        }
        internal PortableEmitter(Dynarec.TranslationLocation key, ulong generation)
        {
            _key = key;
            _generation = generation;
            _builder = new(PortableFrontend.FrontendIdentity, key, sizeof(DspState), Fields);
            _entry = _builder.CreateBlock();
            _builder.SelectBlock(_entry);
        }
        private Dynarec.Value U(uint value) => _builder.Constant(Dynarec.DataType.I32, value);
        private Dynarec.Value Wide(ulong value) => _builder.Constant(Dynarec.DataType.I64, value);
        private Dynarec.Value Binary(Dynarec.IrOp operation, Dynarec.Value left, Dynarec.Value right, Dynarec.DataType type)
            => _builder.Emit(operation, type, left, right);
        private Dynarec.Value Unary(Dynarec.IrOp operation, Dynarec.Value value, Dynarec.DataType type)
            => _builder.Emit(operation, type, value);
        private Dynarec.Value Choose(Dynarec.Value condition, Dynarec.Value taken, Dynarec.Value other)
            => _builder.Emit(Dynarec.IrOp.Select, taken.Type, condition, taken, other);
        private Dynarec.Value B(Dynarec.IrOp operation, Dynarec.Value left, Dynarec.Value right)
            => Binary(operation, left, right, Dynarec.DataType.I32);
        private Dynarec.Value Add(Dynarec.Value left, Dynarec.Value right) => B(Dynarec.IrOp.Add, left, right);
        private Dynarec.Value And(Dynarec.Value value, uint mask) => B(Dynarec.IrOp.And, value, U(mask));
        private Dynarec.Value Or(Dynarec.Value left, Dynarec.Value right) => B(Dynarec.IrOp.Or, left, right);
        private Dynarec.Value Xor(Dynarec.Value left, Dynarec.Value right) => B(Dynarec.IrOp.Xor, left, right);
        private Dynarec.Value Shl(Dynarec.Value value, uint bits) => B(Dynarec.IrOp.ShiftLeft, value, U(bits));
        private Dynarec.Value Shr(Dynarec.Value value, uint bits) => B(Dynarec.IrOp.ShiftRight, value, U(bits));
        private Dynarec.Value Sar(Dynarec.Value value, uint bits) => B(Dynarec.IrOp.ShiftArithmetic, value, U(bits));
        private Dynarec.Value Eq(Dynarec.Value left, Dynarec.Value right) => B(Dynarec.IrOp.Equal, left, right);
        private Dynarec.Value Sign(Dynarec.Value value, uint bits) => Sar(Shl(value, 32 - bits), 32 - bits);
        private static int StateWordField(int offset)
        {
            if ((offset & (sizeof(uint) - 1)) != 0 ||
                (uint)(offset / sizeof(uint)) >= (uint)Fields.Length)
                throw new InvalidOperationException(PortableStateError);
            return offset / sizeof(uint);
        }

        private static int ScalarField(string name)
            => StateWordField(StateOffset(name));
        private Dynarec.Value Scalar(string name)
            => _builder.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I32, auxiliary: ScalarField(name));
        private void Scalar(string name, Dynarec.Value value)
            => _builder.Effect(Dynarec.IrOp.StoreState, value, Dynarec.Value.None, Dynarec.Value.None, auxiliary: ScalarField(name));
        private int Snapshot(bool committed)
            => _builder.AddExit(new((ulong)_step, _key.Mode, 0, 0), [], committed);
        private Dynarec.MemoryAccess Access(PortableSpace space, bool word)
            => new((ulong)space, word ? sizeof(ushort) : sizeof(uint),
                word ? sizeof(ushort) : sizeof(uint), false, false, ReadService(space), WriteService(space));
        private Dynarec.Value Read(PortableSpace space, Dynarec.Value address, bool word = false)
        {
            address = Unary(Dynarec.IrOp.ZeroExtend, address, Dynarec.DataType.I64);
            int before = Snapshot(false), after = Snapshot(true);
            return _builder.Emit(Dynarec.IrOp.LoadMemory, Dynarec.DataType.I32, address,
                immediate: (ulong)before, high: (ulong)after,
                auxiliary: _builder.AddMemoryAccess(Access(space, word)));
        }
        private void Write(PortableSpace space, Dynarec.Value address, Dynarec.Value value, bool word = false)
        {
            address = Unary(Dynarec.IrOp.ZeroExtend, address, Dynarec.DataType.I64);
            int before = Snapshot(false), after = Snapshot(true);
            _builder.Effect(Dynarec.IrOp.StoreMemory, address, value, Dynarec.Value.None,
                immediate: (ulong)before, high: (ulong)after,
                auxiliary: _builder.AddMemoryAccess(Access(space, word)));
        }
        private Dynarec.Value ArrayAddress(int offset, Dynarec.Value index) => Add(U((uint)offset), Shl(index, 2));
        private Dynarec.Value StateArray(string name, uint index)
        {
            int offset = checked(StateOffset(name) + checked((int)index * sizeof(uint)));
            return _builder.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I32,
                auxiliary: StateWordField(offset));
        }

        private void StateArray(string name, uint index, Dynarec.Value value)
        {
            int offset = checked(StateOffset(name) + checked((int)index * sizeof(uint)));
            _builder.Effect(Dynarec.IrOp.StoreState, value,
                Dynarec.Value.None, Dynarec.Value.None,
                auxiliary: StateWordField(offset));
        }
        private Dynarec.Value StateArray(string name, Dynarec.Value index)
            => Read(PortableSpace.State, ArrayAddress(StateOffset(name), index));
        private void StateArray(string name, Dynarec.Value index, Dynarec.Value value)
            => Write(PortableSpace.State, ArrayAddress(StateOffset(name), index), value);
        private Dynarec.Value DataArray(string name, uint index)
            => Read(PortableSpace.Data, U((uint)DataOffset(name) + index * sizeof(uint)));
        private void DataArray(string name, uint index, Dynarec.Value value)
            => Write(PortableSpace.Data, U((uint)DataOffset(name) + index * sizeof(uint)), value);
        private Dynarec.Value CountLeadingZeros(Dynarec.Value value)
        {
            Dynarec.Value zero = Eq(value, U(0));
            Dynarec.Value count = U(0);
            for (uint shift = 16; shift != 0; shift >>= 1)
            {
                Dynarec.Value below = B(Dynarec.IrOp.LessUnsigned, value, U(1u << (int)(32 - shift)));
                count = Choose(below, Add(count, U(shift)), count);
                value = Choose(below, Shl(value, shift), value);
            }
            return Add(count, zero);
        }
        private Dynarec.Value Product(Dynarec.Value x, Dynarec.Value y)
        {
            Dynarec.Value left = Unary(Dynarec.IrOp.SignExtend, x, Dynarec.DataType.I64);
            Dynarec.Value right = Unary(Dynarec.IrOp.SignExtend, y, Dynarec.DataType.I64);
            Dynarec.Value value = Binary(Dynarec.IrOp.Multiply, left, right, Dynarec.DataType.I64);
            value = Binary(Dynarec.IrOp.ShiftArithmetic, value, Wide(12UL), Dynarec.DataType.I64);
            return Unary(Dynarec.IrOp.Truncate, value, Dynarec.DataType.I32);
        }
        private Dynarec.Value Clamp24(Dynarec.Value value)
        {
            Dynarec.Value lower = U(unchecked((uint)-0x800000));
            Dynarec.Value upper = U(0x7FFFFF);
            value = Choose(B(Dynarec.IrOp.LessSigned, value, lower), lower, value);
            return Choose(B(Dynarec.IrOp.LessSigned, upper, value), upper, value);
        }
        private Dynarec.Value PackSample(Dynarec.Value value)
        {
            Dynarec.Value sign = And(Sar(value, 23), 1);
            Dynarec.Value normalized = And(Xor(value, Shl(value, 1)), 0xFFFFFF);
            Dynarec.Value exponent = B(Dynarec.IrOp.Subtract,
                CountLeadingZeros(normalized), U(8));
            exponent = Choose(B(Dynarec.IrOp.LessUnsigned, exponent, U(12)), exponent, U(12));
            Dynarec.Value shift = Choose(B(Dynarec.IrOp.LessUnsigned, exponent, U(11)), exponent, U(11));
            value = B(Dynarec.IrOp.ShiftLeft, value, shift);
            return And(Or(And(Sar(value, 11), 0x7FF), Or(Shl(sign, 15), Shl(exponent, 11))), ushort.MaxValue);
        }
        private Dynarec.Value UnpackSample(Dynarec.Value value)
        {
            Dynarec.Value sign = And(Shr(value, 15), 1);
            Dynarec.Value exponent = And(Shr(value, 11), 15);
            Dynarec.Value result = Or(Shl(And(value, 0x7FF), 11), Shl(sign, 22));
            Dynarec.Value large = B(Dynarec.IrOp.LessUnsigned, U(11), exponent);
            result = Choose(large, result, Xor(result, U(1u << 22)));
            exponent = Choose(large, U(11), exponent);
            result = Sign(Or(result, Shl(sign, 23)), 24);
            return B(Dynarec.IrOp.ShiftArithmetic, result, exponent);
        }

        internal Dynarec.IrRegion Compile(ReadOnlySpan<Instruction> program, ReadOnlySpan<byte> snapshot)
        {
            if (_key.Pc >= PortableSteps || _key.Pc % PortableBlockSteps != 0 ||
                _key.Variant != 0 || _key.MemoryView != 0 || _key.Continuation != 0 ||
                program.Length != PortableSteps || snapshot.Length != PortableProgramBytes)
                throw new InvalidOperationException(PortableStateError);
            int first = checked((int)_key.Pc);
            int end = Math.Min(first + PortableBlockSteps, PortableSteps);
            _step = first;
            _builder.AddDependency(new((ulong)PortableSpace.Program, (ulong)(first * 4 * sizeof(uint)),
                (ulong)((end - first) * 4 * sizeof(uint)), _generation));
            Dynarec.Value mdec = Scalar(nameof(DspState.MDEC_CT));
            Dynarec.Value rbl = Scalar(nameof(DspState.RBL));
            Dynarec.Value rbp = Scalar(nameof(DspState.RBP));
            Dynarec.Value accumulator = first == 0 ? U(0) : Scalar(nameof(DspState.NativeAccumulator));
            Dynarec.Value fraction = first == 0 ? U(0) : Scalar(nameof(DspState.FRC_REG));
            Dynarec.Value yRegister = first == 0 ? U(0) : Scalar(nameof(DspState.Y_REG));
            Dynarec.Value addressRegister = first == 0 ? U(0) : Scalar(nameof(DspState.ADRS_REG));
            var memory = new Dynarec.Value[4];
            for (int i = 0; i < memory.Length; i++)
                memory[i] = first == 0 ? U(0) : StateArray(nameof(DspState.MEMVAL), (uint)i);
            for (int step = first; step < end; step++)
            {
                _step = step;
                ref readonly Instruction op = ref program[step];
                if (op.IsZero)
                {
                    Dynarec.Value temporary = StateArray(nameof(DspState.TEMP), And(mdec, 0x7F));
                    accumulator = Add(Product(temporary, fraction), temporary);
                    continue;
                }
                Dynarec.Value inputs = op.IRA <= 0x1F ? StateArray(nameof(DspState.MEMS), (uint)op.IRA) :
                    op.IRA <= 0x2F ? Shl(StateArray(nameof(DspState.MIXS), (uint)op.IRA - 0x20), 4) :
                    op.IRA <= 0x31 ? Shl(DataArray(nameof(AicaDspData.EXTS), (uint)op.IRA - 0x30), 8) : U(0);
                if (op.IWT) StateArray(nameof(DspState.MEMS), (uint)op.IWA, memory[step & 3]);
                bool needsTemp = !op.XSEL || !op.ZERO && !op.BSEL;
                Dynarec.Value temp = needsTemp
                    ? StateArray(nameof(DspState.TEMP), And(Add(U(op.TRA), mdec), 0x7F)) : U(0);
                Dynarec.Value addend = op.ZERO ? U(0) : op.BSEL ? accumulator : temp;
                if (!op.ZERO && op.NEGB) addend = Unary(Dynarec.IrOp.Negate, addend, Dynarec.DataType.I32);
                Dynarec.Value x = op.XSEL ? inputs : temp;
                Dynarec.Value y = op.YSEL switch
                {
                    0 => fraction,
                    1 => Sar(Sign(DataArray(nameof(AicaDspData.COEF), (uint)step), 16), 3),
                    2 => Sar(yRegister, 11),
                    _ => And(Sar(yRegister, 4), 0xFFF)
                };
                if (op.YRL) yRegister = inputs;
                Dynarec.Value shifted = op.SHIFT is 0 or 3 ? accumulator : Shl(accumulator, 1);
                if (op.SHIFT < 2) shifted = Clamp24(shifted);
                accumulator = Add(Product(x, y), addend);
                if (op.TWT) StateArray(nameof(DspState.TEMP), And(Add(U(op.TWA), mdec), 0x7F), shifted);
                if (op.FRCL) fraction = op.SHIFT == 3 ? And(shifted, 0xFFF) : Sar(shifted, 11);
                if ((step & 1) != 0 && (op.MRD || op.MWT))
                {
                    Dynarec.Value address = DataArray(nameof(AicaDspData.MADRS), op.MASA);
                    if (op.ADREB) address = Add(address, And(addressRegister, 0xFFF));
                    if (op.NXADR) address = Add(address, U(1));
                    address = op.TABLE ? And(address, ushort.MaxValue) : B(Dynarec.IrOp.And, Add(address, mdec), rbl);
                    address = And(Add(Shl(address, 1), rbp), (uint)_key.Mode);
                    if (op.MRD)
                    {
                        Dynarec.Value raw = Read(PortableSpace.Ram, address, word: true);
                        memory[(step + 2) & 3] = op.NOFL ? Shl(Sign(raw, 16), 8) : UnpackSample(raw);
                    }
                    if (op.MWT)
                        Write(PortableSpace.Ram, address,
                            op.NOFL ? And(Sar(shifted, 8), ushort.MaxValue) : PackSample(shifted), word: true);
                }
                if (op.ADRL) addressRegister = op.SHIFT == 3 ? Sar(shifted, 12) : Sar(inputs, 16);
                if (op.EWT) DataArray(nameof(AicaDspData.EFREG), op.EWA, Sar(shifted, 8));
            }
            if (end == PortableSteps)
            {
                Dynarec.Value next = B(Dynarec.IrOp.Subtract, mdec, U(1));
                Scalar(nameof(DspState.MDEC_CT), Choose(Eq(next, U(0)), Add(rbl, U(1)), next));
            }
            else
            {
                Scalar(nameof(DspState.NativeAccumulator), accumulator);
                Scalar(nameof(DspState.FRC_REG), fraction);
                Scalar(nameof(DspState.Y_REG), yRegister);
                Scalar(nameof(DspState.ADRS_REG), addressRegister);
                for (int i = 0; i < memory.Length; i++)
                    StateArray(nameof(DspState.MEMVAL), (uint)i, memory[i]);
            }
            _builder.Effect(Dynarec.IrOp.ChargeCycles, Dynarec.Value.None, Dynarec.Value.None,
                Dynarec.Value.None, immediate: (ulong)(end - first));
            _step = end;
            _builder.Exit(end == PortableSteps ? Dynarec.ExitReason.Stop : Dynarec.ExitReason.None, Snapshot(true));
            return _builder.Finish(_entry);
        }
    }

    private static int ReadService(PortableSpace space) => ((int)space - 1) * PortableServiceStride;
    private static int WriteService(PortableSpace space) => ReadService(space) + 1;
}
