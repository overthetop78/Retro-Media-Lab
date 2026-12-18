using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using N = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26JitConstants;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using D = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26DynarecConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend
    {
        private readonly Dictionary<J.Key, uint[]> _observations = [];
        private readonly uint[] _observedWords = new uint[D.MaximumBlockInstructions];
        private J.Key _observedKey;
        private ulong _observedNextPc;
        private int _observedCount;

        private void ClearObservations()
        {
            _observations.Clear();
            _observedCount = 0;
        }

        public J.StepResult InterpretInstruction()
        {
            long before = _cpu.Cycles;
            if (!_cpu._pipelineReady)
                _cpu.RefillPipeline();
            J.Key key = _cpu.ExportPortableControl();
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
            return new(checked((uint)(_cpu.Cycles - before)), J.Exit.Dispatch, true);
        }

        private void Observe(J.Key key, uint instruction, bool stableBanks)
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
            _observedNextPc = (key.Pc + C.WordBytes) & C.AddressMask;
            if (!_observations.ContainsKey(_observedKey)
                && _observations.Count == D.BlockCacheEntries)
            {
                // Cache d'observation froid : le cache de code a sa propre politique.
                _observations.Clear();
            }
            _observations[_observedKey] = _observedWords.AsSpan(0, _observedCount).ToArray();
            if (EndsObservedBlock(instruction))
                _observedCount = 0;
        }

        public J.CaptureResult Capture(J.Key key)
        {
            EnsureOwner();
            if (!_observations.TryGetValue(key, out uint[]? words))
                return new(J.CaptureStatus.Temporary, null);
            var builder = new J.Builder(key, StateBytes, floatingStatusObservable: false);
            uint cycles = 0;
            uint address = checked((uint)key.Pc);
            foreach (uint instruction in words)
            {
                EmitInstruction(builder, address, instruction,
                    (Arm26Model)(key.Mode >> N.ModelKeyShift), ref cycles);
                address = (address + C.WordBytes) & C.AddressMask;
            }
            J.Destination next = LoadDestination(builder);
            J.IrBlock block = builder.Finish(
                new J.Terminal(J.Value.None, next, next, cycles, J.Exit.Dispatch),
                MemoryMarshal.AsBytes(words.AsSpan()), []);
            return new(J.CaptureStatus.Ready, block);
        }
    }
}
