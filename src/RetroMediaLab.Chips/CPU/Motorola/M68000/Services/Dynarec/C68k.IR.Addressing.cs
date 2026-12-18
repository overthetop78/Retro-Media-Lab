using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using A = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrArithmetic;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kJitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private enum OperandKind { DataRegister, AddressRegister, Memory }
        private readonly record struct OperandLocation(
            OperandKind Kind, int Index, J.Value Address, bool Decremented = false)
        {
            internal bool IsMemory => Kind == OperandKind.Memory;
        }

        private J.Value Immediate(int bits)
        {
            J.Value pc = Pc;
            J.Value value = bits switch
            {
                C.ByteBits => And(FetchWord(pc), C.ByteMask),
                C.WordBits => FetchWord(pc),
                C.LongBits => FetchLong(pc),
                _ => throw new ArgumentOutOfRangeException(nameof(bits))
            };
            SetPc(Add(pc, U((uint)(bits == C.LongBits ? sizeof(uint) : sizeof(ushort)))));
            return value;
        }

        private J.Value IndexedAddress(J.Value baseAddress)
        {
            J.Value extension = Immediate(C.WordBits);
            J.Value displaced = Add(baseAddress, A.SignExtend(_b, extension, C.ByteBits));
            return Add(displaced, ReadIndexedRegister(extension));
        }

        private OperandLocation ResolveOperand(int mode, int index, int bits)
        {
            if ((uint)mode > 7 || (uint)index >= N.RegisterCount)
                throw new InvalidOperationException(N.StateError);
            if (mode == 0) return new(OperandKind.DataRegister, index, J.Value.None);
            if (mode == 1) return new(OperandKind.AddressRegister, index, J.Value.None);
            J.Value address;
            switch (mode)
            {
                case 2:
                    address = ReadRegister(address: true, index);
                    break;
                case 3:
                    address = ReadRegister(address: true, index);
                    uint increment = bits == C.ByteBits && index == N.RegisterCount - 1
                        ? sizeof(ushort) : (uint)(bits / C.ByteBits);
                    WriteRegister(address: true, index, Add(address, U(increment)));
                    break;
                case 4:
                    uint decrement = bits == C.ByteBits && index == N.RegisterCount - 1
                        ? sizeof(ushort) : (uint)(bits / C.ByteBits);
                    address = Sub(ReadRegister(address: true, index), U(decrement));
                    WriteRegister(address: true, index, address);
                    return new(OperandKind.Memory, index, address, Decremented: true);
                case 5:
                    J.Value baseAddress = ReadRegister(address: true, index);
                    address = Add(baseAddress, A.SignExtend(_b, Immediate(C.WordBits), C.WordBits));
                    break;
                case 6:
                    address = IndexedAddress(ReadRegister(address: true, index));
                    break;
                case 7:
                    address = index switch
                    {
                        0 => A.SignExtend(_b, Immediate(C.WordBits), C.WordBits),
                        1 => Immediate(C.LongBits),
                        2 => PcDisplacement(),
                        3 => IndexedAddress(Sub(Pc, Load(N.Word.FetchBias))),
                        _ => throw new InvalidOperationException(N.StateError)
                    };
                    break;
                default: throw new InvalidOperationException(N.StateError);
            }
            return new(OperandKind.Memory, index, address);
        }

        private J.Value PcDisplacement()
        {
            J.Value logical = Sub(Pc, Load(N.Word.FetchBias));
            return Add(logical, A.SignExtend(_b, Immediate(C.WordBits), C.WordBits));
        }

        private J.Value ReadMemory(J.Value address, int bits, bool decrementOrder = false)
            => CallValue(bits switch
            {
                C.ByteBits => N.Helper.ReadByte,
                C.WordBits => N.Helper.ReadWord,
                C.LongBits => decrementOrder ? N.Helper.ReadLongDecrement : N.Helper.ReadLong,
                _ => throw new ArgumentOutOfRangeException(nameof(bits))
            }, address);

        private void WriteMemory(J.Value address, J.Value value, int bits, bool decrementOrder = false)
            => Call(bits switch
            {
                C.ByteBits => N.Helper.WriteByte,
                C.WordBits => N.Helper.WriteWord,
                C.LongBits => decrementOrder ? N.Helper.WriteLongDecrement : N.Helper.WriteLong,
                _ => throw new ArgumentOutOfRangeException(nameof(bits))
            }, address, value);

        private J.Value ReadOperand(OperandLocation operand, int bits)
            => operand.Kind switch
            {
                OperandKind.DataRegister => ReadRegister(address: false, operand.Index, bits),
                OperandKind.AddressRegister => ReadRegister(address: true, operand.Index, bits),
                OperandKind.Memory => ReadMemory(operand.Address, bits),
                _ => throw new InvalidOperationException(N.StateError)
            };
        private void WriteOperand(OperandLocation operand, J.Value value, int bits,
            bool decrementOrder = false)
        {
            switch (operand.Kind)
            {
                case OperandKind.DataRegister:
                    WriteRegisterSized(address: false, operand.Index, value, bits);
                    break;
                case OperandKind.AddressRegister:
                    WriteRegisterSized(address: true, operand.Index, value, bits);
                    break;
                case OperandKind.Memory:
                    WriteMemory(operand.Address, value, bits, decrementOrder);
                    break;
                default: throw new InvalidOperationException(N.StateError);
            }
        }
    }
}
