using System.Runtime.InteropServices;
using Cpu6502JitConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502JitConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Op = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502Operation;
using Mode = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502AddressMode;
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
        private readonly HashSet<ushort> _instructionBlockStarts = [];

        private readonly record struct CapturedInstruction(
            ushort Address, byte Opcode, uint Descriptor, ushort Next, bool EndsBlock,
            bool DirectReadCandidate);

        private Dynarec.IrBlock CaptureInstructions(Dynarec.Key key)
        {
            if (((key.Mode >> Cpu6502JitConstants.PhaseKeyShift) & Cpu6502JitConstants.ByteMask) != (uint)Phase.Opcode ||
                (key.Variant & (Cpu6502JitConstants.SinglePhaseVariant | Cpu6502JitConstants.PresentOnlyVariant)) != 0)
                return CompilePhase(key);
            CompilationOpcode[] compilation = ReferenceEquals(_metadata, PortableDecode.Cmos)
                ? PortableDecode.CmosCompilation : PortableDecode.NmosCompilation;
            var instructions = new List<CapturedInstruction>(Cpu6502JitConstants.MaximumBlockInstructions);
            ushort address = checked((ushort)key.Pc);
            while (instructions.Count < Cpu6502JitConstants.MaximumBlockInstructions && _cpu.bus.TryReadCode(address, out byte opcode))
            {
                if (instructions.Count != 0 && _instructionBlockStarts.Contains(address))
                    break;
                uint descriptor = _metadata[opcode];
                CompilationOpcode definition = compilation[opcode];
                ushort next = unchecked((ushort)(address + definition.Length));
                bool stop = definition.EndsBlock;
                instructions.Add(new(address, opcode, descriptor, next, stop,
                    definition.DirectReadCandidate));
                if (stop) break;
                address = next;
            }
            if (instructions.Count == 0)
                return CompilePhase(key);
            _instructionBlockStarts.Add(checked((ushort)key.Pc));
            byte[] snapshot = new byte[instructions.Count * Cpu6502JitConstants.CapturedInstructionBytes];
            int offset = 0;
            foreach (var instruction in instructions)
            {
                snapshot[offset++] = (byte)instruction.Address;
                snapshot[offset++] = (byte)(instruction.Address >> Cpu6502JitConstants.MetadataModeShift);
                snapshot[offset++] = instruction.Opcode;
            }
            bool directReads = (key.Variant & (Cpu6502JitConstants.AtomicReadVariant | Cpu6502JitConstants.PreciseReadVariant)) == Cpu6502JitConstants.AtomicReadVariant
                && _cpu.CanDeferReadCycles && !_preciseReadAddresses.Contains(checked((ushort)key.Pc))
                && CanCompileDirectRead(instructions[0]);
            if (directReads)
            {
                int count = 0;
                while (count < instructions.Count
                    && CanCompileDirectRead(instructions[count])
                    && !_preciseReadAddresses.Contains(instructions[count].Address))
                {
                    count++;
                }
                if (count < instructions.Count)
                    instructions.RemoveRange(count, instructions.Count - count);
                snapshot = snapshot[..(count * Cpu6502JitConstants.CapturedInstructionBytes)];
            }
            var emitter = new PhaseEmitter(key, instructions.ToArray(), _cpu._samplesReset);
            Dynarec.IrBlock block = directReads ? emitter.CompileDirectReads(snapshot) : emitter.Compile(snapshot);
#if RML_DYNAREC_DIAGNOSTICS
            _diagnosticCapturedBlocks++;
            _diagnosticCapturedInstructions += emitter.EmittedInstructions;
#endif
            return block;
        }
    }
}
