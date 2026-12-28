using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Arithmetic = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationArithmetic;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private enum OperandKind { DataRegister, AddressRegister, Memory }
        private readonly record struct OperandLocation(
            OperandKind Kind, int Index, Dynarec.Value Address, bool Decremented = false)
        {
            internal bool IsMemory => Kind == OperandKind.Memory;
        }

        private Dynarec.Value Immediate(int bits)
        {
            Dynarec.Value pc = Pc;
            Dynarec.Value value = bits switch
            {
                M68000Constants.ByteBits => And(FetchWord(pc), M68000Constants.ByteMask),
                M68000Constants.WordBits => FetchWord(pc),
                M68000Constants.LongBits => FetchLong(pc),
                _ => throw new ArgumentOutOfRangeException(nameof(bits))
            };
            SetPc(Add(pc, U((uint)(bits == M68000Constants.LongBits ? sizeof(uint) : sizeof(ushort)))));
            return value;
        }

        private Dynarec.Value IndexedAddress(Dynarec.Value baseAddress)
        {
            Dynarec.Value extension = Immediate(M68000Constants.WordBits);
            Dynarec.Value displaced = Add(baseAddress, M68000Arithmetic.SignExtend(_b, extension, M68000Constants.ByteBits));
            return Add(displaced, ReadIndexedRegister(extension));
        }

        private OperandLocation ResolveOperand(int mode, int index, int bits)
        {
            if ((uint)mode > 7 || (uint)index >= C68kConstants.RegisterCount)
                throw new InvalidOperationException(C68kConstants.StateError);
            if (mode == 0) return new(OperandKind.DataRegister, index, Dynarec.Value.None);
            if (mode == 1) return new(OperandKind.AddressRegister, index, Dynarec.Value.None);
            Dynarec.Value address;
            switch (mode)
            {
                case 2:
                    address = ReadRegister(address: true, index);
                    break;
                case 3:
                    address = ReadRegister(address: true, index);
                    uint increment = bits == M68000Constants.ByteBits && index == C68kConstants.RegisterCount - 1
                        ? sizeof(ushort) : (uint)(bits / M68000Constants.ByteBits);
                    WriteRegister(address: true, index, Add(address, U(increment)));
                    break;
                case 4:
                    uint decrement = bits == M68000Constants.ByteBits && index == C68kConstants.RegisterCount - 1
                        ? sizeof(ushort) : (uint)(bits / M68000Constants.ByteBits);
                    address = Sub(ReadRegister(address: true, index), U(decrement));
                    WriteRegister(address: true, index, address);
                    return new(OperandKind.Memory, index, address, Decremented: true);
                case 5:
                    Dynarec.Value baseAddress = ReadRegister(address: true, index);
                    address = Add(baseAddress, M68000Arithmetic.SignExtend(_b, Immediate(M68000Constants.WordBits), M68000Constants.WordBits));
                    break;
                case 6:
                    address = IndexedAddress(ReadRegister(address: true, index));
                    break;
                case 7:
                    address = index switch
                    {
                        0 => M68000Arithmetic.SignExtend(_b, Immediate(M68000Constants.WordBits), M68000Constants.WordBits),
                        1 => Immediate(M68000Constants.LongBits),
                        2 => PcDisplacement(),
                        3 => IndexedAddress(Sub(Pc, Load(C68kConstants.Word.FetchBias))),
                        _ => throw new InvalidOperationException(C68kConstants.StateError)
                    };
                    break;
                default: throw new InvalidOperationException(C68kConstants.StateError);
            }
            return new(OperandKind.Memory, index, address);
        }

        private Dynarec.Value PcDisplacement()
        {
            Dynarec.Value logical = Sub(Pc, Load(C68kConstants.Word.FetchBias));
            return Add(logical, M68000Arithmetic.SignExtend(_b, Immediate(M68000Constants.WordBits), M68000Constants.WordBits));
        }

        private Dynarec.Value ReadMemory(Dynarec.Value address, int bits, bool decrementOrder = false)
        {
            if (!_useReadWindow)
            {
                return CallValue(bits switch
                {
                    M68000Constants.ByteBits => C68kConstants.Helper.ReadByte,
                    M68000Constants.WordBits => C68kConstants.Helper.ReadWord,
                    M68000Constants.LongBits => decrementOrder ? C68kConstants.Helper.ReadLongDecrement : C68kConstants.Helper.ReadLong,
                    _ => throw new ArgumentOutOfRangeException(nameof(bits))
                }, address);
            }
            int bytes = bits / M68000Constants.ByteBits;
            var offset = Sub(address, Load(C68kConstants.Word.ReadStart));
            var length = Load(C68kConstants.Word.ReadLength);
            var validLength = B(Dynarec.IrOp.LessUnsigned, U((uint)(bytes - 1)), length);
            var inside = Equal(B(Dynarec.IrOp.LessUnsigned, Sub(length, U((uint)bytes)), offset), 0);
            var direct = B(Dynarec.IrOp.And, validLength, inside);
            if (bytes > 1) direct = B(Dynarec.IrOp.And, direct, Equal(And(address, 1), 0));
            BeginIf(direct);
            Dynarec.Value value = U(0);
            for (int octet = 0; octet < bytes; octet++)
            {
                var physical = Xor(B(Dynarec.IrOp.And, Add(offset, U((uint)octet)),
                    Load(C68kConstants.Word.ReadMask)), Load(C68kConstants.Word.ReadByteXor));
                var pointer = Unary(Dynarec.IrOp.ZeroExtend, physical, Dynarec.DataType.I64);
                var part = ReadMemory(pointer, Dynarec.DataType.I32,
                    new Dynarec.MemoryAccess(C68kConstants.ReadDataSpace, 1, 1, false, false,
                        (int)C68kConstants.Helper.ReadWindowByte));
                value = Or(Shl(value, M68000Constants.ByteBits), part);
            }
            Store(C68kConstants.Word.FetchValue, value);
            EndIf();
            BeginIf(Equal(direct, 0));
            Store(C68kConstants.Word.FetchValue, CallValue(bits switch
            {
                M68000Constants.ByteBits => C68kConstants.Helper.ReadByte,
                M68000Constants.WordBits => C68kConstants.Helper.ReadWord,
                M68000Constants.LongBits => decrementOrder ? C68kConstants.Helper.ReadLongDecrement : C68kConstants.Helper.ReadLong,
                _ => throw new ArgumentOutOfRangeException(nameof(bits))
            }, address));
            EndIf();
            return Load(C68kConstants.Word.FetchValue);
        }

        private void WriteMemory(Dynarec.Value address, Dynarec.Value value, int bits, bool decrementOrder = false)
            => Call(bits switch
            {
                M68000Constants.ByteBits => C68kConstants.Helper.WriteByte,
                M68000Constants.WordBits => C68kConstants.Helper.WriteWord,
                M68000Constants.LongBits => decrementOrder ? C68kConstants.Helper.WriteLongDecrement : C68kConstants.Helper.WriteLong,
                _ => throw new ArgumentOutOfRangeException(nameof(bits))
            }, address, value);

        private Dynarec.Value ReadOperand(OperandLocation operand, int bits)
            => operand.Kind switch
            {
                OperandKind.DataRegister => ReadRegister(address: false, operand.Index, bits),
                OperandKind.AddressRegister => ReadRegister(address: true, operand.Index, bits),
                OperandKind.Memory => ReadMemory(operand.Address, bits),
                _ => throw new InvalidOperationException(C68kConstants.StateError)
            };
        private void WriteOperand(OperandLocation operand, Dynarec.Value value, int bits,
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
                default: throw new InvalidOperationException(C68kConstants.StateError);
            }
        }
    }
}
