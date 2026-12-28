using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Phase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private sealed unsafe partial class PortableFrontend
    {
#if RML_DYNAREC_DIAGNOSTICS
        private long _diagnosticCapturedBlocks, _diagnosticCapturedInstructions;
        private long _diagnosticNativeInstructions, _diagnosticOpcodeMismatches;
        private bool _diagnosticInstructionInProgress;
#endif

        private readonly record struct CapturedInstruction(
            ushort Address, byte Opcode, uint Descriptor, ushort Next, bool EndsBlock,
            bool DirectReadCandidate);

        private Dynarec.IrRegion CaptureInstructions(Dynarec.TranslationLocation key)
        {
            if (((key.Mode >> Cpu6502CompilationConstants.PhaseKeyShift) & Cpu6502CompilationConstants.ByteMask) != (uint)Phase.Opcode ||
                (key.Variant & (Cpu6502CompilationConstants.SinglePhaseVariant | Cpu6502CompilationConstants.PresentOnlyVariant)) != 0)
                return CompilePhase(key);
            CompilationOpcode[] compilation = ReferenceEquals(_metadata, PortableDecode.Cmos)
                ? PortableDecode.CmosCompilation : PortableDecode.NmosCompilation;
            int limit = Math.Max(1, _cpu._nativeBlockInstructionLimit);
            var instructions = _capture;
            instructions.Clear();
            bool directReads = (key.Variant & (Cpu6502CompilationConstants.AtomicReadVariant | Cpu6502CompilationConstants.PreciseReadVariant)) == Cpu6502CompilationConstants.AtomicReadVariant
                && _cpu.CanDeferReadCycles;
            ushort address = checked((ushort)key.Pc);
            while (instructions.Count < limit && _cpu.bus.TryReadCode(address, out byte opcode))
            {
                if (instructions.Count != 0 && _runtime!.HasEntry(new(address,
                        key.Mode, key.Variant, key.MemoryView, key.Continuation)))
                    break;
                uint descriptor = _metadata[opcode];
                CompilationOpcode definition = compilation[opcode];
                ushort next = unchecked((ushort)(address + definition.Length));
                bool stop = definition.EndsBlock;
                var instruction = new CapturedInstruction(address, opcode, descriptor, next, stop,
                    definition.DirectReadCandidate);
                if (directReads && (!CanCompileDirectRead(instruction) || _preciseReadAddresses.Contains(address)))
                {
                    if (instructions.Count != 0) break;
                    directReads = false;
                }
                instructions.Add(instruction);
                if (stop) break;
                address = next;
            }
            if (instructions.Count == 0)
                return CompilePhase(key);
            var emitter = new PhaseEmitter(key, instructions.ToArray(), _cpu._samplesReset);
            Dynarec.IrRegion block = directReads ? emitter.CompileDirectReads() : emitter.Compile();
#if RML_DYNAREC_DIAGNOSTICS
            _diagnosticCapturedBlocks++;
            _diagnosticCapturedInstructions += emitter.EmittedInstructions;
#endif
            return block;
        }
    }
}
