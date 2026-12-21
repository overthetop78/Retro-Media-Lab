using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;
using Mode = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502AddressMode;
using Op = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502Operation;
using Phase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private readonly struct CompilationOpcode(byte length, bool endsBlock, bool directReadCandidate)
    {
        internal readonly byte Length = length;
        internal readonly bool EndsBlock = endsBlock;
        internal readonly bool DirectReadCandidate = directReadCandidate;
    }

    private static class PortableDecode
    {
        internal static readonly uint[] Nmos = Create(false);
        internal static readonly uint[] Cmos = Create(true);
        internal static readonly CompilationOpcode[] NmosCompilation = CreateCompilation(Nmos);
        internal static readonly CompilationOpcode[] CmosCompilation = CreateCompilation(Cmos);

        private static CompilationOpcode[] CreateCompilation(uint[] metadata)
        {
            var table = new CompilationOpcode[Cpu6502CompilationConstants.OpcodeCount];
            for (int opcode = 0; opcode < table.Length; opcode++)
            {
                uint descriptor = metadata[opcode];
                var operation = (Op)(descriptor & Cpu6502CompilationConstants.ByteMask);
                var mode = (Mode)((descriptor >> Cpu6502CompilationConstants.MetadataModeShift) & Cpu6502CompilationConstants.ByteMask);
                byte length = mode switch
                {
                    Mode.Implied or Mode.Accumulator or Mode.NopOneCycle => Cpu6502CompilationConstants.SingleByteInstructionLength,
                    Mode.Absolute or Mode.AbsoluteX or Mode.AbsoluteY or Mode.Indirect or
                    Mode.AbsoluteIndexedIndirect or Mode.NopAbsolute => Cpu6502CompilationConstants.ThreeByteInstructionLength,
                    Mode.NopRepeatedOperand when (byte)(descriptor >> Cpu6502CompilationConstants.MetadataRepeatedShift)
                        == Cpu6502CompilationConstants.CmosLongNopRepeatedCycles => Cpu6502CompilationConstants.ThreeByteInstructionLength,
                    _ => Cpu6502CompilationConstants.TwoByteInstructionLength
                };
                bool stop = mode == Mode.Relative || operation is Op.Brk or Op.Jam or Op.Jsr
                    or Op.Jmp or Op.Rts or Op.Rti or Op.Plp or Op.Cld or Op.Sed;
                bool direct;
                if (mode == Mode.Accumulator)
                    direct = operation is Op.Asl or Op.Lsr or Op.Rol or Op.Ror;
                else if (operation is Op.Asl or Op.Lsr or Op.Rol or Op.Ror or Op.Inc or Op.Dec)
                    direct = mode is Mode.ZeroPage or Mode.ZeroPageX or Mode.Absolute or Mode.AbsoluteX;
                else if (operation == Op.Jmp)
                    direct = mode is Mode.Absolute or Mode.Indirect;
                else if (operation is Op.Rts or Op.Rti or Op.Pla or Op.Plp)
                    direct = mode == Mode.Implied;
                else if (operation == Op.Jsr)
                    direct = mode == Mode.Absolute;
                else if (operation is Op.Pha or Op.Php)
                    direct = mode == Mode.Implied;
                else if (operation is Op.Sta or Op.Stx or Op.Sty)
                    direct = mode is Mode.ZeroPage or Mode.ZeroPageX or Mode.ZeroPageY
                        or Mode.Absolute or Mode.AbsoluteX or Mode.AbsoluteY
                        or Mode.IndexedIndirect or Mode.IndirectIndexed;
                else if (mode == Mode.Relative)
                    direct = operation is Op.Bpl or Op.Bmi or Op.Bvc or Op.Bvs or Op.Bcc or Op.Bcs or Op.Bne or Op.Beq;
                else if (mode == Mode.Implied)
                    direct = operation is Op.Tax or Op.Tay or Op.Txa or Op.Tya or Op.Tsx or Op.Txs
                        or Op.Dex or Op.Dey or Op.Inx or Op.Iny or Op.Clc or Op.Sec or Op.Cli
                        or Op.Sei or Op.Clv or Op.Nop;
                else
                    direct = (mode is Mode.Immediate or Mode.ZeroPage or Mode.Absolute
                            or Mode.ZeroPageX or Mode.ZeroPageY or Mode.AbsoluteX or Mode.AbsoluteY
                            or Mode.IndexedIndirect or Mode.IndirectIndexed)
                        && (operation is Op.Ora or Op.And or Op.Eor or Op.Adc or Op.Sbc or Op.Lda
                            or Op.Ldx or Op.Ldy or Op.Cmp or Op.Cpx or Op.Cpy or Op.Bit or Op.Nop);
                table[opcode] = new(length, stop, direct);
            }
            return table;
        }


        private static uint[] Create(bool cmos)
        {
            var table = GC.AllocateArray<uint>(Cpu6502CompilationConstants.OpcodeCount, pinned: true);
            for (int opcode = 0; opcode < table.Length; opcode++)
            {
                Op operation;
                Mode mode;
                byte repeated;
                Phase first;
                if (cmos)
                {
                    CmosInstruction definition = CmosDecode.Instructions[opcode];
                    operation = definition.Operation;
                    mode = definition.Mode;
                    repeated = definition.RepeatedCycles;
                    first = definition.FirstPhase;
                }
                else
                {
                    NmosInstruction definition = NmosInstructions[opcode];
                    operation = definition.Operation;
                    mode = definition.Mode;
                    repeated = 0;
                    first = definition.FirstPhase;
                }
                table[opcode] = (byte)operation
                    | ((uint)(byte)mode << Cpu6502CompilationConstants.MetadataModeShift)
                    | ((uint)repeated << Cpu6502CompilationConstants.MetadataRepeatedShift)
                    | ((uint)(byte)first << Cpu6502CompilationConstants.MetadataPhaseShift);
            }
            return table;
        }
    }
}
