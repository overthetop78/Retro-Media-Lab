using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26CompilationConstants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26CompilationConstants;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using Arm26DynarecConstants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26DynarecConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend
    {
        private Dynarec.TranslationLocation _translationLocation;
        private readonly Dictionary<Dynarec.TranslationLocation, uint[]> _observations = [];
        private readonly uint[] _observedWords = new uint[Arm26DynarecConstants.MaximumBlockInstructions];
        private Dynarec.TranslationLocation _observedKey;
        private ulong _observedNextPc;
        private int _observedCount;

        private void ClearObservations()
        {
            _observations.Clear();
            _observedCount = 0;
        }

        private void InterpretInstruction()
        {
            if (!_cpu._pipelineReady)
                _cpu.RefillPipeline();
            Dynarec.TranslationLocation key = _cpu.ExportPortableControl();
            bool stableBanks = !_cpu._deferredOperandMode.HasValue;
            bool begun = _cpu.TryBeginInstruction(out uint instruction);
            if (begun)
            {
                if (_cpu.InstructionConditionPassed(instruction))
                    _cpu.Execute(instruction);
                Observe(key, instruction, stableBanks);
            }
            else
            {
                _observedCount = 0;
            }
            _cpu.ExportPortableControl();
        }

        private void Observe(Dynarec.TranslationLocation key, uint instruction, bool stableBanks)
        {
            if (!stableBanks || !CanTranslateInstruction(instruction))
            {
                _observedCount = 0;
                return;
            }
            if (_observedCount == 0 || _observedCount == _observedWords.Length
                || key.Pc != _observedNextPc || key.Mode != _observedKey.Mode)
            {
                _observedKey = key;
                _observedCount = 0;
            }
            _observedWords[_observedCount++] = instruction;
            _observedNextPc = (key.Pc + Arm26Constants.WordBytes) & Arm26Constants.AddressMask;
            if (!_observations.ContainsKey(_observedKey)
                && _observations.Count == Arm26DynarecConstants.BlockCacheEntries)
            {
                // Cache d'observation froid : le cache de code a sa propre politique.
                _observations.Clear();
            }
            _observations[_observedKey] = _observedWords.AsSpan(0, _observedCount).ToArray();
            if (EndsObservedBlock(instruction))
                _observedCount = 0;
        }

        public Dynarec.IrRegion Translate(
            Dynarec.TranslationLocation key, Dynarec.GuestMemory memory)
        {
            EnsureOwner();
            if (key.MemoryView != 0 || key.Continuation != 0 ||
                key.Pc > Arm26Constants.AddressMask ||
                (key.Pc & (Arm26Constants.WordBytes - 1)) != 0)
                throw new InvalidOperationException(Arm26CompilationConstants.StateInvariant);

            // The pipeline is part of the translation key. Capturing it does not
            // perform another bus access or change architectural fetch timing.
            uint[] words = _observations.TryGetValue(key, out uint[]? observed)
                ? observed
                : [(uint)(key.Variant >> Arm26Constants.WordBits), (uint)key.Variant];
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
                if (EndsObservedBlock(instruction)) break;
            }
            builder.Exit(Dynarec.ExitReason.None, LoadDestination(builder));
            return builder.Finish(entry);
        }
    }
}
