using System.Numerics;
using System.Reflection;
using System.Reflection.Emit;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using D = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26DynarecConstants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private static MethodInfo BlockMethod(string name) =>
        typeof(CpuArm26).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!;

    private static MethodInfo BlockStaticMethod(string name) =>
        typeof(CpuArm26).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)!;

    private static CompiledBlock CompileObservedBlock(uint address, ReadOnlySpan<uint> words)
    {
        var method = new DynamicMethod(D.BlockMethodName, typeof(bool),
            [typeof(CpuArm26), typeof(Func<bool>)], typeof(CpuArm26), true);
        var il = method.GetILGenerator();
        var state = il.DeclareLocal(typeof(BlockStart));
        var left = il.DeclareLocal(typeof(uint));
        var right = il.DeclareLocal(typeof(uint));
        var result = il.DeclareLocal(typeof(uint));
        var carry = il.DeclareLocal(typeof(bool));
        var overflow = il.DeclareLocal(typeof(bool));
        var complete = il.DefineLabel();
        var mismatch = il.DefineLabel();
        var invoke = typeof(Func<bool>).GetMethod(nameof(Func<bool>.Invoke))!;
        var begin = BlockMethod(nameof(BeginCompiledInstruction));

        var blockAddress = address;
        var blockEntry = il.DefineLabel();

        il.MarkLabel(blockEntry);

        foreach (var instruction in words)
        {
            var next = il.DefineLabel();
            il.Emit(OpCodes.Ldarg_1);
            il.Emit(OpCodes.Callvirt, invoke);
            il.Emit(OpCodes.Brfalse, complete);
            il.Emit(OpCodes.Ldarg_0);
            EmitConstant(il, address);
            EmitConstant(il, instruction);
            EmitConstant(il, C.GetConditionMask((int)(instruction >> C.ConditionShift)));
            il.Emit(OpCodes.Call, begin);
            il.Emit(OpCodes.Stloc, state);
            EmitStartBranch(il, state, BlockStart.Mismatch, mismatch);
            EmitStartBranch(il, state, BlockStart.Exception, complete);
            EmitStartBranch(il, state, BlockStart.Skipped, next);
            EmitCompiledInstruction(il, instruction, left, right, result, carry, overflow);
            il.MarkLabel(next);
            address = (address + C.WordBytes) & C.AddressMask;
        }

        var lastInstruction = words[^1];

        if (((lastInstruction >> C.InstructionClassShift) &
             C.InstructionClassMask) == C.InstructionClassBranch)
        {
            var branchAddress =
                (address - C.WordBytes) & C.AddressMask;

            var displacement =
                (int)(lastInstruction << C.BranchSignShift) >>
                C.BranchScaleShift;

            var target = unchecked(
                branchAddress +
                C.OperandPcOffset +
                (uint)displacement) & C.AddressMask;

            if (target == blockAddress)
            {
                il.Emit(OpCodes.Ldarg_0);

                il.Emit(
                    OpCodes.Ldfld,
                    typeof(CpuArm26).GetField(
                        nameof(_address),
                        BindingFlags.NonPublic |
                        BindingFlags.Instance)!);

                EmitConstant(il, blockAddress);

                il.Emit(OpCodes.Beq, blockEntry);
            }
        }

        il.MarkLabel(complete);
        il.Emit(OpCodes.Ldc_I4_1);
        il.Emit(OpCodes.Ret);
        il.MarkLabel(mismatch);
        il.Emit(OpCodes.Ldc_I4_0);
        il.Emit(OpCodes.Ret);
        return (CompiledBlock)method.CreateDelegate(typeof(CompiledBlock));
    }

    private static void EmitConstant(ILGenerator il, uint value) =>
        il.Emit(OpCodes.Ldc_I4, unchecked((int)value));

    private static void EmitStartBranch(ILGenerator il, LocalBuilder local, BlockStart value, Label target)
    {
        il.Emit(OpCodes.Ldloc, local);
        EmitConstant(il, (uint)value);
        il.Emit(OpCodes.Beq, target);
    }

    // One instance method call with a compile-time opcode; no decoder at runtime.
    private static void EmitOpcodeCall(ILGenerator il, string method, uint instruction)
    {
        il.Emit(OpCodes.Ldarg_0);
        EmitConstant(il, instruction);
        il.Emit(OpCodes.Call, BlockMethod(method));
    }

    private static void EmitNoArgumentCall(ILGenerator il, string method)
    {
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Call, BlockMethod(method));
    }

    private static void EmitCompiledInstruction(ILGenerator il, uint instruction, LocalBuilder left, LocalBuilder right,
        LocalBuilder result, LocalBuilder carry, LocalBuilder overflow)
    {
        switch ((instruction >> C.InstructionClassShift) & C.InstructionClassMask)
        {
            case C.InstructionClassData:
                if ((instruction & C.SwapMask) == C.SwapPattern)
                    EmitOpcodeCall(il, nameof(Swap), instruction);
                else if ((instruction & C.MultiplyMask) == C.MultiplyPattern)
                    EmitOpcodeCall(il, nameof(Multiply), instruction);
                else if ((instruction & C.InvalidRegisterShiftMask) == C.InvalidRegisterShiftMask)
                    EmitNoArgumentCall(il, nameof(UndefinedInstruction));
                else EmitCompiledData(il, instruction, left, right, result, carry, overflow);
                break;
            case C.InstructionClassImmediateData:
                EmitCompiledData(il, instruction, left, right, result, carry, overflow);
                break;
            case C.InstructionClassImmediateTransfer:
            case C.InstructionClassRegisterTransfer:
            {
                if ((instruction & C.UndefinedTransferMask) ==
                    C.UndefinedTransferMask)
                {
                    EmitNoArgumentCall(il, nameof(UndefinedInstruction));
                    break;
                }

                var baseRegister = (int)(
                    (instruction >> C.BaseRegisterShift) &
                    C.RegisterMask);

                var destination = (int)(
                    (instruction >> C.DestinationRegisterShift) &
                    C.RegisterMask);

                il.Emit(OpCodes.Ldarg_0);

                if (IsSimpleWordTransfer(
                    instruction, baseRegister, destination))
                {
                    EmitConstant(il, (uint)baseRegister);
                    EmitConstant(il, (uint)destination);
                    EmitConstant(il, unchecked((uint)
                        WordTransferDisplacement(instruction)));

                    il.Emit(
                        OpCodes.Call,
                        BlockMethod((instruction & C.Load) != 0
                            ? nameof(LoadWordImmediate)
                            : nameof(StoreWordImmediate)));
                }
                else
                {
                    EmitConstant(il, instruction);
                    EmitConstant(il, (uint)baseRegister);
                    EmitConstant(il, (uint)destination);

                    il.Emit(
                        OpCodes.Call,
                        BlockMethod(nameof(SingleTransferDecoded)));
                }

                break;
            }
            case C.InstructionClassBlockTransfer:
                var list = instruction & C.RegisterListMask;
                var span = (uint)((list == 0 ? C.RegisterCount : BitOperations.PopCount(list)) * C.WordBytes);
                il.Emit(OpCodes.Ldarg_0);
                EmitConstant(il, instruction);
                EmitConstant(il, (instruction >> C.BaseRegisterShift) & C.RegisterMask);
                EmitConstant(il, list == 0 ? C.EmptyRegisterList : list);
                EmitConstant(il, span);
                il.Emit(OpCodes.Call, BlockMethod(nameof(BlockTransferDecoded)));
                break;
            case C.InstructionClassBranch:
                il.Emit(OpCodes.Ldarg_0);
                il.Emit((instruction & C.BranchLink) != 0 ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0);
                var displacement = (int)(instruction << C.BranchSignShift) >> C.BranchScaleShift;
                EmitConstant(il, unchecked((uint)displacement));
                il.Emit(OpCodes.Call, BlockMethod(nameof(ExecuteDecodedBranch)));
                break;
            default:
                if ((instruction & C.SoftwareInterruptMask) == C.SoftwareInterruptPattern)
                    EmitNoArgumentCall(il, nameof(ExecuteSoftwareInterrupt));
                else EmitOpcodeCall(il, nameof(CoprocessorInstruction), instruction);
                break;
        }
    }

    private static void EmitOperand(ILGenerator il, uint register, bool includeStatus)
    {
        il.Emit(OpCodes.Ldarg_0);
        if (register < C.FiqFirstBankedRegister)
        {
            il.Emit(OpCodes.Ldfld, typeof(CpuArm26).GetField(nameof(_registers),
                BindingFlags.NonPublic | BindingFlags.Instance)!);
            EmitConstant(il, register);
            il.Emit(OpCodes.Ldelem_U4);
            return;
        }
        EmitConstant(il, register);
        il.Emit(includeStatus ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0);
        EmitConstant(il, C.OperandPcOffset);
        il.Emit(OpCodes.Call, BlockMethod(nameof(Operand)));
    }

    private static void EmitCompiledDataOperand(
        ILGenerator il,
        uint instruction,
        bool needsShifterCarry,
        LocalBuilder carry)
    {
        if ((instruction & C.ImmediateOperand) != 0)
        {
            var rotation = (int)(
                (instruction >> C.RotateShift) &
                C.RotateMask) * C.RotateUnit;

            var immediate = BitOperations.RotateRight(
                instruction & C.ByteMask,
                rotation);

            if (needsShifterCarry)
            {
                if (rotation == 0)
                {
                    EmitNoArgumentCall(il, nameof(CarryBit));
                }
                else
                {
                    il.Emit((immediate & C.Negative) != 0
                        ? OpCodes.Ldc_I4_1
                        : OpCodes.Ldc_I4_0);
                }

                il.Emit(OpCodes.Stloc, carry);
            }

            EmitConstant(il, immediate);
            return;
        }

        const uint shiftMask =
            C.RegisterShift |
            (C.ImmediateShiftMask << C.ImmediateShiftShift) |
            (C.ShiftTypeMask << C.ShiftTypeShift);

        if ((instruction & shiftMask) == 0)
        {
            if (needsShifterCarry)
            {
                EmitNoArgumentCall(il, nameof(CarryBit));
                il.Emit(OpCodes.Stloc, carry);
            }

            EmitOperand(
                il,
                instruction & C.RegisterMask,
                true);

            return;
        }

        if (needsShifterCarry)
        {
            il.Emit(OpCodes.Ldarg_0);
            EmitConstant(il, instruction);
            il.Emit(OpCodes.Ldloca, carry);
            il.Emit(OpCodes.Call, BlockMethod(nameof(DataOperand)));
        }
        else
        {
            EmitOpcodeCall(
                il,
                nameof(DataOperandValue),
                instruction);
        }
    }

    private static void EmitCompiledData(ILGenerator il, uint instruction, LocalBuilder left, LocalBuilder right,
        LocalBuilder result, LocalBuilder carry, LocalBuilder overflow)
    {
        var operation = (ArmDataOperation)((instruction >> C.OperationShift) & C.OperationMask);
        var destination = (instruction >> C.DestinationRegisterShift) & C.RegisterMask;
        var rn = (instruction >> C.BaseRegisterShift) & C.RegisterMask;
        var test = operation is >= ArmDataOperation.Test and <= ArmDataOperation.CompareNegative;
        var flags = test || (instruction & C.SetFlags) != 0;

        // R15 and PSR transfers retain the single architectural implementation.
        if (destination == C.ProgramCounter)
        {
            il.Emit(OpCodes.Ldarg_0);
            EmitConstant(il, instruction);
            EmitConstant(il, (uint)operation);
            EmitConstant(il, destination);
            EmitConstant(il, rn);
            il.Emit(OpCodes.Call, BlockMethod(nameof(DataProcessingDecoded)));
            return;
        }

        var arithmetic = operation is
            ArmDataOperation.Subtract or
            ArmDataOperation.ReverseSubtract or
            ArmDataOperation.Add or
            ArmDataOperation.AddCarry or
            ArmDataOperation.SubtractCarry or
            ArmDataOperation.ReverseSubtractCarry or
            ArmDataOperation.Compare or
            ArmDataOperation.CompareNegative;

        EmitOperand(il, rn, false);
        il.Emit(OpCodes.Stloc, left);

        EmitCompiledDataOperand(
            il,
            instruction,
            flags && !arithmetic,
            carry);

        il.Emit(OpCodes.Stloc, right);
        var reverse = operation is ArmDataOperation.ReverseSubtract or ArmDataOperation.ReverseSubtractCarry;
        var usesCarry = operation is ArmDataOperation.AddCarry or ArmDataOperation.SubtractCarry or
            ArmDataOperation.ReverseSubtractCarry;
        var subtract = operation is ArmDataOperation.Subtract or ArmDataOperation.ReverseSubtract or
            ArmDataOperation.SubtractCarry or ArmDataOperation.ReverseSubtractCarry or ArmDataOperation.Compare;

        if (flags && arithmetic)
        {
            il.Emit(OpCodes.Ldloc, reverse ? right : left);
            il.Emit(OpCodes.Ldloc, reverse ? left : right);
            if (subtract) il.Emit(OpCodes.Not);
            if (usesCarry) EmitNoArgumentCall(il, nameof(CarryBit));
            else il.Emit(subtract ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Ldloca, carry);
            il.Emit(OpCodes.Ldloca, overflow);
            il.Emit(OpCodes.Call, BlockStaticMethod(nameof(AddWithCarry)));
        }
        else if (operation is ArmDataOperation.Move or ArmDataOperation.MoveNot)
        {
            il.Emit(OpCodes.Ldloc, right);
            if (operation == ArmDataOperation.MoveNot) il.Emit(OpCodes.Not);
        }
        else
        {
            il.Emit(OpCodes.Ldloc, reverse ? right : left);
            il.Emit(OpCodes.Ldloc, reverse ? left : right);
            switch (operation)
            {
                case ArmDataOperation.And:
                case ArmDataOperation.Test: il.Emit(OpCodes.And); break;
                case ArmDataOperation.ExclusiveOr:
                case ArmDataOperation.TestEqual: il.Emit(OpCodes.Xor); break;
                case ArmDataOperation.Subtract:
                case ArmDataOperation.ReverseSubtract: il.Emit(OpCodes.Sub); break;
                case ArmDataOperation.Add: il.Emit(OpCodes.Add); break;
                case ArmDataOperation.AddCarry:
                    il.Emit(OpCodes.Add);
                    EmitNoArgumentCall(il, nameof(CarryBit));
                    il.Emit(OpCodes.Add);
                    break;
                case ArmDataOperation.SubtractCarry:
                case ArmDataOperation.ReverseSubtractCarry:
                    il.Emit(OpCodes.Sub);
                    il.Emit(OpCodes.Ldc_I4_1);
                    il.Emit(OpCodes.Sub);
                    EmitNoArgumentCall(il, nameof(CarryBit));
                    il.Emit(OpCodes.Add);
                    break;
                case ArmDataOperation.Or: il.Emit(OpCodes.Or); break;
                case ArmDataOperation.BitClear:
                    il.Emit(OpCodes.Not);
                    il.Emit(OpCodes.And);
                    break;
                default: throw new InvalidOperationException();
            }
        }

        il.Emit(OpCodes.Stloc, result);
        if (flags)
        {
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldloc, result);
            il.Emit(OpCodes.Ldloc, carry);
            if (arithmetic)
            {
                il.Emit(OpCodes.Ldloc, overflow);
                il.Emit(OpCodes.Call, BlockMethod(nameof(SetArithmeticFlags)));
            }
            else il.Emit(OpCodes.Call, BlockMethod(nameof(SetLogicalFlags)));
        }
        if (!test)
        {
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldfld, typeof(CpuArm26).GetField(nameof(_registers),
                BindingFlags.NonPublic | BindingFlags.Instance)!);
            EmitConstant(il, destination);
            il.Emit(OpCodes.Ldloc, result);
            il.Emit(OpCodes.Stelem_I4);
        }
        EmitNoArgumentCall(il, nameof(CountDirectNativeInstruction));
    }

    private static void EmitLocalCall(ILGenerator il, string method, LocalBuilder local)
    {
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldloc, local);
        il.Emit(OpCodes.Call, BlockMethod(method));
    }
}
