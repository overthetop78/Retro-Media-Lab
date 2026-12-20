using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Arithmetic = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationArithmetic;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private Dynarec.Value ReadSource(int bits, out bool memory)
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

        private M68000Arithmetic.Result Arithmetic(Dynarec.Value source, Dynarec.Value destination, int bits,
            bool subtract, bool extend = false)
            => M68000Arithmetic.AddSubtract(_b, source, destination, bits, subtract, extend,
                Load(C68kConstants.Word.Extend), Load(C68kConstants.Word.NotZero), c68kLongCarry: true);

        private void EmitArithmeticToData(int bits, bool subtract, bool compare)
        {
            Dynarec.Value source = ReadSource(bits, out bool memory);
            Dynarec.Value destination = ReadRegister(address: false, RegisterX, bits);
            M68000Arithmetic.Result result = Arithmetic(source, destination, bits, subtract);
            WriteArithmeticFlags(result.Flags, extend: !compare);
            if (!compare) WriteRegisterSized(address: false, RegisterX, result.WideValue, bits);
            if (memory) PostIo();
            Ret();
        }

        private void EmitArithmeticToMemory(int bits, bool subtract)
        {
            // ADDDa/SUBDa capture DX before extension fetches and the destination bus read.
            Dynarec.Value source = ReadRegister(address: false, RegisterX, bits);
            OperandLocation destination = ResolveOperand(SourceMode, SourceRegister, bits);
            if (destination.IsMemory) PreIo();
            Dynarec.Value previous = ReadOperand(destination, bits);
            M68000Arithmetic.Result result = Arithmetic(source, previous, bits, subtract);
            WriteArithmeticFlags(result.Flags, extend: true);
            WriteOperand(destination, result.WideValue, bits);
            if (destination.IsMemory) PostIo();
            Ret();
        }

        private void EmitAddressArithmetic(int bits, bool subtract, bool compare)
        {
            Dynarec.Value source = ReadSource(bits, out bool memory);
            if (bits == M68000Constants.WordBits) source = M68000Arithmetic.SignExtend(_b, source, M68000Constants.WordBits);
            Dynarec.Value destination = ReadRegister(address: true, RegisterX);
            if (compare)
            {
                M68000Arithmetic.Result result = Arithmetic(source, destination, M68000Constants.LongBits, subtract: true);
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
            Dynarec.Value source;
            Dynarec.Value destination;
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
            M68000Arithmetic.Result result = Arithmetic(source, destination, bits, subtract, extend: true);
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
            Dynarec.Value source = ReadOperand(first, bits);
            OperandLocation second = ResolveOperand(3, RegisterX, bits);
            Dynarec.Value destination = ReadOperand(second, bits);
            M68000Arithmetic.Result result = Arithmetic(source, destination, bits, subtract: true);
            WriteArithmeticFlags(result.Flags, extend: false);
            PostIo();
            Ret();
        }

        private bool TryEmitQuickArithmetic()
        {
            if ((C68kConstants.Family)(_tag & C68kConstants.FamilyMask) != C68kConstants.Family.Quick ||
                ((_opcode >> C68kConstants.InstructionSizeShift) & C68kConstants.InstructionSizeMask) == C68kConstants.InstructionSizeMask)
                return false;
            int bits = OperandBits();
            uint amount = (uint)((((_opcode >> C68kConstants.RegisterXShift) - 1) & C68kConstants.OperandRegisterMask) + 1);
            Dynarec.Value source = U(amount);
            bool subtract = (_opcode & C68kConstants.DirectionMask) != 0;
            if (SourceMode == 1)
            {
                Dynarec.Value previous = ReadRegister(address: true, SourceRegister);
                WriteRegister(address: true, SourceRegister,
                    subtract ? Sub(previous, source) : Add(previous, source));
                Ret();
                return true;
            }
            OperandLocation destination = ResolveOperand(SourceMode, SourceRegister, bits);
            if (destination.IsMemory) PreIo();
            Dynarec.Value value = ReadOperand(destination, bits);
            M68000Arithmetic.Result result = Arithmetic(source, value, bits, subtract);
            WriteArithmeticFlags(result.Flags, extend: true);
            WriteOperand(destination, result.WideValue, bits);
            if (destination.IsMemory) PostIo();
            Ret();
            return true;
        }

        private bool TryEmitArithmetic()
        {
            var family = (C68kConstants.Family)(_tag & C68kConstants.FamilyMask);
            if (family is not (C68kConstants.Family.Add or C68kConstants.Family.Subtract or C68kConstants.Family.Compare)) return false;
            int opmode = (_opcode >> C68kConstants.InstructionSizeShift) & C68kConstants.OperandRegisterMask;
            bool compare = family == C68kConstants.Family.Compare;
            bool subtract = family != C68kConstants.Family.Add;
            if (opmode is 3 or 7)
            {
                EmitAddressArithmetic(opmode == 3 ? M68000Constants.WordBits : M68000Constants.LongBits, subtract, compare);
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
