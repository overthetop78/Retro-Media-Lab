using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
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

        internal HostLayout(HostAbi abi, bool guestFloatingEnvironment,
            bool usesVectorRegisters, int outgoingBytes = 0,
            ExecutionTimingModel timingModel = ExecutionTimingModel.RuntimeBudget)
        {
            ArgumentNullException.ThrowIfNull(abi);
            HostTarget target = abi.Target;
            if (!Enum.IsDefined(timingModel)) throw Errors.Create(ErrorCode.Layout);
            TimingModel = timingModel;
            Target = target;
            Abi = abi;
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
