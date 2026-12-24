using static RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed partial class Arm7Di
{
    private void DispatchRegisterDataLow(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);


                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);


                        }
                    }
                    break;
                    case 0x002:
                    case 0x00a:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);

                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);


                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);


                        }
                    }
                    break;
                    case 0x004:
                    case 0x00c:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);

                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);


                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);


                        }
                    }
                    break;
                    case 0x006:
                    case 0x00e:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);


                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);


                        }
                    }
                    break;
                    case 0x001:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);


                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);


                        }
                    }
                    break;
                    case 0x003:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);


                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);


                        }
                    }
                    break;
                    case 0x005:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);


                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);


                        }
                    }
                    break;
                    case 0x007:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);


                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);


                        }
                    }
                    break;
                    case 0x010:
                    case 0x018:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);


                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);

                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);


                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);

                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);


                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);


                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x011:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);


                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x013:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);


                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x015:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);


                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x017:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);


                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I & value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        clockTicks += MemoryLoadCycles;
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
                        clockTicks += MemoryLoadCycles;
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
                        clockTicks += MemoryLoadCycles;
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
                        clockTicks += MemoryLoadCycles;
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
                        clockTicks += MemoryLoadCycles;
                        registers[(int)(dest)].I = (uint)CPUReadHalfWordSigned(address);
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
                        clockTicks += MemoryLoadCycles;
                        registers[(int)(dest)].I = (uint)CPUReadHalfWordSigned(address);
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
                        clockTicks += MemoryLoadCycles;
                        registers[(int)(dest)].I = (uint)CPUReadHalfWordSigned(address);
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
                        clockTicks += MemoryLoadCycles;
                        registers[(int)(dest)].I = (uint)CPUReadHalfWordSigned(address);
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);

                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);

                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);

                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);

                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x031:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x033:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x035:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x037:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                        else
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)((opcode>>16)&15)].I ^ value);

                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value);
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)(destLo)].I = (uint)uTemp;
                        registers[(int)(destHi)].I = (uint)(uTemp >> 32);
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
                        registers[(int)(destLo)].I = (uint)uTemp;
                        registers[(int)(destHi)].I = (uint)(uTemp >> 32);
                        registers[(int)RN_PSR_FLAGS].FLG.Z = ((uTemp)) == 0;
                        registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(destHi)].I & CompilationConstants.Negative)) != 0;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I + value + (registers[(int)RN_PSR_FLAGS].FLG.C ? 1u : 0u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)(destLo)].I = (uint)uTemp;
                        registers[(int)(destHi)].I = (uint)(uTemp >> 32);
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
                        registers[(int)(destLo)].I = (uint)uTemp;
                        registers[(int)(destHi)].I = (uint)(uTemp >> 32);
                        registers[(int)RN_PSR_FLAGS].FLG.Z = ((uTemp)) == 0;
                        registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(destHi)].I & CompilationConstants.Negative)) != 0;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I - value - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)(destLo)].I = (uint)sTemp;
                        registers[(int)(destHi)].I = (uint)(sTemp >> 32);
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
                        registers[(int)(destLo)].I = (uint)sTemp;
                        registers[(int)(destHi)].I = (uint)(sTemp >> 32);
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            {
                                registers[(int)(dest)].I = (uint)(value - registers[(int)(baseRegister)].I - (registers[(int)RN_PSR_FLAGS].FLG.C ? 0u : 1u));
                            }

                            if ((opcode & 0x00100000) != 0)
                            {
                                clockTicks++;
                                CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            }
                            {
                                registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                                ArmNextPC = (uint)(registers[(int)RN_PC].I);
                                registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        registers[(int)(destLo)].I = (uint)sTemp;
                        registers[(int)(destHi)].I = (uint)(sTemp >> 32);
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
                        registers[(int)(destLo)].I = (uint)sTemp;
                        registers[(int)(destHi)].I = (uint)(sTemp >> 32);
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
                        CPUUndefinedException();
                        break;
            }
        }
    }
}
