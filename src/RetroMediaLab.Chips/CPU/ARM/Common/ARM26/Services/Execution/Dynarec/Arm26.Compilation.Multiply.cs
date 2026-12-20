using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using Arm26CompilationConstants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend
    {
        private Dynarec.Value NonZeroValue(Dynarec.RegionBuilder builder, Dynarec.Value value)
            => Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Xor, EqualZero(builder, value),
                Arm26Compilation.Constant(builder, 1u), Dynarec.DataType.I32);

        private void EmitMultiply(Dynarec.RegionBuilder builder, uint instruction)
        {
            uint destination = (instruction >> Arm26Constants.BaseRegisterShift) & Arm26Constants.RegisterMask;
            uint sourceRegister = instruction & Arm26Constants.RegisterMask;
            Dynarec.Value multiplier = Operand(builder,
                (instruction >> Arm26Constants.ShiftRegisterShift) & Arm26Constants.RegisterMask, includeStatus: false);
            Dynarec.Value value = (instruction & Arm26Constants.MultiplyAccumulate) != 0
                ? Operand(builder, (instruction >> Arm26Constants.DestinationRegisterShift) & Arm26Constants.RegisterMask)
                : Arm26Compilation.Constant(builder, 0u);
            if (destination != sourceRegister && destination != Arm26Constants.ProgramCounter
                && sourceRegister != Arm26Constants.ProgramCounter)
            {
                Dynarec.Value product = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Multiply,
                    Operand(builder, sourceRegister, pcOffset: Arm26Constants.StoredPcOffset), multiplier, Dynarec.DataType.I32);
                value = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Add, value, product, Dynarec.DataType.I32);
                CallService(builder, Arm26CompilationConstants.NormalMultiplyCyclesHelper, null,
                    [multiplier]);
            }
            else
            {
                Dynarec.Value carry = Arm26Compilation.Constant(builder, 0u);
                Dynarec.Value active = Arm26Compilation.Constant(builder, 1u);
                Dynarec.Value iterations = Arm26Compilation.Constant(builder, 0u);
                Dynarec.Value fixedSource = Operand(builder, sourceRegister, pcOffset: Arm26Constants.StoredPcOffset);
                for (int digitIndex = 0; digitIndex < Arm26Constants.MaximumMultiplyCycles; digitIndex++)
                {
                    Dynarec.Value source = sourceRegister == destination && destination != Arm26Constants.ProgramCounter
                        ? value : fixedSource;
                    Dynarec.Value shifted = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.ShiftLeft, source,
                        Arm26Compilation.Constant(builder, (uint)(digitIndex * Arm26Constants.MultiplyBitsPerCycle)), Dynarec.DataType.I32);
                    Dynarec.Value twice = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.ShiftLeft, shifted,
                        Arm26Compilation.Constant(builder, (uint)Arm26Constants.MultiplyDoubleShift), Dynarec.DataType.I32);
                    Dynarec.Value digit = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.And, multiplier,
                        Arm26Compilation.Constant(builder, Arm26Constants.MultiplyDigitMask), Dynarec.DataType.I32);
                    Dynarec.Value zeroDigit = EqualZero(builder, digit);
                    Dynarec.Value oneDigit = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Equal, digit,
                        Arm26Compilation.Constant(builder, 1u), Dynarec.DataType.I32);
                    Dynarec.Value twoDigit = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Equal, digit,
                        Arm26Compilation.Constant(builder, 2u), Dynarec.DataType.I32);
                    Dynarec.Value addZero = Arm26Compilation.Select(builder, carry, shifted, Arm26Compilation.Constant(builder, 0u));
                    Dynarec.Value addOne = Arm26Compilation.Select(builder, carry, twice, shifted);
                    Dynarec.Value subtractTwo = Arm26Compilation.Select(builder, carry, shifted, twice);
                    Dynarec.Value subtractThree = Arm26Compilation.Select(builder, carry, Arm26Compilation.Constant(builder, 0u), shifted);
                    Dynarec.Value candidate = Arm26Compilation.Select(builder, zeroDigit,
                        Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Add, value, addZero, Dynarec.DataType.I32),
                        Arm26Compilation.Select(builder, oneDigit,
                            Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Add, value, addOne, Dynarec.DataType.I32),
                            Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Subtract, value,
                                Arm26Compilation.Select(builder, twoDigit, subtractTwo, subtractThree), Dynarec.DataType.I32)));
                    value = Arm26Compilation.Select(builder, active, candidate, value);
                    Dynarec.Value nextCarry = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Xor,
                        Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Or, zeroDigit, oneDigit, Dynarec.DataType.I32),
                        Arm26Compilation.Constant(builder, 1u), Dynarec.DataType.I32);
                    carry = Arm26Compilation.Select(builder, active, nextCarry, carry);
                    iterations = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Add, iterations, active, Dynarec.DataType.I32);
                    multiplier = Arm26Compilation.Select(builder, active,
                        Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.ShiftRight, multiplier,
                            Arm26Compilation.Constant(builder, (uint)Arm26Constants.MultiplyBitsPerCycle), Dynarec.DataType.I32), multiplier);
                    active = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.And, active,
                        Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Or, NonZeroValue(builder, multiplier), carry, Dynarec.DataType.I32), Dynarec.DataType.I32);
                }
                CallService(builder, Arm26CompilationConstants.MultiplyCyclesHelper, null, [iterations]);
            }
            if (destination != Arm26Constants.ProgramCounter)
                StoreState(builder, checked((int)destination * Arm26Constants.WordBytes), value);
            if ((instruction & Arm26Constants.SetFlags) != 0)
            {
                Dynarec.Value status = LoadState(builder, Arm26CompilationConstants.StatusOffset, Dynarec.DataType.I32);
                Dynarec.Value kept = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.And, status,
                    Arm26Compilation.Constant(builder, ~(Arm26Constants.Negative | Arm26Constants.Zero)), Dynarec.DataType.I32);
                Dynarec.Value negative = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.And, value,
                    Arm26Compilation.Constant(builder, Arm26Constants.Negative), Dynarec.DataType.I32);
                Dynarec.Value zero = Arm26Compilation.Select(builder, EqualZero(builder, value),
                    Arm26Compilation.Constant(builder, Arm26Constants.Zero), Arm26Compilation.Constant(builder, 0u));
                StoreState(builder, Arm26CompilationConstants.StatusOffset, Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Or,
                    Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Or, kept, negative, Dynarec.DataType.I32), zero, Dynarec.DataType.I32));
            }
        }
    }
}
