using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using M68000Arithmetic = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationArithmetic;
using M68000Metadata = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000InstructionMetadata;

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
                case M68000Metadata.Operation.Moveq:
                {
                    RegisterReference destination = DataX;
                    Dynarec.Value result = M68000Arithmetic.SignExtend(_b, And(Ir, M68000Constants.ByteMask), M68000Constants.ByteBits);
                    Write(destination, result);
                    WriteFlags(M68000Arithmetic.Logical(_b, result, M68000Constants.LongBits).Flags, extend: false);
                    return true;
                }
                case M68000Metadata.Operation.Movea:
                {
                    RegisterReference destination = AddressX;
                    Dynarec.Value source = ReadSource(_descriptor.First, bits);
                    if (bits == M68000Constants.WordBits) source = M68000Arithmetic.SignExtend(_b, source, M68000Constants.WordBits);
                    Write(destination, source);
                    return true;
                }
                case M68000Metadata.Operation.Move:
                {
                    M68000Metadata.Form form = _descriptor.First;
                    if (form is M68000Metadata.Form.Frs or M68000Metadata.Form.Toc or M68000Metadata.Form.Tos or M68000Metadata.Form.Tou or M68000Metadata.Form.Fru)
                        return false;
                    Dynarec.Value result = ReadSource(_descriptor.Second, bits);
                    OperandLocation destination = ResolveOperand(form, bits, x: true);
                    if (destination.IsRegister)
                    {
                        WriteOperand(destination, result, bits);
                        WriteFlags(M68000Arithmetic.Logical(_b, result, bits).Flags, extend: false);
                    }
                    else
                    {
                        WriteFlags(M68000Arithmetic.Logical(_b, result, bits).Flags, extend: false);
                        if (bits == M68000Constants.LongBits && form == M68000Metadata.Form.Pd)
                        {
                            WriteMemory(Add(destination.Address, Const(sizeof(ushort))), And(result, M68000Constants.WordMask), M68000Constants.WordBits);
                            WriteMemory(destination.Address, And(ShiftRight(result, M68000Constants.WordBits), M68000Constants.WordMask), M68000Constants.WordBits);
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
