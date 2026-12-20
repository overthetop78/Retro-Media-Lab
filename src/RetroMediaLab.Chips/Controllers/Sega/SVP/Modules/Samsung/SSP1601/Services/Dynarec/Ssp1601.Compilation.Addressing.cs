using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using SspConstants = RetroMediaLab.Chips.Controllers.Sega.SVP.Modules.Samsung.SSP1601.Ssp1601DynarecConstants;

namespace RetroMediaLab.Chips.Controllers.Sega.SVP.Modules.Samsung.SSP1601;

internal sealed partial class Ssp1601InstructionEmitter
{
    private Dynarec.Value RamRead(Dynarec.Value index)
    {
        Dynarec.Value address = Unary(Dynarec.IrOp.ZeroExtend, Shl(index, 1), Dynarec.DataType.I64);
        int before = Snapshot(false);
        return _b.Emit(Dynarec.IrOp.LoadMemory, Dynarec.DataType.I32, address,
            immediate: (ulong)before, high: (ulong)Snapshot(true), auxiliary: _ramWord);
    }
    private void RamWrite(Dynarec.Value index, Dynarec.Value value)
    {
        Dynarec.Value address = Unary(Dynarec.IrOp.ZeroExtend, Shl(index, 1), Dynarec.DataType.I64);
        _b.Effect(Dynarec.IrOp.StoreMemory, address, Word(value), Dynarec.Value.None,
            immediate: (ulong)Snapshot(false), high: (ulong)Snapshot(true), auxiliary: _ramWord);
    }

    private Dynarec.Value PointerRead(int instruction)
        => PointerRead(instruction & 3, instruction >> 6 & 4, instruction << 1 & 0x18);

    private Dynarec.Value PointerRead(int register, int bank, int modifier)
    {
        uint ramBase = (uint)(bank * 64);
        if (register == 3) return RamRead(U(ramBase + (uint)(modifier >> 3)));
        int pointer = bank + register;
        Dynarec.Value address = Pointer(pointer);
        Dynarec.Value value = RamRead(B(Dynarec.IrOp.Add, U(ramBase), address));
        if (modifier != 0)
        {
            Dynarec.Value delta = U(modifier == 16 ? uint.MaxValue : 1u);
            Dynarec.Value next = B(Dynarec.IrOp.Add, address, delta);
            if (modifier != 8)
            {
                Dynarec.Value loop = And(Status, 7);
                Dynarec.Value mask = B(Dynarec.IrOp.Subtract, B(Dynarec.IrOp.ShiftLeft, U(1), loop), U(1));
                Dynarec.Value wrapped = B(Dynarec.IrOp.Or,
                    B(Dynarec.IrOp.And, address, Unary(Dynarec.IrOp.Not, mask, Dynarec.DataType.I32)),
                    B(Dynarec.IrOp.And, next, mask));
                next = Select(Eq(loop, U(0)), next, wrapped);
            }
            Pointer(pointer, next);
        }
        return value;
    }

    private void PointerWrite(int instruction, Dynarec.Value value)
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
        Dynarec.Value address = Pointer(pointer);
        if (modifier != 0)
            Pointer(pointer, B(Dynarec.IrOp.Add, address, U(modifier == 16 ? uint.MaxValue : 1u)));
        RamWrite(B(Dynarec.IrOp.Add, U(ramBase), address), value);
    }

    private Dynarec.Value PointerReadIndirect(int instruction)
    {
        int register = instruction & 3;
        int bank = instruction >> 6 & 4;
        int modifier = instruction << 1 & 0x18;
        uint ramBase = (uint)(bank * 64);
        Dynarec.Value index;
        if (register == 3)
            index = U(ramBase + (uint)(modifier >> 3));
        else
        {
            if (modifier != 0) return U(0);
            index = B(Dynarec.IrOp.Add, U(ramBase), Pointer(bank + register));
        }
        Dynarec.Value address = RamRead(index);
        RamWrite(index, B(Dynarec.IrOp.Add, address, U(1)));
        return CallValue(SspConstants.Helper.ProgramRead, Word(address));
    }

    private void LoadProductOperands(int instruction)
    {
        High(1, PointerRead(instruction & 3, 0, instruction << 1 & 0x18));
        High(2, PointerRead(instruction >> 4 & 3, 4, instruction >> 3 & 0x18));
    }
}
