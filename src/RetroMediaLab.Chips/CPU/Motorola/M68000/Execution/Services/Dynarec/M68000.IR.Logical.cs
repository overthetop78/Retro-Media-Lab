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
        private J.IrOp LogicalOperation => _descriptor.Operation switch
        {
            M.Operation.And or M.Operation.Andi => J.IrOp.And,
            M.Operation.Or or M.Operation.Ori => J.IrOp.Or,
            M.Operation.Eor or M.Operation.Eori => J.IrOp.Xor,
            _ => throw new InvalidOperationException(N.StateError)
        };

        private void EmitCompoundLogical(RegisterReference destination,
            J.Value before, J.Value source, int bits)
        {
            if (LogicalOperation == J.IrOp.And)
                source = Or(source, Const(~A.Mask(bits)));
            J.Value full = Binary(LogicalOperation, before, source);
            Write(destination, full);
            WriteFlags(A.Logical(_b, full, bits).Flags, extend: false);
        }

        private void EmitMemoryLogical(OperandLocation destination,
            J.Value source, int bits)
        {
            J.Value value = ReadOperand(destination, bits);
            J.Value result = A.Truncate(_b, Binary(LogicalOperation, source, value), bits);
            A.Flags flags = A.Logical(_b, result, bits).Flags;
            if (LogicalOperation == J.IrOp.And)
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
            if (_descriptor.First == M.Form.Er)
            {
                RegisterReference destination = DataX;
                J.Value before = Read(destination);
                J.Value source = ReadSource(_descriptor.Second, bits);
                EmitCompoundLogical(destination, before, source, bits);
            }
            else if (_descriptor.First == M.Form.Re)
            {
                OperandLocation destination = ResolveOperand(_descriptor.Second, bits);
                J.Value source = Read(DataX);
                EmitMemoryLogical(destination, source, bits);
            }
            else throw new InvalidOperationException(N.StateError);
        }

        private void EmitExclusiveOr()
        {
            int bits = _descriptor.HandlerWidth;
            if (_descriptor.First == M.Form.D)
            {
                RegisterReference destination = DataY;
                J.Value before = Read(destination);
                J.Value source = Read(DataX, bits);
                EmitCompoundLogical(destination, before, source, bits);
            }
            else
            {
                OperandLocation destination = ResolveOperand(_descriptor.First, bits);
                J.Value source = Read(DataX);
                EmitMemoryLogical(destination, source, bits);
            }
        }

        private void EmitImmediateLogical()
        {
            int bits = _descriptor.HandlerWidth;
            if (_descriptor.First == M.Form.D)
            {
                RegisterReference destination = DataY;
                J.Value before = Read(destination);
                J.Value source = Immediate(bits);
                EmitCompoundLogical(destination, before, source, bits);
            }
            else
            {
                J.Value source = Immediate(bits);
                OperandLocation destination = ResolveOperand(_descriptor.First, bits);
                EmitMemoryLogical(destination, source, bits);
            }
        }

        private bool TryEmitLogical()
        {
            switch (_descriptor.Operation)
            {
                case M.Operation.And: case M.Operation.Or:
                    EmitLogicalEffectiveAddress(); return true;
                case M.Operation.Eor:
                    EmitExclusiveOr(); return true;
                case M.Operation.Andi: case M.Operation.Ori: case M.Operation.Eori:
                    if (_descriptor.First is M.Form.Toc or M.Form.Tos) return false;
                    EmitImmediateLogical(); return true;
                default: return false;
            }
        }
    }
}
