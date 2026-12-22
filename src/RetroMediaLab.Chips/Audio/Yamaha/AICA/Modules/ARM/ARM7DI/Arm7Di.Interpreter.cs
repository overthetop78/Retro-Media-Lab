#define ARM7_CPU_READ_MEMORY_QUICK
using System.Numerics;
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
            registers[(int)R15_ARM_NEXT].I = address + 4;
            clockTicks += 6;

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

    private uint ShiftImmediate(uint operand, int type, int shift, bool carryIn, out bool carry)
    {
        if (shift == 0)
        {
            switch (type)
            {
                case 0:
                    carry = carryIn;
                    return operand;
                case 1:
                    carry = (int)operand < 0;
                    return 0;
                case 2:
                    carry = (int)operand < 0;
                    return carry ? uint.MaxValue : 0;
                default:
                    carry = (operand & 1) != 0;
                    return (operand >> 1) | (carryIn ? 0x80000000u : 0u);
            }
        }

        carry = ((operand >> (type == 0 ? 32 - shift : shift - 1)) & 1) != 0;
        return type switch
        {
            0 => operand << shift,
            1 => operand >> shift,
            2 => (uint)((int)operand >> shift),
            _ => BitOperations.RotateRight(operand, shift)
        };
    }

    private uint ShiftRegister(uint operand, int type, int shift, bool carryIn, out bool carry)
    {
        if (shift == 0)
        {
                carry = carryIn;
            return operand;
        }

        if (shift < 32)
            return ShiftImmediate(operand, type, shift, carryIn, out carry);

        switch (type)
        {
            case 0:
                carry = shift == 32 && (operand & 1) != 0;
                return 0;
            case 1:
                carry = shift == 32 && (int)operand < 0;
                return 0;
            case 2:
                carry = (int)operand < 0;
                return carry ? uint.MaxValue : 0;
            default:
                uint rotated = BitOperations.RotateRight(operand, shift);
                carry = (int)rotated < 0;
                return rotated;
        }
    }

    private void DispatchDataAndSingleTransfer(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
    {
        unchecked
        {
#if BKPT_SUPPORT
            if (opcode_hash is 0x127 or 0x7ff)
            {
                registers[15].I -= (uint)4;
                ArmNextPC -= (uint)4;
                Arm7Debugger.Signal(5, (int)((opcode & 0x0f) | ((opcode >> 4) & 0xfff0)));
                return;
            }
#endif
            switch (opcode_hash >> 8)
            {
                case 0: DispatchDataAndSingleTransferGroup0(opcode_hash, opcode, registers, ref clockTicks); break;
                case 1: DispatchDataAndSingleTransferGroup1(opcode_hash, opcode, registers, ref clockTicks); break;
                case 2: DispatchDataAndSingleTransferGroup2(opcode_hash, opcode, registers, ref clockTicks); break;
                case 3: DispatchDataAndSingleTransferGroup3(opcode_hash, opcode, registers, ref clockTicks); break;
                case 4: DispatchDataAndSingleTransferGroup4(opcode_hash, opcode, registers, ref clockTicks); break;
                case 5: DispatchDataAndSingleTransferGroup5(opcode_hash, opcode, registers, ref clockTicks); break;
                case 6: DispatchDataAndSingleTransferGroup6(opcode_hash, opcode, registers, ref clockTicks); break;
                case 7: DispatchDataAndSingleTransferGroup7(opcode_hash, opcode, registers, ref clockTicks); break;
                default: UndefinedDispatchOpcode(opcode); break;
            }
        }
    }

    private void DispatchDataAndSingleTransferGroup0(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
    {
        unchecked
        {
            switch (opcode_hash)
            {
                    case 0x000:
                    case 0x008:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                        }
                    }
                    break;
                    case 0x002:
                    case 0x00a:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                        }
                    }
                    break;
                    case 0x004:
                    case 0x00c:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                        }
                    }
                    break;
                    case 0x006:
                    case 0x00e:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                        }
                    }
                    break;
                    case 0x001:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                        }
                    }
                    break;
                    case 0x003:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                        }
                    }
                    break;
                    case 0x005:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                        }
                    }
                    break;
                    case 0x007:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                        }
                    }
                    break;
                    case 0x010:
                    case 0x018:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x012:
                    case 0x01a:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x014:
                    case 0x01c:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x016:
                    case 0x01e:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x011:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x013:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x015:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x017:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x009:
                    {

                        int dest = (int)((opcode >> 16) & 0x0F);
                        int mult = (int)((opcode & 0x0F));
                        uint rs = (uint)(registers[(int)((opcode >> 8) & 0x0F)].I);
                        registers[(int)(dest)].I = (uint)(registers[(int)(mult)].I * rs);
                        if (((int)rs)<0)
                        rs = ~rs;
                        if ((rs & 0xFFFFFF00) == 0)
                        clockTicks += 2;
                        else if ((rs & 0xFFFF0000) == 0)
                        clockTicks += 3;
                        else if ((rs & 0xFF000000) == 0)
                        clockTicks += 4;
                        else
                        clockTicks += 5;
                    }
                    break;
                    case 0x019:
                    {

                        int dest = (int)((opcode >> 16) & 0x0F);
                        int mult = (int)((opcode & 0x0F));
                        uint rs = (uint)(registers[(int)((opcode >> 8) & 0x0F)].I);
                        registers[(int)(dest)].I = (uint)(registers[(int)(mult)].I * rs);
                        registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                        registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                        if (((int)rs)<0)
                        rs = ~rs;
                        if ((rs & 0xFFFFFF00) == 0)
                        clockTicks += 2;
                        else if ((rs & 0xFFFF0000) == 0)
                        clockTicks += 3;
                        else if ((rs & 0xFF000000) == 0)
                        clockTicks += 4;
                        else
                        clockTicks += 5;
                    }
                    break;

                    case 0x01d:
                    case 0x03d:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        int offset = (int)(registers[(int)(opcode & 0x0F)].I);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                        registers[(int)(dest)].I = (uint)((sbyte)CPUReadByte(address));
                        if (dest != baseRegister)
                        {
                            address -= (uint)(offset);
                            registers[(int)(baseRegister)].I = (uint)(address);
                        }
                    }
                    break;
                    case 0x05d:
                    case 0x07d:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        int offset = (int)((opcode & 0x0F) | ((opcode >> 4) & 0xF0));
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                        registers[(int)(dest)].I = (uint)((sbyte)CPUReadByte(address));
                        if (dest != baseRegister)
                        {
                            address -= (uint)(offset);
                            registers[(int)(baseRegister)].I = (uint)(address);
                        }
                    }
                    break;
                    case 0x09d:
                    case 0x0bd:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        int offset = (int)(registers[(int)(opcode & 0x0F)].I);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                        registers[(int)(dest)].I = (uint)((sbyte)CPUReadByte(address));
                        if (dest != baseRegister)
                        {
                            address += (uint)(offset);
                            registers[(int)(baseRegister)].I = (uint)(address);
                        }
                    }
                    break;
                    case 0x0dd:
                    case 0x0fd:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        int offset = (int)((opcode & 0x0F) | ((opcode >> 4) & 0xF0));
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                        registers[(int)(dest)].I = (uint)((sbyte)CPUReadByte(address));
                        if (dest != baseRegister)
                        {
                            address += (uint)(offset);
                            registers[(int)(baseRegister)].I = (uint)(address);
                        }
                    }
                    break;
                    case 0x01f:
                    case 0x03f:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        int offset = (int)(registers[(int)(opcode & 0x0F)].I);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                        registers[(int)(dest)].I = (uint)((short)CPUReadHalfWordSigned(address));
                        if (dest != baseRegister)
                        {
                            address -= (uint)(offset);
                            registers[(int)(baseRegister)].I = (uint)(address);
                        }
                    }
                    break;
                    case 0x05f:
                    case 0x07f:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        int offset = (int)((opcode & 0x0F) | ((opcode >> 4) & 0xF0));
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                        registers[(int)(dest)].I = (uint)((short)CPUReadHalfWordSigned(address));
                        if (dest != baseRegister)
                        {
                            address -= (uint)(offset);
                            registers[(int)(baseRegister)].I = (uint)(address);
                        }
                    }
                    break;
                    case 0x09f:
                    case 0x0bf:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        int offset = (int)(registers[(int)(opcode & 0x0F)].I);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                        registers[(int)(dest)].I = (uint)((short)CPUReadHalfWordSigned(address));
                        if (dest != baseRegister)
                        {
                            address += (uint)(offset);
                            registers[(int)(baseRegister)].I = (uint)(address);
                        }
                    }
                    break;
                    case 0x0df:
                    case 0x0ff:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        int offset = (int)((opcode & 0x0F) | ((opcode >> 4) & 0xF0));
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                        registers[(int)(dest)].I = (uint)((short)CPUReadHalfWordSigned(address));
                        if (dest != baseRegister)
                        {
                            address += (uint)(offset);
                            registers[(int)(baseRegister)].I = (uint)(address);
                        }
                    }
                    break;
                    case 0x020:
                    case 0x028:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);
                        }
                    }
                    break;
                    case 0x022:
                    case 0x02a:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);
                        }
                    }
                    break;
                    case 0x024:
                    case 0x02c:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);
                        }
                    }
                    break;
                    case 0x026:
                    case 0x02e:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);
                        }
                    }
                    break;
                    case 0x021:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);
                        }
                    }
                    break;
                    case 0x023:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);
                        }
                    }
                    break;
                    case 0x025:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);
                        }
                    }
                    break;
                    case 0x027:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);
                        }
                    }
                    break;
                    case 0x030:
                    case 0x038:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x032:
                    case 0x03a:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x034:
                    case 0x03c:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x036:
                    case 0x03e:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x031:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x033:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x035:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x037:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x029:
                    {

                        int dest = (int)((opcode >> 16) & 0x0F);
                        int mult = (int)((opcode & 0x0F));
                        uint rs = (uint)(registers[(int)((opcode >> 8) & 0x0F)].I);
                        registers[(int)(dest)].I = (uint)(registers[(int)(mult)].I * rs + registers[(int)((opcode>>12)&0x0f)].I);
                        if (((int)rs)<0)
                        rs = ~rs;
                        if ((rs & 0xFFFFFF00) == 0)
                        clockTicks += 3;
                        else if ((rs & 0xFFFF0000) == 0)
                        clockTicks += 4;
                        else if ((rs & 0xFF000000) == 0)
                        clockTicks += 5;
                        else
                        clockTicks += 6;
                    }
                    break;
                    case 0x039:
                    {

                        int dest = (int)((opcode >> 16) & 0x0F);
                        int mult = (int)((opcode & 0x0F));
                        uint rs = (uint)(registers[(int)((opcode >> 8) & 0x0F)].I);
                        registers[(int)(dest)].I = (uint)(registers[(int)(mult)].I * rs + registers[(int)((opcode>>12)&0x0f)].I);
                        registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                        registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                        if (((int)rs)<0)
                        rs = ~rs;
                        if ((rs & 0xFFFFFF00) == 0)
                        clockTicks += 3;
                        else if ((rs & 0xFFFF0000) == 0)
                        clockTicks += 4;
                        else if ((rs & 0xFF000000) == 0)
                        clockTicks += 5;
                        else
                        clockTicks += 6;
                    }
                    break;

                    case 0x040:
                    case 0x048:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }
                        }
                    }
                    break;
                    case 0x042:
                    case 0x04a:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }
                        }
                    }
                    break;
                    case 0x044:
                    case 0x04c:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }
                        }
                    }
                    break;
                    case 0x046:
                    case 0x04e:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }
                        }
                    }
                    break;
                    case 0x041:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }
                        }
                    }
                    break;
                    case 0x043:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }
                        }
                    }
                    break;
                    case 0x045:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }
                        }
                    }
                    break;
                    case 0x047:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }
                        }
                    }
                    break;
                    case 0x050:
                    case 0x058:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x052:
                    case 0x05a:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x054:
                    case 0x05c:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x056:
                    case 0x05e:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x051:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x053:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x055:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x057:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x060:
                    case 0x068:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }
                        }
                    }
                    break;
                    case 0x062:
                    case 0x06a:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }
                        }
                    }
                    break;
                    case 0x064:
                    case 0x06c:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }
                        }
                    }
                    break;
                    case 0x066:
                    case 0x06e:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }
                        }
                    }
                    break;
                    case 0x061:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }
                        }
                    }
                    break;
                    case 0x063:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }
                        }
                    }
                    break;
                    case 0x065:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }
                        }
                    }
                    break;
                    case 0x067:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }
                        }
                    }
                    break;
                    case 0x070:
                    case 0x078:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(rhs - lhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((rhs) >> 31) & ((~(lhs)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((rhs) >> 31) & ((~(lhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((lhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x072:
                    case 0x07a:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(rhs - lhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((rhs) >> 31) & ((~(lhs)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((rhs) >> 31) & ((~(lhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((lhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x074:
                    case 0x07c:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(rhs - lhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((rhs) >> 31) & ((~(lhs)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((rhs) >> 31) & ((~(lhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((lhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x076:
                    case 0x07e:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(rhs - lhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((rhs) >> 31) & ((~(lhs)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((rhs) >> 31) & ((~(lhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((lhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x071:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(rhs - lhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((rhs) >> 31) & ((~(lhs)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((rhs) >> 31) & ((~(lhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((lhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x073:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(rhs - lhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((rhs) >> 31) & ((~(lhs)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((rhs) >> 31) & ((~(lhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((lhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x075:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(rhs - lhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((rhs) >> 31) & ((~(lhs)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((rhs) >> 31) & ((~(lhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((lhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x077:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(rhs - lhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((rhs) >> 31) & ((~(lhs)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((rhs) >> 31) & ((~(lhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((lhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x080:
                    case 0x088:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }
                        }
                    }
                    break;
                    case 0x082:
                    case 0x08a:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }
                        }
                    }
                    break;
                    case 0x084:
                    case 0x08c:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }
                        }
                    }
                    break;
                    case 0x086:
                    case 0x08e:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }
                        }
                    }
                    break;
                    case 0x081:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }
                        }
                    }
                    break;
                    case 0x083:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }
                        }
                    }
                    break;
                    case 0x085:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }
                        }
                    }
                    break;
                    case 0x087:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }
                        }
                    }
                    break;
                    case 0x090:
                    case 0x098:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x092:
                    case 0x09a:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x094:
                    case 0x09c:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x096:
                    case 0x09e:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x091:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x093:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x095:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x097:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x089:
                    {

                        uint umult = (uint)(registers[(int)((opcode & 0x0F))].I);
                        uint usource = (uint)(registers[(int)((opcode >> 8) & 0x0F)].I);
                        int destLo = (int)((opcode >> 12) & 0x0F);
                        int destHi = (int)((opcode >> 16) & 0x0F);
                        ulong uTemp = ((ulong)umult)*((ulong)usource);
                        registers[(int)(destLo)].I = (uint)((uint)uTemp);
                        registers[(int)(destHi)].I = (uint)((uint)(uTemp >> 32));
                        if ((usource & 0xFFFFFF00) == 0)
                        clockTicks += 2;
                        else if ((usource & 0xFFFF0000) == 0)
                        clockTicks += 3;
                        else if ((usource & 0xFF000000) == 0)
                        clockTicks += 4;
                        else
                        clockTicks += 5;
                    }
                    break;
                    case 0x099:
                    {

                        uint umult = (uint)(registers[(int)((opcode & 0x0F))].I);
                        uint usource = (uint)(registers[(int)((opcode >> 8) & 0x0F)].I);
                        int destLo = (int)((opcode >> 12) & 0x0F);
                        int destHi = (int)((opcode >> 16) & 0x0F);
                        ulong uTemp = ((ulong)umult)*((ulong)usource);
                        registers[(int)(destLo)].I = (uint)((uint)uTemp);
                        registers[(int)(destHi)].I = (uint)((uint)(uTemp >> 32));
                        registers[(int)RN_PSR_FLAGS].FLG.Z = ((uTemp)) == 0;
                        registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(destHi)].I & 0x80000000)) != 0;
                        if ((usource & 0xFFFFFF00) == 0)
                        clockTicks += 2;
                        else if ((usource & 0xFFFF0000) == 0)
                        clockTicks += 3;
                        else if ((usource & 0xFF000000) == 0)
                        clockTicks += 4;
                        else
                        clockTicks += 5;
                    }
                    break;

                    case 0x0a0:
                    case 0x0a8:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }
                        }
                    }
                    break;
                    case 0x0a2:
                    case 0x0aa:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }
                        }
                    }
                    break;
                    case 0x0a4:
                    case 0x0ac:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }
                        }
                    }
                    break;
                    case 0x0a6:
                    case 0x0ae:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }
                        }
                    }
                    break;
                    case 0x0a1:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }
                        }
                    }
                    break;
                    case 0x0a3:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }
                        }
                    }
                    break;
                    case 0x0a5:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }
                        }
                    }
                    break;
                    case 0x0a7:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }
                        }
                    }
                    break;
                    case 0x0b0:
                    case 0x0b8:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x0b2:
                    case 0x0ba:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x0b4:
                    case 0x0bc:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x0b6:
                    case 0x0be:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x0b1:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x0b3:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x0b5:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x0b7:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x0a9:
                    {

                        uint umult = (uint)(registers[(int)((opcode & 0x0F))].I);
                        uint usource = (uint)(registers[(int)((opcode >> 8) & 0x0F)].I);
                        int destLo = (int)((opcode >> 12) & 0x0F);
                        int destHi = (int)((opcode >> 16) & 0x0F);
                        ulong uTemp = (ulong)registers[(int)(destHi)].I;
                        uTemp <<= 32;
                        uTemp |= (ulong)registers[(int)(destLo)].I;
                        uTemp += ((ulong)umult)*((ulong)usource);
                        registers[(int)(destLo)].I = (uint)((uint)uTemp);
                        registers[(int)(destHi)].I = (uint)((uint)(uTemp >> 32));
                        if ((usource & 0xFFFFFF00) == 0)
                        clockTicks += 3;
                        else if ((usource & 0xFFFF0000) == 0)
                        clockTicks += 4;
                        else if ((usource & 0xFF000000) == 0)
                        clockTicks += 5;
                        else
                        clockTicks += 6;
                    }
                    break;
                    case 0x0b9:
                    {

                        uint umult = (uint)(registers[(int)((opcode & 0x0F))].I);
                        uint usource = (uint)(registers[(int)((opcode >> 8) & 0x0F)].I);
                        int destLo = (int)((opcode >> 12) & 0x0F);
                        int destHi = (int)((opcode >> 16) & 0x0F);
                        ulong uTemp = (ulong)registers[(int)(destHi)].I;
                        uTemp <<= 32;
                        uTemp |= (ulong)registers[(int)(destLo)].I;
                        uTemp += ((ulong)umult)*((ulong)usource);
                        registers[(int)(destLo)].I = (uint)((uint)uTemp);
                        registers[(int)(destHi)].I = (uint)((uint)(uTemp >> 32));
                        registers[(int)RN_PSR_FLAGS].FLG.Z = ((uTemp)) == 0;
                        registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(destHi)].I & 0x80000000)) != 0;
                        if ((usource & 0xFFFFFF00) == 0)
                        clockTicks += 3;
                        else if ((usource & 0xFFFF0000) == 0)
                        clockTicks += 4;
                        else if ((usource & 0xFF000000) == 0)
                        clockTicks += 5;
                        else
                        clockTicks += 6;
                    }
                    break;

                    case 0x0c0:
                    case 0x0c8:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }
                        }
                    }
                    break;
                    case 0x0c2:
                    case 0x0ca:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }
                        }
                    }
                    break;
                    case 0x0c4:
                    case 0x0cc:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }
                        }
                    }
                    break;
                    case 0x0c6:
                    case 0x0ce:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }
                        }
                    }
                    break;
                    case 0x0c1:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }
                        }
                    }
                    break;
                    case 0x0c3:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }
                        }
                    }
                    break;
                    case 0x0c5:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }
                        }
                    }
                    break;
                    case 0x0c7:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }
                        }
                    }
                    break;
                    case 0x0d0:
                    case 0x0d8:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x0d2:
                    case 0x0da:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x0d4:
                    case 0x0dc:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x0d6:
                    case 0x0de:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x0d1:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x0d3:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x0d5:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x0d7:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x0c9:
                    {

                        int destLo = (int)((opcode >> 12) & 0x0F);
                        int destHi = (int)((opcode >> 16) & 0x0F);
                        uint rs = (uint)(registers[(int)((opcode >> 8) & 0x0F)].I);
                        long m = (int)registers[(int)((opcode & 0x0F))].I;
                        long s = (int)rs;
                        long sTemp = m*s;
                        registers[(int)(destLo)].I = (uint)((uint)sTemp);
                        registers[(int)(destHi)].I = (uint)((uint)(sTemp >> 32));
                        if (((int)rs) < 0)
                        rs = ~rs;
                        if ((rs & 0xFFFFFF00) == 0)
                        clockTicks += 2;
                        else if ((rs & 0xFFFF0000) == 0)
                        clockTicks += 3;
                        else if ((rs & 0xFF000000) == 0)
                        clockTicks += 4;
                        else
                        clockTicks += 5;
                    }
                    break;
                    case 0x0d9:
                    {

                        int destLo = (int)((opcode >> 12) & 0x0F);
                        int destHi = (int)((opcode >> 16) & 0x0F);
                        uint rs = (uint)(registers[(int)((opcode >> 8) & 0x0F)].I);
                        long m = (int)registers[(int)((opcode & 0x0F))].I;
                        long s = (int)rs;
                        long sTemp = m*s;
                        registers[(int)(destLo)].I = (uint)((uint)sTemp);
                        registers[(int)(destHi)].I = (uint)((uint)(sTemp >> 32));
                        registers[(int)RN_PSR_FLAGS].FLG.Z = ((sTemp)) == 0;
                        registers[(int)RN_PSR_FLAGS].FLG.N = (sTemp < 0);
                        if (((int)rs) < 0)
                        rs = ~rs;
                        if ((rs & 0xFFFFFF00) == 0)
                        clockTicks += 2;
                        else if ((rs & 0xFFFF0000) == 0)
                        clockTicks += 3;
                        else if ((rs & 0xFF000000) == 0)
                        clockTicks += 4;
                        else
                        clockTicks += 5;
                    }
                    break;

                    case 0x0e0:
                    case 0x0e8:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }
                        }
                    }
                    break;
                    case 0x0e2:
                    case 0x0ea:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }
                        }
                    }
                    break;
                    case 0x0e4:
                    case 0x0ec:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }
                        }
                    }
                    break;
                    case 0x0e6:
                    case 0x0ee:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }
                        }
                    }
                    break;
                    case 0x0e1:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }
                        }
                    }
                    break;
                    case 0x0e3:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }
                        }
                    }
                    break;
                    case 0x0e5:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }
                        }
                    }
                    break;
                    case 0x0e7:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }
                        }
                    }
                    break;
                    case 0x0f0:
                    case 0x0f8:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(rhs - lhs - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((rhs) >> 31) & ((~(lhs)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((rhs) >> 31) & ((~(lhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((lhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x0f2:
                    case 0x0fa:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(rhs - lhs - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((rhs) >> 31) & ((~(lhs)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((rhs) >> 31) & ((~(lhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((lhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x0f4:
                    case 0x0fc:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(rhs - lhs - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((rhs) >> 31) & ((~(lhs)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((rhs) >> 31) & ((~(lhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((lhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x0f6:
                    case 0x0fe:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(rhs - lhs - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((rhs) >> 31) & ((~(lhs)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((rhs) >> 31) & ((~(lhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((lhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x0f1:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(rhs - lhs - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((rhs) >> 31) & ((~(lhs)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((rhs) >> 31) & ((~(lhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((lhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x0f3:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(rhs - lhs - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((rhs) >> 31) & ((~(lhs)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((rhs) >> 31) & ((~(lhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((lhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x0f5:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(rhs - lhs - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((rhs) >> 31) & ((~(lhs)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((rhs) >> 31) & ((~(lhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((lhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x0f7:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(rhs - lhs - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((rhs) >> 31) & ((~(lhs)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((rhs) >> 31) & ((~(lhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((lhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x0e9:
                    {

                        int destLo = (int)((opcode >> 12) & 0x0F);
                        int destHi = (int)((opcode >> 16) & 0x0F);
                        uint rs = (uint)(registers[(int)((opcode >> 8) & 0x0F)].I);
                        long m = (int)registers[(int)((opcode & 0x0F))].I;
                        long s = (int)rs;
                        long sTemp = (long)registers[(int)(destHi)].I;
                        sTemp <<= 32;
                        sTemp |= (long)registers[(int)(destLo)].I;
                        sTemp += m*s;
                        registers[(int)(destLo)].I = (uint)((uint)sTemp);
                        registers[(int)(destHi)].I = (uint)((uint)(sTemp >> 32));
                        if (((int)rs) < 0)
                        rs = ~rs;
                        if ((rs & 0xFFFFFF00) == 0)
                        clockTicks += 3;
                        else if ((rs & 0xFFFF0000) == 0)
                        clockTicks += 4;
                        else if ((rs & 0xFF000000) == 0)
                        clockTicks += 5;
                        else
                        clockTicks += 6;
                    }
                    break;
                    case 0x0f9:
                    {

                        int destLo = (int)((opcode >> 12) & 0x0F);
                        int destHi = (int)((opcode >> 16) & 0x0F);
                        uint rs = (uint)(registers[(int)((opcode >> 8) & 0x0F)].I);
                        long m = (int)registers[(int)((opcode & 0x0F))].I;
                        long s = (int)rs;
                        long sTemp = (long)registers[(int)(destHi)].I;
                        sTemp <<= 32;
                        sTemp |= (long)registers[(int)(destLo)].I;
                        sTemp += m*s;
                        registers[(int)(destLo)].I = (uint)((uint)sTemp);
                        registers[(int)(destHi)].I = (uint)((uint)(sTemp >> 32));
                        registers[(int)RN_PSR_FLAGS].FLG.Z = ((sTemp)) == 0;
                        registers[(int)RN_PSR_FLAGS].FLG.N = (sTemp < 0);
                        if (((int)rs) < 0)
                        rs = ~rs;
                        if ((rs & 0xFFFFFF00) == 0)
                        clockTicks += 3;
                        else if ((rs & 0xFFFF0000) == 0)
                        clockTicks += 4;
                        else if ((rs & 0xFF000000) == 0)
                        clockTicks += 5;
                        else
                        clockTicks += 6;
                    }
                    break;

                    default:
                        UndefinedDispatchOpcode(opcode);
                        break;
            }
        }
    }

    private void DispatchDataAndSingleTransferGroup1(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
    {
        unchecked
        {
            switch (opcode_hash)
            {
                    case 0x11d:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I - registers[(int)(opcode & 0x0F)].I);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                        registers[(int)(dest)].I = (uint)((sbyte)CPUReadByte(address));
                    }
                    break;
                    case 0x13d:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I - registers[(int)(opcode & 0x0F)].I);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                        registers[(int)(dest)].I = (uint)((sbyte)CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                    }
                    break;
                    case 0x15d:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I - ((opcode & 0x0F)|((opcode>>4)&0xF0)));
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                        registers[(int)(dest)].I = (uint)((sbyte)CPUReadByte(address));
                    }
                    break;
                    case 0x17d:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I - ((opcode & 0x0F)|((opcode>>4)&0xF0)));
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                        registers[(int)(dest)].I = (uint)((sbyte)CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                    }
                    break;
                    case 0x19d:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I + registers[(int)(opcode & 0x0F)].I);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                        registers[(int)(dest)].I = (uint)((sbyte)CPUReadByte(address));
                    }
                    break;
                    case 0x1bd:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I + registers[(int)(opcode & 0x0F)].I);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                        registers[(int)(dest)].I = (uint)((sbyte)CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                    }
                    break;
                    case 0x1dd:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I + ((opcode & 0x0F)|((opcode>>4)&0xF0)));
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                        registers[(int)(dest)].I = (uint)((sbyte)CPUReadByte(address));
                    }
                    break;
                    case 0x1fd:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I + ((opcode & 0x0F)|((opcode>>4)&0xF0)));
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                        registers[(int)(dest)].I = (uint)((sbyte)CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                    }
                    break;
                    case 0x11f:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I - registers[(int)(opcode & 0x0F)].I);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                        registers[(int)(dest)].I = (uint)((short)CPUReadHalfWordSigned(address));
                    }
                    break;
                    case 0x13f:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I - registers[(int)(opcode & 0x0F)].I);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                        registers[(int)(dest)].I = (uint)((short)CPUReadHalfWordSigned(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                    }
                    break;
                    case 0x15f:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I - ((opcode & 0x0F)|((opcode>>4)&0xF0)));
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                        registers[(int)(dest)].I = (uint)((short)CPUReadHalfWordSigned(address));
                    }
                    break;
                    case 0x17f:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I - ((opcode & 0x0F)|((opcode>>4)&0xF0)));
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                        registers[(int)(dest)].I = (uint)((short)CPUReadHalfWordSigned(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                    }
                    break;
                    case 0x19f:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I + registers[(int)(opcode & 0x0F)].I);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                        registers[(int)(dest)].I = (uint)((short)CPUReadHalfWordSigned(address));
                    }
                    break;
                    case 0x1bf:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I + registers[(int)(opcode & 0x0F)].I);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                        registers[(int)(dest)].I = (uint)((short)CPUReadHalfWordSigned(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                    }
                    break;
                    case 0x1df:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I + ((opcode & 0x0F)|((opcode>>4)&0xF0)));
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                        registers[(int)(dest)].I = (uint)((short)CPUReadHalfWordSigned(address));
                    }
                    break;
                    case 0x1ff:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I + ((opcode & 0x0F)|((opcode>>4)&0xF0)));
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                        registers[(int)(dest)].I = (uint)((short)CPUReadHalfWordSigned(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                    }
                    break;

                    case 0x110:
                    case 0x118:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x112:
                    case 0x11a:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x114:
                    case 0x11c:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x116:
                    case 0x11e:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x111:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x113:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x115:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x117:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x100:

                    CPUUpdateCPSR();
                    registers[(int)((opcode >> 12) & 0x0F)].I = (uint)(registers[16].I);
                    break;
                    case 0x109:
                    {

                        uint address = (uint)(registers[(int)((opcode >> 16) & 15)].I);
                        uint temp = (uint)(CPUReadMemory(address));
                        CPUWriteMemory(address, registers[(int)(opcode&15)].I);
                        registers[(int)((opcode >> 12) & 15)].I = (uint)(temp);
                    }
                    break;

                    case 0x130:
                    case 0x138:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x132:
                    case 0x13a:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x134:
                    case 0x13c:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x136:
                    case 0x13e:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x131:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x133:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x135:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x137:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x120:
                    {

                        CPUUpdateCPSR();
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        uint newValue = (uint)(registers[16].I);
                        if (ArmMode > 0x10)
                        {
                            if ((opcode & 0x00010000) != 0)
                            newValue = (newValue & 0xFFFFFF00) | (value & 0x000000FF);
                            if ((opcode & 0x00020000) != 0)
                            newValue = (newValue & 0xFFFF00FF) | (value & 0x0000FF00);
                            if ((opcode & 0x00040000) != 0)
                            newValue = (newValue & 0xFF00FFFF) | (value & 0x00FF0000);
                        }
                        if ((opcode & 0x00080000) != 0)
                        newValue = (newValue & 0x00FFFFFF) | (value & 0xFF000000);
                        newValue |= 0x10;
                        CPUSwitchMode((int)(newValue & 0x1f), false);
                        registers[16].I = (uint)(newValue);
                        CPUUpdateFlags();
                    }
                    break;

                    case 0x150:
                    case 0x158:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x152:
                    case 0x15a:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x154:
                    case 0x15c:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x156:
                    case 0x15e:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x151:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x153:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x155:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x157:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x140:

                    registers[(int)((opcode >> 12) & 0x0F)].I = (uint)(registers[17].I);
                    break;
                    case 0x149:
                    {

                        uint address = (uint)(registers[(int)((opcode >> 16) & 15)].I);
                        uint temp = (uint)(CPUReadByte(address));
                        CPUWriteByte(address, registers[(int)(opcode&15)].B.B0);
                        registers[(int)((opcode>>12)&15)].I = (uint)(temp);
                    }
                    break;

                    case 0x170:
                    case 0x178:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x172:
                    case 0x17a:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x174:
                    case 0x17c:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x176:
                    case 0x17e:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x171:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x173:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x175:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x177:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == 15)
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x160:
                    {

                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        if (ArmMode > 0x10 && ArmMode < 0x1f)
                        {
                            if ((opcode & 0x00010000) != 0)
                            registers[17].I = (uint)((registers[17].I & 0xFFFFFF00) | (value & 0x000000FF));
                            if ((opcode & 0x00020000) != 0)
                            registers[17].I = (uint)((registers[17].I & 0xFFFF00FF) | (value & 0x0000FF00));
                            if ((opcode & 0x00040000) != 0)
                            registers[17].I = (uint)((registers[17].I & 0xFF00FFFF) | (value & 0x00FF0000));
                            if ((opcode & 0x00080000) != 0)
                            registers[17].I = (uint)((registers[17].I & 0x00FFFFFF) | (value & 0xFF000000));
                        }
                    }
                    break;

                    case 0x180:
                    case 0x188:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                        }
                    }
                    break;
                    case 0x182:
                    case 0x18a:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                        }
                    }
                    break;
                    case 0x184:
                    case 0x18c:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                        }
                    }
                    break;
                    case 0x186:
                    case 0x18e:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                        }
                    }
                    break;
                    case 0x181:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                        }
                    }
                    break;
                    case 0x183:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                        }
                    }
                    break;
                    case 0x185:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                        }
                    }
                    break;
                    case 0x187:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                        }
                    }
                    break;
                    case 0x190:
                    case 0x198:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x192:
                    case 0x19a:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x194:
                    case 0x19c:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x196:
                    case 0x19e:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x191:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x193:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x195:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x197:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1a0:
                    case 0x1a8:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(value);
                        }
                    }
                    break;
                    case 0x1a2:
                    case 0x1aa:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(value);
                        }
                    }
                    break;
                    case 0x1a4:
                    case 0x1ac:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(value);
                        }
                    }
                    break;
                    case 0x1a6:
                    case 0x1ae:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(value);
                        }
                    }
                    break;
                    case 0x1a1:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(value);
                        }
                    }
                    break;
                    case 0x1a3:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(value);
                        }
                    }
                    break;
                    case 0x1a5:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(value);
                        }
                    }
                    break;
                    case 0x1a7:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(value);
                        }
                    }
                    break;
                    case 0x1b0:
                    case 0x1b8:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1b2:
                    case 0x1ba:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1b4:
                    case 0x1bc:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1b6:
                    case 0x1be:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1b1:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1b3:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1b5:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1b7:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1c0:
                    case 0x1c8:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                        }
                    }
                    break;
                    case 0x1c2:
                    case 0x1ca:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                        }
                    }
                    break;
                    case 0x1c4:
                    case 0x1cc:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                        }
                    }
                    break;
                    case 0x1c6:
                    case 0x1ce:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                        }
                    }
                    break;
                    case 0x1c1:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                        }
                    }
                    break;
                    case 0x1c3:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                        }
                    }
                    break;
                    case 0x1c5:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                        }
                    }
                    break;
                    case 0x1c7:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                        }
                    }
                    break;
                    case 0x1d0:
                    case 0x1d8:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1d2:
                    case 0x1da:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1d4:
                    case 0x1dc:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1d6:
                    case 0x1de:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1d1:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1d3:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1d5:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1d7:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1e0:
                    case 0x1e8:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(~value);
                        }
                    }
                    break;
                    case 0x1e2:
                    case 0x1ea:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(~value);
                        }
                    }
                    break;
                    case 0x1e4:
                    case 0x1ec:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(~value);
                        }
                    }
                    break;
                    case 0x1e6:
                    case 0x1ee:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(~value);
                        }
                    }
                    break;
                    case 0x1e1:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(~value);
                        }
                    }
                    break;
                    case 0x1e3:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(~value);
                        }
                    }
                    break;
                    case 0x1e5:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(~value);
                        }
                    }
                    break;
                    case 0x1e7:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(~value);
                        }
                    }
                    break;
                    case 0x1f0:
                    case 0x1f8:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(~value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1f2:
                    case 0x1fa:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(~value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1f4:
                    case 0x1fc:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);

                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(~value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1f6:
                    case 0x1fe:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(~value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1f1:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(~value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1f3:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(~value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1f5:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(~value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1f7:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[15].I += (uint)(4);
                        int dest = (int)((opcode>>12) & 15);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out C_OUT);
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(~value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    default:
                        UndefinedDispatchOpcode(opcode);
                        break;
            }
        }
    }

    private void DispatchDataAndSingleTransferGroup2(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
    {
        unchecked
        {
            switch (opcode_hash)
            {
                    case 0x200:
                    case 0x201:
                    case 0x202:
                    case 0x203:
                    case 0x204:
                    case 0x205:
                    case 0x206:
                    case 0x207:
                    case 0x208:
                    case 0x209:
                    case 0x20a:
                    case 0x20b:
                    case 0x20c:
                    case 0x20d:
                    case 0x20e:
                    case 0x20f:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value;
                        if ((shift) != 0)
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                C_OUT = ((v >> (shift - 1)) & 1) != 0;
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        else
                        {
                            value = (uint)(opcode & 0xff);
                        }
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                        }
                    }
                    break;

                    case 0x210:
                    case 0x211:
                    case 0x212:
                    case 0x213:
                    case 0x214:
                    case 0x215:
                    case 0x216:
                    case 0x217:
                    case 0x218:
                    case 0x219:
                    case 0x21a:
                    case 0x21b:
                    case 0x21c:
                    case 0x21d:
                    case 0x21e:
                    case 0x21f:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value;
                        if ((shift) != 0)
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                C_OUT = ((v >> (shift - 1)) & 1) != 0;
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        else
                        {
                            value = (uint)(opcode & 0xff);
                        }
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

#if BKPT_SUPPORT

                            if ((opcode == 0xe0000000) && (registers[0].I == 0xC0DED00D))
                            {
                                Arm7Debugger.Output(null, registers[2].I);
                            }
#endif

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x220:
                    case 0x221:
                    case 0x222:
                    case 0x223:
                    case 0x224:
                    case 0x225:
                    case 0x226:
                    case 0x227:
                    case 0x228:
                    case 0x229:
                    case 0x22a:
                    case 0x22b:
                    case 0x22c:
                    case 0x22d:
                    case 0x22e:
                    case 0x22f:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value;
                        if ((shift) != 0)
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                C_OUT = ((v >> (shift - 1)) & 1) != 0;
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        else
                        {
                            value = (uint)(opcode & 0xff);
                        }
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);
                        }
                    }
                    break;

                    case 0x230:
                    case 0x231:
                    case 0x232:
                    case 0x233:
                    case 0x234:
                    case 0x235:
                    case 0x236:
                    case 0x237:
                    case 0x238:
                    case 0x239:
                    case 0x23a:
                    case 0x23b:
                    case 0x23c:
                    case 0x23d:
                    case 0x23e:
                    case 0x23f:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value;
                        if ((shift) != 0)
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                C_OUT = ((v >> (shift - 1)) & 1) != 0;
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        else
                        {
                            value = (uint)(opcode & 0xff);
                        }
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x240:
                    case 0x241:
                    case 0x242:
                    case 0x243:
                    case 0x244:
                    case 0x245:
                    case 0x246:
                    case 0x247:
                    case 0x248:
                    case 0x249:
                    case 0x24a:
                    case 0x24b:
                    case 0x24c:
                    case 0x24d:
                    case 0x24e:
                    case 0x24f:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint value;
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }
                        }
                    }
                    break;

                    case 0x250:
                    case 0x251:
                    case 0x252:
                    case 0x253:
                    case 0x254:
                    case 0x255:
                    case 0x256:
                    case 0x257:
                    case 0x258:
                    case 0x259:
                    case 0x25a:
                    case 0x25b:
                    case 0x25c:
                    case 0x25d:
                    case 0x25e:
                    case 0x25f:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint value;
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;

                    case 0x260:
                    case 0x261:
                    case 0x262:
                    case 0x263:
                    case 0x264:
                    case 0x265:
                    case 0x266:
                    case 0x267:
                    case 0x268:
                    case 0x269:
                    case 0x26a:
                    case 0x26b:
                    case 0x26c:
                    case 0x26d:
                    case 0x26e:
                    case 0x26f:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint value;
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }
                        }
                    }
                    break;

                    case 0x270:
                    case 0x271:
                    case 0x272:
                    case 0x273:
                    case 0x274:
                    case 0x275:
                    case 0x276:
                    case 0x277:
                    case 0x278:
                    case 0x279:
                    case 0x27a:
                    case 0x27b:
                    case 0x27c:
                    case 0x27d:
                    case 0x27e:
                    case 0x27f:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint value;
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(rhs - lhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((rhs) >> 31) & ((~(lhs)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((rhs) >> 31) & ((~(lhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((lhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;

                    case 0x280:
                    case 0x281:
                    case 0x282:
                    case 0x283:
                    case 0x284:
                    case 0x285:
                    case 0x286:
                    case 0x287:
                    case 0x288:
                    case 0x289:
                    case 0x28a:
                    case 0x28b:
                    case 0x28c:
                    case 0x28d:
                    case 0x28e:
                    case 0x28f:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint value;
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }
                        }
                    }
                    break;

                    case 0x290:
                    case 0x291:
                    case 0x292:
                    case 0x293:
                    case 0x294:
                    case 0x295:
                    case 0x296:
                    case 0x297:
                    case 0x298:
                    case 0x299:
                    case 0x29a:
                    case 0x29b:
                    case 0x29c:
                    case 0x29d:
                    case 0x29e:
                    case 0x29f:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint value;
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x2a0:
                    case 0x2a1:
                    case 0x2a2:
                    case 0x2a3:
                    case 0x2a4:
                    case 0x2a5:
                    case 0x2a6:
                    case 0x2a7:
                    case 0x2a8:
                    case 0x2a9:
                    case 0x2aa:
                    case 0x2ab:
                    case 0x2ac:
                    case 0x2ad:
                    case 0x2ae:
                    case 0x2af:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint value;
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }
                        }
                    }
                    break;

                    case 0x2b0:
                    case 0x2b1:
                    case 0x2b2:
                    case 0x2b3:
                    case 0x2b4:
                    case 0x2b5:
                    case 0x2b6:
                    case 0x2b7:
                    case 0x2b8:
                    case 0x2b9:
                    case 0x2ba:
                    case 0x2bb:
                    case 0x2bc:
                    case 0x2bd:
                    case 0x2be:
                    case 0x2bf:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint value;
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x2c0:
                    case 0x2c1:
                    case 0x2c2:
                    case 0x2c3:
                    case 0x2c4:
                    case 0x2c5:
                    case 0x2c6:
                    case 0x2c7:
                    case 0x2c8:
                    case 0x2c9:
                    case 0x2ca:
                    case 0x2cb:
                    case 0x2cc:
                    case 0x2cd:
                    case 0x2ce:
                    case 0x2cf:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint value;
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }
                        }
                    }
                    break;

                    case 0x2d0:
                    case 0x2d1:
                    case 0x2d2:
                    case 0x2d3:
                    case 0x2d4:
                    case 0x2d5:
                    case 0x2d6:
                    case 0x2d7:
                    case 0x2d8:
                    case 0x2d9:
                    case 0x2da:
                    case 0x2db:
                    case 0x2dc:
                    case 0x2dd:
                    case 0x2de:
                    case 0x2df:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint value;
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x2e0:
                    case 0x2e1:
                    case 0x2e2:
                    case 0x2e3:
                    case 0x2e4:
                    case 0x2e5:
                    case 0x2e6:
                    case 0x2e7:
                    case 0x2e8:
                    case 0x2e9:
                    case 0x2ea:
                    case 0x2eb:
                    case 0x2ec:
                    case 0x2ed:
                    case 0x2ee:
                    case 0x2ef:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint value;
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }
                        }
                    }
                    break;

                    case 0x2f0:
                    case 0x2f1:
                    case 0x2f2:
                    case 0x2f3:
                    case 0x2f4:
                    case 0x2f5:
                    case 0x2f6:
                    case 0x2f7:
                    case 0x2f8:
                    case 0x2f9:
                    case 0x2fa:
                    case 0x2fb:
                    case 0x2fc:
                    case 0x2fd:
                    case 0x2fe:
                    case 0x2ff:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint value;
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        if (dest == 15)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(rhs - lhs - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                                registers[(int)(dest)].I = (uint)(res);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((rhs) >> 31) & ((~(lhs)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((rhs) >> 31) & ((~(lhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((lhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    default:
                        UndefinedDispatchOpcode(opcode);
                        break;
            }
        }
    }

    private void DispatchDataAndSingleTransferGroup3(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
    {
        unchecked
        {
            switch (opcode_hash)
            {
                    case 0x310:
                    case 0x311:
                    case 0x312:
                    case 0x313:
                    case 0x314:
                    case 0x315:
                    case 0x316:
                    case 0x317:
                    case 0x318:
                    case 0x319:
                    case 0x31a:
                    case 0x31b:
                    case 0x31c:
                    case 0x31d:
                    case 0x31e:
                    case 0x31f:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value;
                        if ((shift) != 0)
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                C_OUT = ((v >> (shift - 1)) & 1) != 0;
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        else
                        {
                            value = (uint)(opcode & 0xff);
                        }
                        if (dest == 15)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x330:
                    case 0x331:
                    case 0x332:
                    case 0x333:
                    case 0x334:
                    case 0x335:
                    case 0x336:
                    case 0x337:
                    case 0x338:
                    case 0x339:
                    case 0x33a:
                    case 0x33b:
                    case 0x33c:
                    case 0x33d:
                    case 0x33e:
                    case 0x33f:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value;
                        if ((shift) != 0)
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                C_OUT = ((v >> (shift - 1)) & 1) != 0;
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        else
                        {
                            value = (uint)(opcode & 0xff);
                        }
                        if (dest == 15)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x350:
                    case 0x351:
                    case 0x352:
                    case 0x353:
                    case 0x354:
                    case 0x355:
                    case 0x356:
                    case 0x357:
                    case 0x358:
                    case 0x359:
                    case 0x35a:
                    case 0x35b:
                    case 0x35c:
                    case 0x35d:
                    case 0x35e:
                    case 0x35f:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint value;
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        if (dest == 15)
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs - rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((~(rhs)) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(rhs)) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((~(rhs)) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((rhs) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x370:
                    case 0x371:
                    case 0x372:
                    case 0x373:
                    case 0x374:
                    case 0x375:
                    case 0x376:
                    case 0x377:
                    case 0x378:
                    case 0x379:
                    case 0x37a:
                    case 0x37b:
                    case 0x37c:
                    case 0x37d:
                    case 0x37e:
                    case 0x37f:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint value;
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        if (dest == 15)
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            {
                                uint lhs = (uint)(registers[(int)(baseRegister)].I);
                                uint rhs = (uint)(value);
                                uint res = (uint)(lhs + rhs);
                                registers[(int)RN_PSR_FLAGS].FLG.Z = (res == 0);
                                registers[(int)RN_PSR_FLAGS].FLG.N = (((res) >> 31)) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.C = (((((lhs) >> 31) & ((rhs) >> 31)) |
                                (((lhs) >> 31) & ((~(res)) >> 31)) |
                                (((rhs) >> 31) & ((~(res)) >> 31)))) != 0;

                                registers[(int)RN_PSR_FLAGS].FLG.V = (((((lhs) >> 31) & ((rhs) >> 31) & ((~(res)) >> 31)) |
                                (((~(lhs)) >> 31) & ((~(rhs)) >> 31) & ((res) >> 31)))) != 0;
                            }
                        }
                    }
                    break;
                    case 0x380:
                    case 0x381:
                    case 0x382:
                    case 0x383:
                    case 0x384:
                    case 0x385:
                    case 0x386:
                    case 0x387:
                    case 0x388:
                    case 0x389:
                    case 0x38a:
                    case 0x38b:
                    case 0x38c:
                    case 0x38d:
                    case 0x38e:
                    case 0x38f:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value;
                        if ((shift) != 0)
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                C_OUT = ((v >> (shift - 1)) & 1) != 0;
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        else
                        {
                            value = (uint)(opcode & 0xff);
                        }
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                        }
                    }
                    break;

                    case 0x390:
                    case 0x391:
                    case 0x392:
                    case 0x393:
                    case 0x394:
                    case 0x395:
                    case 0x396:
                    case 0x397:
                    case 0x398:
                    case 0x399:
                    case 0x39a:
                    case 0x39b:
                    case 0x39c:
                    case 0x39d:
                    case 0x39e:
                    case 0x39f:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value;
                        if ((shift) != 0)
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                C_OUT = ((v >> (shift - 1)) & 1) != 0;
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        else
                        {
                            value = (uint)(opcode & 0xff);
                        }
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;

                    case 0x3a0:
                    case 0x3a1:
                    case 0x3a2:
                    case 0x3a3:
                    case 0x3a4:
                    case 0x3a5:
                    case 0x3a6:
                    case 0x3a7:
                    case 0x3a8:
                    case 0x3a9:
                    case 0x3aa:
                    case 0x3ab:
                    case 0x3ac:
                    case 0x3ad:
                    case 0x3ae:
                    case 0x3af:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value;
                        if ((shift) != 0)
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                C_OUT = ((v >> (shift - 1)) & 1) != 0;
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        else
                        {
                            value = (uint)(opcode & 0xff);
                        }
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(value);
                        }
                    }
                    break;

                    case 0x3b0:
                    case 0x3b1:
                    case 0x3b2:
                    case 0x3b3:
                    case 0x3b4:
                    case 0x3b5:
                    case 0x3b6:
                    case 0x3b7:
                    case 0x3b8:
                    case 0x3b9:
                    case 0x3ba:
                    case 0x3bb:
                    case 0x3bc:
                    case 0x3bd:
                    case 0x3be:
                    case 0x3bf:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value;
                        if ((shift) != 0)
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                C_OUT = ((v >> (shift - 1)) & 1) != 0;
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        else
                        {
                            value = (uint)(opcode & 0xff);
                        }
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;

                    case 0x3c0:
                    case 0x3c1:
                    case 0x3c2:
                    case 0x3c3:
                    case 0x3c4:
                    case 0x3c5:
                    case 0x3c6:
                    case 0x3c7:
                    case 0x3c8:
                    case 0x3c9:
                    case 0x3ca:
                    case 0x3cb:
                    case 0x3cc:
                    case 0x3cd:
                    case 0x3ce:
                    case 0x3cf:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value;
                        if ((shift) != 0)
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                C_OUT = ((v >> (shift - 1)) & 1) != 0;
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        else
                        {
                            value = (uint)(opcode & 0xff);
                        }
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                        }
                    }
                    break;

                    case 0x3d0:
                    case 0x3d1:
                    case 0x3d2:
                    case 0x3d3:
                    case 0x3d4:
                    case 0x3d5:
                    case 0x3d6:
                    case 0x3d7:
                    case 0x3d8:
                    case 0x3d9:
                    case 0x3da:
                    case 0x3db:
                    case 0x3dc:
                    case 0x3dd:
                    case 0x3de:
                    case 0x3df:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value;
                        if ((shift) != 0)
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                C_OUT = ((v >> (shift - 1)) & 1) != 0;
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        else
                        {
                            value = (uint)(opcode & 0xff);
                        }
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            {
                                registers[15].I &= (uint)(0xFFFFFFFC);
                                ArmNextPC = (uint)(registers[15].I);
                                registers[15].I += (uint)(4);
                            }
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;

                    case 0x3e0:
                    case 0x3e1:
                    case 0x3e2:
                    case 0x3e3:
                    case 0x3e4:
                    case 0x3e5:
                    case 0x3e6:
                    case 0x3e7:
                    case 0x3e8:
                    case 0x3e9:
                    case 0x3ea:
                    case 0x3eb:
                    case 0x3ec:
                    case 0x3ed:
                    case 0x3ee:
                    case 0x3ef:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value;
                        if ((shift) != 0)
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                C_OUT = ((v >> (shift - 1)) & 1) != 0;
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        else
                        {
                            value = (uint)(opcode & 0xff);
                        }
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(~value);
                        }
                    }
                    break;

                    case 0x3f0:
                    case 0x3f1:
                    case 0x3f2:
                    case 0x3f3:
                    case 0x3f4:
                    case 0x3f5:
                    case 0x3f6:
                    case 0x3f7:
                    case 0x3f8:
                    case 0x3f9:
                    case 0x3fa:
                    case 0x3fb:
                    case 0x3fc:
                    case 0x3fd:
                    case 0x3fe:
                    case 0x3ff:
                    {
                        int shift = (int)((opcode & 0xF00) >> 7);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        bool C_OUT = registers[(int)RN_PSR_FLAGS].FLG.C;
                        uint value;
                        if ((shift) != 0)
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                C_OUT = ((v >> (shift - 1)) & 1) != 0;
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        else
                        {
                            value = (uint)(opcode & 0xff);
                        }
                        if (dest == 15)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            }
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(~value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & 0x80000000)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x320:
                    case 0x321:
                    case 0x322:
                    case 0x323:
                    case 0x324:
                    case 0x325:
                    case 0x326:
                    case 0x327:
                    case 0x328:
                    case 0x329:
                    case 0x32a:
                    case 0x32b:
                    case 0x32c:
                    case 0x32d:
                    case 0x32e:
                    case 0x32f:
                    {

                        CPUUpdateCPSR();
                        uint value = (uint)(opcode & 0xFF);
                        int shift = (int)((opcode & 0xF00) >> 7);
                        if ((shift) != 0)
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            };
                        }
                        uint newValue = (uint)(registers[16].I);
                        if (ArmMode > 0x10)
                        {
                            if ((opcode & 0x00010000) != 0)
                            newValue = (newValue & 0xFFFFFF00) | (value & 0x000000FF);
                            if ((opcode & 0x00020000) != 0)
                            newValue = (newValue & 0xFFFF00FF) | (value & 0x0000FF00);
                            if ((opcode & 0x00040000) != 0)
                            newValue = (newValue & 0xFF00FFFF) | (value & 0x00FF0000);
                        }
                        if ((opcode & 0x00080000) != 0)
                        newValue = (newValue & 0x00FFFFFF) | (value & 0xFF000000);

                        newValue |= 0x10;

                        CPUSwitchMode((int)(newValue & 0x1f), false);
                        registers[16].I = (uint)(newValue);
                        CPUUpdateFlags();
                    }
                    break;
                    case 0x360:
                    case 0x361:
                    case 0x362:
                    case 0x363:
                    case 0x364:
                    case 0x365:
                    case 0x366:
                    case 0x367:
                    case 0x368:
                    case 0x369:
                    case 0x36a:
                    case 0x36b:
                    case 0x36c:
                    case 0x36d:
                    case 0x36e:
                    case 0x36f:
                    {

                        if (ArmMode > 0x10 && ArmMode < 0x1f)
                        {
                            uint value = (uint)(opcode & 0xFF);
                            int shift = (int)((opcode & 0xF00) >> 7);
                            if ((shift) != 0)
                            {

                                {
                                    uint v = (uint)(opcode & 0xff);
                                    value = (uint)(((v << (32 - shift)) |
                                    (v >> shift)));
                                };
                            }
                            if ((opcode & 0x00010000) != 0)
                            registers[17].I = (uint)((registers[17].I & 0xFFFFFF00) | (value & 0x000000FF));
                            if ((opcode & 0x00020000) != 0)
                            registers[17].I = (uint)((registers[17].I & 0xFFFF00FF) | (value & 0x0000FF00));
                            if ((opcode & 0x00040000) != 0)
                            registers[17].I = (uint)((registers[17].I & 0xFF00FFFF) | (value & 0x00FF0000));
                            if ((opcode & 0x00080000) != 0)
                            registers[17].I = (uint)((registers[17].I & 0x00FFFFFF) | (value & 0xFF000000));
                        }
                    }
                    break;

                    default:
                        UndefinedDispatchOpcode(opcode);
                        break;
            }
        }
    }

    private void DispatchDataAndSingleTransferGroup4(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
    {
        unchecked
        {
            switch (opcode_hash)
            {
                    case 0x400:
                    case 0x401:
                    case 0x402:
                    case 0x403:
                    case 0x404:
                    case 0x405:
                    case 0x406:
                    case 0x407:
                    case 0x408:
                    case 0x409:
                    case 0x40a:
                    case 0x40b:
                    case 0x40c:
                    case 0x40d:
                    case 0x40e:
                    case 0x40f:

                    case 0x420:
                    case 0x421:
                    case 0x422:
                    case 0x423:
                    case 0x424:
                    case 0x425:
                    case 0x426:
                    case 0x427:
                    case 0x428:
                    case 0x429:
                    case 0x42a:
                    case 0x42b:
                    case 0x42c:
                    case 0x42d:
                    case 0x42e:
                    case 0x42f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        registers[(int)(baseRegister)].I = (uint)(address - offset);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;

                    case 0x480:
                    case 0x481:
                    case 0x482:
                    case 0x483:
                    case 0x484:
                    case 0x485:
                    case 0x486:
                    case 0x487:
                    case 0x488:
                    case 0x489:
                    case 0x48a:
                    case 0x48b:
                    case 0x48c:
                    case 0x48d:
                    case 0x48e:
                    case 0x48f:

                    case 0x4a0:
                    case 0x4a1:
                    case 0x4a2:
                    case 0x4a3:
                    case 0x4a4:
                    case 0x4a5:
                    case 0x4a6:
                    case 0x4a7:
                    case 0x4a8:
                    case 0x4a9:
                    case 0x4aa:
                    case 0x4ab:
                    case 0x4ac:
                    case 0x4ad:
                    case 0x4ae:
                    case 0x4af:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        registers[(int)(baseRegister)].I = (uint)(address + offset);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;

                    case 0x410:
                    case 0x411:
                    case 0x412:
                    case 0x413:
                    case 0x414:
                    case 0x415:
                    case 0x416:
                    case 0x417:
                    case 0x418:
                    case 0x419:
                    case 0x41a:
                    case 0x41b:
                    case 0x41c:
                    case 0x41d:
                    case 0x41e:
                    case 0x41f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I -= (uint)(offset);
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;

                    case 0x430:
                    case 0x431:
                    case 0x432:
                    case 0x433:
                    case 0x434:
                    case 0x435:
                    case 0x436:
                    case 0x437:
                    case 0x438:
                    case 0x439:
                    case 0x43a:
                    case 0x43b:
                    case 0x43c:
                    case 0x43d:
                    case 0x43e:
                    case 0x43f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I -= (uint)(offset);
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                    }
                    break;

                    case 0x490:
                    case 0x491:
                    case 0x492:
                    case 0x493:
                    case 0x494:
                    case 0x495:
                    case 0x496:
                    case 0x497:
                    case 0x498:
                    case 0x499:
                    case 0x49a:
                    case 0x49b:
                    case 0x49c:
                    case 0x49d:
                    case 0x49e:
                    case 0x49f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I += (uint)(offset);
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;

                    case 0x4b0:
                    case 0x4b1:
                    case 0x4b2:
                    case 0x4b3:
                    case 0x4b4:
                    case 0x4b5:
                    case 0x4b6:
                    case 0x4b7:
                    case 0x4b8:
                    case 0x4b9:
                    case 0x4ba:
                    case 0x4bb:
                    case 0x4bc:
                    case 0x4bd:
                    case 0x4be:
                    case 0x4bf:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I += (uint)(offset);
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                    }
                    break;

                    case 0x440:
                    case 0x441:
                    case 0x442:
                    case 0x443:
                    case 0x444:
                    case 0x445:
                    case 0x446:
                    case 0x447:
                    case 0x448:
                    case 0x449:
                    case 0x44a:
                    case 0x44b:
                    case 0x44c:
                    case 0x44d:
                    case 0x44e:
                    case 0x44f:

                    case 0x460:
                    case 0x461:
                    case 0x462:
                    case 0x463:
                    case 0x464:
                    case 0x465:
                    case 0x466:
                    case 0x467:
                    case 0x468:
                    case 0x469:
                    case 0x46a:
                    case 0x46b:
                    case 0x46c:
                    case 0x46d:
                    case 0x46e:
                    case 0x46f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        registers[(int)(baseRegister)].I = (uint)(address - offset);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;

                    case 0x4c0:
                    case 0x4c1:
                    case 0x4c2:
                    case 0x4c3:
                    case 0x4c4:
                    case 0x4c5:
                    case 0x4c6:
                    case 0x4c7:
                    case 0x4c8:
                    case 0x4c9:
                    case 0x4ca:
                    case 0x4cb:
                    case 0x4cc:
                    case 0x4cd:
                    case 0x4ce:
                    case 0x4cf:

                    case 0x4e0:
                    case 0x4e1:
                    case 0x4e2:
                    case 0x4e3:
                    case 0x4e4:
                    case 0x4e5:
                    case 0x4e6:
                    case 0x4e7:
                    case 0x4e8:
                    case 0x4e9:
                    case 0x4ea:
                    case 0x4eb:
                    case 0x4ec:
                    case 0x4ed:
                    case 0x4ee:
                    case 0x4ef:

                    {
                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        registers[(int)(baseRegister)].I = (uint)(address + offset);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;

                    case 0x450:
                    case 0x451:
                    case 0x452:
                    case 0x453:
                    case 0x454:
                    case 0x455:
                    case 0x456:
                    case 0x457:
                    case 0x458:
                    case 0x459:
                    case 0x45a:
                    case 0x45b:
                    case 0x45c:
                    case 0x45d:
                    case 0x45e:
                    case 0x45f:

                    case 0x470:
                    case 0x471:
                    case 0x472:
                    case 0x473:
                    case 0x474:
                    case 0x475:
                    case 0x476:
                    case 0x477:
                    case 0x478:
                    case 0x479:
                    case 0x47a:
                    case 0x47b:
                    case 0x47c:
                    case 0x47d:
                    case 0x47e:
                    case 0x47f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I -= (uint)(offset);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;

                    case 0x4d0:
                    case 0x4d1:
                    case 0x4d2:
                    case 0x4d3:
                    case 0x4d4:
                    case 0x4d5:
                    case 0x4d6:
                    case 0x4d7:
                    case 0x4d8:
                    case 0x4d9:
                    case 0x4da:
                    case 0x4db:
                    case 0x4dc:
                    case 0x4dd:
                    case 0x4de:
                    case 0x4df:

                    case 0x4f0:
                    case 0x4f1:
                    case 0x4f2:
                    case 0x4f3:
                    case 0x4f4:
                    case 0x4f5:
                    case 0x4f6:
                    case 0x4f7:
                    case 0x4f8:
                    case 0x4f9:
                    case 0x4fa:
                    case 0x4fb:
                    case 0x4fc:
                    case 0x4fd:
                    case 0x4fe:
                    case 0x4ff:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I += (uint)(offset);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;

                    default:
                        UndefinedDispatchOpcode(opcode);
                        break;
            }
        }
    }

    private void DispatchDataAndSingleTransferGroup5(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
    {
        unchecked
        {
            switch (opcode_hash)
            {
                    case 0x500:
                    case 0x501:
                    case 0x502:
                    case 0x503:
                    case 0x504:
                    case 0x505:
                    case 0x506:
                    case 0x507:
                    case 0x508:
                    case 0x509:
                    case 0x50a:
                    case 0x50b:
                    case 0x50c:
                    case 0x50d:
                    case 0x50e:
                    case 0x50f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;

                    case 0x520:
                    case 0x521:
                    case 0x522:
                    case 0x523:
                    case 0x524:
                    case 0x525:
                    case 0x526:
                    case 0x527:
                    case 0x528:
                    case 0x529:
                    case 0x52a:
                    case 0x52b:
                    case 0x52c:
                    case 0x52d:
                    case 0x52e:
                    case 0x52f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;

                    case 0x580:
                    case 0x581:
                    case 0x582:
                    case 0x583:
                    case 0x584:
                    case 0x585:
                    case 0x586:
                    case 0x587:
                    case 0x588:
                    case 0x589:
                    case 0x58a:
                    case 0x58b:
                    case 0x58c:
                    case 0x58d:
                    case 0x58e:
                    case 0x58f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;

                    case 0x5a0:
                    case 0x5a1:
                    case 0x5a2:
                    case 0x5a3:
                    case 0x5a4:
                    case 0x5a5:
                    case 0x5a6:
                    case 0x5a7:
                    case 0x5a8:
                    case 0x5a9:
                    case 0x5aa:
                    case 0x5ab:
                    case 0x5ac:
                    case 0x5ad:
                    case 0x5ae:
                    case 0x5af:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;

                    case 0x510:
                    case 0x511:
                    case 0x512:
                    case 0x513:
                    case 0x514:
                    case 0x515:
                    case 0x516:
                    case 0x517:
                    case 0x518:
                    case 0x519:
                    case 0x51a:
                    case 0x51b:
                    case 0x51c:
                    case 0x51d:
                    case 0x51e:
                    case 0x51f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;

                    case 0x530:
                    case 0x531:
                    case 0x532:
                    case 0x533:
                    case 0x534:
                    case 0x535:
                    case 0x536:
                    case 0x537:
                    case 0x538:
                    case 0x539:
                    case 0x53a:
                    case 0x53b:
                    case 0x53c:
                    case 0x53d:
                    case 0x53e:
                    case 0x53f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;

                    case 0x590:
                    case 0x591:
                    case 0x592:
                    case 0x593:
                    case 0x594:
                    case 0x595:
                    case 0x596:
                    case 0x597:
                    case 0x598:
                    case 0x599:
                    case 0x59a:
                    case 0x59b:
                    case 0x59c:
                    case 0x59d:
                    case 0x59e:
                    case 0x59f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;

                    case 0x5b0:
                    case 0x5b1:
                    case 0x5b2:
                    case 0x5b3:
                    case 0x5b4:
                    case 0x5b5:
                    case 0x5b6:
                    case 0x5b7:
                    case 0x5b8:
                    case 0x5b9:
                    case 0x5ba:
                    case 0x5bb:
                    case 0x5bc:
                    case 0x5bd:
                    case 0x5be:
                    case 0x5bf:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;

                    case 0x540:
                    case 0x541:
                    case 0x542:
                    case 0x543:
                    case 0x544:
                    case 0x545:
                    case 0x546:
                    case 0x547:
                    case 0x548:
                    case 0x549:
                    case 0x54a:
                    case 0x54b:
                    case 0x54c:
                    case 0x54d:
                    case 0x54e:
                    case 0x54f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;

                    case 0x560:
                    case 0x561:
                    case 0x562:
                    case 0x563:
                    case 0x564:
                    case 0x565:
                    case 0x566:
                    case 0x567:
                    case 0x568:
                    case 0x569:
                    case 0x56a:
                    case 0x56b:
                    case 0x56c:
                    case 0x56d:
                    case 0x56e:
                    case 0x56f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;

                    case 0x5c0:
                    case 0x5c1:
                    case 0x5c2:
                    case 0x5c3:
                    case 0x5c4:
                    case 0x5c5:
                    case 0x5c6:
                    case 0x5c7:
                    case 0x5c8:
                    case 0x5c9:
                    case 0x5ca:
                    case 0x5cb:
                    case 0x5cc:
                    case 0x5cd:
                    case 0x5ce:
                    case 0x5cf:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;

                    case 0x5e0:
                    case 0x5e1:
                    case 0x5e2:
                    case 0x5e3:
                    case 0x5e4:
                    case 0x5e5:
                    case 0x5e6:
                    case 0x5e7:
                    case 0x5e8:
                    case 0x5e9:
                    case 0x5ea:
                    case 0x5eb:
                    case 0x5ec:
                    case 0x5ed:
                    case 0x5ee:
                    case 0x5ef:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteByte(address, (byte)registers[(int)(dest)].I);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;

                    case 0x550:
                    case 0x551:
                    case 0x552:
                    case 0x553:
                    case 0x554:
                    case 0x555:
                    case 0x556:
                    case 0x557:
                    case 0x558:
                    case 0x559:
                    case 0x55a:
                    case 0x55b:
                    case 0x55c:
                    case 0x55d:
                    case 0x55e:
                    case 0x55f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;

                    case 0x570:
                    case 0x571:
                    case 0x572:
                    case 0x573:
                    case 0x574:
                    case 0x575:
                    case 0x576:
                    case 0x577:
                    case 0x578:
                    case 0x579:
                    case 0x57a:
                    case 0x57b:
                    case 0x57c:
                    case 0x57d:
                    case 0x57e:
                    case 0x57f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;

                    case 0x5d0:
                    case 0x5d1:
                    case 0x5d2:
                    case 0x5d3:
                    case 0x5d4:
                    case 0x5d5:
                    case 0x5d6:
                    case 0x5d7:
                    case 0x5d8:
                    case 0x5d9:
                    case 0x5da:
                    case 0x5db:
                    case 0x5dc:
                    case 0x5dd:
                    case 0x5de:
                    case 0x5df:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;

                    case 0x5f0:
                    case 0x5f1:
                    case 0x5f2:
                    case 0x5f3:
                    case 0x5f4:
                    case 0x5f5:
                    case 0x5f6:
                    case 0x5f7:
                    case 0x5f8:
                    case 0x5f9:
                    case 0x5fa:
                    case 0x5fb:
                    case 0x5fc:
                    case 0x5fd:
                    case 0x5fe:
                    case 0x5ff:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    default:
                        UndefinedDispatchOpcode(opcode);
                        break;
            }
        }
    }

    private void DispatchDataAndSingleTransferGroup6(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
    {
        unchecked
        {
            switch (opcode_hash)
            {
                    case 0x600:
                    case 0x608:

                    case 0x620:
                    case 0x628:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        registers[(int)(baseRegister)].I = (uint)(address - offset);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;
                    case 0x602:
                    case 0x60a:

                    case 0x622:
                    case 0x62a:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        registers[(int)(baseRegister)].I = (uint)(address - offset);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;
                    case 0x604:
                    case 0x60c:

                    case 0x624:
                    case 0x62c:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset;
                        if ((shift) != 0)
                        offset = (int)((int)registers[(int)(opcode & 15)].I >> shift);
                        else if ((registers[(int)(opcode & 15)].I & 0x80000000) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        registers[(int)(baseRegister)].I = (uint)(address - offset);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;
                    case 0x606:
                    case 0x60e:

                    case 0x626:
                    case 0x62e:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        if ((shift) != 0)
                        {

                            {
                                value = (uint)(((value << (32 - shift)) |
                                (value >> shift)));
                            };
                        }
                        else
                        {

                            {
                                shift = (registers[(int)RN_PSR_FLAGS].FLG.C ? 1 : 0);
                                value = (uint)(((value >> 1) |
                                ((uint)shift << 31)));
                            };
                        }
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        registers[(int)(baseRegister)].I = (uint)(address - value);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;
                    case 0x680:
                    case 0x688:

                    case 0x6a0:
                    case 0x6a8:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        registers[(int)(baseRegister)].I = (uint)(address + offset);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;
                    case 0x682:
                    case 0x68a:

                    case 0x6a2:
                    case 0x6aa:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        registers[(int)(baseRegister)].I = (uint)(address + offset);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;
                    case 0x684:
                    case 0x68c:

                    case 0x6a4:
                    case 0x6ac:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset;
                        if ((shift) != 0)
                        offset = (int)((int)registers[(int)(opcode & 15)].I >> shift);
                        else if ((registers[(int)(opcode & 15)].I & 0x80000000) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        registers[(int)(baseRegister)].I = (uint)(address + offset);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;
                    case 0x686:
                    case 0x68e:

                    case 0x6a6:
                    case 0x6ae:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        if ((shift) != 0)
                        {

                            {
                                value = (uint)(((value << (32 - shift)) |
                                (value >> shift)));
                            };
                        }
                        else
                        {

                            {
                                shift = (registers[(int)RN_PSR_FLAGS].FLG.C ? 1 : 0);
                                value = (uint)(((value >> 1) |
                                ((uint)shift << 31)));
                            };
                        }
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        registers[(int)(baseRegister)].I = (uint)(address + value);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;
                    case 0x610:
                    case 0x618:

                    case 0x630:
                    case 0x638:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address - offset);
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;
                    case 0x612:
                    case 0x61a:

                    case 0x632:
                    case 0x63a:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address - offset);
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;
                    case 0x614:
                    case 0x61c:

                    case 0x634:
                    case 0x63c:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset;
                        if ((shift) != 0)
                        offset = (int)((int)registers[(int)(opcode & 15)].I >> shift);
                        else if ((registers[(int)(opcode & 15)].I & 0x80000000) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address - offset);
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;
                    case 0x616:
                    case 0x61e:

                    case 0x636:
                    case 0x63e:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        if ((shift) != 0)
                        {

                            {
                                value = (uint)(((value << (32 - shift)) |
                                (value >> shift)));
                            };
                        }
                        else
                        {

                            {
                                shift = (registers[(int)RN_PSR_FLAGS].FLG.C ? 1 : 0);
                                value = (uint)(((value >> 1) |
                                ((uint)shift << 31)));
                            };
                        }
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address - value);
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;
                    case 0x690:
                    case 0x698:

                    case 0x6b0:
                    case 0x6b8:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address + offset);
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;
                    case 0x692:
                    case 0x69a:

                    case 0x6b2:
                    case 0x6ba:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address + offset);
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;
                    case 0x694:
                    case 0x69c:

                    case 0x6b4:
                    case 0x6bc:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset;
                        if ((shift) != 0)
                        offset = (int)((int)registers[(int)(opcode & 15)].I >> shift);
                        else if ((registers[(int)(opcode & 15)].I & 0x80000000) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address + offset);
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;
                    case 0x696:
                    case 0x69e:

                    case 0x6b6:
                    case 0x6be:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        if ((shift) != 0)
                        {

                            {
                                value = (uint)(((value << (32 - shift)) |
                                (value >> shift)));
                            };
                        }
                        else
                        {

                            {
                                shift = (registers[(int)RN_PSR_FLAGS].FLG.C ? 1 : 0);
                                value = (uint)(((value >> 1) |
                                ((uint)shift << 31)));
                            };
                        }
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address + value);
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;
                    case 0x640:
                    case 0x648:

                    case 0x660:
                    case 0x668:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        registers[(int)(baseRegister)].I = (uint)(address - offset);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x642:
                    case 0x64a:

                    case 0x662:
                    case 0x66a:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        registers[(int)(baseRegister)].I = (uint)(address - offset);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x644:
                    case 0x64c:

                    case 0x664:
                    case 0x66c:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset;
                        if ((shift) != 0)
                        offset = (int)((int)registers[(int)(opcode & 15)].I >> shift);
                        else if ((registers[(int)(opcode & 15)].I & 0x80000000) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        registers[(int)(baseRegister)].I = (uint)(address - offset);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x646:
                    case 0x64e:

                    case 0x666:
                    case 0x66e:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        if ((shift) != 0)
                        {

                            {
                                value = (uint)(((value << (32 - shift)) |
                                (value >> shift)));
                            };
                        }
                        else
                        {

                            {
                                shift = (registers[(int)RN_PSR_FLAGS].FLG.C ? 1 : 0);
                                value = (uint)(((value >> 1) |
                                ((uint)shift << 31)));
                            };
                        }
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        registers[(int)(baseRegister)].I = (uint)(address - value);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x6c0:
                    case 0x6c8:

                    case 0x6e0:
                    case 0x6e8:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        registers[(int)(baseRegister)].I = (uint)(address + offset);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x6c2:
                    case 0x6ca:

                    case 0x6e2:
                    case 0x6ea:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        registers[(int)(baseRegister)].I = (uint)(address + offset);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x6c4:
                    case 0x6cc:

                    case 0x6e4:
                    case 0x6ec:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset;
                        if ((shift) != 0)
                        offset = (int)((int)registers[(int)(opcode & 15)].I >> shift);
                        else if ((registers[(int)(opcode & 15)].I & 0x80000000) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        registers[(int)(baseRegister)].I = (uint)(address + offset);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x6c6:
                    case 0x6ce:

                    case 0x6e6:
                    case 0x6ee:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        if ((shift) != 0)
                        {

                            {
                                value = (uint)(((value << (32 - shift)) |
                                (value >> shift)));
                            };
                        }
                        else
                        {

                            {
                                shift = (registers[(int)RN_PSR_FLAGS].FLG.C ? 1 : 0);
                                value = (uint)(((value >> 1) |
                                ((uint)shift << 31)));
                            };
                        }
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        registers[(int)(baseRegister)].I = (uint)(address + value);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x650:
                    case 0x658:

                    case 0x670:
                    case 0x678:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address - offset);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x652:
                    case 0x65a:

                    case 0x672:
                    case 0x67a:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address - offset);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x654:
                    case 0x65c:

                    case 0x674:
                    case 0x67c:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset;
                        if ((shift) != 0)
                        offset = (int)((int)registers[(int)(opcode & 15)].I >> shift);
                        else if ((registers[(int)(opcode & 15)].I & 0x80000000) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address - offset);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x656:
                    case 0x65e:

                    case 0x676:
                    case 0x67e:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        if ((shift) != 0)
                        {

                            {
                                value = (uint)(((value << (32 - shift)) |
                                (value >> shift)));
                            };
                        }
                        else
                        {

                            {
                                shift = (registers[(int)RN_PSR_FLAGS].FLG.C ? 1 : 0);
                                value = (uint)(((value >> 1) |
                                ((uint)shift << 31)));
                            };
                        }
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address - value);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x6d0:
                    case 0x6d8:

                    case 0x6f0:
                    case 0x6f8:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address + offset);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x6d2:
                    case 0x6da:

                    case 0x6f2:
                    case 0x6fa:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address + offset);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x6d4:
                    case 0x6dc:

                    case 0x6f4:
                    case 0x6fc:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset;
                        if ((shift) != 0)
                        offset = (int)((int)registers[(int)(opcode & 15)].I >> shift);
                        else if ((registers[(int)(opcode & 15)].I & 0x80000000) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address + offset);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x6d6:
                    case 0x6de:

                    case 0x6f6:
                    case 0x6fe:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        if ((shift) != 0)
                        {

                            {
                                value = (uint)(((value << (32 - shift)) |
                                (value >> shift)));
                            };
                        }
                        else
                        {

                            {
                                shift = (registers[(int)RN_PSR_FLAGS].FLG.C ? 1 : 0);
                                value = (uint)(((value >> 1) |
                                ((uint)shift << 31)));
                            };
                        }
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address + value);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    default:
                        UndefinedDispatchOpcode(opcode);
                        break;
            }
        }
    }

    private void DispatchDataAndSingleTransferGroup7(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
    {
        unchecked
        {
            switch (opcode_hash)
            {
                    case 0x700:
                    case 0x708:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;
                    case 0x702:
                    case 0x70a:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;
                    case 0x704:
                    case 0x70c:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset;
                        if ((shift) != 0)
                        offset = (int)((int)registers[(int)(opcode & 15)].I >> shift);
                        else if ((registers[(int)(opcode & 15)].I & 0x80000000) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;
                    case 0x706:
                    case 0x70e:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        if ((shift) != 0)
                        {

                            {
                                value = (uint)(((value << (32 - shift)) |
                                (value >> shift)));
                            };
                        }
                        else
                        {

                            {
                                shift = (registers[(int)RN_PSR_FLAGS].FLG.C ? 1 : 0);
                                value = (uint)(((value >> 1) |
                                ((uint)shift << 31)));
                            };
                        }
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - value);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;
                    case 0x720:
                    case 0x728:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;
                    case 0x722:
                    case 0x72a:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;
                    case 0x724:
                    case 0x72c:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset;
                        if ((shift) != 0)
                        offset = (int)((int)registers[(int)(opcode & 15)].I >> shift);
                        else if ((registers[(int)(opcode & 15)].I & 0x80000000) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;
                    case 0x726:
                    case 0x72e:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        if ((shift) != 0)
                        {

                            {
                                value = (uint)(((value << (32 - shift)) |
                                (value >> shift)));
                            };
                        }
                        else
                        {

                            {
                                shift = (registers[(int)RN_PSR_FLAGS].FLG.C ? 1 : 0);
                                value = (uint)(((value >> 1) |
                                ((uint)shift << 31)));
                            };
                        }
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - value);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;
                    case 0x780:
                    case 0x788:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;
                    case 0x782:
                    case 0x78a:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;
                    case 0x784:
                    case 0x78c:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset;
                        if ((shift) != 0)
                        offset = (int)((int)registers[(int)(opcode & 15)].I >> shift);
                        else if ((registers[(int)(opcode & 15)].I & 0x80000000) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;
                    case 0x786:
                    case 0x78e:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        if ((shift) != 0)
                        {

                            {
                                value = (uint)(((value << (32 - shift)) |
                                (value >> shift)));
                            };
                        }
                        else
                        {

                            {
                                shift = (registers[(int)RN_PSR_FLAGS].FLG.C ? 1 : 0);
                                value = (uint)(((value >> 1) |
                                ((uint)shift << 31)));
                            };
                        }
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + value);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;
                    case 0x7a0:
                    case 0x7a8:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;
                    case 0x7a2:
                    case 0x7aa:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;
                    case 0x7a4:
                    case 0x7ac:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset;
                        if ((shift) != 0)
                        offset = (int)((int)registers[(int)(opcode & 15)].I >> shift);
                        else if ((registers[(int)(opcode & 15)].I & 0x80000000) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;
                    case 0x7a6:
                    case 0x7ae:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        if ((shift) != 0)
                        {

                            {
                                value = (uint)(((value << (32 - shift)) |
                                (value >> shift)));
                            };
                        }
                        else
                        {

                            {
                                shift = (registers[(int)RN_PSR_FLAGS].FLG.C ? 1 : 0);
                                value = (uint)(((value >> 1) |
                                ((uint)shift << 31)));
                            };
                        }
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + value);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteMemory(address, registers[(int)(dest)].I);
                        clockTicks += 2 + CPUUpdateTicksAccess32(address);
                    }
                    break;
                    case 0x710:
                    case 0x718:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;
                    case 0x712:
                    case 0x71a:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;
                    case 0x714:
                    case 0x71c:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset;
                        if ((shift) != 0)
                        offset = (int)((int)registers[(int)(opcode & 15)].I >> shift);
                        else if ((registers[(int)(opcode & 15)].I & 0x80000000) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;
                    case 0x716:
                    case 0x71e:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        if ((shift) != 0)
                        {

                            {
                                value = (uint)(((value << (32 - shift)) |
                                (value >> shift)));
                            };
                        }
                        else
                        {

                            {
                                shift = (registers[(int)RN_PSR_FLAGS].FLG.C ? 1 : 0);
                                value = (uint)(((value >> 1) |
                                ((uint)shift << 31)));
                            };
                        }
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - value);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;
                    case 0x730:
                    case 0x738:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;
                    case 0x732:
                    case 0x73a:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;
                    case 0x734:
                    case 0x73c:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset;
                        if ((shift) != 0)
                        offset = (int)((int)registers[(int)(opcode & 15)].I >> shift);
                        else if ((registers[(int)(opcode & 15)].I & 0x80000000) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;
                    case 0x736:
                    case 0x73e:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        if ((shift) != 0)
                        {

                            {
                                value = (uint)(((value << (32 - shift)) |
                                (value >> shift)));
                            };
                        }
                        else
                        {

                            {
                                shift = (registers[(int)RN_PSR_FLAGS].FLG.C ? 1 : 0);
                                value = (uint)(((value >> 1) |
                                ((uint)shift << 31)));
                            };
                        }
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - value);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;
                    case 0x790:
                    case 0x798:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;
                    case 0x792:
                    case 0x79a:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;
                    case 0x794:
                    case 0x79c:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset;
                        if ((shift) != 0)
                        offset = (int)((int)registers[(int)(opcode & 15)].I >> shift);
                        else if ((registers[(int)(opcode & 15)].I & 0x80000000) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;
                    case 0x796:
                    case 0x79e:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        if ((shift) != 0)
                        {

                            {
                                value = (uint)(((value << (32 - shift)) |
                                (value >> shift)));
                            };
                        }
                        else
                        {

                            {
                                shift = (registers[(int)RN_PSR_FLAGS].FLG.C ? 1 : 0);
                                value = (uint)(((value >> 1) |
                                ((uint)shift << 31)));
                            };
                        }
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + value);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;
                    case 0x7b0:
                    case 0x7b8:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;
                    case 0x7b2:
                    case 0x7ba:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;
                    case 0x7b4:
                    case 0x7bc:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset;
                        if ((shift) != 0)
                        offset = (int)((int)registers[(int)(opcode & 15)].I >> shift);
                        else if ((registers[(int)(opcode & 15)].I & 0x80000000) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;
                    case 0x7b6:
                    case 0x7be:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        if ((shift) != 0)
                        {

                            {
                                value = (uint)(((value << (32 - shift)) |
                                (value >> shift)));
                            };
                        }
                        else
                        {

                            {
                                shift = (registers[(int)RN_PSR_FLAGS].FLG.C ? 1 : 0);
                                value = (uint)(((value >> 1) |
                                ((uint)shift << 31)));
                            };
                        }
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + value);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                        clockTicks += 3 + CPUUpdateTicksAccess32(address);
                        if (dest == 15)
                        {
                            clockTicks += 2;
                            registers[15].I &= (uint)(0xFFFFFFFC);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;
                    case 0x740:
                    case 0x748:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x742:
                    case 0x74a:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x744:
                    case 0x74c:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset;
                        if ((shift) != 0)
                        offset = (int)((int)registers[(int)(opcode & 15)].I >> shift);
                        else if ((registers[(int)(opcode & 15)].I & 0x80000000) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x746:
                    case 0x74e:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        if ((shift) != 0)
                        {

                            {
                                value = (uint)(((value << (32 - shift)) |
                                (value >> shift)));
                            };
                        }
                        else
                        {

                            {
                                shift = (registers[(int)RN_PSR_FLAGS].FLG.C ? 1 : 0);
                                value = (uint)(((value >> 1) |
                                ((uint)shift << 31)));
                            };
                        }
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - value);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x760:
                    case 0x768:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x762:
                    case 0x76a:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x764:
                    case 0x76c:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset;
                        if ((shift) != 0)
                        offset = (int)((int)registers[(int)(opcode & 15)].I >> shift);
                        else if ((registers[(int)(opcode & 15)].I & 0x80000000) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x766:
                    case 0x76e:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        if ((shift) != 0)
                        {

                            {
                                value = (uint)(((value << (32 - shift)) |
                                (value >> shift)));
                            };
                        }
                        else
                        {

                            {
                                shift = (registers[(int)RN_PSR_FLAGS].FLG.C ? 1 : 0);
                                value = (uint)(((value >> 1) |
                                ((uint)shift << 31)));
                            };
                        }
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - value);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x7c0:
                    case 0x7c8:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x7c2:
                    case 0x7ca:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x7c4:
                    case 0x7cc:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset;
                        if ((shift) != 0)
                        offset = (int)((int)registers[(int)(opcode & 15)].I >> shift);
                        else if ((registers[(int)(opcode & 15)].I & 0x80000000) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x7c6:
                    case 0x7ce:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        if ((shift) != 0)
                        {

                            {
                                value = (uint)(((value << (32 - shift)) |
                                (value >> shift)));
                            };
                        }
                        else
                        {

                            {
                                shift = (registers[(int)RN_PSR_FLAGS].FLG.C ? 1 : 0);
                                value = (uint)(((value >> 1) |
                                ((uint)shift << 31)));
                            };
                        }
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + value);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x7e0:
                    case 0x7e8:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x7e2:
                    case 0x7ea:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x7e4:
                    case 0x7ec:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset;
                        if ((shift) != 0)
                        offset = (int)((int)registers[(int)(opcode & 15)].I >> shift);
                        else if ((registers[(int)(opcode & 15)].I & 0x80000000) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x7e6:
                    case 0x7ee:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        if ((shift) != 0)
                        {

                            {
                                value = (uint)(((value << (32 - shift)) |
                                (value >> shift)));
                            };
                        }
                        else
                        {

                            {
                                shift = (registers[(int)RN_PSR_FLAGS].FLG.C ? 1 : 0);
                                value = (uint)(((value >> 1) |
                                ((uint)shift << 31)));
                            };
                        }
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + value);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x750:
                    case 0x758:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x752:
                    case 0x75a:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x754:
                    case 0x75c:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset;
                        if ((shift) != 0)
                        offset = (int)((int)registers[(int)(opcode & 15)].I >> shift);
                        else if ((registers[(int)(opcode & 15)].I & 0x80000000) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x756:
                    case 0x75e:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        if ((shift) != 0)
                        {

                            {
                                value = (uint)(((value << (32 - shift)) |
                                (value >> shift)));
                            };
                        }
                        else
                        {

                            {
                                shift = (registers[(int)RN_PSR_FLAGS].FLG.C ? 1 : 0);
                                value = (uint)(((value >> 1) |
                                ((uint)shift << 31)));
                            };
                        }
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - value);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x770:
                    case 0x778:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x772:
                    case 0x77a:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x774:
                    case 0x77c:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset;
                        if ((shift) != 0)
                        offset = (int)((int)registers[(int)(opcode & 15)].I >> shift);
                        else if ((registers[(int)(opcode & 15)].I & 0x80000000) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x776:
                    case 0x77e:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        if ((shift) != 0)
                        {

                            {
                                value = (uint)(((value << (32 - shift)) |
                                (value >> shift)));
                            };
                        }
                        else
                        {

                            {
                                shift = (registers[(int)RN_PSR_FLAGS].FLG.C ? 1 : 0);
                                value = (uint)(((value >> 1) |
                                ((uint)shift << 31)));
                            };
                        }
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - value);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x7d0:
                    case 0x7d8:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x7d2:
                    case 0x7da:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x7d4:
                    case 0x7dc:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset;
                        if ((shift) != 0)
                        offset = (int)((int)registers[(int)(opcode & 15)].I >> shift);
                        else if ((registers[(int)(opcode & 15)].I & 0x80000000) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x7d6:
                    case 0x7de:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        if ((shift) != 0)
                        {

                            {
                                value = (uint)(((value << (32 - shift)) |
                                (value >> shift)));
                            };
                        }
                        else
                        {

                            {
                                shift = (registers[(int)RN_PSR_FLAGS].FLG.C ? 1 : 0);
                                value = (uint)(((value >> 1) |
                                ((uint)shift << 31)));
                            };
                        }
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + value);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x7f0:
                    case 0x7f8:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x7f2:
                    case 0x7fa:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x7f4:
                    case 0x7fc:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset;
                        if ((shift) != 0)
                        offset = (int)((int)registers[(int)(opcode & 15)].I >> shift);
                        else if ((registers[(int)(opcode & 15)].I & 0x80000000) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;
                    case 0x7f6:
                    case 0x7fe:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        if ((shift) != 0)
                        {

                            {
                                value = (uint)(((value << (32 - shift)) |
                                (value >> shift)));
                            };
                        }
                        else
                        {

                            {
                                shift = (registers[(int)RN_PSR_FLAGS].FLG.C ? 1 : 0);
                                value = (uint)(((value >> 1) |
                                ((uint)shift << 31)));
                            };
                        }
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + value);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                        clockTicks += 3 + CPUUpdateTicksAccess16(address);
                    }
                    break;

                    default:
                        UndefinedDispatchOpcode(opcode);
                        break;
            }
        }
    }

    private void DispatchMultipleTransfer(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
    {
        unchecked
        {
            switch (opcode_hash >> 8)
            {
                case 8: DispatchMultipleTransferGroup8(opcode_hash, opcode, registers, ref clockTicks); break;
                case 9: DispatchMultipleTransferGroup9(opcode_hash, opcode, registers, ref clockTicks); break;
                default: UndefinedDispatchOpcode(opcode); break;
            }
        }
    }

    private void DispatchMultipleTransferGroup8(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
    {
        unchecked
        {
            switch (opcode_hash)
            {
                    case 0x800:
                    case 0x801:
                    case 0x802:
                    case 0x803:
                    case 0x804:
                    case 0x805:
                    case 0x806:
                    case 0x807:
                    case 0x808:
                    case 0x809:
                    case 0x80a:
                    case 0x80b:
                    case 0x80c:
                    case 0x80d:
                    case 0x80e:
                    case 0x80f:

                    {
                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint temp = (uint)(registers[(int)(baseRegister)].I -
                        4 * (CpuBitsSet[(int)(opcode & 255)] + CpuBitsSet[(int)((opcode >> 8) & 255)]));
                        uint address = (uint)((temp + 4) & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;

                        uint mask = opcode & 0x7FFFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            CPUWriteMemory(address, registers[register].I);
                            if ((offset == 0))
                            {
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                offset = 1;
                            }
                            else
                            {
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            }
                            address += (uint)(4);
                        }
                        if ((opcode & 32768) != 0)
                        {
                            CPUWriteMemory(address, registers[15].I+4);
                            if ((offset == 0))
                            clockTicks += 1 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                        }
                    }
                    break;

                    case 0x820:
                    case 0x821:
                    case 0x822:
                    case 0x823:
                    case 0x824:
                    case 0x825:
                    case 0x826:
                    case 0x827:
                    case 0x828:
                    case 0x829:
                    case 0x82a:
                    case 0x82b:
                    case 0x82c:
                    case 0x82d:
                    case 0x82e:
                    case 0x82f:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint temp = (uint)(registers[(int)(baseRegister)].I -
                        4 * (CpuBitsSet[(int)(opcode & 255)] + CpuBitsSet[(int)((opcode >> 8) & 255)]));
                        uint address = (uint)((temp+4) & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;

                        uint mask = opcode & 0x7FFFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            CPUWriteMemory(address, registers[register].I);
                            if ((offset == 0))
                            {
                                registers[(int)(baseRegister)].I = (uint)(temp);
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                offset = 1;
                            }
                            else
                            {
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            }
                            address += (uint)(4);
                        }
                        if ((opcode & 32768) != 0)
                        {
                            CPUWriteMemory(address, registers[15].I+4);
                            if ((offset == 0))
                            clockTicks += 1 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            registers[(int)(baseRegister)].I = (uint)(temp);
                        }
                    }
                    break;

                    case 0x840:
                    case 0x841:
                    case 0x842:
                    case 0x843:
                    case 0x844:
                    case 0x845:
                    case 0x846:
                    case 0x847:
                    case 0x848:
                    case 0x849:
                    case 0x84a:
                    case 0x84b:
                    case 0x84c:
                    case 0x84d:
                    case 0x84e:
                    case 0x84f:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint temp = (uint)(registers[(int)(baseRegister)].I -
                        4 * (CpuBitsSet[(int)(opcode & 255)] + CpuBitsSet[(int)((opcode >> 8) & 255)]));
                        uint address = (uint)((temp+4) & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;

                        uint mask = opcode & 0x00FFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            CPUWriteMemory(address, registers[register].I);
                            if ((offset == 0))
                            {
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                offset = 1;
                            }
                            else
                            {
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            }
                            address += (uint)(4);
                        }

#if ARM7_CPU_READ_MEMORY_QUICK
                        if (ArmMode == 0x11)
                        {

                            uint maskR8ToR12 = opcode & 0x1F00u;
                            while (maskR8ToR12 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                maskR8ToR12 &= maskR8ToR12 - 1;
                                CPUWriteMemory(address, registers[(int)R8_FIQ + (register - 8)].I);
                                if ((offset == 0))
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }
                        else
#else
                        verify(ArmMode==0);
#endif
                        {

                            uint maskR8ToR12 = opcode & 0x1F00u;
                            while (maskR8ToR12 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                maskR8ToR12 &= maskR8ToR12 - 1;
                                CPUWriteMemory(address, registers[register].I);
                                if ((offset == 0))
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }
#if ARM7_CPU_READ_MEMORY_QUICK
                        if (ArmMode != 0x10 && ArmMode != 0x1f)
                        {

                            uint maskR13ToR14 = opcode & 0x6000u;
                            while (maskR13ToR14 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                maskR13ToR14 &= maskR13ToR14 - 1;
                                CPUWriteMemory(address, registers[(int)R13_USR + (register - 13)].I);
                                if ((offset == 0))
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }
                        else
#endif
                        {

                            uint maskR13ToR14 = opcode & 0x6000u;
                            while (maskR13ToR14 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                maskR13ToR14 &= maskR13ToR14 - 1;
                                CPUWriteMemory(address, registers[register].I);
                                if ((offset == 0))
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }

                        if ((opcode & 32768) != 0)
                        {
                            CPUWriteMemory(address, registers[15].I+4);
                            if ((offset == 0))
                            clockTicks += 1 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                        }
                    }
                    break;

                    case 0x860:
                    case 0x861:
                    case 0x862:
                    case 0x863:
                    case 0x864:
                    case 0x865:
                    case 0x866:
                    case 0x867:
                    case 0x868:
                    case 0x869:
                    case 0x86a:
                    case 0x86b:
                    case 0x86c:
                    case 0x86d:
                    case 0x86e:
                    case 0x86f:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint temp = (uint)(registers[(int)(baseRegister)].I -
                        4 * (CpuBitsSet[(int)(opcode & 255)] + CpuBitsSet[(int)((opcode >> 8) & 255)]));
                        uint address = (uint)((temp+4) & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;

                        uint mask = opcode & 0x00FFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            CPUWriteMemory(address, registers[register].I);
                            if ((offset == 0))
                            {
                                registers[(int)(baseRegister)].I = (uint)(temp);
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                offset = 1;
                            }
                            else
                            {
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            }
                            address += (uint)(4);
                        }

#if ARM7_CPU_READ_MEMORY_QUICK
                        if (ArmMode == 0x11)
                        {

                            uint maskR8ToR12 = opcode & 0x1F00u;
                            while (maskR8ToR12 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                maskR8ToR12 &= maskR8ToR12 - 1;
                                CPUWriteMemory(address, registers[(int)R8_FIQ + (register - 8)].I);
                                if ((offset == 0))
                                {
                                    registers[(int)(baseRegister)].I = (uint)(temp);
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }
                        else
#else
                        verify(ArmMode==0);
#endif
                        {

                            uint maskR8ToR12 = opcode & 0x1F00u;
                            while (maskR8ToR12 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                maskR8ToR12 &= maskR8ToR12 - 1;
                                CPUWriteMemory(address, registers[register].I);
                                if ((offset == 0))
                                {
                                    registers[(int)(baseRegister)].I = (uint)(temp);
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }

#if ARM7_CPU_READ_MEMORY_QUICK
                        if (ArmMode != 0x10 && ArmMode != 0x1f)
                        {

                            uint maskR13ToR14 = opcode & 0x6000u;
                            while (maskR13ToR14 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                maskR13ToR14 &= maskR13ToR14 - 1;
                                CPUWriteMemory(address, registers[(int)R13_USR + (register - 13)].I);
                                if ((offset == 0))
                                {
                                    registers[(int)(baseRegister)].I = (uint)(temp);
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }
                        else
#endif
                        {

                            uint maskR13ToR14 = opcode & 0x6000u;
                            while (maskR13ToR14 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                maskR13ToR14 &= maskR13ToR14 - 1;
                                CPUWriteMemory(address, registers[register].I);
                                if ((offset == 0))
                                {
                                    registers[(int)(baseRegister)].I = (uint)(temp);
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }

                        if ((opcode & 32768) != 0)
                        {
                            CPUWriteMemory(address, registers[15].I+4);
                            if ((offset == 0))
                            clockTicks += 1 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            registers[(int)(baseRegister)].I = (uint)(temp);
                        }
                    }
                    break;

                    case 0x880:
                    case 0x881:
                    case 0x882:
                    case 0x883:
                    case 0x884:
                    case 0x885:
                    case 0x886:
                    case 0x887:
                    case 0x888:
                    case 0x889:
                    case 0x88a:
                    case 0x88b:
                    case 0x88c:
                    case 0x88d:
                    case 0x88e:
                    case 0x88f:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint address = (uint)(registers[(int)(baseRegister)].I & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;

                        uint mask = opcode & 0x7FFFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            CPUWriteMemory(address, registers[register].I);
                            if ((offset == 0))
                            {
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                offset = 1;
                            }
                            else
                            {
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            }
                            address += (uint)(4);
                        }
                        if ((opcode & 32768) != 0)
                        {
                            CPUWriteMemory(address, registers[15].I+4);
                            if ((offset == 0))
                            clockTicks += 1 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                        }
                    }
                    break;

                    case 0x8a0:
                    case 0x8a1:
                    case 0x8a2:
                    case 0x8a3:
                    case 0x8a4:
                    case 0x8a5:
                    case 0x8a6:
                    case 0x8a7:
                    case 0x8a8:
                    case 0x8a9:
                    case 0x8aa:
                    case 0x8ab:
                    case 0x8ac:
                    case 0x8ad:
                    case 0x8ae:
                    case 0x8af:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint address = (uint)(registers[(int)(baseRegister)].I & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;
                        uint temp = (uint)(registers[(int)(baseRegister)].I + 4*(CpuBitsSet[(int)(opcode & 0xFF)] +
                        CpuBitsSet[(int)((opcode >> 8) & 255)]));

                        uint mask = opcode & 0x7FFFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            CPUWriteMemory(address, registers[register].I);
                            if ((offset == 0))
                            {
                                registers[(int)(baseRegister)].I = (uint)(temp);
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                offset = 1;
                            }
                            else
                            {
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            }
                            address += (uint)(4);
                        }
                        if ((opcode & 32768) != 0)
                        {
                            CPUWriteMemory(address, registers[15].I+4);
                            if ((offset == 0))
                            {
                                registers[(int)(baseRegister)].I = (uint)(temp);
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                            }
                            else
                            clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                        }
                    }
                    break;

                    case 0x8c0:
                    case 0x8c1:
                    case 0x8c2:
                    case 0x8c3:
                    case 0x8c4:
                    case 0x8c5:
                    case 0x8c6:
                    case 0x8c7:
                    case 0x8c8:
                    case 0x8c9:
                    case 0x8ca:
                    case 0x8cb:
                    case 0x8cc:
                    case 0x8cd:
                    case 0x8ce:
                    case 0x8cf:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint address = (uint)(registers[(int)(baseRegister)].I & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;

                        uint mask = opcode & 0x00FFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            CPUWriteMemory(address, registers[register].I);
                            if ((offset == 0))
                            {
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                offset = 1;
                            }
                            else
                            {
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            }
                            address += (uint)(4);
                        }
#if ARM7_CPU_READ_MEMORY_QUICK
                        if (ArmMode == 0x11)
                        {

                            uint maskR8ToR12 = opcode & 0x1F00u;
                            while (maskR8ToR12 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                maskR8ToR12 &= maskR8ToR12 - 1;
                                CPUWriteMemory(address, registers[(int)R8_FIQ + (register - 8)].I);
                                if ((offset == 0))
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }
                        else
#else
                        verify(ArmMode==0);
#endif
                        {

                            uint maskR8ToR12 = opcode & 0x1F00u;
                            while (maskR8ToR12 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                maskR8ToR12 &= maskR8ToR12 - 1;
                                CPUWriteMemory(address, registers[register].I);
                                if ((offset == 0))
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }
#if ARM7_CPU_READ_MEMORY_QUICK
                        if (ArmMode != 0x10 && ArmMode != 0x1f)
                        {

                            uint maskR13ToR14 = opcode & 0x6000u;
                            while (maskR13ToR14 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                maskR13ToR14 &= maskR13ToR14 - 1;
                                CPUWriteMemory(address, registers[(int)R13_USR + (register - 13)].I);
                                if ((offset == 0))
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }
                        else
#endif
                        {

                            uint maskR13ToR14 = opcode & 0x6000u;
                            while (maskR13ToR14 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                maskR13ToR14 &= maskR13ToR14 - 1;
                                CPUWriteMemory(address, registers[register].I);
                                if ((offset == 0))
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }
                        if ((opcode & 32768) != 0)
                        {
                            CPUWriteMemory(address, registers[15].I+4);
                            if ((offset == 0))
                            clockTicks += 1 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                        }
                    }
                    break;

                    case 0x8e0:
                    case 0x8e1:
                    case 0x8e2:
                    case 0x8e3:
                    case 0x8e4:
                    case 0x8e5:
                    case 0x8e6:
                    case 0x8e7:
                    case 0x8e8:
                    case 0x8e9:
                    case 0x8ea:
                    case 0x8eb:
                    case 0x8ec:
                    case 0x8ed:
                    case 0x8ee:
                    case 0x8ef:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint address = (uint)(registers[(int)(baseRegister)].I & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;
                        uint temp = (uint)(registers[(int)(baseRegister)].I + 4*(CpuBitsSet[(int)(opcode & 0xFF)] +
                        CpuBitsSet[(int)((opcode >> 8) & 255)]));

                        uint mask = opcode & 0x00FFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            CPUWriteMemory(address, registers[register].I);
                            if ((offset == 0))
                            {
                                registers[(int)(baseRegister)].I = (uint)(temp);
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                offset = 1;
                            }
                            else
                            {
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            }
                            address += (uint)(4);
                        }

#if ARM7_CPU_READ_MEMORY_QUICK
                        if (ArmMode == 0x11)
                        {

                            uint maskR8ToR12 = opcode & 0x1F00u;
                            while (maskR8ToR12 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                maskR8ToR12 &= maskR8ToR12 - 1;
                                CPUWriteMemory(address, registers[(int)R8_FIQ + (register - 8)].I);
                                if ((offset == 0))
                                {
                                    registers[(int)(baseRegister)].I = (uint)(temp);
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }
                        else
#else
                        verify(ArmMode==0);
#endif
                        {

                            uint maskR8ToR12 = opcode & 0x1F00u;
                            while (maskR8ToR12 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                maskR8ToR12 &= maskR8ToR12 - 1;
                                CPUWriteMemory(address, registers[register].I);
                                if ((offset == 0))
                                {
                                    registers[(int)(baseRegister)].I = (uint)(temp);
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }

#if ARM7_CPU_READ_MEMORY_QUICK
                        if (ArmMode != 0x10 && ArmMode != 0x1f)
                        {

                            uint maskR13ToR14 = opcode & 0x6000u;
                            while (maskR13ToR14 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                maskR13ToR14 &= maskR13ToR14 - 1;
                                CPUWriteMemory(address, registers[(int)R13_USR + (register - 13)].I);
                                if ((offset == 0))
                                {
                                    registers[(int)(baseRegister)].I = (uint)(temp);
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }
                        else
#endif
                        {

                            uint maskR13ToR14 = opcode & 0x6000u;
                            while (maskR13ToR14 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                maskR13ToR14 &= maskR13ToR14 - 1;
                                CPUWriteMemory(address, registers[register].I);
                                if ((offset == 0))
                                {
                                    registers[(int)(baseRegister)].I = (uint)(temp);
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }
                        if ((opcode & 32768) != 0)
                        {
                            CPUWriteMemory(address, registers[15].I+4);
                            if ((offset == 0))
                            {
                                registers[(int)(baseRegister)].I = (uint)(temp);
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                            }
                            else
                            clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                        }
                    }
                    break;

                    case 0x810:
                    case 0x811:
                    case 0x812:
                    case 0x813:
                    case 0x814:
                    case 0x815:
                    case 0x816:
                    case 0x817:
                    case 0x818:
                    case 0x819:
                    case 0x81a:
                    case 0x81b:
                    case 0x81c:
                    case 0x81d:
                    case 0x81e:
                    case 0x81f:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint temp = (uint)(registers[(int)(baseRegister)].I -
                        4 * (CpuBitsSet[(int)(opcode & 255)] + CpuBitsSet[(int)((opcode >> 8) & 255)]));
                        uint address = (uint)((temp + 4) & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;

                        uint mask = opcode & 0x7FFFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            registers[register].I = (uint)(CPUReadMemory(address));
                            if ((offset) != 0)
                            clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            else
                            {
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                offset = 1;
                            }
                            address += (uint)(4);
                        }
                        if ((opcode & 32768) != 0)
                        {
                            registers[15].I = (uint)(CPUReadMemory(address));
                            if ((offset == 0))
                            clockTicks += 2 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 2 + CPUUpdateTicksAccessSeq32(address);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;

                    case 0x830:
                    case 0x831:
                    case 0x832:
                    case 0x833:
                    case 0x834:
                    case 0x835:
                    case 0x836:
                    case 0x837:
                    case 0x838:
                    case 0x839:
                    case 0x83a:
                    case 0x83b:
                    case 0x83c:
                    case 0x83d:
                    case 0x83e:
                    case 0x83f:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint temp = (uint)(registers[(int)(baseRegister)].I -
                        4 * (CpuBitsSet[(int)(opcode & 255)] + CpuBitsSet[(int)((opcode >> 8) & 255)]));
                        uint address = (uint)((temp + 4) & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;

                        uint mask = opcode & 0x7FFFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            registers[register].I = (uint)(CPUReadMemory(address));
                            if ((offset) != 0)
                            clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            else
                            {
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                offset = 1;
                            }
                            address += (uint)(4);
                        }
                        if ((opcode & 32768) != 0)
                        {
                            registers[15].I = (uint)(CPUReadMemory(address));
                            if ((offset == 0))
                            clockTicks += 2 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 2 + CPUUpdateTicksAccessSeq32(address);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        if (!((opcode & (1u << baseRegister)) != 0))
                        registers[(int)(baseRegister)].I = (uint)(temp);
                    }
                    break;

                    case 0x850:
                    case 0x851:
                    case 0x852:
                    case 0x853:
                    case 0x854:
                    case 0x855:
                    case 0x856:
                    case 0x857:
                    case 0x858:
                    case 0x859:
                    case 0x85a:
                    case 0x85b:
                    case 0x85c:
                    case 0x85d:
                    case 0x85e:
                    case 0x85f:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint temp = (uint)(registers[(int)(baseRegister)].I -
                        4 * (CpuBitsSet[(int)(opcode & 255)] + CpuBitsSet[(int)((opcode >> 8) & 255)]));
                        uint address = (uint)((temp + 4) & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;
                        if ((opcode & 0x8000) != 0)
                        {

                            uint mask = opcode & 0x7FFFu;
                            while (mask != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(mask);
                                mask &= mask - 1;
                                registers[register].I = (uint)(CPUReadMemory(address));
                                if ((offset) != 0)
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                address += (uint)(4);
                            }

                            registers[15].I = (uint)(CPUReadMemory(address));
                            if ((offset == 0))
                            clockTicks += 2 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 2 + CPUUpdateTicksAccessSeq32(address);

                            CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            {
                                ArmNextPC = (uint)(registers[15].I & 0xFFFFFFFC);
                                registers[15].I = (uint)(ArmNextPC + 4);
                            }
                        }
                        else
                        {

                            uint mask = opcode & 0x00FFu;
                            while (mask != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(mask);
                                mask &= mask - 1;
                                registers[register].I = (uint)(CPUReadMemory(address));
                                if ((offset) != 0)
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                address += (uint)(4);
                            }

#if ARM7_CPU_READ_MEMORY_QUICK
                            if (ArmMode == 0x11)
                            {

                                uint maskR8ToR12 = opcode & 0x1F00u;
                                while (maskR8ToR12 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                    maskR8ToR12 &= maskR8ToR12 - 1;
                                    registers[(int)R8_FIQ + (register - 8)].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }
                            else
#else
                            verify(ArmMode==0);
#endif
                            {

                                uint maskR8ToR12 = opcode & 0x1F00u;
                                while (maskR8ToR12 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                    maskR8ToR12 &= maskR8ToR12 - 1;
                                    registers[register].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }

#if ARM7_CPU_READ_MEMORY_QUICK
                            if (ArmMode != 0x10 && ArmMode != 0x1f)
                            {

                                uint maskR13ToR14 = opcode & 0x6000u;
                                while (maskR13ToR14 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                    maskR13ToR14 &= maskR13ToR14 - 1;
                                    registers[(int)R13_USR + (register - 13)].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }
                            else
#endif
                            {

                                uint maskR13ToR14 = opcode & 0x6000u;
                                while (maskR13ToR14 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                    maskR13ToR14 &= maskR13ToR14 - 1;
                                    registers[register].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }
                        }
                    }
                    break;

                    case 0x870:
                    case 0x871:
                    case 0x872:
                    case 0x873:
                    case 0x874:
                    case 0x875:
                    case 0x876:
                    case 0x877:
                    case 0x878:
                    case 0x879:
                    case 0x87a:
                    case 0x87b:
                    case 0x87c:
                    case 0x87d:
                    case 0x87e:
                    case 0x87f:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint temp = (uint)(registers[(int)(baseRegister)].I -
                        4 * (CpuBitsSet[(int)(opcode & 255)] + CpuBitsSet[(int)((opcode >> 8) & 255)]));
                        uint address = (uint)((temp + 4) & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;
                        if ((opcode & 0x8000) != 0)
                        {

                            uint mask = opcode & 0x7FFFu;
                            while (mask != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(mask);
                                mask &= mask - 1;
                                registers[register].I = (uint)(CPUReadMemory(address));
                                if ((offset) != 0)
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                address += (uint)(4);
                            }

                            registers[15].I = (uint)(CPUReadMemory(address));
                            if ((offset == 0))
                            clockTicks += 2 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 2 + CPUUpdateTicksAccessSeq32(address);

                            if (!((opcode & (1u << baseRegister)) != 0))
                            registers[(int)(baseRegister)].I = (uint)(temp);

                            CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            {
                                ArmNextPC = (uint)(registers[15].I & 0xFFFFFFFC);
                                registers[15].I = (uint)(ArmNextPC + 4);
                            }
                        }
                        else
                        {

                            uint mask = opcode & 0x00FFu;
                            while (mask != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(mask);
                                mask &= mask - 1;
                                registers[register].I = (uint)(CPUReadMemory(address));
                                if ((offset) != 0)
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                address += (uint)(4);
                            }

#if ARM7_CPU_READ_MEMORY_QUICK
                            if (ArmMode == 0x11)
                            {

                                uint maskR8ToR12 = opcode & 0x1F00u;
                                while (maskR8ToR12 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                    maskR8ToR12 &= maskR8ToR12 - 1;
                                    registers[(int)R8_FIQ + (register - 8)].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }
                            else
#else
                            verify(ArmMode==0);
#endif
                            {

                                uint maskR8ToR12 = opcode & 0x1F00u;
                                while (maskR8ToR12 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                    maskR8ToR12 &= maskR8ToR12 - 1;
                                    registers[register].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }

#if ARM7_CPU_READ_MEMORY_QUICK
                            if (ArmMode != 0x10 && ArmMode != 0x1f)
                            {

                                uint maskR13ToR14 = opcode & 0x6000u;
                                while (maskR13ToR14 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                    maskR13ToR14 &= maskR13ToR14 - 1;
                                    registers[(int)R13_USR + (register - 13)].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }
                            else
#endif
                            {

                                uint maskR13ToR14 = opcode & 0x6000u;
                                while (maskR13ToR14 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                    maskR13ToR14 &= maskR13ToR14 - 1;
                                    registers[register].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }

                            if (!((opcode & (1u << baseRegister)) != 0))
                            registers[(int)(baseRegister)].I = (uint)(temp);
                        }
                    }
                    break;

                    case 0x890:
                    case 0x891:
                    case 0x892:
                    case 0x893:
                    case 0x894:
                    case 0x895:
                    case 0x896:
                    case 0x897:
                    case 0x898:
                    case 0x899:
                    case 0x89a:
                    case 0x89b:
                    case 0x89c:
                    case 0x89d:
                    case 0x89e:
                    case 0x89f:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint address = (uint)(registers[(int)(baseRegister)].I & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;

                        uint mask = opcode & 0x7FFFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            registers[register].I = (uint)(CPUReadMemory(address));
                            if ((offset) != 0)
                            clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            else
                            {
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                offset = 1;
                            }
                            address += (uint)(4);
                        }
                        if ((opcode & 32768) != 0)
                        {
                            registers[15].I = (uint)(CPUReadMemory(address));
                            if ((offset == 0))
                            clockTicks += 2 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 2 + CPUUpdateTicksAccessSeq32(address);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;

                    case 0x8b0:
                    case 0x8b1:
                    case 0x8b2:
                    case 0x8b3:
                    case 0x8b4:
                    case 0x8b5:
                    case 0x8b6:
                    case 0x8b7:
                    case 0x8b8:
                    case 0x8b9:
                    case 0x8ba:
                    case 0x8bb:
                    case 0x8bc:
                    case 0x8bd:
                    case 0x8be:
                    case 0x8bf:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint temp = (uint)(registers[(int)(baseRegister)].I +
                        4 * (CpuBitsSet[(int)(opcode & 255)] + CpuBitsSet[(int)((opcode >> 8) & 255)]));
                        uint address = (uint)(registers[(int)(baseRegister)].I & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;

                        uint mask = opcode & 0x7FFFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            registers[register].I = (uint)(CPUReadMemory(address));
                            if ((offset) != 0)
                            clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            else
                            {
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                offset = 1;
                            }
                            address += (uint)(4);
                        }
                        if ((opcode & 32768) != 0)
                        {
                            registers[15].I = (uint)(CPUReadMemory(address));
                            if ((offset == 0))
                            clockTicks += 2 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 2 + CPUUpdateTicksAccessSeq32(address);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        if (!((opcode & (1u << baseRegister)) != 0))
                        registers[(int)(baseRegister)].I = (uint)(temp);
                    }
                    break;

                    case 0x8d0:
                    case 0x8d1:
                    case 0x8d2:
                    case 0x8d3:
                    case 0x8d4:
                    case 0x8d5:
                    case 0x8d6:
                    case 0x8d7:
                    case 0x8d8:
                    case 0x8d9:
                    case 0x8da:
                    case 0x8db:
                    case 0x8dc:
                    case 0x8dd:
                    case 0x8de:
                    case 0x8df:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint address = (uint)(registers[(int)(baseRegister)].I & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;
                        if ((opcode & 0x8000) != 0)
                        {

                            uint mask = opcode & 0x7FFFu;
                            while (mask != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(mask);
                                mask &= mask - 1;
                                registers[register].I = (uint)(CPUReadMemory(address));
                                if ((offset) != 0)
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                address += (uint)(4);
                            }

                            registers[15].I = (uint)(CPUReadMemory(address));
                            if ((offset == 0))
                            clockTicks += 2 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 2 + CPUUpdateTicksAccessSeq32(address);

                            CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            {
                                ArmNextPC = (uint)(registers[15].I & 0xFFFFFFFC);
                                registers[15].I = (uint)(ArmNextPC + 4);
                            }
                        }
                        else
                        {

                            uint mask = opcode & 0x00FFu;
                            while (mask != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(mask);
                                mask &= mask - 1;
                                registers[register].I = (uint)(CPUReadMemory(address));
                                if ((offset) != 0)
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                address += (uint)(4);
                            }

#if ARM7_CPU_READ_MEMORY_QUICK
                            if (ArmMode == 0x11)
                            {

                                uint maskR8ToR12 = opcode & 0x1F00u;
                                while (maskR8ToR12 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                    maskR8ToR12 &= maskR8ToR12 - 1;
                                    registers[(int)R8_FIQ + (register - 8)].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }
                            else
#endif
                            {

                                uint maskR8ToR12 = opcode & 0x1F00u;
                                while (maskR8ToR12 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                    maskR8ToR12 &= maskR8ToR12 - 1;
                                    registers[register].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }

#if ARM7_CPU_READ_MEMORY_QUICK
                            if (ArmMode != 0x10 && ArmMode != 0x1f)
                            {

                                uint maskR13ToR14 = opcode & 0x6000u;
                                while (maskR13ToR14 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                    maskR13ToR14 &= maskR13ToR14 - 1;
                                    registers[(int)R13_USR + (register - 13)].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }
                            else
#endif
                            {

                                uint maskR13ToR14 = opcode & 0x6000u;
                                while (maskR13ToR14 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                    maskR13ToR14 &= maskR13ToR14 - 1;
                                    registers[register].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }
                        }
                    }
                    break;

                    case 0x8f0:
                    case 0x8f1:
                    case 0x8f2:
                    case 0x8f3:
                    case 0x8f4:
                    case 0x8f5:
                    case 0x8f6:
                    case 0x8f7:
                    case 0x8f8:
                    case 0x8f9:
                    case 0x8fa:
                    case 0x8fb:
                    case 0x8fc:
                    case 0x8fd:
                    case 0x8fe:
                    case 0x8ff:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint temp = (uint)(registers[(int)(baseRegister)].I +
                        4 * (CpuBitsSet[(int)(opcode & 255)] + CpuBitsSet[(int)((opcode >> 8) & 255)]));
                        uint address = (uint)(registers[(int)(baseRegister)].I & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;
                        if ((opcode & 0x8000) != 0)
                        {

                            uint mask = opcode & 0x7FFFu;
                            while (mask != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(mask);
                                mask &= mask - 1;
                                registers[register].I = (uint)(CPUReadMemory(address));
                                if ((offset) != 0)
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                address += (uint)(4);
                            }

                            registers[15].I = (uint)(CPUReadMemory(address));
                            if ((offset == 0))
                            clockTicks += 2 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 2 + CPUUpdateTicksAccessSeq32(address);

                            if (!((opcode & (1u << baseRegister)) != 0))
                            registers[(int)(baseRegister)].I = (uint)(temp);

                            CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            {
                                ArmNextPC = (uint)(registers[15].I & 0xFFFFFFFC);
                                registers[15].I = (uint)(ArmNextPC + 4);
                            }
                        }
                        else
                        {

                            uint mask = opcode & 0x00FFu;
                            while (mask != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(mask);
                                mask &= mask - 1;
                                registers[register].I = (uint)(CPUReadMemory(address));
                                if ((offset) != 0)
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                address += (uint)(4);
                            }

#if ARM7_CPU_READ_MEMORY_QUICK
                            if (ArmMode == 0x11)
                            {

                                uint maskR8ToR12 = opcode & 0x1F00u;
                                while (maskR8ToR12 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                    maskR8ToR12 &= maskR8ToR12 - 1;
                                    registers[(int)R8_FIQ + (register - 8)].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }
                            else
#endif
                            {

                                uint maskR8ToR12 = opcode & 0x1F00u;
                                while (maskR8ToR12 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                    maskR8ToR12 &= maskR8ToR12 - 1;
                                    registers[register].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }

#if ARM7_CPU_READ_MEMORY_QUICK
                            if (ArmMode != 0x10 && ArmMode != 0x1f)
                            {

                                uint maskR13ToR14 = opcode & 0x6000u;
                                while (maskR13ToR14 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                    maskR13ToR14 &= maskR13ToR14 - 1;
                                    registers[(int)R13_USR + (register - 13)].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }
                            else
#endif
                            {

                                uint maskR13ToR14 = opcode & 0x6000u;
                                while (maskR13ToR14 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                    maskR13ToR14 &= maskR13ToR14 - 1;
                                    registers[register].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }

                            if (!((opcode & (1u << baseRegister)) != 0))
                            registers[(int)(baseRegister)].I = (uint)(temp);
                        }
                    }
                    break;

                    default:
                        UndefinedDispatchOpcode(opcode);
                        break;
            }
        }
    }

    private void DispatchMultipleTransferGroup9(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
    {
        unchecked
        {
            switch (opcode_hash)
            {
                    case 0x900:
                    case 0x901:
                    case 0x902:
                    case 0x903:
                    case 0x904:
                    case 0x905:
                    case 0x906:
                    case 0x907:
                    case 0x908:
                    case 0x909:
                    case 0x90a:
                    case 0x90b:
                    case 0x90c:
                    case 0x90d:
                    case 0x90e:
                    case 0x90f:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint temp = (uint)(registers[(int)(baseRegister)].I -
                        4 * (CpuBitsSet[(int)(opcode & 255)] + CpuBitsSet[(int)((opcode >> 8) & 255)]));
                        uint address = (uint)(temp & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;

                        uint mask = opcode & 0x7FFFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            CPUWriteMemory(address, registers[register].I);
                            if ((offset == 0))
                            {
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                offset = 1;
                            }
                            else
                            {
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            }
                            address += (uint)(4);
                        }
                        if ((opcode & 32768) != 0)
                        {
                            CPUWriteMemory(address, registers[15].I+4);
                            if ((offset == 0))
                            clockTicks += 1 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                        }
                    }
                    break;

                    case 0x920:
                    case 0x921:
                    case 0x922:
                    case 0x923:
                    case 0x924:
                    case 0x925:
                    case 0x926:
                    case 0x927:
                    case 0x928:
                    case 0x929:
                    case 0x92a:
                    case 0x92b:
                    case 0x92c:
                    case 0x92d:
                    case 0x92e:
                    case 0x92f:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint temp = (uint)(registers[(int)(baseRegister)].I -
                        4 * (CpuBitsSet[(int)(opcode & 255)] + CpuBitsSet[(int)((opcode >> 8) & 255)]));
                        uint address = (uint)(temp & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;

                        uint mask = opcode & 0x7FFFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            CPUWriteMemory(address, registers[register].I);
                            if ((offset == 0))
                            {
                                registers[(int)(baseRegister)].I = (uint)(temp);
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                offset = 1;
                            }
                            else
                            {
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            }
                            address += (uint)(4);
                        }
                        if ((opcode & 32768) != 0)
                        {
                            CPUWriteMemory(address, registers[15].I+4);
                            if ((offset == 0))
                            clockTicks += 1 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            registers[(int)(baseRegister)].I = (uint)(temp);
                        }
                    }
                    break;

                    case 0x940:
                    case 0x941:
                    case 0x942:
                    case 0x943:
                    case 0x944:
                    case 0x945:
                    case 0x946:
                    case 0x947:
                    case 0x948:
                    case 0x949:
                    case 0x94a:
                    case 0x94b:
                    case 0x94c:
                    case 0x94d:
                    case 0x94e:
                    case 0x94f:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint temp = (uint)(registers[(int)(baseRegister)].I -
                        4 * (CpuBitsSet[(int)(opcode & 255)] + CpuBitsSet[(int)((opcode >> 8) & 255)]));
                        uint address = (uint)(temp & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;

                        uint mask = opcode & 0x00FFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            CPUWriteMemory(address, registers[register].I);
                            if ((offset == 0))
                            {
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                offset = 1;
                            }
                            else
                            {
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            }
                            address += (uint)(4);
                        }

#if ARM7_CPU_READ_MEMORY_QUICK
                        if (ArmMode == 0x11)
                        {

                            uint maskR8ToR12 = opcode & 0x1F00u;
                            while (maskR8ToR12 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                maskR8ToR12 &= maskR8ToR12 - 1;
                                CPUWriteMemory(address, registers[(int)R8_FIQ + (register - 8)].I);
                                if ((offset == 0))
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }
                        else
#else
                        verify(ArmMode==0);
#endif
                        {

                            uint maskR8ToR12 = opcode & 0x1F00u;
                            while (maskR8ToR12 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                maskR8ToR12 &= maskR8ToR12 - 1;
                                CPUWriteMemory(address, registers[register].I);
                                if ((offset == 0))
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }

#if ARM7_CPU_READ_MEMORY_QUICK
                        if (ArmMode != 0x10 && ArmMode != 0x1f)
                        {

                            uint maskR13ToR14 = opcode & 0x6000u;
                            while (maskR13ToR14 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                maskR13ToR14 &= maskR13ToR14 - 1;
                                CPUWriteMemory(address, registers[(int)R13_USR + (register - 13)].I);
                                if ((offset == 0))
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }
                        else
#endif
                        {

                            uint maskR13ToR14 = opcode & 0x6000u;
                            while (maskR13ToR14 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                maskR13ToR14 &= maskR13ToR14 - 1;
                                CPUWriteMemory(address, registers[register].I);
                                if ((offset == 0))
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }

                        if ((opcode & 32768) != 0)
                        {
                            CPUWriteMemory(address, registers[15].I+4);
                            if ((offset == 0))
                            clockTicks += 1 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                        }
                    }
                    break;

                    case 0x960:
                    case 0x961:
                    case 0x962:
                    case 0x963:
                    case 0x964:
                    case 0x965:
                    case 0x966:
                    case 0x967:
                    case 0x968:
                    case 0x969:
                    case 0x96a:
                    case 0x96b:
                    case 0x96c:
                    case 0x96d:
                    case 0x96e:
                    case 0x96f:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint temp = (uint)(registers[(int)(baseRegister)].I -
                        4 * (CpuBitsSet[(int)(opcode & 255)] + CpuBitsSet[(int)((opcode >> 8) & 255)]));
                        uint address = (uint)(temp & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;

                        uint mask = opcode & 0x00FFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            CPUWriteMemory(address, registers[register].I);
                            if ((offset == 0))
                            {
                                registers[(int)(baseRegister)].I = (uint)(temp);
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                offset = 1;
                            }
                            else
                            {
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            }
                            address += (uint)(4);
                        }

#if ARM7_CPU_READ_MEMORY_QUICK
                        if (ArmMode == 0x11)
                        {

                            uint maskR8ToR12 = opcode & 0x1F00u;
                            while (maskR8ToR12 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                maskR8ToR12 &= maskR8ToR12 - 1;
                                CPUWriteMemory(address, registers[(int)R8_FIQ + (register - 8)].I);
                                if ((offset == 0))
                                {
                                    registers[(int)(baseRegister)].I = (uint)(temp);
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }
                        else
#else
                        verify(ArmMode==0);
#endif
                        {

                            uint maskR8ToR12 = opcode & 0x1F00u;
                            while (maskR8ToR12 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                maskR8ToR12 &= maskR8ToR12 - 1;
                                CPUWriteMemory(address, registers[register].I);
                                if ((offset == 0))
                                {
                                    registers[(int)(baseRegister)].I = (uint)(temp);
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }

#if ARM7_CPU_READ_MEMORY_QUICK
                        if (ArmMode != 0x10 && ArmMode != 0x1f)
                        {

                            uint maskR13ToR14 = opcode & 0x6000u;
                            while (maskR13ToR14 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                maskR13ToR14 &= maskR13ToR14 - 1;
                                CPUWriteMemory(address, registers[(int)R13_USR + (register - 13)].I);
                                if ((offset == 0))
                                {
                                    registers[(int)(baseRegister)].I = (uint)(temp);
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }
                        else
#endif
                        {

                            uint maskR13ToR14 = opcode & 0x6000u;
                            while (maskR13ToR14 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                maskR13ToR14 &= maskR13ToR14 - 1;
                                CPUWriteMemory(address, registers[register].I);
                                if ((offset == 0))
                                {
                                    registers[(int)(baseRegister)].I = (uint)(temp);
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }

                        if ((opcode & 32768) != 0)
                        {
                            CPUWriteMemory(address, registers[15].I+4);
                            if ((offset == 0))
                            clockTicks += 1 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            registers[(int)(baseRegister)].I = (uint)(temp);
                        }
                    }
                    break;

                    case 0x980:
                    case 0x981:
                    case 0x982:
                    case 0x983:
                    case 0x984:
                    case 0x985:
                    case 0x986:
                    case 0x987:
                    case 0x988:
                    case 0x989:
                    case 0x98a:
                    case 0x98b:
                    case 0x98c:
                    case 0x98d:
                    case 0x98e:
                    case 0x98f:

                    {
                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint address = (uint)((registers[(int)(baseRegister)].I+4) & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;

                        uint mask = opcode & 0x7FFFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            CPUWriteMemory(address, registers[register].I);
                            if ((offset == 0))
                            {
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                offset = 1;
                            }
                            else
                            {
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            }
                            address += (uint)(4);
                        }
                        if ((opcode & 32768) != 0)
                        {
                            CPUWriteMemory(address, registers[15].I+4);
                            if ((offset == 0))
                            clockTicks += 1 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                        }
                    }
                    break;

                    case 0x9a0:
                    case 0x9a1:
                    case 0x9a2:
                    case 0x9a3:
                    case 0x9a4:
                    case 0x9a5:
                    case 0x9a6:
                    case 0x9a7:
                    case 0x9a8:
                    case 0x9a9:
                    case 0x9aa:
                    case 0x9ab:
                    case 0x9ac:
                    case 0x9ad:
                    case 0x9ae:
                    case 0x9af:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint address = (uint)((registers[(int)(baseRegister)].I+4) & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;
                        uint temp = (uint)(registers[(int)(baseRegister)].I + 4*(CpuBitsSet[(int)(opcode & 0xFF)] +
                        CpuBitsSet[(int)((opcode >> 8) & 255)]));

                        uint mask = opcode & 0x7FFFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            CPUWriteMemory(address, registers[register].I);
                            if ((offset == 0))
                            {
                                registers[(int)(baseRegister)].I = (uint)(temp);
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                offset = 1;
                            }
                            else
                            {
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            }
                            address += (uint)(4);
                        }
                        if ((opcode & 32768) != 0)
                        {
                            CPUWriteMemory(address, registers[15].I+4);
                            if ((offset == 0))
                            {
                                registers[(int)(baseRegister)].I = (uint)(temp);
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                            }
                            else
                            clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                        }
                    }
                    break;

                    case 0x9c0:
                    case 0x9c1:
                    case 0x9c2:
                    case 0x9c3:
                    case 0x9c4:
                    case 0x9c5:
                    case 0x9c6:
                    case 0x9c7:
                    case 0x9c8:
                    case 0x9c9:
                    case 0x9ca:
                    case 0x9cb:
                    case 0x9cc:
                    case 0x9cd:
                    case 0x9ce:
                    case 0x9cf:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint address = (uint)((registers[(int)(baseRegister)].I+4) & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;

                        uint mask = opcode & 0x00FFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            CPUWriteMemory(address, registers[register].I);
                            if ((offset == 0))
                            {
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                offset = 1;
                            }
                            else
                            {
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            }
                            address += (uint)(4);
                        }

#if ARM7_CPU_READ_MEMORY_QUICK
                        if (ArmMode == 0x11)
                        {

                            uint maskR8ToR12 = opcode & 0x1F00u;
                            while (maskR8ToR12 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                maskR8ToR12 &= maskR8ToR12 - 1;
                                CPUWriteMemory(address, registers[(int)R8_FIQ + (register - 8)].I);
                                if ((offset == 0))
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }
                        else
#else
                        verify(ArmMode==0);
#endif
                        {

                            uint maskR8ToR12 = opcode & 0x1F00u;
                            while (maskR8ToR12 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                maskR8ToR12 &= maskR8ToR12 - 1;
                                CPUWriteMemory(address, registers[register].I);
                                if ((offset == 0))
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }

#if ARM7_CPU_READ_MEMORY_QUICK
                        if (ArmMode != 0x10 && ArmMode != 0x1f)
                        {

                            uint maskR13ToR14 = opcode & 0x6000u;
                            while (maskR13ToR14 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                maskR13ToR14 &= maskR13ToR14 - 1;
                                CPUWriteMemory(address, registers[(int)R13_USR + (register - 13)].I);
                                if ((offset == 0))
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }
                        else
#endif
                        {

                            uint maskR13ToR14 = opcode & 0x6000u;
                            while (maskR13ToR14 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                maskR13ToR14 &= maskR13ToR14 - 1;
                                CPUWriteMemory(address, registers[register].I);
                                if ((offset == 0))
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }
                        if ((opcode & 32768) != 0)
                        {
                            CPUWriteMemory(address, registers[15].I+4);
                            if ((offset == 0))
                            clockTicks += 1 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                        }
                    }
                    break;

                    case 0x9e0:
                    case 0x9e1:
                    case 0x9e2:
                    case 0x9e3:
                    case 0x9e4:
                    case 0x9e5:
                    case 0x9e6:
                    case 0x9e7:
                    case 0x9e8:
                    case 0x9e9:
                    case 0x9ea:
                    case 0x9eb:
                    case 0x9ec:
                    case 0x9ed:
                    case 0x9ee:
                    case 0x9ef:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint address = (uint)((registers[(int)(baseRegister)].I+4) & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;
                        uint temp = (uint)(registers[(int)(baseRegister)].I + 4*(CpuBitsSet[(int)(opcode & 0xFF)] +
                        CpuBitsSet[(int)((opcode >> 8) & 255)]));

                        uint mask = opcode & 0x00FFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            CPUWriteMemory(address, registers[register].I);
                            if ((offset == 0))
                            {
                                registers[(int)(baseRegister)].I = (uint)(temp);
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                offset = 1;
                            }
                            else
                            {
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            }
                            address += (uint)(4);
                        }

#if ARM7_CPU_READ_MEMORY_QUICK
                        if (ArmMode == 0x11)
                        {

                            uint maskR8ToR12 = opcode & 0x1F00u;
                            while (maskR8ToR12 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                maskR8ToR12 &= maskR8ToR12 - 1;
                                CPUWriteMemory(address, registers[(int)R8_FIQ + (register - 8)].I);
                                if ((offset == 0))
                                {
                                    registers[(int)(baseRegister)].I = (uint)(temp);
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }
                        else
#else
                        verify(ArmMode==0);
#endif
                        {

                            uint maskR8ToR12 = opcode & 0x1F00u;
                            while (maskR8ToR12 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                maskR8ToR12 &= maskR8ToR12 - 1;
                                CPUWriteMemory(address, registers[register].I);
                                if ((offset == 0))
                                {
                                    registers[(int)(baseRegister)].I = (uint)(temp);
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }

#if ARM7_CPU_READ_MEMORY_QUICK
                        if (ArmMode != 0x10 && ArmMode != 0x1f)
                        {

                            uint maskR13ToR14 = opcode & 0x6000u;
                            while (maskR13ToR14 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                maskR13ToR14 &= maskR13ToR14 - 1;
                                CPUWriteMemory(address, registers[(int)R13_USR + (register - 13)].I);
                                if ((offset == 0))
                                {
                                    registers[(int)(baseRegister)].I = (uint)(temp);
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }
                        else
#endif
                        {

                            uint maskR13ToR14 = opcode & 0x6000u;
                            while (maskR13ToR14 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                maskR13ToR14 &= maskR13ToR14 - 1;
                                CPUWriteMemory(address, registers[register].I);
                                if ((offset == 0))
                                {
                                    registers[(int)(baseRegister)].I = (uint)(temp);
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                }
                                address += (uint)(4);
                            }
                        }
                        if ((opcode & 32768) != 0)
                        {
                            CPUWriteMemory(address, registers[15].I+4);
                            if ((offset == 0))
                            {
                                registers[(int)(baseRegister)].I = (uint)(temp);
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                            }
                            else
                            clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                        }
                    }
                    break;

                    case 0x910:
                    case 0x911:
                    case 0x912:
                    case 0x913:
                    case 0x914:
                    case 0x915:
                    case 0x916:
                    case 0x917:
                    case 0x918:
                    case 0x919:
                    case 0x91a:
                    case 0x91b:
                    case 0x91c:
                    case 0x91d:
                    case 0x91e:
                    case 0x91f:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint temp = (uint)(registers[(int)(baseRegister)].I -
                        4 * (CpuBitsSet[(int)(opcode & 255)] + CpuBitsSet[(int)((opcode >> 8) & 255)]));
                        uint address = (uint)(temp & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;

                        uint mask = opcode & 0x7FFFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            registers[register].I = (uint)(CPUReadMemory(address));
                            if ((offset) != 0)
                            clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            else
                            {
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                offset = 1;
                            }
                            address += (uint)(4);
                        }
                        if ((opcode & 32768) != 0)
                        {
                            registers[15].I = (uint)(CPUReadMemory(address));
                            if ((offset == 0))
                            clockTicks += 2 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 2 + CPUUpdateTicksAccessSeq32(address);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;

                    case 0x930:
                    case 0x931:
                    case 0x932:
                    case 0x933:
                    case 0x934:
                    case 0x935:
                    case 0x936:
                    case 0x937:
                    case 0x938:
                    case 0x939:
                    case 0x93a:
                    case 0x93b:
                    case 0x93c:
                    case 0x93d:
                    case 0x93e:
                    case 0x93f:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint temp = (uint)(registers[(int)(baseRegister)].I -
                        4 * (CpuBitsSet[(int)(opcode & 255)] + CpuBitsSet[(int)((opcode >> 8) & 255)]));
                        uint address = (uint)(temp & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;

                        uint mask = opcode & 0x7FFFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            registers[register].I = (uint)(CPUReadMemory(address));
                            if ((offset) != 0)
                            clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            else
                            {
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                offset = 1;
                            }
                            address += (uint)(4);
                        }
                        if ((opcode & 32768) != 0)
                        {
                            registers[15].I = (uint)(CPUReadMemory(address));
                            if ((offset == 0))
                            clockTicks += 2 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 2 + CPUUpdateTicksAccessSeq32(address);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        if (!((opcode & (1u << baseRegister)) != 0))
                        registers[(int)(baseRegister)].I = (uint)(temp);
                    }
                    break;

                    case 0x950:
                    case 0x951:
                    case 0x952:
                    case 0x953:
                    case 0x954:
                    case 0x955:
                    case 0x956:
                    case 0x957:
                    case 0x958:
                    case 0x959:
                    case 0x95a:
                    case 0x95b:
                    case 0x95c:
                    case 0x95d:
                    case 0x95e:
                    case 0x95f:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint temp = (uint)(registers[(int)(baseRegister)].I -
                        4 * (CpuBitsSet[(int)(opcode & 255)] + CpuBitsSet[(int)((opcode >> 8) & 255)]));
                        uint address = (uint)(temp & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;
                        if ((opcode & 0x8000) != 0)
                        {

                            uint mask = opcode & 0x7FFFu;
                            while (mask != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(mask);
                                mask &= mask - 1;
                                registers[register].I = (uint)(CPUReadMemory(address));
                                if ((offset) != 0)
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                address += (uint)(4);
                            }

                            registers[15].I = (uint)(CPUReadMemory(address));
                            if ((offset == 0))
                            clockTicks += 2 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 2 + CPUUpdateTicksAccessSeq32(address);

                            CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            {
                                ArmNextPC = (uint)(registers[15].I & 0xFFFFFFFC);
                                registers[15].I = (uint)(ArmNextPC + 4);
                            }
                        }
                        else
                        {

                            uint mask = opcode & 0x00FFu;
                            while (mask != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(mask);
                                mask &= mask - 1;
                                registers[register].I = (uint)(CPUReadMemory(address));
                                if ((offset) != 0)
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                address += (uint)(4);
                            }

#if ARM7_CPU_READ_MEMORY_QUICK
                            if (ArmMode == 0x11)
                            {

                                uint maskR8ToR12 = opcode & 0x1F00u;
                                while (maskR8ToR12 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                    maskR8ToR12 &= maskR8ToR12 - 1;
                                    registers[(int)R8_FIQ + (register - 8)].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }
                            else
#endif
                            {

                                uint maskR8ToR12 = opcode & 0x1F00u;
                                while (maskR8ToR12 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                    maskR8ToR12 &= maskR8ToR12 - 1;
                                    registers[register].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }

#if ARM7_CPU_READ_MEMORY_QUICK
                            if (ArmMode != 0x10 && ArmMode != 0x1f)
                            {

                                uint maskR13ToR14 = opcode & 0x6000u;
                                while (maskR13ToR14 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                    maskR13ToR14 &= maskR13ToR14 - 1;
                                    registers[(int)R13_USR + (register - 13)].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }
                            else
#endif
                            {

                                uint maskR13ToR14 = opcode & 0x6000u;
                                while (maskR13ToR14 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                    maskR13ToR14 &= maskR13ToR14 - 1;
                                    registers[register].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }
                        }
                    }
                    break;

                    case 0x970:
                    case 0x971:
                    case 0x972:
                    case 0x973:
                    case 0x974:
                    case 0x975:
                    case 0x976:
                    case 0x977:
                    case 0x978:
                    case 0x979:
                    case 0x97a:
                    case 0x97b:
                    case 0x97c:
                    case 0x97d:
                    case 0x97e:
                    case 0x97f:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint temp = (uint)(registers[(int)(baseRegister)].I -
                        4 * (CpuBitsSet[(int)(opcode & 255)] + CpuBitsSet[(int)((opcode >> 8) & 255)]));
                        uint address = (uint)(temp & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;
                        if ((opcode & 0x8000) != 0)
                        {

                            uint mask = opcode & 0x7FFFu;
                            while (mask != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(mask);
                                mask &= mask - 1;
                                registers[register].I = (uint)(CPUReadMemory(address));
                                if ((offset) != 0)
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                address += (uint)(4);
                            }

                            registers[15].I = (uint)(CPUReadMemory(address));
                            if ((offset == 0))
                            clockTicks += 2 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 2 + CPUUpdateTicksAccessSeq32(address);

                            if (!((opcode & (1u << baseRegister)) != 0))
                            registers[(int)(baseRegister)].I = (uint)(temp);

                            CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            {
                                ArmNextPC = (uint)(registers[15].I & 0xFFFFFFFC);
                                registers[15].I = (uint)(ArmNextPC + 4);
                            }
                        }
                        else
                        {

                            uint mask = opcode & 0x00FFu;
                            while (mask != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(mask);
                                mask &= mask - 1;
                                registers[register].I = (uint)(CPUReadMemory(address));
                                if ((offset) != 0)
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                address += (uint)(4);
                            }

#if ARM7_CPU_READ_MEMORY_QUICK
                            if (ArmMode == 0x11)
                            {

                                uint maskR8ToR12 = opcode & 0x1F00u;
                                while (maskR8ToR12 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                    maskR8ToR12 &= maskR8ToR12 - 1;
                                    registers[(int)R8_FIQ + (register - 8)].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }
                            else
#endif
                            {

                                uint maskR8ToR12 = opcode & 0x1F00u;
                                while (maskR8ToR12 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                    maskR8ToR12 &= maskR8ToR12 - 1;
                                    registers[register].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }

#if ARM7_CPU_READ_MEMORY_QUICK
                            if (ArmMode != 0x10 && ArmMode != 0x1f)
                            {

                                uint maskR13ToR14 = opcode & 0x6000u;
                                while (maskR13ToR14 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                    maskR13ToR14 &= maskR13ToR14 - 1;
                                    registers[(int)R13_USR + (register - 13)].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }
                            else
#endif
                            {

                                uint maskR13ToR14 = opcode & 0x6000u;
                                while (maskR13ToR14 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                    maskR13ToR14 &= maskR13ToR14 - 1;
                                    registers[register].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }

                            if (!((opcode & (1u << baseRegister)) != 0))
                            registers[(int)(baseRegister)].I = (uint)(temp);
                        }
                    }
                    break;

                    case 0x990:
                    case 0x991:
                    case 0x992:
                    case 0x993:
                    case 0x994:
                    case 0x995:
                    case 0x996:
                    case 0x997:
                    case 0x998:
                    case 0x999:
                    case 0x99a:
                    case 0x99b:
                    case 0x99c:
                    case 0x99d:
                    case 0x99e:
                    case 0x99f:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint address = (uint)((registers[(int)(baseRegister)].I+4) & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;

                        uint mask = opcode & 0x7FFFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            registers[register].I = (uint)(CPUReadMemory(address));
                            if ((offset) != 0)
                            clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            else
                            {
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                offset = 1;
                            }
                            address += (uint)(4);
                        }
                        if ((opcode & 32768) != 0)
                        {
                            registers[15].I = (uint)(CPUReadMemory(address));
                            if ((offset == 0))
                            clockTicks += 2 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 2 + CPUUpdateTicksAccessSeq32(address);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                    }
                    break;

                    case 0x9b0:
                    case 0x9b1:
                    case 0x9b2:
                    case 0x9b3:
                    case 0x9b4:
                    case 0x9b5:
                    case 0x9b6:
                    case 0x9b7:
                    case 0x9b8:
                    case 0x9b9:
                    case 0x9ba:
                    case 0x9bb:
                    case 0x9bc:
                    case 0x9bd:
                    case 0x9be:
                    case 0x9bf:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint temp = (uint)(registers[(int)(baseRegister)].I +
                        4 * (CpuBitsSet[(int)(opcode & 255)] + CpuBitsSet[(int)((opcode >> 8) & 255)]));
                        uint address = (uint)((registers[(int)(baseRegister)].I+4) & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;

                        uint mask = opcode & 0x7FFFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            registers[register].I = (uint)(CPUReadMemory(address));
                            if ((offset) != 0)
                            clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                            else
                            {
                                clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                offset = 1;
                            }
                            address += (uint)(4);
                        }
                        if ((opcode & 32768) != 0)
                        {
                            registers[15].I = (uint)(CPUReadMemory(address));
                            if ((offset == 0))
                            clockTicks += 2 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 2 + CPUUpdateTicksAccessSeq32(address);
                            ArmNextPC = (uint)(registers[15].I);
                            registers[15].I += (uint)(4);
                        }
                        if (!((opcode & (1u << baseRegister)) != 0))
                        registers[(int)(baseRegister)].I = (uint)(temp);
                    }
                    break;

                    case 0x9d0:
                    case 0x9d1:
                    case 0x9d2:
                    case 0x9d3:
                    case 0x9d4:
                    case 0x9d5:
                    case 0x9d6:
                    case 0x9d7:
                    case 0x9d8:
                    case 0x9d9:
                    case 0x9da:
                    case 0x9db:
                    case 0x9dc:
                    case 0x9dd:
                    case 0x9de:
                    case 0x9df:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint address = (uint)((registers[(int)(baseRegister)].I+4) & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;
                        if ((opcode & 0x8000) != 0)
                        {

                            uint mask = opcode & 0x7FFFu;
                            while (mask != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(mask);
                                mask &= mask - 1;
                                registers[register].I = (uint)(CPUReadMemory(address));
                                if ((offset) != 0)
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                address += (uint)(4);
                            }

                            registers[15].I = (uint)(CPUReadMemory(address));
                            if ((offset == 0))
                            clockTicks += 2 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 2 + CPUUpdateTicksAccessSeq32(address);

                            CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            {
                                ArmNextPC = (uint)(registers[15].I & 0xFFFFFFFC);
                                registers[15].I = (uint)(ArmNextPC + 4);
                            }
                        }
                        else
                        {

                            uint mask = opcode & 0x00FFu;
                            while (mask != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(mask);
                                mask &= mask - 1;
                                registers[register].I = (uint)(CPUReadMemory(address));
                                if ((offset) != 0)
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                address += (uint)(4);
                            }

#if ARM7_CPU_READ_MEMORY_QUICK
                            if (ArmMode == 0x11)
                            {

                                uint maskR8ToR12 = opcode & 0x1F00u;
                                while (maskR8ToR12 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                    maskR8ToR12 &= maskR8ToR12 - 1;
                                    registers[(int)R8_FIQ + (register - 8)].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }
                            else
#endif
                            {

                                uint maskR8ToR12 = opcode & 0x1F00u;
                                while (maskR8ToR12 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                    maskR8ToR12 &= maskR8ToR12 - 1;
                                    registers[register].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }

#if ARM7_CPU_READ_MEMORY_QUICK
                            if (ArmMode != 0x10 && ArmMode != 0x1f)
                            {

                                uint maskR13ToR14 = opcode & 0x6000u;
                                while (maskR13ToR14 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                    maskR13ToR14 &= maskR13ToR14 - 1;
                                    registers[(int)R13_USR + (register - 13)].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }
                            else
#endif
                            {

                                uint maskR13ToR14 = opcode & 0x6000u;
                                while (maskR13ToR14 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                    maskR13ToR14 &= maskR13ToR14 - 1;
                                    registers[register].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }
                        }
                    }
                    break;

                    case 0x9f0:
                    case 0x9f1:
                    case 0x9f2:
                    case 0x9f3:
                    case 0x9f4:
                    case 0x9f5:
                    case 0x9f6:
                    case 0x9f7:
                    case 0x9f8:
                    case 0x9f9:
                    case 0x9fa:
                    case 0x9fb:
                    case 0x9fc:
                    case 0x9fd:
                    case 0x9fe:
                    case 0x9ff:
                    {

                        int baseRegister = (int)((opcode & 0x000F0000) >> 16);
                        uint temp = (uint)(registers[(int)(baseRegister)].I +
                        4 * (CpuBitsSet[(int)(opcode & 255)] + CpuBitsSet[(int)((opcode >> 8) & 255)]));
                        uint address = (uint)((registers[(int)(baseRegister)].I+4) & 0xFFFFFFFC);
                        clockTicks += 2;
                        int offset = 0;
                        if ((opcode & 0x8000) != 0)
                        {

                            uint mask = opcode & 0x7FFFu;
                            while (mask != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(mask);
                                mask &= mask - 1;
                                registers[register].I = (uint)(CPUReadMemory(address));
                                if ((offset) != 0)
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                address += (uint)(4);
                            }

                            registers[15].I = (uint)(CPUReadMemory(address));
                            if ((offset == 0))
                            clockTicks += 2 + CPUUpdateTicksAccess32(address);
                            else
                            clockTicks += 2 + CPUUpdateTicksAccessSeq32(address);

                            if (!((opcode & (1u << baseRegister)) != 0))
                            registers[(int)(baseRegister)].I = (uint)(temp);

                            CPUSwitchMode((int)(registers[17].I & 0x1f), false);
                            {
                                ArmNextPC = (uint)(registers[15].I & 0xFFFFFFFC);
                                registers[15].I = (uint)(ArmNextPC + 4);
                            }
                        }
                        else
                        {

                            uint mask = opcode & 0x00FFu;
                            while (mask != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(mask);
                                mask &= mask - 1;
                                registers[register].I = (uint)(CPUReadMemory(address));
                                if ((offset) != 0)
                                clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                else
                                {
                                    clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                    offset = 1;
                                }
                                address += (uint)(4);
                            }

#if ARM7_CPU_READ_MEMORY_QUICK
                            if (ArmMode == 0x11)
                            {

                                uint maskR8ToR12 = opcode & 0x1F00u;
                                while (maskR8ToR12 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                    maskR8ToR12 &= maskR8ToR12 - 1;
                                    registers[(int)R8_FIQ + (register - 8)].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }
                            else
#endif
                            {

                                uint maskR8ToR12 = opcode & 0x1F00u;
                                while (maskR8ToR12 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                    maskR8ToR12 &= maskR8ToR12 - 1;
                                    registers[register].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }

#if ARM7_CPU_READ_MEMORY_QUICK
                            if (ArmMode != 0x10 && ArmMode != 0x1f)
                            {

                                uint maskR13ToR14 = opcode & 0x6000u;
                                while (maskR13ToR14 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                    maskR13ToR14 &= maskR13ToR14 - 1;
                                    registers[(int)R13_USR + (register - 13)].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }
                            else
#endif
                            {

                                uint maskR13ToR14 = opcode & 0x6000u;
                                while (maskR13ToR14 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                    maskR13ToR14 &= maskR13ToR14 - 1;
                                    registers[register].I = (uint)(CPUReadMemory(address));
                                    if ((offset) != 0)
                                    clockTicks += 1 + CPUUpdateTicksAccessSeq32(address);
                                    else
                                    {
                                        clockTicks += 1 + CPUUpdateTicksAccess32(address);
                                        offset = 1;
                                    }
                                    address += (uint)(4);
                                }
                            }

                            if (!((opcode & (1u << baseRegister)) != 0))
                            registers[(int)(baseRegister)].I = (uint)(temp);
                        }
                    }
                    break;

                    default:
                        UndefinedDispatchOpcode(opcode);
                        break;
            }
        }
    }

    private void DispatchBranchAndSystem(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
    {
        unchecked
        {
            switch (opcode_hash)
            {
                    case 0xa00:
                    case 0xa01:
                    case 0xa02:
                    case 0xa03:
                    case 0xa04:
                    case 0xa05:
                    case 0xa06:
                    case 0xa07:
                    case 0xa08:
                    case 0xa09:
                    case 0xa0a:
                    case 0xa0b:
                    case 0xa0c:
                    case 0xa0d:
                    case 0xa0e:
                    case 0xa0f:

                    case 0xa10:
                    case 0xa11:
                    case 0xa12:
                    case 0xa13:
                    case 0xa14:
                    case 0xa15:
                    case 0xa16:
                    case 0xa17:
                    case 0xa18:
                    case 0xa19:
                    case 0xa1a:
                    case 0xa1b:
                    case 0xa1c:
                    case 0xa1d:
                    case 0xa1e:
                    case 0xa1f:

                    case 0xa20:
                    case 0xa21:
                    case 0xa22:
                    case 0xa23:
                    case 0xa24:
                    case 0xa25:
                    case 0xa26:
                    case 0xa27:
                    case 0xa28:
                    case 0xa29:
                    case 0xa2a:
                    case 0xa2b:
                    case 0xa2c:
                    case 0xa2d:
                    case 0xa2e:
                    case 0xa2f:

                    case 0xa30:
                    case 0xa31:
                    case 0xa32:
                    case 0xa33:
                    case 0xa34:
                    case 0xa35:
                    case 0xa36:
                    case 0xa37:
                    case 0xa38:
                    case 0xa39:
                    case 0xa3a:
                    case 0xa3b:
                    case 0xa3c:
                    case 0xa3d:
                    case 0xa3e:
                    case 0xa3f:

                    case 0xa40:
                    case 0xa41:
                    case 0xa42:
                    case 0xa43:
                    case 0xa44:
                    case 0xa45:
                    case 0xa46:
                    case 0xa47:
                    case 0xa48:
                    case 0xa49:
                    case 0xa4a:
                    case 0xa4b:
                    case 0xa4c:
                    case 0xa4d:
                    case 0xa4e:
                    case 0xa4f:

                    case 0xa50:
                    case 0xa51:
                    case 0xa52:
                    case 0xa53:
                    case 0xa54:
                    case 0xa55:
                    case 0xa56:
                    case 0xa57:
                    case 0xa58:
                    case 0xa59:
                    case 0xa5a:
                    case 0xa5b:
                    case 0xa5c:
                    case 0xa5d:
                    case 0xa5e:
                    case 0xa5f:

                    case 0xa60:
                    case 0xa61:
                    case 0xa62:
                    case 0xa63:
                    case 0xa64:
                    case 0xa65:
                    case 0xa66:
                    case 0xa67:
                    case 0xa68:
                    case 0xa69:
                    case 0xa6a:
                    case 0xa6b:
                    case 0xa6c:
                    case 0xa6d:
                    case 0xa6e:
                    case 0xa6f:

                    case 0xa70:
                    case 0xa71:
                    case 0xa72:
                    case 0xa73:
                    case 0xa74:
                    case 0xa75:
                    case 0xa76:
                    case 0xa77:
                    case 0xa78:
                    case 0xa79:
                    case 0xa7a:
                    case 0xa7b:
                    case 0xa7c:
                    case 0xa7d:
                    case 0xa7e:
                    case 0xa7f:

                    case 0xa80:
                    case 0xa81:
                    case 0xa82:
                    case 0xa83:
                    case 0xa84:
                    case 0xa85:
                    case 0xa86:
                    case 0xa87:
                    case 0xa88:
                    case 0xa89:
                    case 0xa8a:
                    case 0xa8b:
                    case 0xa8c:
                    case 0xa8d:
                    case 0xa8e:
                    case 0xa8f:

                    case 0xa90:
                    case 0xa91:
                    case 0xa92:
                    case 0xa93:
                    case 0xa94:
                    case 0xa95:
                    case 0xa96:
                    case 0xa97:
                    case 0xa98:
                    case 0xa99:
                    case 0xa9a:
                    case 0xa9b:
                    case 0xa9c:
                    case 0xa9d:
                    case 0xa9e:
                    case 0xa9f:

                    case 0xaa0:
                    case 0xaa1:
                    case 0xaa2:
                    case 0xaa3:
                    case 0xaa4:
                    case 0xaa5:
                    case 0xaa6:
                    case 0xaa7:
                    case 0xaa8:
                    case 0xaa9:
                    case 0xaaa:
                    case 0xaab:
                    case 0xaac:
                    case 0xaad:
                    case 0xaae:
                    case 0xaaf:

                    case 0xab0:
                    case 0xab1:
                    case 0xab2:
                    case 0xab3:
                    case 0xab4:
                    case 0xab5:
                    case 0xab6:
                    case 0xab7:
                    case 0xab8:
                    case 0xab9:
                    case 0xaba:
                    case 0xabb:
                    case 0xabc:
                    case 0xabd:
                    case 0xabe:
                    case 0xabf:

                    case 0xac0:
                    case 0xac1:
                    case 0xac2:
                    case 0xac3:
                    case 0xac4:
                    case 0xac5:
                    case 0xac6:
                    case 0xac7:
                    case 0xac8:
                    case 0xac9:
                    case 0xaca:
                    case 0xacb:
                    case 0xacc:
                    case 0xacd:
                    case 0xace:
                    case 0xacf:

                    case 0xad0:
                    case 0xad1:
                    case 0xad2:
                    case 0xad3:
                    case 0xad4:
                    case 0xad5:
                    case 0xad6:
                    case 0xad7:
                    case 0xad8:
                    case 0xad9:
                    case 0xada:
                    case 0xadb:
                    case 0xadc:
                    case 0xadd:
                    case 0xade:
                    case 0xadf:

                    case 0xae0:
                    case 0xae1:
                    case 0xae2:
                    case 0xae3:
                    case 0xae4:
                    case 0xae5:
                    case 0xae6:
                    case 0xae7:
                    case 0xae8:
                    case 0xae9:
                    case 0xaea:
                    case 0xaeb:
                    case 0xaec:
                    case 0xaed:
                    case 0xaee:
                    case 0xaef:

                    case 0xaf0:
                    case 0xaf1:
                    case 0xaf2:
                    case 0xaf3:
                    case 0xaf4:
                    case 0xaf5:
                    case 0xaf6:
                    case 0xaf7:
                    case 0xaf8:
                    case 0xaf9:
                    case 0xafa:
                    case 0xafb:
                    case 0xafc:
                    case 0xafd:
                    case 0xafe:
                    case 0xaff:
                    {

                        clockTicks += 3;
                        int offset = (int)(opcode & 0x00FFFFFF);
                        if ((offset & 0x00800000) != 0)
                        {
                            offset |= (int)0xFF000000u;
                        }
                        offset <<= 2;
                        registers[15].I += (uint)(offset);
                        ArmNextPC = (uint)(registers[15].I);
                        registers[15].I += (uint)(4);
                    }
                    break;

                    case 0xb00:
                    case 0xb01:
                    case 0xb02:
                    case 0xb03:
                    case 0xb04:
                    case 0xb05:
                    case 0xb06:
                    case 0xb07:
                    case 0xb08:
                    case 0xb09:
                    case 0xb0a:
                    case 0xb0b:
                    case 0xb0c:
                    case 0xb0d:
                    case 0xb0e:
                    case 0xb0f:

                    case 0xb10:
                    case 0xb11:
                    case 0xb12:
                    case 0xb13:
                    case 0xb14:
                    case 0xb15:
                    case 0xb16:
                    case 0xb17:
                    case 0xb18:
                    case 0xb19:
                    case 0xb1a:
                    case 0xb1b:
                    case 0xb1c:
                    case 0xb1d:
                    case 0xb1e:
                    case 0xb1f:

                    case 0xb20:
                    case 0xb21:
                    case 0xb22:
                    case 0xb23:
                    case 0xb24:
                    case 0xb25:
                    case 0xb26:
                    case 0xb27:
                    case 0xb28:
                    case 0xb29:
                    case 0xb2a:
                    case 0xb2b:
                    case 0xb2c:
                    case 0xb2d:
                    case 0xb2e:
                    case 0xb2f:

                    case 0xb30:
                    case 0xb31:
                    case 0xb32:
                    case 0xb33:
                    case 0xb34:
                    case 0xb35:
                    case 0xb36:
                    case 0xb37:
                    case 0xb38:
                    case 0xb39:
                    case 0xb3a:
                    case 0xb3b:
                    case 0xb3c:
                    case 0xb3d:
                    case 0xb3e:
                    case 0xb3f:

                    case 0xb40:
                    case 0xb41:
                    case 0xb42:
                    case 0xb43:
                    case 0xb44:
                    case 0xb45:
                    case 0xb46:
                    case 0xb47:
                    case 0xb48:
                    case 0xb49:
                    case 0xb4a:
                    case 0xb4b:
                    case 0xb4c:
                    case 0xb4d:
                    case 0xb4e:
                    case 0xb4f:

                    case 0xb50:
                    case 0xb51:
                    case 0xb52:
                    case 0xb53:
                    case 0xb54:
                    case 0xb55:
                    case 0xb56:
                    case 0xb57:
                    case 0xb58:
                    case 0xb59:
                    case 0xb5a:
                    case 0xb5b:
                    case 0xb5c:
                    case 0xb5d:
                    case 0xb5e:
                    case 0xb5f:

                    case 0xb60:
                    case 0xb61:
                    case 0xb62:
                    case 0xb63:
                    case 0xb64:
                    case 0xb65:
                    case 0xb66:
                    case 0xb67:
                    case 0xb68:
                    case 0xb69:
                    case 0xb6a:
                    case 0xb6b:
                    case 0xb6c:
                    case 0xb6d:
                    case 0xb6e:
                    case 0xb6f:

                    case 0xb70:
                    case 0xb71:
                    case 0xb72:
                    case 0xb73:
                    case 0xb74:
                    case 0xb75:
                    case 0xb76:
                    case 0xb77:
                    case 0xb78:
                    case 0xb79:
                    case 0xb7a:
                    case 0xb7b:
                    case 0xb7c:
                    case 0xb7d:
                    case 0xb7e:
                    case 0xb7f:

                    case 0xb80:
                    case 0xb81:
                    case 0xb82:
                    case 0xb83:
                    case 0xb84:
                    case 0xb85:
                    case 0xb86:
                    case 0xb87:
                    case 0xb88:
                    case 0xb89:
                    case 0xb8a:
                    case 0xb8b:
                    case 0xb8c:
                    case 0xb8d:
                    case 0xb8e:
                    case 0xb8f:

                    case 0xb90:
                    case 0xb91:
                    case 0xb92:
                    case 0xb93:
                    case 0xb94:
                    case 0xb95:
                    case 0xb96:
                    case 0xb97:
                    case 0xb98:
                    case 0xb99:
                    case 0xb9a:
                    case 0xb9b:
                    case 0xb9c:
                    case 0xb9d:
                    case 0xb9e:
                    case 0xb9f:

                    case 0xba0:
                    case 0xba1:
                    case 0xba2:
                    case 0xba3:
                    case 0xba4:
                    case 0xba5:
                    case 0xba6:
                    case 0xba7:
                    case 0xba8:
                    case 0xba9:
                    case 0xbaa:
                    case 0xbab:
                    case 0xbac:
                    case 0xbad:
                    case 0xbae:
                    case 0xbaf:

                    case 0xbb0:
                    case 0xbb1:
                    case 0xbb2:
                    case 0xbb3:
                    case 0xbb4:
                    case 0xbb5:
                    case 0xbb6:
                    case 0xbb7:
                    case 0xbb8:
                    case 0xbb9:
                    case 0xbba:
                    case 0xbbb:
                    case 0xbbc:
                    case 0xbbd:
                    case 0xbbe:
                    case 0xbbf:

                    case 0xbc0:
                    case 0xbc1:
                    case 0xbc2:
                    case 0xbc3:
                    case 0xbc4:
                    case 0xbc5:
                    case 0xbc6:
                    case 0xbc7:
                    case 0xbc8:
                    case 0xbc9:
                    case 0xbca:
                    case 0xbcb:
                    case 0xbcc:
                    case 0xbcd:
                    case 0xbce:
                    case 0xbcf:

                    case 0xbd0:
                    case 0xbd1:
                    case 0xbd2:
                    case 0xbd3:
                    case 0xbd4:
                    case 0xbd5:
                    case 0xbd6:
                    case 0xbd7:
                    case 0xbd8:
                    case 0xbd9:
                    case 0xbda:
                    case 0xbdb:
                    case 0xbdc:
                    case 0xbdd:
                    case 0xbde:
                    case 0xbdf:

                    case 0xbe0:
                    case 0xbe1:
                    case 0xbe2:
                    case 0xbe3:
                    case 0xbe4:
                    case 0xbe5:
                    case 0xbe6:
                    case 0xbe7:
                    case 0xbe8:
                    case 0xbe9:
                    case 0xbea:
                    case 0xbeb:
                    case 0xbec:
                    case 0xbed:
                    case 0xbee:
                    case 0xbef:

                    case 0xbf0:
                    case 0xbf1:
                    case 0xbf2:
                    case 0xbf3:
                    case 0xbf4:
                    case 0xbf5:
                    case 0xbf6:
                    case 0xbf7:
                    case 0xbf8:
                    case 0xbf9:
                    case 0xbfa:
                    case 0xbfb:
                    case 0xbfc:
                    case 0xbfd:
                    case 0xbfe:
                    case 0xbff:
                    {

                        clockTicks += 3;
                        int offset = (int)(opcode & 0x00FFFFFF);
                        if ((offset & 0x00800000) != 0)
                        {
                            offset |= (int)0xFF000000u;
                        }
                        offset <<= 2;
                        registers[14].I = (uint)(registers[15].I - 4);
                        registers[15].I += (uint)(offset);
                        ArmNextPC = (uint)(registers[15].I);
                        registers[15].I += (uint)(4);
                    }
                    break;

                    case 0xf00:
                    case 0xf01:
                    case 0xf02:
                    case 0xf03:
                    case 0xf04:
                    case 0xf05:
                    case 0xf06:
                    case 0xf07:
                    case 0xf08:
                    case 0xf09:
                    case 0xf0a:
                    case 0xf0b:
                    case 0xf0c:
                    case 0xf0d:
                    case 0xf0e:
                    case 0xf0f:

                    case 0xf10:
                    case 0xf11:
                    case 0xf12:
                    case 0xf13:
                    case 0xf14:
                    case 0xf15:
                    case 0xf16:
                    case 0xf17:
                    case 0xf18:
                    case 0xf19:
                    case 0xf1a:
                    case 0xf1b:
                    case 0xf1c:
                    case 0xf1d:
                    case 0xf1e:
                    case 0xf1f:

                    case 0xf20:
                    case 0xf21:
                    case 0xf22:
                    case 0xf23:
                    case 0xf24:
                    case 0xf25:
                    case 0xf26:
                    case 0xf27:
                    case 0xf28:
                    case 0xf29:
                    case 0xf2a:
                    case 0xf2b:
                    case 0xf2c:
                    case 0xf2d:
                    case 0xf2e:
                    case 0xf2f:

                    case 0xf30:
                    case 0xf31:
                    case 0xf32:
                    case 0xf33:
                    case 0xf34:
                    case 0xf35:
                    case 0xf36:
                    case 0xf37:
                    case 0xf38:
                    case 0xf39:
                    case 0xf3a:
                    case 0xf3b:
                    case 0xf3c:
                    case 0xf3d:
                    case 0xf3e:
                    case 0xf3f:

                    case 0xf40:
                    case 0xf41:
                    case 0xf42:
                    case 0xf43:
                    case 0xf44:
                    case 0xf45:
                    case 0xf46:
                    case 0xf47:
                    case 0xf48:
                    case 0xf49:
                    case 0xf4a:
                    case 0xf4b:
                    case 0xf4c:
                    case 0xf4d:
                    case 0xf4e:
                    case 0xf4f:

                    case 0xf50:
                    case 0xf51:
                    case 0xf52:
                    case 0xf53:
                    case 0xf54:
                    case 0xf55:
                    case 0xf56:
                    case 0xf57:
                    case 0xf58:
                    case 0xf59:
                    case 0xf5a:
                    case 0xf5b:
                    case 0xf5c:
                    case 0xf5d:
                    case 0xf5e:
                    case 0xf5f:

                    case 0xf60:
                    case 0xf61:
                    case 0xf62:
                    case 0xf63:
                    case 0xf64:
                    case 0xf65:
                    case 0xf66:
                    case 0xf67:
                    case 0xf68:
                    case 0xf69:
                    case 0xf6a:
                    case 0xf6b:
                    case 0xf6c:
                    case 0xf6d:
                    case 0xf6e:
                    case 0xf6f:

                    case 0xf70:
                    case 0xf71:
                    case 0xf72:
                    case 0xf73:
                    case 0xf74:
                    case 0xf75:
                    case 0xf76:
                    case 0xf77:
                    case 0xf78:
                    case 0xf79:
                    case 0xf7a:
                    case 0xf7b:
                    case 0xf7c:
                    case 0xf7d:
                    case 0xf7e:
                    case 0xf7f:

                    case 0xf80:
                    case 0xf81:
                    case 0xf82:
                    case 0xf83:
                    case 0xf84:
                    case 0xf85:
                    case 0xf86:
                    case 0xf87:
                    case 0xf88:
                    case 0xf89:
                    case 0xf8a:
                    case 0xf8b:
                    case 0xf8c:
                    case 0xf8d:
                    case 0xf8e:
                    case 0xf8f:

                    case 0xf90:
                    case 0xf91:
                    case 0xf92:
                    case 0xf93:
                    case 0xf94:
                    case 0xf95:
                    case 0xf96:
                    case 0xf97:
                    case 0xf98:
                    case 0xf99:
                    case 0xf9a:
                    case 0xf9b:
                    case 0xf9c:
                    case 0xf9d:
                    case 0xf9e:
                    case 0xf9f:

                    case 0xfa0:
                    case 0xfa1:
                    case 0xfa2:
                    case 0xfa3:
                    case 0xfa4:
                    case 0xfa5:
                    case 0xfa6:
                    case 0xfa7:
                    case 0xfa8:
                    case 0xfa9:
                    case 0xfaa:
                    case 0xfab:
                    case 0xfac:
                    case 0xfad:
                    case 0xfae:
                    case 0xfaf:

                    case 0xfb0:
                    case 0xfb1:
                    case 0xfb2:
                    case 0xfb3:
                    case 0xfb4:
                    case 0xfb5:
                    case 0xfb6:
                    case 0xfb7:
                    case 0xfb8:
                    case 0xfb9:
                    case 0xfba:
                    case 0xfbb:
                    case 0xfbc:
                    case 0xfbd:
                    case 0xfbe:
                    case 0xfbf:

                    case 0xfc0:
                    case 0xfc1:
                    case 0xfc2:
                    case 0xfc3:
                    case 0xfc4:
                    case 0xfc5:
                    case 0xfc6:
                    case 0xfc7:
                    case 0xfc8:
                    case 0xfc9:
                    case 0xfca:
                    case 0xfcb:
                    case 0xfcc:
                    case 0xfcd:
                    case 0xfce:
                    case 0xfcf:

                    case 0xfd0:
                    case 0xfd1:
                    case 0xfd2:
                    case 0xfd3:
                    case 0xfd4:
                    case 0xfd5:
                    case 0xfd6:
                    case 0xfd7:
                    case 0xfd8:
                    case 0xfd9:
                    case 0xfda:
                    case 0xfdb:
                    case 0xfdc:
                    case 0xfdd:
                    case 0xfde:
                    case 0xfdf:

                    case 0xfe0:
                    case 0xfe1:
                    case 0xfe2:
                    case 0xfe3:
                    case 0xfe4:
                    case 0xfe5:
                    case 0xfe6:
                    case 0xfe7:
                    case 0xfe8:
                    case 0xfe9:
                    case 0xfea:
                    case 0xfeb:
                    case 0xfec:
                    case 0xfed:
                    case 0xfee:
                    case 0xfef:

                    case 0xff0:
                    case 0xff1:
                    case 0xff2:
                    case 0xff3:
                    case 0xff4:
                    case 0xff5:
                    case 0xff6:
                    case 0xff7:
                    case 0xff8:
                    case 0xff9:
                    case 0xffa:
                    case 0xffb:
                    case 0xffc:
                    case 0xffd:
                    case 0xffe:
                    case 0xfff:

                    clockTicks += 3;
                    CPUSoftwareInterrupt((int)(opcode & 0x00FFFFFF));
                    break;
#if GP_SUPPORT
                    case 0xe11:
                    case 0xe13:
                    case 0xe15:
                    case 0xe17:
                    case 0xe19:
                    case 0xe1b:
                    case 0xe1d:
                    case 0xe1f:

                    break;
                    case 0xe01:
                    case 0xe03:
                    case 0xe05:
                    case 0xe07:
                    case 0xe09:
                    case 0xe0b:
                    case 0xe0d:
                    case 0xe0f:

                    break;
#endif
                    default:
                        UndefinedDispatchOpcode(opcode);
                        break;
            }
        }
    }

    private void UndefinedDispatchOpcode(uint opcode)
    {
#if DEV_VERSION
        if ((Arm7Debugger.SystemVerbose & Arm7Debugger.VerboseUndefined) != 0)
        System.Diagnostics.Trace.TraceInformation($"Undefined ARM instruction {opcode:x8} at {ArmNextPC-4:x8}");
#endif
        CPUUndefinedException();
    }
}
