using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26JitConstants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26JitConstants;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using Arm26DynarecConstants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26DynarecConstants;
using JitApi = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend
    {
        private readonly Dictionary<JitApi.Key, uint[]> _observations = [];
        private readonly uint[] _observedWords = new uint[Arm26DynarecConstants.MaximumBlockInstructions];
        private JitApi.Key _observedKey;
        private ulong _observedNextPc;
        private int _observedCount;

        private void ClearObservations()
        {
            _observations.Clear();
            _observedCount = 0;
        }

        public JitApi.StepResult InterpretInstruction()
        {
            long before = _cpu.Cycles;
            if (!_cpu._pipelineReady)
                _cpu.RefillPipeline();
            JitApi.Key key = _cpu.ExportPortableControl();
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
            return new(checked((uint)(_cpu.Cycles - before)), JitApi.Exit.Dispatch, true);
        }

        private void Observe(JitApi.Key key, uint instruction, bool stableBanks)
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

        public JitApi.CaptureResult Capture(JitApi.Key key)
        {
            EnsureOwner();
            if (!_observations.TryGetValue(key, out uint[]? words))
                return new(JitApi.CaptureStatus.Temporary, null);
            var builder = new JitApi.Builder(key, StateBytes, floatingStatusObservable: false);
            uint cycles = 0;
            uint address = checked((uint)key.Pc);
            foreach (uint instruction in words)
            {
                EmitInstruction(builder, address, instruction,
                    (Arm26Model)(key.Mode >> Arm26JitConstants.ModelKeyShift), ref cycles);
                address = (address + Arm26Constants.WordBytes) & Arm26Constants.AddressMask;
            }
            JitApi.Destination next = LoadDestination(builder);
            JitApi.IrBlock block = builder.Finish(
                new JitApi.Terminal(JitApi.Value.None, next, next, cycles, JitApi.Exit.Dispatch),
                MemoryMarshal.AsBytes(words.AsSpan()), []);
            return new(JitApi.CaptureStatus.Ready, block);
        }
    }
}
