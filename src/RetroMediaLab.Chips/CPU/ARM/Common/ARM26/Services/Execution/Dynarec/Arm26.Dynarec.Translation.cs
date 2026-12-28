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

            // La compilation consomme le pipeline en place. Chaque mot est vérifié avant
            // son exécution, sans relire un bus ni modifier l'état de la prélecture.
            ReadOnlySpan<uint> words = _cpu._pipeline;
            _translationLocation = key;
            var builder = new Dynarec.RegionBuilder(
                Identity, key, StateBytes, EmitterFields);
            int entry = builder.CreateBlock();
            builder.SelectBlock(entry);
            uint cycles = 0;
            uint address = checked((uint)key.Pc);
            foreach (uint instruction in words)
            {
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
