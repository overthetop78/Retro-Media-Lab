using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using A = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrArithmetic;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kJitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private J.Value ReadSource(int bits, out bool memory)
        {
            if (SourceMode == 7 && SourceRegister == 4)
            {
                memory = false;
                return Immediate(bits);
            }
            OperandLocation source = ResolveOperand(SourceMode, SourceRegister, bits);
            memory = source.IsMemory;
            if (memory) PreIo();
            return ReadOperand(source, bits);
        }

        private A.Result Arithmetic(J.Value source, J.Value destination, int bits,
            bool subtract, bool extend = false)
            => A.AddSubtract(_b, source, destination, bits, subtract, extend,
                Load(N.Word.Extend), Load(N.Word.NotZero), c68kLongCarry: true);

        private void EmitArithmeticToData(int bits, bool subtract, bool compare)
        {
            J.Value source = ReadSource(bits, out bool memory);
            J.Value destination = ReadRegister(address: false, RegisterX, bits);
            A.Result result = Arithmetic(source, destination, bits, subtract);
            WriteArithmeticFlags(result.Flags, extend: !compare);
            if (!compare) WriteRegisterSized(address: false, RegisterX, result.WideValue, bits);
            if (memory) PostIo();
            Ret();
        }

        private void EmitArithmeticToMemory(int bits, bool subtract)
        {
            // ADDDa/SUBDa capture DX before extension fetches and the destination bus read.
            J.Value source = ReadRegister(address: false, RegisterX, bits);
            OperandLocation destination = ResolveOperand(SourceMode, SourceRegister, bits);
            if (destination.IsMemory) PreIo();
            J.Value previous = ReadOperand(destination, bits);
            A.Result result = Arithmetic(source, previous, bits, subtract);
            WriteArithmeticFlags(result.Flags, extend: true);
            WriteOperand(destination, result.WideValue, bits);
            if (destination.IsMemory) PostIo();
            Ret();
        }

        private void EmitAddressArithmetic(int bits, bool subtract, bool compare)
        {
            J.Value source = ReadSource(bits, out bool memory);
            if (bits == C.WordBits) source = A.SignExtend(_b, source, C.WordBits);
            J.Value destination = ReadRegister(address: true, RegisterX);
            if (compare)
            {
                A.Result result = Arithmetic(source, destination, C.LongBits, subtract: true);
                WriteArithmeticFlags(result.Flags, extend: false);
            }
            else WriteRegister(address: true, RegisterX,
                subtract ? Sub(destination, source) : Add(destination, source));
            if (memory) PostIo();
            Ret();
        }

        private void EmitExtendArithmetic(int bits, bool subtract)
        {
            bool memory = SourceMode == 1;
            J.Value source;
            J.Value destination;
            OperandLocation target = default;
            if (memory)
            {
                OperandLocation first = ResolveOperand(4, SourceRegister, bits);
                PreIo();
                source = ReadOperand(first, bits);
                // The second address register is read only after the first bus access.
                target = ResolveOperand(4, RegisterX, bits);
                destination = ReadOperand(target, bits);
            }
            else
            {
                source = ReadRegister(address: false, SourceRegister, bits);
                destination = ReadRegister(address: false, RegisterX, bits);
            }
            A.Result result = Arithmetic(source, destination, bits, subtract, extend: true);
            WriteArithmeticFlags(result.Flags, extend: true);
            if (memory)
            {
                WriteOperand(target, result.WideValue, bits);
                PostIo();
            }
            else WriteRegisterSized(address: false, RegisterX, result.WideValue, bits);
            Ret();
        }

        private void EmitCompareMemory(int bits)
        {
            OperandLocation first = ResolveOperand(3, SourceRegister, bits);
            PreIo();
            J.Value source = ReadOperand(first, bits);
            OperandLocation second = ResolveOperand(3, RegisterX, bits);
            J.Value destination = ReadOperand(second, bits);
            A.Result result = Arithmetic(source, destination, bits, subtract: true);
            WriteArithmeticFlags(result.Flags, extend: false);
            PostIo();
            Ret();
        }

        private bool TryEmitQuickArithmetic()
        {
            if ((N.Family)(_tag & N.FamilyMask) != N.Family.Quick ||
                ((_opcode >> N.InstructionSizeShift) & N.InstructionSizeMask) == N.InstructionSizeMask)
                return false;
            int bits = OperandBits();
            uint amount = (uint)((((_opcode >> N.RegisterXShift) - 1) & N.OperandRegisterMask) + 1);
            J.Value source = U(amount);
            bool subtract = (_opcode & N.DirectionMask) != 0;
            if (SourceMode == 1)
            {
                J.Value previous = ReadRegister(address: true, SourceRegister);
                WriteRegister(address: true, SourceRegister,
                    subtract ? Sub(previous, source) : Add(previous, source));
                Ret();
                return true;
            }
            OperandLocation destination = ResolveOperand(SourceMode, SourceRegister, bits);
            if (destination.IsMemory) PreIo();
            J.Value value = ReadOperand(destination, bits);
            A.Result result = Arithmetic(source, value, bits, subtract);
            WriteArithmeticFlags(result.Flags, extend: true);
            WriteOperand(destination, result.WideValue, bits);
            if (destination.IsMemory) PostIo();
            Ret();
            return true;
        }

        private bool TryEmitArithmetic()
        {
            var family = (N.Family)(_tag & N.FamilyMask);
            if (family is not (N.Family.Add or N.Family.Subtract or N.Family.Compare)) return false;
            int opmode = (_opcode >> N.InstructionSizeShift) & N.OperandRegisterMask;
            bool compare = family == N.Family.Compare;
            bool subtract = family != N.Family.Add;
            if (opmode is 3 or 7)
            {
                EmitAddressArithmetic(opmode == 3 ? C.WordBits : C.LongBits, subtract, compare);
                return true;
            }
            int bits = OperandBits();
            if (opmode < 3) EmitArithmeticToData(bits, subtract, compare);
            else if (compare)
            {
                if (SourceMode != 1) return false; // EOR is emitted in the logical family.
                EmitCompareMemory(bits);
            }
            else if (SourceMode <= 1) EmitExtendArithmetic(bits, subtract);
            else EmitArithmeticToMemory(bits, subtract);
            return true;
        }
    }
}
