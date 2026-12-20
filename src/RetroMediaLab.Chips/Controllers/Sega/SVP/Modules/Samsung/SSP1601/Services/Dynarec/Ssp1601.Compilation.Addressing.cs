using JitApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using SspConstants = RetroMediaLab.Chips.Controllers.Sega.SVP.Modules.Samsung.SSP1601.Ssp1601DynarecConstants;

namespace RetroMediaLab.Chips.Controllers.Sega.SVP.Modules.Samsung.SSP1601;

internal sealed partial class Ssp1601InstructionEmitter
{
    private static readonly JitApi.Access RamWord = new(SspConstants.InternalRamSpace, sizeof(ushort), sizeof(ushort), JitApi.ByteOrder.Little, false);
    private JitApi.Value RamRead(JitApi.Value index)
        => _b.Read(Shl(index, 1), JitApi.IrType.I32, RamWord);
    private void RamWrite(JitApi.Value index, JitApi.Value value)
        => _b.Write(Shl(index, 1), Word(value), RamWord);

    private JitApi.Value PointerRead(int instruction)
        => PointerRead(instruction & 3, instruction >> 6 & 4, instruction << 1 & 0x18);

    private JitApi.Value PointerRead(int register, int bank, int modifier)
    {
        uint ramBase = (uint)(bank * 64);
        if (register == 3) return RamRead(U(ramBase + (uint)(modifier >> 3)));
        int pointer = bank + register;
        JitApi.Value address = Pointer(pointer);
        JitApi.Value value = RamRead(B(JitApi.IrOp.Add, U(ramBase), address));
        if (modifier != 0)
        {
            JitApi.Value delta = U(modifier == 16 ? uint.MaxValue : 1u);
            JitApi.Value next = B(JitApi.IrOp.Add, address, delta);
            if (modifier != 8)
            {
                JitApi.Value loop = And(Status, 7);
                JitApi.Value mask = B(JitApi.IrOp.Subtract, B(JitApi.IrOp.ShiftLeft, U(1), loop), U(1));
                JitApi.Value wrapped = B(JitApi.IrOp.Or,
                    B(JitApi.IrOp.And, address, _b.Unary(JitApi.IrOp.Not, mask, JitApi.IrType.I32)),
                    B(JitApi.IrOp.And, next, mask));
                next = _b.Choose(Eq(loop, U(0)), next, wrapped);
            }
            Pointer(pointer, next);
        }
        return value;
    }

    private void PointerWrite(int instruction, JitApi.Value value)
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
        JitApi.Value address = Pointer(pointer);
        if (modifier != 0)
            Pointer(pointer, B(JitApi.IrOp.Add, address, U(modifier == 16 ? uint.MaxValue : 1u)));
        RamWrite(B(JitApi.IrOp.Add, U(ramBase), address), value);
    }

    private JitApi.Value PointerReadIndirect(int instruction)
    {
        int register = instruction & 3;
        int bank = instruction >> 6 & 4;
        int modifier = instruction << 1 & 0x18;
        uint ramBase = (uint)(bank * 64);
        JitApi.Value index;
        if (register == 3)
            index = U(ramBase + (uint)(modifier >> 3));
        else
        {
            if (modifier != 0) return U(0);
            index = B(JitApi.IrOp.Add, U(ramBase), Pointer(bank + register));
        }
        JitApi.Value address = RamRead(index);
        RamWrite(index, B(JitApi.IrOp.Add, address, U(1)));
        return CallValue(SspConstants.Helper.ProgramRead, Word(address));
    }

    private void LoadProductOperands(int instruction)
    {
        High(1, PointerRead(instruction & 3, 0, instruction << 1 & 0x18));
        High(2, PointerRead(instruction >> 4 & 3, 4, instruction >> 3 & 0x18));
    }
}
