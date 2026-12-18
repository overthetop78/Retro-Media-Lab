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
        private readonly record struct OperandLocation(bool IsRegister,
            RegisterReference Register, J.Value Address, bool PcRelative);

        private J.Value IndexedAddress(J.Value baseAddress)
        {
            J.Value extension = Immediate16();
            // Exactly extension >> 12, like m68ki_get_ea_ix; no new scale bits.
            var register = new RegisterReference(ShiftRight(extension, 12));
            J.Value index = Read(register);
            index = _b.Choose(And(extension, 1u << 11), index,
                A.SignExtend(_b, index, C.WordBits));
            return Add(Add(baseAddress, index), A.SignExtend(_b, extension, C.ByteBits));
        }

        private J.Value EffectiveAddress(M.Form form, int bits, bool x)
        {
            _ = A.Mask(bits);
            bool stackByte = form is M.Form.Pi7 or M.Form.Pd7;
            RegisterReference addressRegister = stackByte ? StackPointer : OpcodeRegister(x, address: true);
            uint increment = stackByte && bits == C.ByteBits
                ? sizeof(ushort) : checked((uint)bits / C.ByteBits);
            switch (form)
            {
                case M.Form.Ai:
                    return Read(addressRegister);
                case M.Form.Pi:
                case M.Form.Pi7:
                {
                    J.Value address = Read(addressRegister);
                    Write(addressRegister, Add(address, Const(increment)));
                    return address;
                }
                case M.Form.Pd:
                case M.Form.Pd7:
                {
                    J.Value address = Sub(Read(addressRegister), Const(increment));
                    Write(addressRegister, address);
                    return address;
                }
                case M.Form.Di:
                {
                    J.Value address = Read(addressRegister);
                    J.Value displacement = A.SignExtend(_b, Immediate16(), C.WordBits);
                    return Add(address, displacement);
                }
                case M.Form.Ix:
                {
                    J.Value address = Read(addressRegister);
                    return IndexedAddress(address);
                }
                case M.Form.Aw:
                    return A.SignExtend(_b, Immediate16(), C.WordBits);
                case M.Form.Al:
                    return Immediate32();
                case M.Form.Pcdi:
                {
                    J.Value pc = Pc;
                    J.Value displacement = A.SignExtend(_b, Immediate16(), C.WordBits);
                    return Add(pc, displacement);
                }
                case M.Form.Pcix:
                {
                    J.Value pc = Pc;
                    return IndexedAddress(pc);
                }
                default: throw new ArgumentOutOfRangeException(nameof(form));
            }
        }

        private OperandLocation ResolveOperand(M.Form form, int bits, bool x = false)
        {
            if (form is M.Form.D or M.Form.A)
                return new(true, OpcodeRegister(x, address: form == M.Form.A), J.Value.None, false);
            return new(false, default, EffectiveAddress(form, bits, x),
                form is M.Form.Pcdi or M.Form.Pcix);
        }
        private J.Value ReadOperand(OperandLocation operand, int bits)
            => operand.IsRegister ? Read(operand.Register, bits)
                : ReadMemory(operand.Address, bits, operand.PcRelative);
        private J.Value ReadSource(M.Form form, int bits, bool x = false)
            => form == M.Form.I ? Immediate(bits) : ReadOperand(ResolveOperand(form, bits, x), bits);
        private void WriteOperand(OperandLocation operand, J.Value value, int bits)
        {
            if (operand.IsRegister) WriteSized(operand.Register, value, bits);
            else
            {
                if (operand.PcRelative) throw new InvalidOperationException(N.StateError);
                WriteMemory(operand.Address, value, bits);
            }
        }
    }
}
