using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    /// <summary>Value-type bus lets the JIT specialize the interpreter for this SoC.</summary>
    internal readonly partial struct CpuBus(Sh7095 owner) : ISh2Bus, ISh2NativeReadCacheBus, ISh2NativeIdleBus, ISh2NativeMappedBus, ISh2UnhandledInstructionBus, ISh2ReadWaitBus
    {
        public bool ReadWaitEnabled => owner._external is ISh2ReadWaitBus wait && wait.ReadWaitEnabled;
        public bool ShouldWaitForRead(uint address, int bytes)
            => owner._external is ISh2ReadWaitBus wait && wait.ShouldWaitForRead(address, bytes);

        public bool TryHandleUnhandledInstruction(uint instructionAddress)
        {
            bool handled = owner._external is ISh2UnhandledInstructionBus handler &&
                handler.TryHandleUnhandledInstruction(instructionAddress);
            if (owner._cpuTransition != CpuTransition.None) AbortCpuTransition();
            return handled;
        }
    }
}
