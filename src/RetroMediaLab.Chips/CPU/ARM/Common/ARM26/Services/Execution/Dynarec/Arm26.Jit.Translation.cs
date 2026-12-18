using System.Numerics;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using N = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend
    {
        private static bool CanTranslateData(uint instruction)
        {
            uint instructionClass = (instruction >> C.InstructionClassShift) & C.InstructionClassMask;
            if (instructionClass != C.InstructionClassData
                && instructionClass != C.InstructionClassImmediateData)
                return false;
            if (instructionClass == C.InstructionClassData
                && ((instruction & C.SwapMask) == C.SwapPattern
                    || (instruction & C.MultiplyMask) == C.MultiplyPattern
                    || (instruction & C.InvalidRegisterShiftMask) == C.InvalidRegisterShiftMask))
                return false;
            return true;
        }

        private static bool CanTranslateInstruction(uint instruction)
            => true; // Toutes les classes incluent leur chemin d'exception architecturale.

        private static bool EndsObservedBlock(uint instruction)
            => !CanTranslateData(instruction)
                || ((instruction >> C.DestinationRegisterShift) & C.RegisterMask) == C.ProgramCounter;

        private static J.Destination LoadDestination(J.Builder builder)
            => new(builder.Unary(J.IrOp.ZeroExtend,
                    builder.LoadState(N.AddressOffset, J.IrType.I32), J.IrType.I64),
                builder.LoadState(N.ModeOffset, J.IrType.I64),
                builder.LoadState(N.VariantOffset, J.IrType.I64));

        private static J.Value Operand(J.Builder builder, uint register,
            bool includeStatus = true, uint pcOffset = C.OperandPcOffset)
        {
            if (register != C.ProgramCounter)
                return builder.LoadState(checked((int)register * C.WordBytes), J.IrType.I32);
            J.Value address = builder.Binary(J.IrOp.Add,
                builder.LoadState(N.InstructionAddressOffset, J.IrType.I32),
                builder.Constant(pcOffset), J.IrType.I32);
            address = builder.Binary(J.IrOp.And, address,
                builder.Constant(C.AddressMask), J.IrType.I32);
            return includeStatus
                ? builder.Binary(J.IrOp.Or, address,
                    builder.LoadState(N.StatusOffset, J.IrType.I32), J.IrType.I32)
                : address;
        }

        private static J.Value Carry(J.Builder builder, J.Value status)
            => builder.Binary(J.IrOp.And,
                builder.Binary(J.IrOp.ShiftRight, status,
                    builder.Constant((uint)BitOperations.TrailingZeroCount(C.Carry)), J.IrType.I32),
                builder.Constant(1u), J.IrType.I32);

        private static void EmitInstruction(J.Builder builder,
            uint address, uint instruction, Arm26Model model, ref uint prefix)
        {
            builder.Checkpoint(address, prefix);
            J.Value begin = builder.Call(N.BeginHelper, J.IrType.I32,
                [builder.Constant(address), builder.Constant(instruction)]);
            J.Destination afterBegin = LoadDestination(builder);
            builder.Guard(builder.Binary(J.IrOp.Equal, begin,
                builder.Constant(N.BeginBudget), J.IrType.I32), afterBegin, J.Exit.Budget, prefix);
            builder.Guard(builder.Binary(J.IrOp.Equal, begin,
                builder.Constant(N.BeginInterpret), J.IrType.I32), afterBegin, J.Exit.Interpret, prefix);
            builder.Guard(builder.Binary(J.IrOp.Equal, begin,
                builder.Constant(N.BeginInterrupt), J.IrType.I32), afterBegin, J.Exit.Interrupt, prefix);

            uint fetched = checked(prefix + 1);
            J.Value status = builder.LoadState(N.StatusOffset, J.IrType.I32);
            ushort mask = C.GetConditionMask((int)(instruction >> C.ConditionShift));
            if (mask != ushort.MaxValue)
            {
                J.Value condition = builder.Binary(J.IrOp.ShiftRight, status,
                    builder.Constant((uint)C.ConditionShift), J.IrType.I32);
                J.Value selected = builder.Binary(J.IrOp.ShiftLeft,
                    builder.Constant(1u), condition, J.IrType.I32);
                J.Value passed = builder.Binary(J.IrOp.And, selected,
                    builder.Constant((uint)mask), J.IrType.I32);
                builder.Guard(builder.Binary(J.IrOp.Equal, passed,
                    builder.Constant(0u), J.IrType.I32), afterBegin, J.Exit.Dispatch, fetched);
            }

            prefix = fetched;
            uint instructionClass = (instruction >> C.InstructionClassShift) & C.InstructionClassMask;
            if (instructionClass == C.InstructionClassBranch)
            {
                int displacement = (int)(instruction << C.BranchSignShift) >> C.BranchScaleShift;
                if ((instruction & C.BranchLink) != 0)
                {
                    J.Value link = Operand(builder, C.ProgramCounter,
                        pcOffset: C.BranchReturnOffset);
                    builder.StoreState(C.LinkRegister * C.WordBytes, link);
                }
                J.Value target = builder.Binary(J.IrOp.Add,
                    builder.LoadState(N.InstructionAddressOffset, J.IrType.I32),
                    builder.Constant(unchecked((uint)(C.OperandPcOffset + displacement))), J.IrType.I32);
                builder.Call(N.ProgramCounterHelper, null,
                    [target, builder.Constant(0u)], cyclesBeforeCall: 1);
                return;
            }
            if ((instruction & C.SoftwareInterruptMask) == C.SoftwareInterruptPattern)
            {
                builder.Call(N.SoftwareInterruptHelper, null, [], cyclesBeforeCall: 1);
                return;
            }
            switch (instructionClass)
            {
                case C.InstructionClassData:
                    if ((instruction & C.SwapMask) == C.SwapPattern)
                        EmitSwap(builder, instruction, model, prefix);
                    else if ((instruction & C.MultiplyMask) == C.MultiplyPattern)
                        EmitMultiply(builder, instruction);
                    else if ((instruction & C.InvalidRegisterShiftMask) == C.InvalidRegisterShiftMask)
                        GuardFault(builder, builder.Constant(1u), N.UndefinedFault, prefix);
                    else
                        EmitDataBody(builder, instruction, status, ref prefix);
                    break;
                case C.InstructionClassImmediateData:
                    EmitDataBody(builder, instruction, status, ref prefix);
                    break;
                case C.InstructionClassImmediateTransfer:
                case C.InstructionClassRegisterTransfer:
                    if ((instruction & C.UndefinedTransferMask) == C.UndefinedTransferMask)
                        GuardFault(builder, builder.Constant(1u), N.UndefinedFault, prefix);
                    else
                        EmitSingleTransfer(builder, instruction, ref prefix);
                    break;
                case C.InstructionClassBlockTransfer:
                    EmitBlockTransfer(builder, instruction, ref prefix);
                    break;
                default:
                    EmitCoprocessor(builder, instruction, model, prefix);
                    break;
            }
        }

        private static void EmitDataBody(J.Builder builder,
            uint instruction, J.Value status, ref uint prefix)
        {
            var operation = (ArmDataOperation)((instruction >> C.OperationShift) & C.OperationMask);
            uint destination = (instruction >> C.DestinationRegisterShift) & C.RegisterMask;
            bool test = operation is >= ArmDataOperation.Test and <= ArmDataOperation.CompareNegative;
            bool flags = test || (instruction & C.SetFlags) != 0;
            J.Value carry = Carry(builder, status);
            J.Value left = Operand(builder,
                (instruction >> C.BaseRegisterShift) & C.RegisterMask, includeStatus: false);
            Arm26Ir.ShiftResult right;
            bool registerShift = (instruction & C.ImmediateOperand) == 0
                && (instruction & C.RegisterShift) != 0;
            if ((instruction & C.ImmediateOperand) != 0)
            {
                int rotation = (int)((instruction >> C.RotateShift) & C.RotateMask) * C.RotateUnit;
                uint immediate = BitOperations.RotateRight(instruction & C.ByteMask, rotation);
                right = new(builder.Constant(immediate), rotation == 0 ? carry
                    : builder.Constant((immediate & C.Negative) != 0 ? 1u : 0u));
            }
            else
            {
                J.Value value = Operand(builder, instruction & C.RegisterMask,
                    pcOffset: checked((uint)(registerShift ? C.StoredPcOffset : C.OperandPcOffset)));
                var shift = (ArmShiftType)((instruction >> C.ShiftTypeShift) & C.ShiftTypeMask);
                if (registerShift)
                {
                    J.Value amount = Operand(builder,
                        (instruction >> C.ShiftRegisterShift) & C.RegisterMask);
                    builder.Call(N.MergeCycleHelper, null, [], cyclesBeforeCall: 1);
                    right = Arm26Ir.ShiftRegister(builder, value, shift, amount, carry, flags);
                }
                else
                {
                    right = Arm26Ir.ShiftImmediate(builder, value, shift,
                        (int)((instruction >> C.ImmediateShiftShift) & C.ImmediateShiftMask), carry, flags);
                }
            }
            Arm26Ir.DataResult result = Arm26Ir.Data(builder,
                operation, left, right.Result, carry, right.Carry, flags);
            uint elapsed = registerShift ? 2u : 1u;
            if (destination == C.ProgramCounter)
            {
                if (test)
                {
                    builder.Call(N.StatusHelper, null, [result.Result, builder.Constant(1u)], cyclesBeforeCall: elapsed);
                }
                else
                {
                    builder.Call(N.ProgramCounterHelper, null,
                        [result.Result, builder.Constant((instruction & C.SetFlags) != 0 ? 1u : 0u)],
                        cyclesBeforeCall: elapsed);
                }
            }
            else
            {
                if (flags)
                    builder.StoreState(N.StatusOffset, Arm26Ir.Flags(builder, status, result));
                if (!test)
                    builder.StoreState(checked((int)destination * C.WordBytes), result.Result);
            }
            prefix = checked(prefix + (registerShift ? 1u : 0u));
        }
    }
}
