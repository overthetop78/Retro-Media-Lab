using System.Numerics;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Enums;
using Z80Flags = RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Constants.Z80Flags;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Services;

public sealed partial class CpuZ80
{
    private void WriteFlags(byte flags)
    {
        _registers.F = flags;
        _instructionFlagsModified = true;
    }

    private static byte Parity(byte value) => (BitOperations.PopCount((uint)value) & 1) == 0 ? Z80Flags.ParityOverflow : (byte)0;

    private void TestBit(byte value, byte xy)
    {
        int mask = 1 << ((_opcode >> 3) & 7);
        int tested = value & mask;
        WriteFlags((byte)((_registers.F & Z80Flags.Carry) | Z80Flags.HalfCarry | (xy & Z80Flags.ResultBits)
            | (tested == 0 ? Z80Flags.Zero | Z80Flags.ParityOverflow : tested & Z80Flags.Sign)));
    }

    private void DecimalAdjust()
    {
        byte before = _registers.A;
        bool subtract = (_registers.F & Z80Flags.Subtract) != 0;
        bool carry = (_registers.F & Z80Flags.Carry) != 0;
        int correction = ((_registers.F & Z80Flags.HalfCarry) != 0 || (before & 0x0f) > 9) ? 6 : 0;
        if (carry || before > 0x99) { correction |= 0x60; carry = true; }
        _registers.A = unchecked((byte)(subtract ? before - correction : before + correction));
        byte result = _registers.A;
        WriteFlags((byte)((result & (Z80Flags.Sign | Z80Flags.ResultBits)) | (result == 0 ? Z80Flags.Zero : 0)
            | Parity(result) | ((before ^ result) & Z80Flags.HalfCarry)
            | (subtract ? Z80Flags.Subtract : 0) | (carry ? Z80Flags.Carry : 0)));
        RetireInstruction();
    }

    private void SetComplementCarry(bool complement)
    {
        byte old = _registers.F;
        int xy = _registers.A;
        if (_profile.CarryFlagSource == Z80CarryFlagSource.AccumulatorWithQHistory) xy |= old & ~_registers.Q;
        int carry = complement ? (old ^ Z80Flags.Carry) & Z80Flags.Carry : Z80Flags.Carry;
        WriteFlags((byte)((old & (Z80Flags.Sign | Z80Flags.Zero | Z80Flags.ParityOverflow)) | (xy & Z80Flags.ResultBits)
            | (complement && (old & Z80Flags.Carry) != 0 ? Z80Flags.HalfCarry : 0) | carry));
        RetireInstruction();
    }
}
