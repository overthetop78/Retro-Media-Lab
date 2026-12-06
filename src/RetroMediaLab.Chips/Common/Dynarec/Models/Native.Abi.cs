namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Native
{
    internal readonly record struct ArgumentLocation(int Register, int StackOffset)
    {
        internal bool IsRegister => Register >= 0;
    }

    // Describes scalar, fixed-prototype calls. Aggregate/vararg lowering belongs
    // to the client and must not be inferred from this integer-argument map.
    internal sealed class Abi(CallingConvention convention, int pointerBytes, int stackAlignment,
        int returnAddressBytes, int shadowBytes, int[] integerArguments, int[] floatingArguments,
        ulong preservedRegisters, ulong preservedVectors, int preservedVectorBits,
        bool calleePopsArguments = false, int linkRegister = -1, ulong reservedRegisters = 0)
    {
        internal CallingConvention Convention { get; } = convention;
        internal int PointerBytes { get; } = pointerBytes;
        internal int StackAlignment { get; } = stackAlignment;
        internal int ReturnAddressBytes { get; } = returnAddressBytes;
        internal int ShadowBytes { get; } = shadowBytes;
        internal ReadOnlySpan<int> IntegerArguments => integerArguments;
        internal ReadOnlySpan<int> FloatingArguments => floatingArguments;
        internal ulong PreservedRegisters { get; } = preservedRegisters;
        internal ulong PreservedVectors { get; } = preservedVectors;
        internal int PreservedVectorBits { get; } = preservedVectorBits;
        internal bool CalleePopsArguments { get; } = calleePopsArguments;
        internal int LinkRegister { get; } = linkRegister;
        internal ulong ReservedRegisters { get; } = reservedRegisters;

        internal ArgumentLocation IntegerArgument(int index)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            return index < integerArguments.Length ? new(integerArguments[index], -1)
                : new(-1, checked(ReturnAddressBytes + ShadowBytes + (index - integerArguments.Length) * PointerBytes));
        }

        internal bool IsPreserved(int register) => (uint)register < 64
            ? (PreservedRegisters & (1UL << register)) != 0 : throw new ArgumentOutOfRangeException(nameof(register));

        internal bool IsVolatile(int register) => (uint)register < 64
            ? ((PreservedRegisters | ReservedRegisters) & (1UL << register)) == 0
            : throw new ArgumentOutOfRangeException(nameof(register));

        internal int CallStackBytes(int stackArguments, int bytesAlreadyConsumed)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(stackArguments);
            ArgumentOutOfRangeException.ThrowIfNegative(bytesAlreadyConsumed);
            int payload = checked(ShadowBytes + stackArguments * PointerBytes);
            int padding = (ReturnAddressBytes - bytesAlreadyConsumed - payload) & (StackAlignment - 1);
            return checked(payload + padding);
        }
    }
}
