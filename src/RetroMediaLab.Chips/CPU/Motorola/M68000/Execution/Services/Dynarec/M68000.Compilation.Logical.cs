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
        private Dynarec.IrOp LogicalOperation => _descriptor.Operation switch
        {
            M68000Metadata.Operation.And or M68000Metadata.Operation.Andi => Dynarec.IrOp.And,
            M68000Metadata.Operation.Or or M68000Metadata.Operation.Ori => Dynarec.IrOp.Or,
            M68000Metadata.Operation.Eor or M68000Metadata.Operation.Eori => Dynarec.IrOp.Xor,
            _ => throw new InvalidOperationException(M68000NativeConstants.StateError)
        };

        private void EmitCompoundLogical(RegisterReference destination,
            Dynarec.Value before, Dynarec.Value source, int bits)
        {
            if (LogicalOperation == Dynarec.IrOp.And)
                source = Or(source, Const(~M68000Arithmetic.Mask(bits)));
            Dynarec.Value full = Binary(LogicalOperation, before, source);
            Write(destination, full);
            WriteFlags(M68000Arithmetic.Logical(_b, full, bits).Flags, extend: false);
        }

        private void EmitMemoryLogical(OperandLocation destination,
            Dynarec.Value source, int bits)
        {
            Dynarec.Value value = ReadOperand(destination, bits);
            Dynarec.Value result = M68000Arithmetic.Truncate(_b, Binary(LogicalOperation, source, value), bits);
            M68000Arithmetic.Flags flags = M68000Arithmetic.Logical(_b, result, bits).Flags;
            if (LogicalOperation == Dynarec.IrOp.And)
            {
                WriteFlags(flags, extend: false);
                WriteOperand(destination, result, bits);
            }
            else
            {
                WriteOperand(destination, result, bits);
                WriteFlags(flags, extend: false);
            }
        }

        private void EmitLogicalEffectiveAddress()
        {
            int bits = _descriptor.HandlerWidth;
            if (_descriptor.First == M68000Metadata.Form.Er)
            {
                RegisterReference destination = DataX;
                Dynarec.Value before = Read(destination);
                Dynarec.Value source = ReadSource(_descriptor.Second, bits);
                EmitCompoundLogical(destination, before, source, bits);
            }
            else if (_descriptor.First == M68000Metadata.Form.Re)
            {
                OperandLocation destination = ResolveOperand(_descriptor.Second, bits);
                Dynarec.Value source = Read(DataX);
                EmitMemoryLogical(destination, source, bits);
            }
            else throw new InvalidOperationException(M68000NativeConstants.StateError);
        }

        private void EmitExclusiveOr()
        {
            int bits = _descriptor.HandlerWidth;
            if (_descriptor.First == M68000Metadata.Form.D)
            {
                RegisterReference destination = DataY;
                Dynarec.Value before = Read(destination);
                Dynarec.Value source = Read(DataX, bits);
                EmitCompoundLogical(destination, before, source, bits);
            }
            else
            {
                OperandLocation destination = ResolveOperand(_descriptor.First, bits);
                Dynarec.Value source = Read(DataX);
                EmitMemoryLogical(destination, source, bits);
            }
        }

        private void EmitImmediateLogical()
        {
            int bits = _descriptor.HandlerWidth;
            if (_descriptor.First == M68000Metadata.Form.D)
            {
                RegisterReference destination = DataY;
                Dynarec.Value before = Read(destination);
                Dynarec.Value source = Immediate(bits);
                EmitCompoundLogical(destination, before, source, bits);
            }
            else
            {
                Dynarec.Value source = Immediate(bits);
                OperandLocation destination = ResolveOperand(_descriptor.First, bits);
                EmitMemoryLogical(destination, source, bits);
            }
        }

        private bool TryEmitLogical()
        {
            switch (_descriptor.Operation)
            {
                case M68000Metadata.Operation.And: case M68000Metadata.Operation.Or:
                    EmitLogicalEffectiveAddress(); return true;
                case M68000Metadata.Operation.Eor:
                    EmitExclusiveOr(); return true;
                case M68000Metadata.Operation.Andi: case M68000Metadata.Operation.Ori: case M68000Metadata.Operation.Eori:
                    if (_descriptor.First is M68000Metadata.Form.Toc or M68000Metadata.Form.Tos) return false;
                    EmitImmediateLogical(); return true;
                default: return false;
            }
        }
    }
}
