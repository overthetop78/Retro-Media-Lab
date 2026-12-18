using System.Runtime.InteropServices;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaDsp
{
    private sealed class PortableEmitter
    {
        private readonly J.Builder _b;
        private readonly J.Key _key;
        private static int StateOffset(string name) => Marshal.OffsetOf<DspState>(name).ToInt32();
        private static int DataOffset(string name) => Marshal.OffsetOf<AicaDspData>(name).ToInt32();
        internal PortableEmitter(J.Key key)
        {
            _key = key;
            _b = new J.Builder(key, sizeof(DspState), floatingStatusObservable: false);
        }
        private J.Value U(uint value) => _b.Constant(value);
        private J.Value B(J.IrOp operation, J.Value left, J.Value right)
            => _b.Binary(operation, left, right, J.IrType.I32);
        private J.Value Add(J.Value a, J.Value b) => B(J.IrOp.Add, a, b);
        private J.Value And(J.Value a, uint mask) => B(J.IrOp.And, a, U(mask));
        private J.Value Or(J.Value a, J.Value b) => B(J.IrOp.Or, a, b);
        private J.Value Xor(J.Value a, J.Value b) => B(J.IrOp.Xor, a, b);
        private J.Value Shl(J.Value value, uint bits) => B(J.IrOp.ShiftLeft, value, U(bits));
        private J.Value Shr(J.Value value, uint bits) => B(J.IrOp.ShiftRight, value, U(bits));
        private J.Value Sar(J.Value value, uint bits) => B(J.IrOp.ShiftArithmetic, value, U(bits));
        private J.Value Eq(J.Value a, J.Value b) => B(J.IrOp.Equal, a, b);
        private J.Value Sign(J.Value value, uint bits) => Sar(Shl(value, 32 - bits), 32 - bits);
        private J.Value Scalar(string name) => _b.LoadState(StateOffset(name), J.IrType.I32);
        private void Scalar(string name, J.Value value) => _b.StoreState(StateOffset(name), value);
        private J.Value Read(PortableSpace space, J.Value address, bool word = false)
            => _b.Read(address, J.IrType.I32, new J.Access((ulong)space,
                word ? sizeof(ushort) : sizeof(uint), word ? sizeof(ushort) : sizeof(uint), J.ByteOrder.Little, false));
        private void Write(PortableSpace space, J.Value address, J.Value value, bool word = false)
            => _b.Write(address, value, new J.Access((ulong)space,
                word ? sizeof(ushort) : sizeof(uint), word ? sizeof(ushort) : sizeof(uint), J.ByteOrder.Little, false));
        private J.Value ArrayAddress(int offset, J.Value index) => Add(U((uint)offset), Shl(index, 2));
        private J.Value StateArray(string name, J.Value index)
            => Read(PortableSpace.State, ArrayAddress(StateOffset(name), index));
        private void StateArray(string name, J.Value index, J.Value value)
            => Write(PortableSpace.State, ArrayAddress(StateOffset(name), index), value);
        private J.Value DataArray(string name, uint index)
            => Read(PortableSpace.Data, U((uint)DataOffset(name) + index * sizeof(uint)));
        private void DataArray(string name, uint index, J.Value value)
            => Write(PortableSpace.Data, U((uint)DataOffset(name) + index * sizeof(uint)), value);

        private J.Value Product(J.Value x, J.Value y)
        {
            J.Value left = _b.Unary(J.IrOp.SignExtend, x, J.IrType.I64);
            J.Value right = _b.Unary(J.IrOp.SignExtend, y, J.IrType.I64);
            J.Value value = _b.Binary(J.IrOp.Multiply, left, right, J.IrType.I64);
            value = _b.Binary(J.IrOp.ShiftArithmetic, value, _b.Constant(12UL), J.IrType.I64);
            return _b.Unary(J.IrOp.Truncate, value, J.IrType.I32);
        }
        private J.Value Clamp24(J.Value value)
        {
            J.Value lower = U(unchecked((uint)-0x800000));
            J.Value upper = U(0x7FFFFF);
            value = _b.Choose(B(J.IrOp.LessSigned, value, lower), lower, value);
            return _b.Choose(B(J.IrOp.LessSigned, upper, value), upper, value);
        }
        private J.Value PackSample(J.Value value)
        {
            J.Value sign = And(Sar(value, 23), 1);
            J.Value normalized = And(Xor(value, Shl(value, 1)), 0xFFFFFF);
            J.Value exponent = B(J.IrOp.Subtract,
                _b.Unary(J.IrOp.CountLeadingZeros32, normalized, J.IrType.I32), U(8));
            exponent = _b.Choose(B(J.IrOp.LessUnsigned, exponent, U(12)), exponent, U(12));
            J.Value shift = _b.Choose(B(J.IrOp.LessUnsigned, exponent, U(11)), exponent, U(11));
            value = B(J.IrOp.ShiftLeft, value, shift);
            return And(Or(And(Sar(value, 11), 0x7FF), Or(Shl(sign, 15), Shl(exponent, 11))), ushort.MaxValue);
        }
        private J.Value UnpackSample(J.Value value)
        {
            J.Value sign = And(Shr(value, 15), 1);
            J.Value exponent = And(Shr(value, 11), 15);
            J.Value result = Or(Shl(And(value, 0x7FF), 11), Shl(sign, 22));
            J.Value large = B(J.IrOp.LessUnsigned, U(11), exponent);
            result = _b.Choose(large, result, Xor(result, U(1u << 22)));
            exponent = _b.Choose(large, U(11), exponent);
            result = Sign(Or(result, Shl(sign, 23)), 24);
            return B(J.IrOp.ShiftArithmetic, result, exponent);
        }

        internal J.IrBlock Compile(ReadOnlySpan<Instruction> program, ReadOnlySpan<byte> snapshot)
        {
            if (_key.Pc != 0 || _key.Variant != 0 || program.Length != PortableSteps || snapshot.Length != PortableProgramBytes)
                throw new InvalidOperationException(PortableStateError);
            J.Value mdec = Scalar(nameof(DspState.MDEC_CT));
            J.Value rbl = Scalar(nameof(DspState.RBL));
            J.Value rbp = Scalar(nameof(DspState.RBP));
            J.Value accumulator = U(0), fraction = U(0), yRegister = U(0), addressRegister = U(0);
            J.Value[] memory = [U(0), U(0), U(0), U(0)];
            for (int step = 0; step < program.Length; step++)
            {
                _b.Checkpoint((ulong)step, (uint)step);
                ref readonly Instruction op = ref program[step];
                if (op.IsZero)
                {
                    J.Value temporary = StateArray(nameof(DspState.TEMP), And(mdec, 0x7F));
                    accumulator = Add(Product(temporary, fraction), temporary);
                    continue;
                }
                J.Value inputs = op.IRA <= 0x1F ? StateArray(nameof(DspState.MEMS), U(op.IRA)) :
                    op.IRA <= 0x2F ? Shl(StateArray(nameof(DspState.MIXS), U((uint)op.IRA - 0x20)), 4) :
                    op.IRA <= 0x31 ? Shl(DataArray(nameof(AicaDspData.EXTS), (uint)op.IRA - 0x30), 8) : U(0);
                if (op.IWT) StateArray(nameof(DspState.MEMS), U(op.IWA), memory[step & 3]);
                bool needsTemp = !op.XSEL || !op.ZERO && !op.BSEL;
                J.Value temp = needsTemp
                    ? StateArray(nameof(DspState.TEMP), And(Add(U(op.TRA), mdec), 0x7F)) : U(0);
                J.Value addend = op.ZERO ? U(0) : op.BSEL ? accumulator : temp;
                if (!op.ZERO && op.NEGB) addend = _b.Unary(J.IrOp.Negate, addend, J.IrType.I32);
                J.Value x = op.XSEL ? inputs : temp;
                J.Value y = op.YSEL switch
                {
                    0 => fraction,
                    1 => Sar(Sign(DataArray(nameof(AicaDspData.COEF), (uint)step), 16), 3),
                    2 => Sar(yRegister, 11),
                    _ => And(Sar(yRegister, 4), 0xFFF)
                };
                if (op.YRL) yRegister = inputs;
                J.Value shifted = op.SHIFT is 0 or 3 ? accumulator : Shl(accumulator, 1);
                if (op.SHIFT < 2) shifted = Clamp24(shifted);
                accumulator = Add(Product(x, y), addend);
                if (op.TWT) StateArray(nameof(DspState.TEMP), And(Add(U(op.TWA), mdec), 0x7F), shifted);
                if (op.FRCL) fraction = op.SHIFT == 3 ? And(shifted, 0xFFF) : Sar(shifted, 11);
                if ((step & 1) != 0 && (op.MRD || op.MWT))
                {
                    J.Value address = DataArray(nameof(AicaDspData.MADRS), op.MASA);
                    if (op.ADREB) address = Add(address, And(addressRegister, 0xFFF));
                    if (op.NXADR) address = Add(address, U(1));
                    address = op.TABLE ? And(address, ushort.MaxValue) : B(J.IrOp.And, Add(address, mdec), rbl);
                    address = And(Add(Shl(address, 1), rbp), (uint)_key.Mode);
                    if (op.MRD)
                    {
                        J.Value raw = Read(PortableSpace.Ram, address, word: true);
                        memory[(step + 2) & 3] = op.NOFL ? Shl(Sign(raw, 16), 8) : UnpackSample(raw);
                    }
                    if (op.MWT)
                        Write(PortableSpace.Ram, address,
                            op.NOFL ? And(Sar(shifted, 8), ushort.MaxValue) : PackSample(shifted), word: true);
                }
                if (op.ADRL) addressRegister = op.SHIFT == 3 ? Sar(shifted, 12) : Sar(inputs, 16);
                if (op.EWT) DataArray(nameof(AicaDspData.EFREG), op.EWA, Sar(shifted, 8));
            }
            J.Value next = B(J.IrOp.Subtract, mdec, U(1));
            Scalar(nameof(DspState.MDEC_CT), _b.Choose(Eq(next, U(0)), Add(rbl, U(1)), next));
            var destination = new J.Destination(_b.Constant((ulong)PortableSteps), _b.Constant(_key.Mode), _b.Constant(0UL));
            var terminal = new J.Terminal(U(1), destination, destination, PortableSteps, J.Exit.Stopped);
            J.Dependency[] dependencies = [new((ulong)PortableSpace.Program, 0, (ulong)snapshot.Length)];
            return _b.Finish(terminal, snapshot, dependencies);
        }
    }
}
