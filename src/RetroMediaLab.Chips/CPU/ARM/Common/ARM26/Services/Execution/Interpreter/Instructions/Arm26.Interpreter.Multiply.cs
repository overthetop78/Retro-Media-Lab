using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using System.Numerics;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private void Multiply(uint instruction)
    {
        var destination = (int)((instruction >> Arm26Constants.BaseRegisterShift) & Arm26Constants.RegisterMask);
        var multiplicandRegister = (int)(instruction & Arm26Constants.RegisterMask);
        var multiplier = Operand((int)((instruction >> Arm26Constants.ShiftRegisterShift) & Arm26Constants.RegisterMask), includeStatus: false);
        var value = (instruction & Arm26Constants.MultiplyAccumulate) != 0
            ? Operand((int)((instruction >> Arm26Constants.DestinationRegisterShift) & Arm26Constants.RegisterMask)) : 0;
        int iterations;
        if (destination != multiplicandRegister && destination != Arm26Constants.ProgramCounter &&
            multiplicandRegister != Arm26Constants.ProgramCounter)
        {
            // Le compteur de Booth ne dépend que de Rs. Un dernier chiffre
            // négatif exige un cycle de correction, sauf à la limite de 32 bits.
            var bits = Arm26Constants.WordBits - BitOperations.LeadingZeroCount(multiplier);
            iterations = Math.Min(Arm26Constants.MaximumMultiplyCycles,
                Math.Max(1, (bits + Arm26Constants.MultiplyBitsPerCycle) / Arm26Constants.MultiplyBitsPerCycle));
            value = unchecked(value + Operand(multiplicandRegister, pcOffset: Arm26Constants.StoredPcOffset) * multiplier);
        }
        else
        {
            var carry = false;
            iterations = 0;
            do
            {
                // Rd is the Booth accumulator. Reading Rm again is significant
                // when software uses the documented invalid Rd == Rm combination.
                var multiplicand = multiplicandRegister == destination && destination != Arm26Constants.ProgramCounter
                    ? value : Operand(multiplicandRegister, pcOffset: Arm26Constants.StoredPcOffset);
                var shifted = multiplicand << (iterations * Arm26Constants.MultiplyBitsPerCycle);
                switch ((ArmMultiplyDigit)(multiplier & Arm26Constants.MultiplyDigitMask))
                {
                    case ArmMultiplyDigit.Zero:
                        if (carry) value = unchecked(value + shifted);
                        carry = false;
                        break;
                    case ArmMultiplyDigit.One:
                        value = unchecked(value + (carry ? shifted << Arm26Constants.MultiplyDoubleShift : shifted));
                        carry = false;
                        break;
                    case ArmMultiplyDigit.Two:
                        value = unchecked(value - (carry ? shifted : shifted << Arm26Constants.MultiplyDoubleShift));
                        carry = true;
                        break;
                    case ArmMultiplyDigit.Three:
                        if (!carry) value = unchecked(value - shifted);
                        carry = true;
                        break;
                }
                iterations++;
                multiplier >>= Arm26Constants.MultiplyBitsPerCycle;
            } while ((multiplier != 0 || carry) && iterations < Arm26Constants.MaximumMultiplyCycles);
        }
        if (model == Arm26Model.Arm3)
        {
            for (var cycle = 0; cycle < iterations; cycle++) InternalCycle();
        }
        else
        {
            Cycles += iterations;
            bus.MultiplyCycles((InstructionAddress + Arm26Constants.StoredPcOffset) & Arm26Constants.AddressMask, iterations);
            _nextFetchSequential = false;
        }
        if (destination != Arm26Constants.ProgramCounter) _registers[destination] = value;
        if ((instruction & Arm26Constants.SetFlags) != 0) SetNz(value);
    }
}
