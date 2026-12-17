using System.Numerics;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private void Multiply(uint instruction)
    {
        var destination = (int)((instruction >> C.BaseRegisterShift) & C.RegisterMask);
        var multiplicandRegister = (int)(instruction & C.RegisterMask);
        var multiplier = Operand((int)((instruction >> C.ShiftRegisterShift) & C.RegisterMask), includeStatus: false);
        var value = (instruction & C.MultiplyAccumulate) != 0
            ? Operand((int)((instruction >> C.DestinationRegisterShift) & C.RegisterMask)) : 0;
        int iterations;
        if (destination != multiplicandRegister && destination != C.ProgramCounter &&
            multiplicandRegister != C.ProgramCounter)
        {
            // Le compteur de Booth ne dépend que de Rs. Un dernier chiffre
            // négatif exige un cycle de correction, sauf à la limite de 32 bits.
            var bits = C.WordBits - BitOperations.LeadingZeroCount(multiplier);
            iterations = Math.Min(C.MaximumMultiplyCycles,
                Math.Max(1, (bits + C.MultiplyBitsPerCycle) / C.MultiplyBitsPerCycle));
            value = unchecked(value + Operand(multiplicandRegister, pcOffset: C.StoredPcOffset) * multiplier);
        }
        else
        {
            var carry = false;
            iterations = 0;
            do
            {
                // Rd is the Booth accumulator. Reading Rm again is significant
                // when software uses the documented invalid Rd == Rm combination.
                var multiplicand = multiplicandRegister == destination && destination != C.ProgramCounter
                    ? value : Operand(multiplicandRegister, pcOffset: C.StoredPcOffset);
                var shifted = multiplicand << (iterations * C.MultiplyBitsPerCycle);
                switch ((ArmMultiplyDigit)(multiplier & C.MultiplyDigitMask))
                {
                    case ArmMultiplyDigit.Zero:
                        if (carry) value = unchecked(value + shifted);
                        carry = false;
                        break;
                    case ArmMultiplyDigit.One:
                        value = unchecked(value + (carry ? shifted << C.MultiplyDoubleShift : shifted));
                        carry = false;
                        break;
                    case ArmMultiplyDigit.Two:
                        value = unchecked(value - (carry ? shifted : shifted << C.MultiplyDoubleShift));
                        carry = true;
                        break;
                    case ArmMultiplyDigit.Three:
                        if (!carry) value = unchecked(value - shifted);
                        carry = true;
                        break;
                }
                iterations++;
                multiplier >>= C.MultiplyBitsPerCycle;
            } while ((multiplier != 0 || carry) && iterations < C.MaximumMultiplyCycles);
        }
        if (model == Arm26Model.Arm3)
        {
            for (var cycle = 0; cycle < iterations; cycle++) InternalCycle();
        }
        else
        {
            Cycles += iterations;
            bus.MultiplyCycles((InstructionAddress + C.StoredPcOffset) & C.AddressMask, iterations);
            _nextFetchSequential = false;
        }
        if (destination != C.ProgramCounter) _registers[destination] = value;
        if ((instruction & C.SetFlags) != 0) SetNz(value);
    }
}
