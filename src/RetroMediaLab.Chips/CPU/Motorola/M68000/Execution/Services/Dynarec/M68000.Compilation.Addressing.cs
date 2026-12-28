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
        private readonly record struct OperandLocation(bool IsRegister,
            RegisterReference Register, Dynarec.Value Address, bool PcRelative);

        private Dynarec.Value IndexedAddress(Dynarec.Value baseAddress)
        {
            Dynarec.Value extension = Immediate16();
            // Bits 15..12 select D0..A7. The byte offset is four times that index.
            var register = new RegisterReference(And(ShiftRight(extension, 10),
                M68000NativeConstants.RegisterBytes - sizeof(uint)));
            Dynarec.Value index = Read(register);
            index = Choose(And(extension, 1u << 11), index,
                M68000Arithmetic.SignExtend(_b, index, M68000Constants.WordBits));
            return Add(Add(baseAddress, index), M68000Arithmetic.SignExtend(_b, extension, M68000Constants.ByteBits));
        }

        private Dynarec.Value EffectiveAddress(M68000Metadata.Form form, int bits, bool x)
        {
            _ = M68000Arithmetic.Mask(bits);
            bool stackByte = form is M68000Metadata.Form.Pi7 or M68000Metadata.Form.Pd7;
            RegisterReference addressRegister = stackByte ? StackPointer : OpcodeRegister(x, address: true);
            uint increment = stackByte && bits == M68000Constants.ByteBits
                ? sizeof(ushort) : checked((uint)bits / M68000Constants.ByteBits);
            switch (form)
            {
                case M68000Metadata.Form.Ai:
                    return Read(addressRegister);
                case M68000Metadata.Form.Pi:
                case M68000Metadata.Form.Pi7:
                {
                    Dynarec.Value address = Read(addressRegister);
                    Write(addressRegister, Add(address, Const(increment)));
                    return address;
                }
                case M68000Metadata.Form.Pd:
                case M68000Metadata.Form.Pd7:
                {
                    Dynarec.Value address = Sub(Read(addressRegister), Const(increment));
                    Write(addressRegister, address);
                    return address;
                }
                case M68000Metadata.Form.Di:
                {
                    Dynarec.Value address = Read(addressRegister);
                    Dynarec.Value displacement = M68000Arithmetic.SignExtend(_b, Immediate16(), M68000Constants.WordBits);
                    return Add(address, displacement);
                }
                case M68000Metadata.Form.Ix:
                {
                    Dynarec.Value address = Read(addressRegister);
                    return IndexedAddress(address);
                }
                case M68000Metadata.Form.Aw:
                    return M68000Arithmetic.SignExtend(_b, Immediate16(), M68000Constants.WordBits);
                case M68000Metadata.Form.Al:
                    return Immediate32();
                case M68000Metadata.Form.Pcdi:
                {
                    Dynarec.Value pc = Pc;
                    Dynarec.Value displacement = M68000Arithmetic.SignExtend(_b, Immediate16(), M68000Constants.WordBits);
                    return Add(pc, displacement);
                }
                case M68000Metadata.Form.Pcix:
                {
                    Dynarec.Value pc = Pc;
                    return IndexedAddress(pc);
                }
                default: throw new ArgumentOutOfRangeException(nameof(form));
            }
        }

        private OperandLocation ResolveOperand(M68000Metadata.Form form, int bits, bool x = false)
        {
            if (form is M68000Metadata.Form.D or M68000Metadata.Form.A)
                return new(true, OpcodeRegister(x, address: form == M68000Metadata.Form.A), Dynarec.Value.None, false);
            return new(false, default, EffectiveAddress(form, bits, x),
                form is M68000Metadata.Form.Pcdi or M68000Metadata.Form.Pcix);
        }
        private Dynarec.Value ReadOperand(OperandLocation operand, int bits)
            => operand.IsRegister ? Read(operand.Register, bits)
                : ReadMemory(operand.Address, bits, operand.PcRelative);
        private Dynarec.Value ReadSource(M68000Metadata.Form form, int bits, bool x = false)
            => form == M68000Metadata.Form.I ? Immediate(bits) : ReadOperand(ResolveOperand(form, bits, x), bits);
        private void WriteOperand(OperandLocation operand, Dynarec.Value value, int bits)
        {
            if (operand.IsRegister) WriteSized(operand.Register, value, bits);
            else
            {
                if (operand.PcRelative) throw new InvalidOperationException(M68000NativeConstants.StateError);
                WriteMemory(operand.Address, value, bits);
            }
        }
    }
}
