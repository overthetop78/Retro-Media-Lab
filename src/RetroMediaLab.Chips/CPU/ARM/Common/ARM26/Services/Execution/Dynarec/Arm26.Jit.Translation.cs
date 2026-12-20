using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using System.Numerics;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using Arm26JitConstants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26JitConstants;
using JitApi = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend
    {
        private static bool CanTranslateData(uint instruction)
        {
            uint instructionClass = (instruction >> Arm26Constants.InstructionClassShift) & Arm26Constants.InstructionClassMask;
            if (instructionClass != Arm26Constants.InstructionClassData
                && instructionClass != Arm26Constants.InstructionClassImmediateData)
                return false;
            if (instructionClass == Arm26Constants.InstructionClassData
                && ((instruction & Arm26Constants.SwapMask) == Arm26Constants.SwapPattern
                    || (instruction & Arm26Constants.MultiplyMask) == Arm26Constants.MultiplyPattern
                    || (instruction & Arm26Constants.InvalidRegisterShiftMask) == Arm26Constants.InvalidRegisterShiftMask))
                return false;
            return true;
        }

        private static bool CanTranslateInstruction(uint instruction)
            => true; // Toutes les classes incluent leur chemin d'exception architecturale.

        private static bool EndsObservedBlock(uint instruction)
            => !CanTranslateData(instruction)
                || ((instruction >> Arm26Constants.DestinationRegisterShift) & Arm26Constants.RegisterMask) == Arm26Constants.ProgramCounter;

        private static JitApi.Destination LoadDestination(JitApi.Builder builder)
            => new(builder.Unary(JitApi.IrOp.ZeroExtend,
                    builder.LoadState(Arm26JitConstants.AddressOffset, JitApi.IrType.I32), JitApi.IrType.I64),
                builder.LoadState(Arm26JitConstants.ModeOffset, JitApi.IrType.I64),
                builder.LoadState(Arm26JitConstants.VariantOffset, JitApi.IrType.I64));

        private static JitApi.Value Operand(JitApi.Builder builder, uint register,
            bool includeStatus = true, uint pcOffset = Arm26Constants.OperandPcOffset)
        {
            if (register != Arm26Constants.ProgramCounter)
                return builder.LoadState(checked((int)register * Arm26Constants.WordBytes), JitApi.IrType.I32);
            JitApi.Value address = builder.Binary(JitApi.IrOp.Add,
                builder.LoadState(Arm26JitConstants.InstructionAddressOffset, JitApi.IrType.I32),
                builder.Constant(pcOffset), JitApi.IrType.I32);
            address = builder.Binary(JitApi.IrOp.And, address,
                builder.Constant(Arm26Constants.AddressMask), JitApi.IrType.I32);
            return includeStatus
                ? builder.Binary(JitApi.IrOp.Or, address,
                    builder.LoadState(Arm26JitConstants.StatusOffset, JitApi.IrType.I32), JitApi.IrType.I32)
                : address;
        }

        private static JitApi.Value Carry(JitApi.Builder builder, JitApi.Value status)
            => builder.Binary(JitApi.IrOp.And,
                builder.Binary(JitApi.IrOp.ShiftRight, status,
                    builder.Constant((uint)BitOperations.TrailingZeroCount(Arm26Constants.Carry)), JitApi.IrType.I32),
                builder.Constant(1u), JitApi.IrType.I32);

        private static void EmitInstruction(JitApi.Builder builder,
            uint address, uint instruction, Arm26Model model, ref uint prefix)
        {
            builder.Checkpoint(address, prefix);
            JitApi.Value begin = builder.Call(Arm26JitConstants.BeginHelper, JitApi.IrType.I32,
                [builder.Constant(address), builder.Constant(instruction)]);
            JitApi.Destination afterBegin = LoadDestination(builder);
            builder.Guard(builder.Binary(JitApi.IrOp.Equal, begin,
                builder.Constant(Arm26JitConstants.BeginBudget), JitApi.IrType.I32), afterBegin, JitApi.Exit.Budget, prefix);
            builder.Guard(builder.Binary(JitApi.IrOp.Equal, begin,
                builder.Constant(Arm26JitConstants.BeginInterpret), JitApi.IrType.I32), afterBegin, JitApi.Exit.Interpret, prefix);
            builder.Guard(builder.Binary(JitApi.IrOp.Equal, begin,
                builder.Constant(Arm26JitConstants.BeginInterrupt), JitApi.IrType.I32), afterBegin, JitApi.Exit.Interrupt, prefix);

            uint fetched = checked(prefix + 1);
            JitApi.Value status = builder.LoadState(Arm26JitConstants.StatusOffset, JitApi.IrType.I32);
            ushort mask = Arm26Constants.GetConditionMask((int)(instruction >> Arm26Constants.ConditionShift));
            if (mask != ushort.MaxValue)
            {
                JitApi.Value condition = builder.Binary(JitApi.IrOp.ShiftRight, status,
                    builder.Constant((uint)Arm26Constants.ConditionShift), JitApi.IrType.I32);
                JitApi.Value selected = builder.Binary(JitApi.IrOp.ShiftLeft,
                    builder.Constant(1u), condition, JitApi.IrType.I32);
                JitApi.Value passed = builder.Binary(JitApi.IrOp.And, selected,
                    builder.Constant((uint)mask), JitApi.IrType.I32);
                builder.Guard(builder.Binary(JitApi.IrOp.Equal, passed,
                    builder.Constant(0u), JitApi.IrType.I32), afterBegin, JitApi.Exit.Dispatch, fetched);
            }

            prefix = fetched;
            uint instructionClass = (instruction >> Arm26Constants.InstructionClassShift) & Arm26Constants.InstructionClassMask;
            if (instructionClass == Arm26Constants.InstructionClassBranch)
            {
                int displacement = (int)(instruction << Arm26Constants.BranchSignShift) >> Arm26Constants.BranchScaleShift;
                if ((instruction & Arm26Constants.BranchLink) != 0)
                {
                    JitApi.Value link = Operand(builder, Arm26Constants.ProgramCounter,
                        pcOffset: Arm26Constants.BranchReturnOffset);
                    builder.StoreState(Arm26Constants.LinkRegister * Arm26Constants.WordBytes, link);
                }
                JitApi.Value target = builder.Binary(JitApi.IrOp.Add,
                    builder.LoadState(Arm26JitConstants.InstructionAddressOffset, JitApi.IrType.I32),
                    builder.Constant(unchecked((uint)(Arm26Constants.OperandPcOffset + displacement))), JitApi.IrType.I32);
                builder.Call(Arm26JitConstants.ProgramCounterHelper, null,
                    [target, builder.Constant(0u)], cyclesBeforeCall: 1);
                return;
            }
            if ((instruction & Arm26Constants.SoftwareInterruptMask) == Arm26Constants.SoftwareInterruptPattern)
            {
                builder.Call(Arm26JitConstants.SoftwareInterruptHelper, null, [], cyclesBeforeCall: 1);
                return;
            }
            switch (instructionClass)
            {
                case Arm26Constants.InstructionClassData:
                    if ((instruction & Arm26Constants.SwapMask) == Arm26Constants.SwapPattern)
                        EmitSwap(builder, instruction, model, prefix);
                    else if ((instruction & Arm26Constants.MultiplyMask) == Arm26Constants.MultiplyPattern)
                        EmitMultiply(builder, instruction);
                    else if ((instruction & Arm26Constants.InvalidRegisterShiftMask) == Arm26Constants.InvalidRegisterShiftMask)
                        GuardFault(builder, builder.Constant(1u), Arm26JitConstants.UndefinedFault, prefix);
                    else
                        EmitDataBody(builder, instruction, status, ref prefix);
                    break;
                case Arm26Constants.InstructionClassImmediateData:
                    EmitDataBody(builder, instruction, status, ref prefix);
                    break;
                case Arm26Constants.InstructionClassImmediateTransfer:
                case Arm26Constants.InstructionClassRegisterTransfer:
                    if ((instruction & Arm26Constants.UndefinedTransferMask) == Arm26Constants.UndefinedTransferMask)
                        GuardFault(builder, builder.Constant(1u), Arm26JitConstants.UndefinedFault, prefix);
                    else
                        EmitSingleTransfer(builder, instruction, ref prefix);
                    break;
                case Arm26Constants.InstructionClassBlockTransfer:
                    EmitBlockTransfer(builder, instruction, ref prefix);
                    break;
                default:
                    EmitCoprocessor(builder, instruction, model, prefix);
                    break;
            }
        }

        private static void EmitDataBody(JitApi.Builder builder,
            uint instruction, JitApi.Value status, ref uint prefix)
        {
            var operation = (ArmDataOperation)((instruction >> Arm26Constants.OperationShift) & Arm26Constants.OperationMask);
            uint destination = (instruction >> Arm26Constants.DestinationRegisterShift) & Arm26Constants.RegisterMask;
            bool test = operation is >= ArmDataOperation.Test and <= ArmDataOperation.CompareNegative;
            bool flags = test || (instruction & Arm26Constants.SetFlags) != 0;
            JitApi.Value carry = Carry(builder, status);
            JitApi.Value left = Operand(builder,
                (instruction >> Arm26Constants.BaseRegisterShift) & Arm26Constants.RegisterMask, includeStatus: false);
            Arm26Ir.ShiftResult right;
            bool registerShift = (instruction & Arm26Constants.ImmediateOperand) == 0
                && (instruction & Arm26Constants.RegisterShift) != 0;
            if ((instruction & Arm26Constants.ImmediateOperand) != 0)
            {
                int rotation = (int)((instruction >> Arm26Constants.RotateShift) & Arm26Constants.RotateMask) * Arm26Constants.RotateUnit;
                uint immediate = BitOperations.RotateRight(instruction & Arm26Constants.ByteMask, rotation);
                right = new(builder.Constant(immediate), rotation == 0 ? carry
                    : builder.Constant((immediate & Arm26Constants.Negative) != 0 ? 1u : 0u));
            }
            else
            {
                JitApi.Value value = Operand(builder, instruction & Arm26Constants.RegisterMask,
                    pcOffset: checked((uint)(registerShift ? Arm26Constants.StoredPcOffset : Arm26Constants.OperandPcOffset)));
                var shift = (ArmShiftType)((instruction >> Arm26Constants.ShiftTypeShift) & Arm26Constants.ShiftTypeMask);
                if (registerShift)
                {
                    JitApi.Value amount = Operand(builder,
                        (instruction >> Arm26Constants.ShiftRegisterShift) & Arm26Constants.RegisterMask);
                    builder.Call(Arm26JitConstants.MergeCycleHelper, null, [], cyclesBeforeCall: 1);
                    right = Arm26Ir.ShiftRegister(builder, value, shift, amount, carry, flags);
                }
                else
                {
                    right = Arm26Ir.ShiftImmediate(builder, value, shift,
                        (int)((instruction >> Arm26Constants.ImmediateShiftShift) & Arm26Constants.ImmediateShiftMask), carry, flags);
                }
            }
            Arm26Ir.DataResult result = Arm26Ir.Data(builder,
                operation, left, right.Result, carry, right.Carry, flags);
            uint elapsed = registerShift ? 2u : 1u;
            if (destination == Arm26Constants.ProgramCounter)
            {
                if (test)
                {
                    builder.Call(Arm26JitConstants.StatusHelper, null, [result.Result, builder.Constant(1u)], cyclesBeforeCall: elapsed);
                }
                else
                {
                    builder.Call(Arm26JitConstants.ProgramCounterHelper, null,
                        [result.Result, builder.Constant((instruction & Arm26Constants.SetFlags) != 0 ? 1u : 0u)],
                        cyclesBeforeCall: elapsed);
                }
            }
            else
            {
                if (flags)
                    builder.StoreState(Arm26JitConstants.StatusOffset, Arm26Ir.Flags(builder, status, result));
                if (!test)
                    builder.StoreState(checked((int)destination * Arm26Constants.WordBytes), result.Result);
            }
            prefix = checked(prefix + (registerShift ? 1u : 0u));
        }
    }
}
