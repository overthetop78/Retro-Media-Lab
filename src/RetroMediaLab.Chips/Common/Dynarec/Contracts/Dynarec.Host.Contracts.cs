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

    internal readonly record struct HostLayoutKey(HostTarget Target,
        bool GuestFloatingEnvironment, bool UsesVectorRegisters, int OutgoingBytes,
        ExecutionTimingModel TimingModel = ExecutionTimingModel.RuntimeBudget);
}
