using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class HostAbi
    {
        private readonly int[] _integerArguments;
        private readonly int[] _vectorArguments;
        private readonly int[] _savedGeneral;
        private readonly int[] _savedVectors;
        internal HostTarget Target { get; }
        internal int PointerBytes { get; }
        internal int StackAlignment { get; }
        internal int ReturnAddressBytes { get; }
        internal int ShadowBytes { get; }
        internal int PreservedVectorBytes { get; }
        internal ReadOnlySpan<int> SavedGeneral => _savedGeneral;
        internal ReadOnlySpan<int> SavedVectors => _savedVectors;
        internal ulong GeneralSaveMask { get; }
        internal ulong VectorSaveMask { get; }

        internal HostAbi(HostTarget target)
        {
            if (!Enum.IsDefined(target.Architecture) || !Enum.IsDefined(target.System))
                throw Errors.Create(ErrorCode.Target);
            Target = target;
            StackAlignment = Limits.StackAlignment;
            switch (target.Architecture)
            {
                case HostArchitecture.X86:
                    if (target.System == HostSystem.MacOS)
                        throw Errors.Create(ErrorCode.Target);
                    PointerBytes = Limits.Pointer32;
                    ReturnAddressBytes = Limits.Pointer32;
                    ShadowBytes = 0;
                    _integerArguments = [];
                    _vectorArguments = [];
                    _savedGeneral = AbiRegisters.X86Saved.ToArray();
                    _savedVectors = [];
                    PreservedVectorBytes = 0;
                    break;
                case HostArchitecture.X64:
                    PointerBytes = Limits.Pointer64;
                    ReturnAddressBytes = Limits.Pointer64;
                    bool windows = target.System == HostSystem.Windows;
                    ShadowBytes = windows ? Limits.WindowsX64ShadowBytes : 0;
                    _integerArguments = (windows ? AbiRegisters.WindowsX64Arguments : AbiRegisters.SysVX64Arguments).ToArray();
                    _vectorArguments = (windows ? AbiRegisters.FirstFour : AbiRegisters.FirstEight).ToArray();
                    _savedGeneral = (windows ? AbiRegisters.WindowsX64Saved : AbiRegisters.SysVX64Saved).ToArray();
                    _savedVectors = windows ? AbiRegisters.WindowsX64Vectors.ToArray() : [];
                    PreservedVectorBytes = windows ? Limits.X64PreservedVectorBytes : 0;
                    break;
                case HostArchitecture.Arm64:
                    PointerBytes = Limits.Pointer64;
                    ReturnAddressBytes = 0;
                    ShadowBytes = 0;
                    _integerArguments = AbiRegisters.FirstEight.ToArray();
                    _vectorArguments = AbiRegisters.FirstEight.ToArray();
                    _savedGeneral = AbiRegisters.Arm64Saved.ToArray();
                    _savedVectors = AbiRegisters.Arm64SavedVectors.ToArray();
                    PreservedVectorBytes = Limits.Arm64PreservedVectorBytes;
                    break;
                default:
                    throw Errors.Create(ErrorCode.Target);
            }
            GeneralSaveMask = Mask(_savedGeneral);
            VectorSaveMask = Mask(_savedVectors);
        }

        internal ArgumentLocation[] Layout(ReadOnlySpan<DataType> arguments)
        {
            var locations = new ArgumentLocation[arguments.Length];
            int integer = 0, vector = 0, stack = ShadowBytes;
            bool windowsX64 = Target.Architecture == HostArchitecture.X64 &&
                Target.System == HostSystem.Windows;
            bool darwinArm64 = Target.Architecture == HostArchitecture.Arm64 &&
                Target.System == HostSystem.MacOS;
            for (int i = 0; i < arguments.Length; i++)
            {
                DataType type = arguments[i];
                if (type == DataType.V128)
                    throw Errors.Create(ErrorCode.Service);
                int bytes = Bytes(type);
                bool floating = type is DataType.F32 or DataType.F64;
                int register = Limits.NoIndex;
                if (windowsX64)
                {
                    if (i < _integerArguments.Length)
                        register = floating ? _vectorArguments[i] : _integerArguments[i];
                }
                else if (Target.Architecture != HostArchitecture.X86)
                {
                    if (floating && vector < _vectorArguments.Length)
                        register = _vectorArguments[vector++];
                    else if (!floating && integer < _integerArguments.Length)
                        register = _integerArguments[integer++];
                }
                if (register >= 0)
                {
                    locations[i] = new(register, floating, Limits.NoIndex, bytes);
                    continue;
                }
                int alignment = darwinArm64 ? bytes : PointerBytes;
                int occupied = darwinArm64 ? bytes : Align(bytes, PointerBytes);
                stack = Align(stack, alignment);
                locations[i] = new(Limits.NoIndex, false, checked(ReturnAddressBytes + stack), bytes);
                stack = checked(stack + occupied);
            }
            return locations;
        }

        internal int CallFrameBytes(int payloadBytes, int alreadyPushed)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(payloadBytes);
            ArgumentOutOfRangeException.ThrowIfNegative(alreadyPushed);
            int payload = Math.Max(payloadBytes, ShadowBytes);
            int padding = (int)((-(long)ReturnAddressBytes - alreadyPushed - payload)
                & (StackAlignment - 1));
            return checked(payload + padding);
        }

        internal static int Align(int value, int alignment)
        {
            if (value < 0 || alignment <= 0 || (alignment & (alignment - 1)) != 0)
                throw Errors.Create(ErrorCode.Layout);
            return checked(value + alignment - 1) & -alignment;
        }

        private static ulong Mask(ReadOnlySpan<int> registers)
        {
            ulong mask = 0;
            foreach (int register in registers) mask |= 1UL << register;
            return mask;
        }
    }
}
