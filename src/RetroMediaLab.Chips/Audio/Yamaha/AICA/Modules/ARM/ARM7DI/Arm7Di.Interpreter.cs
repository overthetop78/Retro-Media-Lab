using static RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed partial class Arm7Di
{
    private void ExecuteInstruction(Span<Arm7RegisterPair> registers, ref int clockTicks)
    {
        unchecked
        {
            uint address = registers[(int)R15_ARM_NEXT].I;
            uint opcode = CPUReadMemoryQuick(address);
            registers[(int)R15_ARM_NEXT].I = address + CompilationConstants.InstructionBytes;
            clockTicks += (int)CompilationConstants.BaseCycles;

            int condition = (int)(opcode >> 28);
            if (condition != 0x0E &&
                ((ConditionMasks[condition] >> (int)(registers[(int)RN_PSR_FLAGS].I >> 28)) & 1) == 0)
                return;

            int opcode_hash = (int)(((opcode >> 16) & 0xFF0) | ((opcode >> 4) & 0x0F));
            if (opcode_hash < 0x800)
                DispatchDataAndSingleTransfer(opcode_hash, opcode, registers, ref clockTicks);
            else if (opcode_hash < 0xA00)
                DispatchMultipleTransfer(opcode_hash, opcode, registers, ref clockTicks);
            else
                DispatchBranchAndSystem(opcode_hash, opcode, registers, ref clockTicks);
        }
    }

    private void DispatchDataAndSingleTransfer(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
    {
        unchecked
        {
            switch (opcode_hash >> 8)
            {
                case 0: DispatchRegisterDataLow(opcode_hash, opcode, registers, ref clockTicks); break;
                case 1: DispatchRegisterDataHigh(opcode_hash, opcode, registers, ref clockTicks); break;
                case 2: DispatchDataImmediateLow(opcode_hash, opcode, registers, ref clockTicks); break;
                case 3: DispatchDataImmediateHigh(opcode_hash, opcode, registers, ref clockTicks); break;
                case 4: DispatchSingleImmediatePostIndexed(opcode_hash, opcode, registers, ref clockTicks); break;
                case 5: DispatchSingleImmediatePreIndexed(opcode_hash, opcode, registers, ref clockTicks); break;
                case 6: DispatchSingleRegisterPostIndexed(opcode_hash, opcode, registers, ref clockTicks); break;
                case 7: DispatchSingleRegisterPreIndexed(opcode_hash, opcode, registers, ref clockTicks); break;
                default: CPUUndefinedException(); break;
            }
        }
    }

    private void DispatchMultipleTransfer(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
    {
        unchecked
        {
            switch (opcode_hash >> 8)
            {
                case 8: DispatchMultipleTransferPostIndexed(opcode_hash, opcode, registers, ref clockTicks); break;
                case 9: DispatchMultipleTransferPreIndexed(opcode_hash, opcode, registers, ref clockTicks); break;
                default: CPUUndefinedException(); break;
            }
        }
    }

}
