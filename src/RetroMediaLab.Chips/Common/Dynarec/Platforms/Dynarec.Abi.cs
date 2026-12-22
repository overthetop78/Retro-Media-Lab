using System;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal readonly record struct HostTarget(HostArchitecture Architecture, HostSystem System)
    {
        internal static HostTarget Current
        {
            get
            {
                HostSystem system = OperatingSystem.IsWindows() ? HostSystem.Windows
                    : OperatingSystem.IsLinux() ? HostSystem.Linux
                    : OperatingSystem.IsMacOS() ? HostSystem.MacOS
                    : throw Errors.Create(ErrorCode.Target);
                HostArchitecture architecture = RuntimeInformation.ProcessArchitecture switch
                {
                    global::System.Runtime.InteropServices.Architecture.X86 => HostArchitecture.X86,
                    global::System.Runtime.InteropServices.Architecture.X64 => HostArchitecture.X64,
                    global::System.Runtime.InteropServices.Architecture.Arm64 => HostArchitecture.Arm64,
                    _ => throw Errors.Create(ErrorCode.Target)
                };
                if (architecture == HostArchitecture.X86 && system == HostSystem.MacOS)
                    throw Errors.Create(ErrorCode.Target);
                return new(architecture, system);
            }
        }
    }

    internal readonly record struct ArgumentLocation(
        int Register, bool Vector, int StackOffset, int Bytes);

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
                    PointerBytes = 8;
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
                int register = -1;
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
                    locations[i] = new(register, floating, -1, bytes);
                    continue;
                }
                int alignment = darwinArm64 ? bytes : PointerBytes;
                int occupied = darwinArm64 ? bytes : Align(bytes, PointerBytes);
                stack = Align(stack, alignment);
                locations[i] = new(-1, false, checked(ReturnAddressBytes + stack), bytes);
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

    internal readonly record struct HostLayoutKey(HostTarget Target,
        bool GuestFloatingEnvironment, bool UsesVectorRegisters, int OutgoingBytes,
        ExecutionTimingModel TimingModel = ExecutionTimingModel.RuntimeBudget);

    internal sealed class HostLayout
    {
        internal HostTarget Target { get; }
        internal HostLayoutKey Key => new(Target, GuestFloatingEnvironment, UsesVectorRegisters, OutgoingBytes, TimingModel);
        internal ExecutionTimingModel TimingModel { get; }
        internal HostAbi Abi { get; }
        internal int Context { get; }
        internal int Spills { get; }
        internal int State { get; }
        internal int Budget { get; }
        internal int Executed { get; }
        internal int Memory { get; }
        internal ulong ReservedGeneral { get; }
        internal ulong ReservedVector => Limits.VectorScratchMask;
        internal int OutgoingBytes { get; }
        internal bool GuestFloatingEnvironment { get; }
        internal bool UsesVectorRegisters { get; }

        internal HostLayout(HostTarget target, bool guestFloatingEnvironment,
            bool usesVectorRegisters, int outgoingBytes = 0,
            ExecutionTimingModel timingModel = ExecutionTimingModel.RuntimeBudget)
        {
            if (!Enum.IsDefined(timingModel)) throw Errors.Create(ErrorCode.Layout);
            TimingModel = timingModel;
            Target = target;
            Abi = new HostAbi(target);
            if (outgoingBytes < 0) throw Errors.Create(ErrorCode.Layout);
            OutgoingBytes = HostAbi.Align(Math.Max(Abi.ShadowBytes, outgoingBytes), Limits.StackAlignment);
            GuestFloatingEnvironment = guestFloatingEnvironment;
            UsesVectorRegisters = usesVectorRegisters;
            (Context, Spills, State, Budget, Executed, Memory) = target.Architecture switch
            {
                HostArchitecture.X86 => (Limits.X86Context, Limits.X86Spills, Limits.X86State, Limits.X86Budget, Limits.NoIndex, Limits.NoIndex),
                HostArchitecture.X64 => (Limits.X64Context, Limits.X64Spills, Limits.X64State, Limits.X64Budget, Limits.X64Executed, Limits.X64Memory),
                HostArchitecture.Arm64 => (Limits.Arm64Context, Limits.Arm64Spills, Limits.Arm64State, Limits.Arm64Budget, Limits.Arm64Executed, Limits.Arm64Memory),
                _ => throw Errors.Create(ErrorCode.Target)
            };
            ulong reserved = target.Architecture == HostArchitecture.Arm64
                ? (1UL << Limits.Arm64PlatformRegister) | (1UL << Limits.Arm64FrameRegister) | (1UL << Limits.Arm64LinkRegister) | (1UL << Limits.Arm64StackRegister)
                : (1UL << Limits.X86StackRegister) |
                    (target.Architecture == HostArchitecture.X86 ? 1UL << Limits.X86FrameRegister : 0);
            reserved |= target.Architecture == HostArchitecture.Arm64
                ? (1UL << ArmEncoding.Scratch) | (1UL << ArmEncoding.SecondScratch) | (1UL << ArmEncoding.ThirdScratch)
                : (1UL << IntelRegisters.Accumulator) | (1UL << IntelRegisters.Count);
            ulong selected = 0;
            foreach (int register in new[] { Context, Spills, State, Budget, Executed, Memory })
            {
                if (register < 0) continue;
                ulong bit = 1UL << register;
                if ((selected & bit) != 0 || (Abi.GeneralSaveMask & bit) == 0)
                    throw Errors.Create(ErrorCode.Layout);
                selected |= bit;
            }
            ReservedGeneral = reserved | selected;
        }
    }

}
