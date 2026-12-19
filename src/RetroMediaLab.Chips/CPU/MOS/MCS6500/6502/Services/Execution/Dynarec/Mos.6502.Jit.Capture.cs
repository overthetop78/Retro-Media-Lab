using System.Runtime.InteropServices;
using N = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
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

        private J.IrBlock CaptureInstructions(J.Key key)
        {
            if (((key.Mode >> N.PhaseKeyShift) & N.ByteMask) != (uint)Phase.Opcode ||
                (key.Variant & (N.SinglePhaseVariant | N.PresentOnlyVariant)) != 0)
                return CompilePhase(key);
            CompilationOpcode[] compilation = ReferenceEquals(_metadata, PortableDecode.Cmos)
                ? PortableDecode.CmosCompilation : PortableDecode.NmosCompilation;
            var instructions = new List<CapturedInstruction>(N.MaximumBlockInstructions);
            ushort address = checked((ushort)key.Pc);
            while (instructions.Count < N.MaximumBlockInstructions && _cpu.bus.TryReadCode(address, out byte opcode))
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
            byte[] snapshot = new byte[instructions.Count * N.CapturedInstructionBytes];
            int offset = 0;
            foreach (var instruction in instructions)
            {
                snapshot[offset++] = (byte)instruction.Address;
                snapshot[offset++] = (byte)(instruction.Address >> N.MetadataModeShift);
                snapshot[offset++] = instruction.Opcode;
            }
            bool directReads = (key.Variant & (N.AtomicReadVariant | N.PreciseReadVariant)) == N.AtomicReadVariant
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
                snapshot = snapshot[..(count * N.CapturedInstructionBytes)];
            }
            var emitter = new PhaseEmitter(key, instructions.ToArray(), _cpu._samplesReset);
            J.IrBlock block = directReads ? emitter.CompileDirectReads(snapshot) : emitter.Compile(snapshot);
#if RML_DYNAREC_DIAGNOSTICS
            _diagnosticCapturedBlocks++;
            _diagnosticCapturedInstructions += emitter.EmittedInstructions;
#endif
            return block;
        }
    }
}
