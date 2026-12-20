using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using System.Numerics;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using Arm26CompilationConstants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend
    {
        private static readonly Dynarec.StateField[] EmitterFields = CreateEmitterFields();

        private static Dynarec.StateField[] CreateEmitterFields()
        {
            var fields = new List<Dynarec.StateField>();
            for (int word = 0; word < Arm26CompilationConstants.StateWords; word++)
            {
                bool wide = word is Arm26CompilationConstants.ModeLowWord or Arm26CompilationConstants.VariantLowWord;
                fields.Add(new(fields.Count, word * sizeof(uint),
                    wide ? Dynarec.DataType.I64 : Dynarec.DataType.I32));
                if (wide) word++;
            }
            return fields.ToArray();
        }

        private int EmitterField(int offset, Dynarec.DataType type)
        {
            for (int index = 0; index < EmitterFields.Length; index++)
                if (EmitterFields[index].Offset == offset && EmitterFields[index].Type == type) return index;
            throw new InvalidOperationException(Arm26CompilationConstants.StateInvariant);
        }

        private Dynarec.Value LoadState(Dynarec.RegionBuilder builder, int offset, Dynarec.DataType type)
            => builder.Emit(Dynarec.IrOp.LoadState, type, auxiliary: EmitterField(offset, type));
        private void StoreState(Dynarec.RegionBuilder builder, int offset, Dynarec.Value value)
            => builder.Effect(Dynarec.IrOp.StoreState, value, Dynarec.Value.None,
                Dynarec.Value.None, auxiliary: EmitterField(offset, value.Type));

        private bool CanTranslateData(uint instruction)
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

        private bool CanTranslateInstruction(uint instruction)
            => true; // Toutes les classes incluent leur chemin d'exception architecturale.

        private bool EndsObservedBlock(uint instruction)
            => !CanTranslateData(instruction)
                || ((instruction >> Arm26Constants.DestinationRegisterShift) & Arm26Constants.RegisterMask) == Arm26Constants.ProgramCounter;

        private int LoadDestination(Dynarec.RegionBuilder builder, bool committed = true)
            => builder.AddExit(new(0, 0, 0, 0), [], committed,
            [
                new(Dynarec.LocationField.Pc, Arm26Compilation.EmitUnary(builder, Dynarec.IrOp.ZeroExtend,
                    LoadState(builder, Arm26CompilationConstants.AddressOffset, Dynarec.DataType.I32), Dynarec.DataType.I64)),
                new(Dynarec.LocationField.Mode, LoadState(builder, Arm26CompilationConstants.ModeOffset, Dynarec.DataType.I64)),
                new(Dynarec.LocationField.Variant, LoadState(builder, Arm26CompilationConstants.VariantOffset, Dynarec.DataType.I64))
            ]);

        private Dynarec.Value CallService(Dynarec.RegionBuilder builder, int helper,
            Dynarec.DataType? type, ReadOnlySpan<Dynarec.Value> arguments)
        {
            int before = builder.AddExit(_translationLocation, [], false);
            int after = builder.AddExit(_translationLocation, [], true);
            Dynarec.Value value = builder.Call(helper, arguments, type, before, out int site);
            builder.SetCallSuccessExit(site, after);
            return value;
        }

        private void ExitWhen(Dynarec.RegionBuilder builder, Dynarec.Value condition,
            int snapshot, Dynarec.ExitReason reason)
        {
            int exit = builder.CreateBlock();
            int next = builder.CreateBlock();
            builder.Branch(condition, exit, next);
            builder.SelectBlock(exit);
            builder.Exit(reason, snapshot);
            builder.SelectBlock(next);
        }
        private Dynarec.Value Operand(Dynarec.RegionBuilder builder, uint register,
            bool includeStatus = true, uint pcOffset = Arm26Constants.OperandPcOffset)
        {
            if (register != Arm26Constants.ProgramCounter)
                return LoadState(builder, checked((int)register * Arm26Constants.WordBytes), Dynarec.DataType.I32);
            Dynarec.Value address = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Add,
                LoadState(builder, Arm26CompilationConstants.InstructionAddressOffset, Dynarec.DataType.I32),
                Arm26Compilation.Constant(builder, pcOffset), Dynarec.DataType.I32);
            address = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.And, address,
                Arm26Compilation.Constant(builder, Arm26Constants.AddressMask), Dynarec.DataType.I32);
            return includeStatus
                ? Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Or, address,
                    LoadState(builder, Arm26CompilationConstants.StatusOffset, Dynarec.DataType.I32), Dynarec.DataType.I32)
                : address;
        }

        private Dynarec.Value Carry(Dynarec.RegionBuilder builder, Dynarec.Value status)
            => Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.And,
                Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.ShiftRight, status,
                    Arm26Compilation.Constant(builder, (uint)BitOperations.TrailingZeroCount(Arm26Constants.Carry)), Dynarec.DataType.I32),
                Arm26Compilation.Constant(builder, 1u), Dynarec.DataType.I32);

        private void EmitInstruction(Dynarec.RegionBuilder builder,
            uint address, uint instruction, Arm26Model model, ref uint prefix)
        {
            builder.Effect(Dynarec.IrOp.BudgetGuard, Dynarec.Value.None, Dynarec.Value.None,
                Dynarec.Value.None, immediate: 1, auxiliary: LoadDestination(builder, false));
            Dynarec.Value begin = CallService(builder, Arm26CompilationConstants.BeginHelper, Dynarec.DataType.I32,
                [Arm26Compilation.Constant(builder, address), Arm26Compilation.Constant(builder, instruction)]);
            int afterBegin = LoadDestination(builder);
            ExitWhen(builder, Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Equal, begin,
                Arm26Compilation.Constant(builder, Arm26CompilationConstants.BeginBudget), Dynarec.DataType.I32), afterBegin, Dynarec.ExitReason.Budget);
            ExitWhen(builder, Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Equal, begin,
                Arm26Compilation.Constant(builder, Arm26CompilationConstants.BeginInterpret), Dynarec.DataType.I32), afterBegin, Dynarec.ExitReason.Unsupported);
            ExitWhen(builder, Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Equal, begin,
                Arm26Compilation.Constant(builder, Arm26CompilationConstants.BeginInterrupt), Dynarec.DataType.I32), afterBegin, Dynarec.ExitReason.Interrupt);

            builder.Effect(Dynarec.IrOp.ChargeCycles, Dynarec.Value.None, Dynarec.Value.None,
                Dynarec.Value.None, immediate: 1);
            uint fetched = checked(prefix + 1);
            Dynarec.Value status = LoadState(builder, Arm26CompilationConstants.StatusOffset, Dynarec.DataType.I32);
            ushort mask = Arm26Constants.GetConditionMask((int)(instruction >> Arm26Constants.ConditionShift));
            if (mask != ushort.MaxValue)
            {
                Dynarec.Value condition = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.ShiftRight, status,
                    Arm26Compilation.Constant(builder, (uint)Arm26Constants.ConditionShift), Dynarec.DataType.I32);
                Dynarec.Value selected = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.ShiftLeft,
                    Arm26Compilation.Constant(builder, 1u), condition, Dynarec.DataType.I32);
                Dynarec.Value passed = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.And, selected,
                    Arm26Compilation.Constant(builder, (uint)mask), Dynarec.DataType.I32);
                ExitWhen(builder, Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Equal, passed,
                    Arm26Compilation.Constant(builder, 0u), Dynarec.DataType.I32), afterBegin, Dynarec.ExitReason.None);
            }

            prefix = fetched;
            uint instructionClass = (instruction >> Arm26Constants.InstructionClassShift) & Arm26Constants.InstructionClassMask;
            if (instructionClass == Arm26Constants.InstructionClassBranch)
            {
                int displacement = (int)(instruction << Arm26Constants.BranchSignShift) >> Arm26Constants.BranchScaleShift;
                if ((instruction & Arm26Constants.BranchLink) != 0)
                {
                    Dynarec.Value link = Operand(builder, Arm26Constants.ProgramCounter,
                        pcOffset: Arm26Constants.BranchReturnOffset);
                    StoreState(builder, Arm26Constants.LinkRegister * Arm26Constants.WordBytes, link);
                }
                Dynarec.Value target = Arm26Compilation.EmitBinary(builder, Dynarec.IrOp.Add,
                    LoadState(builder, Arm26CompilationConstants.InstructionAddressOffset, Dynarec.DataType.I32),
                    Arm26Compilation.Constant(builder, unchecked((uint)(Arm26Constants.OperandPcOffset + displacement))), Dynarec.DataType.I32);
                CallService(builder, Arm26CompilationConstants.ProgramCounterHelper, null,
                    [target, Arm26Compilation.Constant(builder, 0u)]);
                return;
            }
            if ((instruction & Arm26Constants.SoftwareInterruptMask) == Arm26Constants.SoftwareInterruptPattern)
            {
                CallService(builder, Arm26CompilationConstants.SoftwareInterruptHelper, null, []);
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
                        GuardFault(builder, Arm26Compilation.Constant(builder, 1u), Arm26CompilationConstants.UndefinedFault, prefix);
                    else
                        EmitDataBody(builder, instruction, status, ref prefix);
                    break;
                case Arm26Constants.InstructionClassImmediateData:
                    EmitDataBody(builder, instruction, status, ref prefix);
                    break;
                case Arm26Constants.InstructionClassImmediateTransfer:
                case Arm26Constants.InstructionClassRegisterTransfer:
                    if ((instruction & Arm26Constants.UndefinedTransferMask) == Arm26Constants.UndefinedTransferMask)
                        GuardFault(builder, Arm26Compilation.Constant(builder, 1u), Arm26CompilationConstants.UndefinedFault, prefix);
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

        private void EmitDataBody(Dynarec.RegionBuilder builder,
            uint instruction, Dynarec.Value status, ref uint prefix)
        {
            var operation = (ArmDataOperation)((instruction >> Arm26Constants.OperationShift) & Arm26Constants.OperationMask);
            uint destination = (instruction >> Arm26Constants.DestinationRegisterShift) & Arm26Constants.RegisterMask;
            bool test = operation is >= ArmDataOperation.Test and <= ArmDataOperation.CompareNegative;
            bool flags = test || (instruction & Arm26Constants.SetFlags) != 0;
            Dynarec.Value carry = Carry(builder, status);
            Dynarec.Value left = Operand(builder,
                (instruction >> Arm26Constants.BaseRegisterShift) & Arm26Constants.RegisterMask, includeStatus: false);
            Arm26Compilation.ShiftResult right;
            bool registerShift = (instruction & Arm26Constants.ImmediateOperand) == 0
                && (instruction & Arm26Constants.RegisterShift) != 0;
            if ((instruction & Arm26Constants.ImmediateOperand) != 0)
            {
                int rotation = (int)((instruction >> Arm26Constants.RotateShift) & Arm26Constants.RotateMask) * Arm26Constants.RotateUnit;
                uint immediate = BitOperations.RotateRight(instruction & Arm26Constants.ByteMask, rotation);
                right = new(Arm26Compilation.Constant(builder, immediate), rotation == 0 ? carry
                    : Arm26Compilation.Constant(builder, (immediate & Arm26Constants.Negative) != 0 ? 1u : 0u));
            }
            else
            {
                Dynarec.Value value = Operand(builder, instruction & Arm26Constants.RegisterMask,
                    pcOffset: checked((uint)(registerShift ? Arm26Constants.StoredPcOffset : Arm26Constants.OperandPcOffset)));
                var shift = (ArmShiftType)((instruction >> Arm26Constants.ShiftTypeShift) & Arm26Constants.ShiftTypeMask);
                if (registerShift)
                {
                    Dynarec.Value amount = Operand(builder,
                        (instruction >> Arm26Constants.ShiftRegisterShift) & Arm26Constants.RegisterMask);
                    CallService(builder, Arm26CompilationConstants.MergeCycleHelper, null, []);
                    right = Arm26Compilation.ShiftRegister(builder, value, shift, amount, carry, flags);
                }
                else
                {
                    right = Arm26Compilation.ShiftImmediate(builder, value, shift,
                        (int)((instruction >> Arm26Constants.ImmediateShiftShift) & Arm26Constants.ImmediateShiftMask), carry, flags);
                }
            }
            Arm26Compilation.DataResult result = Arm26Compilation.Data(builder,
                operation, left, right.Result, carry, right.Carry, flags);
            uint elapsed = registerShift ? 2u : 1u;
            if (destination == Arm26Constants.ProgramCounter)
            {
                if (test)
                {
                    CallService(builder, Arm26CompilationConstants.StatusHelper, null, [result.Result, Arm26Compilation.Constant(builder, 1u)]);
                }
                else
                {
                    CallService(builder, Arm26CompilationConstants.ProgramCounterHelper, null,
                        [result.Result, Arm26Compilation.Constant(builder, (instruction & Arm26Constants.SetFlags) != 0 ? 1u : 0u)]);
                }
            }
            else
            {
                if (flags)
                    StoreState(builder, Arm26CompilationConstants.StatusOffset, Arm26Compilation.Flags(builder, status, result));
                if (!test)
                    StoreState(builder, checked((int)destination * Arm26Constants.WordBytes), result.Result);
            }
            prefix = checked(prefix + (registerShift ? 1u : 0u));
        }
    }
}
