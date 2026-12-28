using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26CompilationConstants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26CompilationConstants;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend
    {
        private Dynarec.TranslationLocation _translationLocation;

        public Dynarec.IrRegion Translate(
            Dynarec.TranslationLocation key, Dynarec.GuestMemory memory)
        {
            EnsureOwner();
            if (key.MemoryView != 0 || key.Variant != 0 || key.Continuation != 0 ||
                key.Pc != _cpu._address || key.Mode != _cpu.PortableModeKey || !_cpu._pipelineReady ||
                key.Pc > Arm26Constants.AddressMask ||
                (key.Pc & (Arm26Constants.WordBytes - 1)) != 0)
                throw new InvalidOperationException(Arm26CompilationConstants.StateInvariant);

            // The first words come from the architectural pipeline. Following words
            // are speculative only; BeginInstruction still validates each real fetch.
            ReadOnlySpan<uint> words = _cpu._pipeline;
            _translationLocation = key;
            var builder = new Dynarec.RegionBuilder(
                Identity, key, StateBytes, EmitterFields);
            int entry = builder.CreateBlock();
            builder.SelectBlock(entry);
            uint cycles = 0;
            uint address = checked((uint)key.Pc);
            for (int index = 0; index < Arm26CompilationConstants.MaximumRegionInstructions; index++)
            {
                uint instruction;
                if (index < words.Length)
                    instruction = words[index];
                else if (!_cpu.bus.TryPeekInstruction(address, _cpu.Mode == Arm26Mode.User, out instruction))
                    break;
                builder.AddDependency(new(Arm26CompilationConstants.BusSpace, address,
                    Arm26Constants.WordBytes, _generation));
                EmitInstruction(builder, address, instruction,
                    (Arm26Model)(key.Mode >> Arm26CompilationConstants.ModelKeyShift), ref cycles);
                address = (address + Arm26Constants.WordBytes) & Arm26Constants.AddressMask;
                if (EndsBlock(instruction)) break;
            }
            builder.Exit(Dynarec.ExitReason.None, LoadDestination(builder));
            return builder.Finish(entry);
        }
    }
}
