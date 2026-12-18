using N = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502JitConstants;
using Mode = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502AddressMode;
using Op = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502Operation;
using Phase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private static class PortableDecode
    {
        internal static readonly uint[] Nmos = Create(false);
        internal static readonly uint[] Cmos = Create(true);

        private static uint[] Create(bool cmos)
        {
            var table = GC.AllocateArray<uint>(N.OpcodeCount, pinned: true);
            for (int opcode = 0; opcode < table.Length; opcode++)
            {
                Op operation;
                Mode mode;
                byte repeated;
                if (cmos)
                {
                    CmosInstruction definition = CmosDecode.Instructions[opcode];
                    operation = definition.Operation;
                    mode = definition.Mode;
                    repeated = definition.RepeatedCycles;
                }
                else
                {
                    NmosInstruction definition = NmosInstructions[opcode];
                    operation = definition.Operation;
                    mode = definition.Mode;
                    repeated = 0;
                }
                Phase first;
                if (cmos && mode == Mode.NopOneCycle)
                    first = Phase.Opcode;
                else if (operation == Op.Brk)
                    first = Phase.BrkPadding;
                else if (!cmos && operation == Op.Jam)
                    first = Phase.JamOperand;
                else if (mode is Mode.Implied or Mode.Accumulator)
                    first = Phase.Implied;
                else if (cmos && repeated != 0)
                    first = Phase.NopRepeat;
                else
                    first = Phase.OperandLow;
                table[opcode] = (byte)operation
                    | ((uint)(byte)mode << N.MetadataModeShift)
                    | ((uint)repeated << N.MetadataRepeatedShift)
                    | ((uint)(byte)first << N.MetadataPhaseShift);
            }
            return table;
        }
    }
}
