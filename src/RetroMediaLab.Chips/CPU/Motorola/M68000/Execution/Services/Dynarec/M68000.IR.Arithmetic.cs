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
        private A.Result ArithmeticResult(J.Value source, J.Value destination,
            int bits, bool subtract, bool extend = false)
            => A.AddSubtract(_b, source, destination, bits, subtract, extend,
                Load(N.Extend), Load(N.NotZero), c68kLongCarry: false);

        private J.Value QuickValue()
            => Add(And(Sub(ShiftRight(Ir, 9), Const(1)), N.DataRegisters - 1u), Const(1));

        private static M.Form PairStepForm(M.Form variant, bool x, bool decrement)
        {
            bool a7 = variant == M.Form.Axy7 || variant == (x ? M.Form.Ax7 : M.Form.Ay7);
            return decrement ? a7 ? M.Form.Pd7 : M.Form.Pd : a7 ? M.Form.Pi7 : M.Form.Pi;
        }

        private void EmitRegisterArithmetic(RegisterReference destination,
            J.Value source, int bits, bool subtract, bool extend = false)
        {
            J.Value value = Read(destination, bits);
            A.Result result = ArithmeticResult(source, value, bits, subtract, extend);
            WriteFlags(result.Flags, extend: true);
            WriteSized(destination, result.Value, bits);
        }

        private void EmitMemoryArithmetic(OperandLocation destination,
            J.Value source, int bits, bool subtract, bool extend = false)
        {
            J.Value value = ReadOperand(destination, bits);
            A.Result result = ArithmeticResult(source, value, bits, subtract, extend);
            WriteFlags(result.Flags, extend: true);
            WriteOperand(destination, result.Value, bits);
        }

        private void EmitBasicArithmetic(bool subtract)
        {
            int bits = _descriptor.HandlerWidth;
            if (_descriptor.First == M.Form.Er)
            {
                RegisterReference destination = DataX;
                J.Value source = ReadSource(_descriptor.Second, bits);
                EmitRegisterArithmetic(destination, source, bits, subtract);
            }
            else if (_descriptor.First == M.Form.Re)
            {
                OperandLocation destination = ResolveOperand(_descriptor.Second, bits);
                J.Value source = Read(DataX, bits);
                EmitMemoryArithmetic(destination, source, bits, subtract);
            }
            else throw new InvalidOperationException(N.StateError);
        }

        private void EmitImmediateArithmetic(bool subtract)
        {
            int bits = _descriptor.HandlerWidth;
            if (_descriptor.First == M.Form.D)
            {
                RegisterReference destination = DataY;
                J.Value source = Immediate(bits);
                EmitRegisterArithmetic(destination, source, bits, subtract);
            }
            else
            {
                J.Value source = Immediate(bits);
                OperandLocation destination = ResolveOperand(_descriptor.First, bits);
                EmitMemoryArithmetic(destination, source, bits, subtract);
            }
        }

        private void EmitQuickArithmetic(bool subtract)
        {
            int bits = _descriptor.HandlerWidth;
            if (_descriptor.First == M.Form.A)
            {
                RegisterReference destination = AddressY;
                J.Value before = Read(destination);
                J.Value quick = QuickValue();
                Write(destination, subtract ? Sub(before, quick) : Add(before, quick));
            }
            else if (_descriptor.First == M.Form.D)
            {
                RegisterReference destination = DataY;
                J.Value quick = QuickValue();
                EmitRegisterArithmetic(destination, quick, bits, subtract);
                if (!subtract) Store(N.StateField(nameof(Cpu68000State.poll_detected)), Const(0));
            }
            else
            {
                J.Value quick = QuickValue();
                OperandLocation destination = ResolveOperand(_descriptor.First, bits);
                EmitMemoryArithmetic(destination, quick, bits, subtract);
            }
        }

        private void EmitAddressArithmetic(bool subtract)
        {
            RegisterReference destination = AddressX;
            int bits = _descriptor.HandlerWidth;
            J.Value source = ReadSource(_descriptor.First, bits);
            if (bits == C.WordBits) source = A.SignExtend(_b, source, C.WordBits);
            J.Value value = Read(destination);
            Write(destination, subtract ? Sub(value, source) : Add(value, source));
        }

        private void EmitExtendArithmetic(bool subtract)
        {
            int bits = _descriptor.HandlerWidth;
            if (_descriptor.First == M.Form.Rr)
            {
                RegisterReference destination = DataX;
                J.Value source = Read(DataY, bits);
                EmitRegisterArithmetic(destination, source, bits, subtract, extend: true);
            }
            else if (_descriptor.First == M.Form.Mm)
            {
                M.Form variant = _descriptor.Second;
                J.Value source = ReadSource(PairStepForm(variant, x: false, decrement: true), bits);
                OperandLocation destination = ResolveOperand(PairStepForm(variant, x: true, decrement: true), bits, x: true);
                EmitMemoryArithmetic(destination, source, bits, subtract, extend: true);
            }
            else throw new InvalidOperationException(N.StateError);
        }

        private void EmitCompare()
        {
            int bits = _descriptor.HandlerWidth;
            J.Value source, destination;
            switch (_descriptor.Operation)
            {
                case M.Operation.Cmp:
                    source = ReadSource(_descriptor.First, bits);
                    destination = Read(DataX, bits);
                    break;
                case M.Operation.Cmpa:
                    source = ReadSource(_descriptor.First, bits);
                    if (bits == C.WordBits) source = A.SignExtend(_b, source, C.WordBits);
                    destination = Read(AddressX);
                    bits = C.LongBits;
                    break;
                case M.Operation.Cmpi:
                    source = Immediate(bits);
                    destination = ReadSource(_descriptor.First, bits);
                    break;
                case M.Operation.Cmpm:
                {
                    M.Form variant = _descriptor.First;
                    source = ReadSource(PairStepForm(variant, x: false, decrement: false), bits);
                    destination = ReadSource(PairStepForm(variant, x: true, decrement: false), bits, x: true);
                    break;
                }
                default: throw new InvalidOperationException(N.StateError);
            }
            WriteFlags(ArithmeticResult(source, destination, bits, subtract: true).Flags, extend: false);
        }

        private bool TryEmitArithmetic()
        {
            switch (_descriptor.Operation)
            {
                case M.Operation.Add: EmitBasicArithmetic(subtract: false); return true;
                case M.Operation.Sub: EmitBasicArithmetic(subtract: true); return true;
                case M.Operation.Addi: EmitImmediateArithmetic(subtract: false); return true;
                case M.Operation.Subi: EmitImmediateArithmetic(subtract: true); return true;
                case M.Operation.Addq: EmitQuickArithmetic(subtract: false); return true;
                case M.Operation.Subq: EmitQuickArithmetic(subtract: true); return true;
                case M.Operation.Adda: EmitAddressArithmetic(subtract: false); return true;
                case M.Operation.Suba: EmitAddressArithmetic(subtract: true); return true;
                case M.Operation.Addx: EmitExtendArithmetic(subtract: false); return true;
                case M.Operation.Subx: EmitExtendArithmetic(subtract: true); return true;
                case M.Operation.Cmp: case M.Operation.Cmpa: case M.Operation.Cmpi: case M.Operation.Cmpm:
                    EmitCompare(); return true;
                default: return false;
            }
        }
    }
}
