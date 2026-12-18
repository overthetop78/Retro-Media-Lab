using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using N = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend
    {
        private static J.Value NonZeroValue(J.Builder builder, J.Value value)
            => builder.Binary(J.IrOp.Xor, EqualZero(builder, value),
                builder.Constant(1u), J.IrType.I32);

        private static void EmitMultiply(J.Builder builder, uint instruction)
        {
            uint destination = (instruction >> C.BaseRegisterShift) & C.RegisterMask;
            uint sourceRegister = instruction & C.RegisterMask;
            J.Value multiplier = Operand(builder,
                (instruction >> C.ShiftRegisterShift) & C.RegisterMask, includeStatus: false);
            J.Value value = (instruction & C.MultiplyAccumulate) != 0
                ? Operand(builder, (instruction >> C.DestinationRegisterShift) & C.RegisterMask)
                : builder.Constant(0u);
            if (destination != sourceRegister && destination != C.ProgramCounter
                && sourceRegister != C.ProgramCounter)
            {
                J.Value product = builder.Binary(J.IrOp.Multiply,
                    Operand(builder, sourceRegister, pcOffset: C.StoredPcOffset), multiplier, J.IrType.I32);
                value = builder.Binary(J.IrOp.Add, value, product, J.IrType.I32);
                builder.Call(N.NormalMultiplyCyclesHelper, null,
                    [multiplier], cyclesBeforeCall: 1);
            }
            else
            {
                J.Value carry = builder.Constant(0u);
                J.Value active = builder.Constant(1u);
                J.Value iterations = builder.Constant(0u);
                J.Value fixedSource = Operand(builder, sourceRegister, pcOffset: C.StoredPcOffset);
                for (int digitIndex = 0; digitIndex < C.MaximumMultiplyCycles; digitIndex++)
                {
                    J.Value source = sourceRegister == destination && destination != C.ProgramCounter
                        ? value : fixedSource;
                    J.Value shifted = builder.Binary(J.IrOp.ShiftLeft, source,
                        builder.Constant((uint)(digitIndex * C.MultiplyBitsPerCycle)), J.IrType.I32);
                    J.Value twice = builder.Binary(J.IrOp.ShiftLeft, shifted,
                        builder.Constant((uint)C.MultiplyDoubleShift), J.IrType.I32);
                    J.Value digit = builder.Binary(J.IrOp.And, multiplier,
                        builder.Constant(C.MultiplyDigitMask), J.IrType.I32);
                    J.Value zeroDigit = EqualZero(builder, digit);
                    J.Value oneDigit = builder.Binary(J.IrOp.Equal, digit,
                        builder.Constant(1u), J.IrType.I32);
                    J.Value twoDigit = builder.Binary(J.IrOp.Equal, digit,
                        builder.Constant(2u), J.IrType.I32);
                    J.Value addZero = builder.Choose(carry, shifted, builder.Constant(0u));
                    J.Value addOne = builder.Choose(carry, twice, shifted);
                    J.Value subtractTwo = builder.Choose(carry, shifted, twice);
                    J.Value subtractThree = builder.Choose(carry, builder.Constant(0u), shifted);
                    J.Value candidate = builder.Choose(zeroDigit,
                        builder.Binary(J.IrOp.Add, value, addZero, J.IrType.I32),
                        builder.Choose(oneDigit,
                            builder.Binary(J.IrOp.Add, value, addOne, J.IrType.I32),
                            builder.Binary(J.IrOp.Subtract, value,
                                builder.Choose(twoDigit, subtractTwo, subtractThree), J.IrType.I32)));
                    value = builder.Choose(active, candidate, value);
                    J.Value nextCarry = builder.Binary(J.IrOp.Xor,
                        builder.Binary(J.IrOp.Or, zeroDigit, oneDigit, J.IrType.I32),
                        builder.Constant(1u), J.IrType.I32);
                    carry = builder.Choose(active, nextCarry, carry);
                    iterations = builder.Binary(J.IrOp.Add, iterations, active, J.IrType.I32);
                    multiplier = builder.Choose(active,
                        builder.Binary(J.IrOp.ShiftRight, multiplier,
                            builder.Constant((uint)C.MultiplyBitsPerCycle), J.IrType.I32), multiplier);
                    active = builder.Binary(J.IrOp.And, active,
                        builder.Binary(J.IrOp.Or, NonZeroValue(builder, multiplier), carry, J.IrType.I32), J.IrType.I32);
                }
                builder.Call(N.MultiplyCyclesHelper, null, [iterations], cyclesBeforeCall: 1);
            }
            if (destination != C.ProgramCounter)
                builder.StoreState(checked((int)destination * C.WordBytes), value);
            if ((instruction & C.SetFlags) != 0)
            {
                J.Value status = builder.LoadState(N.StatusOffset, J.IrType.I32);
                J.Value kept = builder.Binary(J.IrOp.And, status,
                    builder.Constant(~(C.Negative | C.Zero)), J.IrType.I32);
                J.Value negative = builder.Binary(J.IrOp.And, value,
                    builder.Constant(C.Negative), J.IrType.I32);
                J.Value zero = builder.Choose(EqualZero(builder, value),
                    builder.Constant(C.Zero), builder.Constant(0u));
                builder.StoreState(N.StatusOffset, builder.Binary(J.IrOp.Or,
                    builder.Binary(J.IrOp.Or, kept, negative, J.IrType.I32), zero, J.IrType.I32));
            }
        }
    }
}
