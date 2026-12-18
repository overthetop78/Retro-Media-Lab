using System.Numerics;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Native
{
    internal readonly record struct ArgumentLocation(int Register, int StackOffset)
    {
        internal bool IsRegister => Register >= 0;
    }

    internal enum ScalarArgument : byte
    {
        Unsigned8, Signed8, Unsigned16, Signed16, Int32, Int64, Pointer, Float32, Float64
    }
    internal enum ArgumentExtension : byte { None, Zero32, Sign32 }
    internal readonly record struct TypedArgumentLocation(
        int Register, bool VectorRegister, int StackOffset, int Bytes, ArgumentExtension Extension);
    internal sealed record SignatureLayout(TypedArgumentLocation[] Arguments, int StackBytes);

    internal sealed class Abi
    {
        private readonly int[] _integerArguments;
        private readonly int[] _floatingArguments;
        internal CallingConvention Convention { get; }
        internal int PointerBytes { get; }
        internal int StackAlignment { get; }
        internal int ReturnAddressBytes { get; }
        internal int ShadowBytes { get; }
        internal ReadOnlySpan<int> IntegerArguments => _integerArguments;
        internal ReadOnlySpan<int> FloatingArguments => _floatingArguments;
        internal ulong PreservedRegisters { get; }
        internal ulong PreservedVectors { get; }
        internal int PreservedVectorBits { get; }
        internal bool CalleePopsArguments { get; }
        internal int LinkRegister { get; }
        internal ulong ReservedRegisters { get; }

        internal Abi(CallingConvention convention, int pointerBytes, int stackAlignment,
            int returnAddressBytes, int shadowBytes, int[] integerArguments, int[] floatingArguments,
            ulong preservedRegisters, ulong preservedVectors, int preservedVectorBits,
            bool calleePopsArguments = false, int linkRegister = -1, ulong reservedRegisters = 0)
        {
            if (pointerBytes is not (4 or 8) || stackAlignment <= 0 ||
                !BitOperations.IsPow2((uint)stackAlignment) || returnAddressBytes < 0 || shadowBytes < 0)
                throw new ArgumentException(AbiErrors.Description);
            Convention = convention;
            PointerBytes = pointerBytes;
            StackAlignment = stackAlignment;
            ReturnAddressBytes = returnAddressBytes;
            ShadowBytes = shadowBytes;
            _integerArguments = (int[])integerArguments.Clone();
            _floatingArguments = (int[])floatingArguments.Clone();
            PreservedRegisters = preservedRegisters;
            PreservedVectors = preservedVectors;
            PreservedVectorBits = preservedVectorBits;
            CalleePopsArguments = calleePopsArguments;
            LinkRegister = linkRegister;
            ReservedRegisters = reservedRegisters;
        }

        // Existing callers use this method only for pointer-sized integer arguments.
        internal ArgumentLocation IntegerArgument(int index)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            return index < _integerArguments.Length
                ? new(_integerArguments[index], -1)
                : new(-1, checked(ReturnAddressBytes + ShadowBytes +
                    (index - _integerArguments.Length) * PointerBytes));
        }

        internal bool IsPreserved(int register)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(register);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(register, 64);
            return (PreservedRegisters & (1UL << register)) != 0;
        }

        internal bool IsVolatile(int register)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(register);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(register, 64);
            return ((PreservedRegisters | ReservedRegisters) & (1UL << register)) == 0;
        }

        internal int CallStackBytes(int stackArguments, int bytesAlreadyConsumed)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(stackArguments);
            return CallStackBytesForPayload(checked(ShadowBytes + stackArguments * PointerBytes),
                bytesAlreadyConsumed);
        }

        internal int CallStackBytesForPayload(int payloadBytes, int bytesAlreadyConsumed)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(payloadBytes);
            ArgumentOutOfRangeException.ThrowIfNegative(bytesAlreadyConsumed);
            // Entry SP = aligned caller SP - pushed return address.
            int padding = (int)((-(long)ReturnAddressBytes - bytesAlreadyConsumed - payloadBytes)
                & (StackAlignment - 1));
            return checked(payloadBytes + padding);
        }

        internal SignatureLayout Layout(ReadOnlySpan<ScalarArgument> arguments)
        {
            var locations = new TypedArgumentLocation[arguments.Length];
            int integerIndex = 0, vectorIndex = 0, stack = ShadowBytes;
            bool windowsX64 = Convention == CallingConvention.WindowsX64;
            bool x86 = PointerBytes == sizeof(uint);
            bool darwinArm64 = Convention == CallingConvention.MacOSArm64;
            for (int i = 0; i < arguments.Length; i++)
            {
                ScalarArgument argument = arguments[i];
                bool floating = argument is ScalarArgument.Float32 or ScalarArgument.Float64;
                int size = argument switch
                {
                    ScalarArgument.Unsigned8 or ScalarArgument.Signed8 => sizeof(byte),
                    ScalarArgument.Unsigned16 or ScalarArgument.Signed16 => sizeof(ushort),
                    ScalarArgument.Int32 or ScalarArgument.Float32 => sizeof(uint),
                    ScalarArgument.Int64 or ScalarArgument.Float64 => sizeof(ulong),
                    ScalarArgument.Pointer => PointerBytes,
                    _ => throw new ArgumentOutOfRangeException(nameof(arguments))
                };
                ArgumentExtension extension = argument switch
                {
                    ScalarArgument.Unsigned8 or ScalarArgument.Unsigned16 => ArgumentExtension.Zero32,
                    ScalarArgument.Signed8 or ScalarArgument.Signed16 => ArgumentExtension.Sign32,
                    _ => ArgumentExtension.None
                };
                int register = -1;
                if (!x86)
                {
                    if (windowsX64)
                    {
                        if (i < _integerArguments.Length)
                            register = floating ? _floatingArguments[i] : _integerArguments[i];
                    }
                    else if (floating)
                    {
                        if (vectorIndex < _floatingArguments.Length)
                            register = _floatingArguments[vectorIndex++];
                    }
                    else if (integerIndex < _integerArguments.Length)
                        register = _integerArguments[integerIndex++];
                }
                if (register >= 0)
                {
                    locations[i] = new(register, floating, -1, size, extension);
                    continue;
                }
                int alignment = darwinArm64 ? size : x86 ? sizeof(uint) : PointerBytes;
                int occupied = darwinArm64 ? size : Align(size, x86 ? sizeof(uint) : PointerBytes);
                stack = Align(stack, alignment);
                locations[i] = new(-1, false, checked(ReturnAddressBytes + stack), size, extension);
                stack = checked(stack + occupied);
            }
            return new(locations, Align(stack, PointerBytes));
        }

        private static int Align(int value, int alignment)
            => checked((value + alignment - 1) & -alignment);
    }

    internal static class AbiErrors
    {
        internal const string Description = "Invalid native ABI description.";
        internal const string Platform = "No native backend is available for this process ABI.";
    }
}
