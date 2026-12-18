using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using A = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrArithmetic;
using M = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000InstructionMetadata;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private bool TryEmitTransfer()
        {
            int bits = _descriptor.HandlerWidth;
            switch (_descriptor.Operation)
            {
                case M.Operation.Moveq:
                {
                    RegisterReference destination = DataX;
                    J.Value result = A.SignExtend(_b, And(Ir, C.ByteMask), C.ByteBits);
                    Write(destination, result);
                    WriteFlags(A.Logical(_b, result, C.LongBits).Flags, extend: false);
                    return true;
                }
                case M.Operation.Movea:
                {
                    RegisterReference destination = AddressX;
                    J.Value source = ReadSource(_descriptor.First, bits);
                    if (bits == C.WordBits) source = A.SignExtend(_b, source, C.WordBits);
                    Write(destination, source);
                    return true;
                }
                case M.Operation.Move:
                {
                    M.Form form = _descriptor.First;
                    if (form is M.Form.Frs or M.Form.Toc or M.Form.Tos or M.Form.Tou or M.Form.Fru)
                        return false;
                    J.Value result = ReadSource(_descriptor.Second, bits);
                    OperandLocation destination = ResolveOperand(form, bits, x: true);
                    if (destination.IsRegister)
                    {
                        WriteOperand(destination, result, bits);
                        WriteFlags(A.Logical(_b, result, bits).Flags, extend: false);
                    }
                    else
                    {
                        WriteFlags(A.Logical(_b, result, bits).Flags, extend: false);
                        if (bits == C.LongBits && form == M.Form.Pd)
                        {
                            WriteMemory(Add(destination.Address, Const(sizeof(ushort))), And(result, C.WordMask), C.WordBits);
                            WriteMemory(destination.Address, And(ShiftRight(result, C.WordBits), C.WordMask), C.WordBits);
                        }
                        else WriteOperand(destination, result, bits);
                    }
                    return true;
                }
                default: return false;
            }
        }
    }
}
