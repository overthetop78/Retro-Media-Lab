using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Samsung.SSP1601.Ssp1601DynarecConstants;

namespace RetroMediaLab.Chips.CPU.Samsung.SSP1601;

internal sealed partial class Ssp1601InstructionEmitter
{
    private static readonly J.Access RamWord = new(N.InternalRamSpace, sizeof(ushort), sizeof(ushort), J.ByteOrder.Little, false);
    private J.Value RamRead(J.Value index)
        => _b.Read(Shl(index, 1), J.IrType.I32, RamWord);
    private void RamWrite(J.Value index, J.Value value)
        => _b.Write(Shl(index, 1), Word(value), RamWord);

    private J.Value PointerRead(int instruction)
        => PointerRead(instruction & 3, instruction >> 6 & 4, instruction << 1 & 0x18);

    private J.Value PointerRead(int register, int bank, int modifier)
    {
        uint ramBase = (uint)(bank * 64);
        if (register == 3) return RamRead(U(ramBase + (uint)(modifier >> 3)));
        int pointer = bank + register;
        J.Value address = Pointer(pointer);
        J.Value value = RamRead(B(J.IrOp.Add, U(ramBase), address));
        if (modifier != 0)
        {
            J.Value delta = U(modifier == 16 ? uint.MaxValue : 1u);
            J.Value next = B(J.IrOp.Add, address, delta);
            if (modifier != 8)
            {
                J.Value loop = And(Status, 7);
                J.Value mask = B(J.IrOp.Subtract, B(J.IrOp.ShiftLeft, U(1), loop), U(1));
                J.Value wrapped = B(J.IrOp.Or,
                    B(J.IrOp.And, address, _b.Unary(J.IrOp.Not, mask, J.IrType.I32)),
                    B(J.IrOp.And, next, mask));
                next = _b.Choose(Eq(loop, U(0)), next, wrapped);
            }
            Pointer(pointer, next);
        }
        return value;
    }

    private void PointerWrite(int instruction, J.Value value)
    {
        int register = instruction & 3;
        int bank = instruction >> 6 & 4;
        int modifier = instruction << 1 & 0x18;
        uint ramBase = (uint)(bank * 64);
        if (register == 3)
        {
            RamWrite(U(ramBase + (uint)(modifier >> 3)), value);
            return;
        }
        int pointer = bank + register;
        J.Value address = Pointer(pointer);
        if (modifier != 0)
            Pointer(pointer, B(J.IrOp.Add, address, U(modifier == 16 ? uint.MaxValue : 1u)));
        RamWrite(B(J.IrOp.Add, U(ramBase), address), value);
    }

    private J.Value PointerReadIndirect(int instruction)
    {
        int register = instruction & 3;
        int bank = instruction >> 6 & 4;
        int modifier = instruction << 1 & 0x18;
        uint ramBase = (uint)(bank * 64);
        J.Value index;
        if (register == 3)
            index = U(ramBase + (uint)(modifier >> 3));
        else
        {
            if (modifier != 0) return U(0);
            index = B(J.IrOp.Add, U(ramBase), Pointer(bank + register));
        }
        J.Value address = RamRead(index);
        RamWrite(index, B(J.IrOp.Add, address, U(1)));
        return CallValue(N.Helper.ProgramRead, Word(address));
    }

    private void LoadProductOperands(int instruction)
    {
        High(1, PointerRead(instruction & 3, 0, instruction << 1 & 0x18));
        High(2, PointerRead(instruction >> 4 & 3, 4, instruction >> 3 & 0x18));
    }
}
