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
        private M68000Arithmetic.Result ArithmeticResult(Dynarec.Value source, Dynarec.Value destination,
            int bits, bool subtract, bool extend = false)
            => M68000Arithmetic.AddSubtract(_b, source, destination, bits, subtract, extend,
                Load(M68000NativeConstants.Extend), Load(M68000NativeConstants.NotZero), c68kLongCarry: false);

        private Dynarec.Value QuickValue()
            => Add(And(Sub(ShiftRight(Ir, 9), Const(1)), M68000NativeConstants.DataRegisters - 1u), Const(1));

        private static M68000Metadata.Form PairStepForm(M68000Metadata.Form variant, bool x, bool decrement)
        {
            bool a7 = variant == M68000Metadata.Form.Axy7 || variant == (x ? M68000Metadata.Form.Ax7 : M68000Metadata.Form.Ay7);
            return decrement ? a7 ? M68000Metadata.Form.Pd7 : M68000Metadata.Form.Pd : a7 ? M68000Metadata.Form.Pi7 : M68000Metadata.Form.Pi;
        }

        private void EmitRegisterArithmetic(RegisterReference destination,
            Dynarec.Value source, int bits, bool subtract, bool extend = false)
        {
            Dynarec.Value value = Read(destination, bits);
            M68000Arithmetic.Result result = ArithmeticResult(source, value, bits, subtract, extend);
            WriteFlags(result.Flags, extend: true);
            WriteSized(destination, result.Value, bits);
        }

        private void EmitMemoryArithmetic(OperandLocation destination,
            Dynarec.Value source, int bits, bool subtract, bool extend = false)
        {
            Dynarec.Value value = ReadOperand(destination, bits);
            M68000Arithmetic.Result result = ArithmeticResult(source, value, bits, subtract, extend);
            WriteFlags(result.Flags, extend: true);
            WriteOperand(destination, result.Value, bits);
        }

        private void EmitBasicArithmetic(bool subtract)
        {
            int bits = _descriptor.HandlerWidth;
            if (_descriptor.First == M68000Metadata.Form.Er)
            {
                RegisterReference destination = DataX;
                Dynarec.Value source = ReadSource(_descriptor.Second, bits);
                EmitRegisterArithmetic(destination, source, bits, subtract);
            }
            else if (_descriptor.First == M68000Metadata.Form.Re)
            {
                OperandLocation destination = ResolveOperand(_descriptor.Second, bits);
                Dynarec.Value source = Read(DataX, bits);
                EmitMemoryArithmetic(destination, source, bits, subtract);
            }
            else throw new InvalidOperationException(M68000NativeConstants.StateError);
        }

        private void EmitImmediateArithmetic(bool subtract)
        {
            int bits = _descriptor.HandlerWidth;
            if (_descriptor.First == M68000Metadata.Form.D)
            {
                RegisterReference destination = DataY;
                Dynarec.Value source = Immediate(bits);
                EmitRegisterArithmetic(destination, source, bits, subtract);
            }
            else
            {
                Dynarec.Value source = Immediate(bits);
                OperandLocation destination = ResolveOperand(_descriptor.First, bits);
                EmitMemoryArithmetic(destination, source, bits, subtract);
            }
        }

        private void EmitQuickArithmetic(bool subtract)
        {
            int bits = _descriptor.HandlerWidth;
            if (_descriptor.First == M68000Metadata.Form.A)
            {
                RegisterReference destination = AddressY;
                Dynarec.Value before = Read(destination);
                Dynarec.Value quick = QuickValue();
                Write(destination, subtract ? Sub(before, quick) : Add(before, quick));
            }
            else if (_descriptor.First == M68000Metadata.Form.D)
            {
                RegisterReference destination = DataY;
                Dynarec.Value quick = QuickValue();
                EmitRegisterArithmetic(destination, quick, bits, subtract);
                if (!subtract) Store(M68000NativeConstants.StateField(nameof(Cpu68000State.poll_detected)), Const(0));
            }
            else
            {
                Dynarec.Value quick = QuickValue();
                OperandLocation destination = ResolveOperand(_descriptor.First, bits);
                EmitMemoryArithmetic(destination, quick, bits, subtract);
            }
        }

        private void EmitAddressArithmetic(bool subtract)
        {
            RegisterReference destination = AddressX;
            int bits = _descriptor.HandlerWidth;
            Dynarec.Value source = ReadSource(_descriptor.First, bits);
            if (bits == M68000Constants.WordBits) source = M68000Arithmetic.SignExtend(_b, source, M68000Constants.WordBits);
            Dynarec.Value value = Read(destination);
            Write(destination, subtract ? Sub(value, source) : Add(value, source));
        }

        private void EmitExtendArithmetic(bool subtract)
        {
            int bits = _descriptor.HandlerWidth;
            if (_descriptor.First == M68000Metadata.Form.Rr)
            {
                RegisterReference destination = DataX;
                Dynarec.Value source = Read(DataY, bits);
                EmitRegisterArithmetic(destination, source, bits, subtract, extend: true);
            }
            else if (_descriptor.First == M68000Metadata.Form.Mm)
            {
                M68000Metadata.Form variant = _descriptor.Second;
                Dynarec.Value source = ReadSource(PairStepForm(variant, x: false, decrement: true), bits);
                OperandLocation destination = ResolveOperand(PairStepForm(variant, x: true, decrement: true), bits, x: true);
                EmitMemoryArithmetic(destination, source, bits, subtract, extend: true);
            }
            else throw new InvalidOperationException(M68000NativeConstants.StateError);
        }

        private void EmitCompare()
        {
            int bits = _descriptor.HandlerWidth;
            Dynarec.Value source, destination;
            switch (_descriptor.Operation)
            {
                case M68000Metadata.Operation.Cmp:
                    source = ReadSource(_descriptor.First, bits);
                    destination = Read(DataX, bits);
                    break;
                case M68000Metadata.Operation.Cmpa:
                    source = ReadSource(_descriptor.First, bits);
                    if (bits == M68000Constants.WordBits) source = M68000Arithmetic.SignExtend(_b, source, M68000Constants.WordBits);
                    destination = Read(AddressX);
                    bits = M68000Constants.LongBits;
                    break;
                case M68000Metadata.Operation.Cmpi:
                    source = Immediate(bits);
                    destination = ReadSource(_descriptor.First, bits);
                    break;
                case M68000Metadata.Operation.Cmpm:
                {
                    M68000Metadata.Form variant = _descriptor.First;
                    source = ReadSource(PairStepForm(variant, x: false, decrement: false), bits);
                    destination = ReadSource(PairStepForm(variant, x: true, decrement: false), bits, x: true);
                    break;
                }
                default: throw new InvalidOperationException(M68000NativeConstants.StateError);
            }
            WriteFlags(ArithmeticResult(source, destination, bits, subtract: true).Flags, extend: false);
        }

        private bool TryEmitArithmetic()
        {
            switch (_descriptor.Operation)
            {
                case M68000Metadata.Operation.Add: EmitBasicArithmetic(subtract: false); return true;
                case M68000Metadata.Operation.Sub: EmitBasicArithmetic(subtract: true); return true;
                case M68000Metadata.Operation.Addi: EmitImmediateArithmetic(subtract: false); return true;
                case M68000Metadata.Operation.Subi: EmitImmediateArithmetic(subtract: true); return true;
                case M68000Metadata.Operation.Addq: EmitQuickArithmetic(subtract: false); return true;
                case M68000Metadata.Operation.Subq: EmitQuickArithmetic(subtract: true); return true;
                case M68000Metadata.Operation.Adda: EmitAddressArithmetic(subtract: false); return true;
                case M68000Metadata.Operation.Suba: EmitAddressArithmetic(subtract: true); return true;
                case M68000Metadata.Operation.Addx: EmitExtendArithmetic(subtract: false); return true;
                case M68000Metadata.Operation.Subx: EmitExtendArithmetic(subtract: true); return true;
                case M68000Metadata.Operation.Cmp: case M68000Metadata.Operation.Cmpa: case M68000Metadata.Operation.Cmpi: case M68000Metadata.Operation.Cmpm:
                    EmitCompare(); return true;
                default: return false;
            }
        }
    }
}
