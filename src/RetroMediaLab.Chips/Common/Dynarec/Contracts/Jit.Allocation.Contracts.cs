namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static class AllocationConstants
    {
        internal const int SlotBytes = 16;
        internal const int NoRegister = -1;
        internal const int NoPosition = -1;
    }

    internal enum LocationKind : byte { Discard, Constant, Register, Home }
    internal enum TransferKind : byte { Save, Reload }

    internal readonly record struct Location(
        LocationKind Kind,
        IrType Type,
        int ValueId,
        int Register = AllocationConstants.NoRegister,
        int HighRegister = AllocationConstants.NoRegister,
        ulong Low = 0,
        ulong High = 0)
    {
        internal int HomeOffset => checked(ValueId * AllocationConstants.SlotBytes);
        internal bool IsVector => Type is IrType.F32 or IrType.F64 or IrType.V128;
    }

    internal readonly record struct RegisterTransfer(TransferKind Kind, Location Location);

    internal sealed record InstructionAllocation(
        Location[] Inputs,
        Location Result,
        RegisterTransfer[] Before,
        Location[] AcrossCall);

    internal sealed record RegisterPlan(
        InstructionAllocation[] Instructions,
        Location[] TerminalInputs,
        int HomeBytes,
        int MaxHelperArguments);

    internal sealed class LiveValue
    {
        internal Value Value { get; }
        internal int Definition { get; }
        internal int[] Uses { get; }
        internal bool IsConstant { get; }
        internal ulong Low { get; }
        internal ulong High { get; }
        internal int LastUse => Uses.Length == 0 ? Definition : Uses[^1];

        internal LiveValue(Value value, int definition, int[] uses,
            bool constant, ulong low, ulong high)
        {
            Value = value;
            Definition = definition;
            Uses = uses;
            IsConstant = constant;
            Low = low;
            High = high;
        }

        internal int NextUse(int position)
        {
            int index = Array.BinarySearch(Uses, position);
            if (index < 0)
                index = ~index;
            return index < Uses.Length ? Uses[index] : int.MaxValue;
        }
    }
}
