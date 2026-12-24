using static RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed partial class Arm7Di
{
    private void DispatchRegisterDataHigh(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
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
                        clockTicks += MemoryLoadCycles;
                        registers[(int)(dest)].I = (uint)((sbyte)CPUReadByte(address));
                    }
                    break;
                    case 0x13d:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I - registers[(int)(opcode & 0x0F)].I);
                        clockTicks += MemoryLoadCycles;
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
                        clockTicks += MemoryLoadCycles;
                        registers[(int)(dest)].I = (uint)((sbyte)CPUReadByte(address));
                    }
                    break;
                    case 0x17d:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I - ((opcode & 0x0F)|((opcode>>4)&0xF0)));
                        clockTicks += MemoryLoadCycles;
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
                        clockTicks += MemoryLoadCycles;
                        registers[(int)(dest)].I = (uint)((sbyte)CPUReadByte(address));
                    }
                    break;
                    case 0x1bd:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I + registers[(int)(opcode & 0x0F)].I);
                        clockTicks += MemoryLoadCycles;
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
                        clockTicks += MemoryLoadCycles;
                        registers[(int)(dest)].I = (uint)((sbyte)CPUReadByte(address));
                    }
                    break;
                    case 0x1fd:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I + ((opcode & 0x0F)|((opcode>>4)&0xF0)));
                        clockTicks += MemoryLoadCycles;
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
                        clockTicks += MemoryLoadCycles;
                        registers[(int)(dest)].I = (uint)CPUReadHalfWordSigned(address);
                    }
                    break;
                    case 0x13f:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I - registers[(int)(opcode & 0x0F)].I);
                        clockTicks += MemoryLoadCycles;
                        registers[(int)(dest)].I = (uint)CPUReadHalfWordSigned(address);
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                    }
                    break;
                    case 0x15f:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I - ((opcode & 0x0F)|((opcode>>4)&0xF0)));
                        clockTicks += MemoryLoadCycles;
                        registers[(int)(dest)].I = (uint)CPUReadHalfWordSigned(address);
                    }
                    break;
                    case 0x17f:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I - ((opcode & 0x0F)|((opcode>>4)&0xF0)));
                        clockTicks += MemoryLoadCycles;
                        registers[(int)(dest)].I = (uint)CPUReadHalfWordSigned(address);
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                    }
                    break;
                    case 0x19f:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I + registers[(int)(opcode & 0x0F)].I);
                        clockTicks += MemoryLoadCycles;
                        registers[(int)(dest)].I = (uint)CPUReadHalfWordSigned(address);
                    }
                    break;
                    case 0x1bf:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I + registers[(int)(opcode & 0x0F)].I);
                        clockTicks += MemoryLoadCycles;
                        registers[(int)(dest)].I = (uint)CPUReadHalfWordSigned(address);
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                    }
                    break;
                    case 0x1df:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I + ((opcode & 0x0F)|((opcode>>4)&0xF0)));
                        clockTicks += MemoryLoadCycles;
                        registers[(int)(dest)].I = (uint)CPUReadHalfWordSigned(address);
                    }
                    break;
                    case 0x1ff:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int dest = (int)((opcode >> 12) & 0x0F);
                        uint address = (uint)(registers[(int)(baseRegister)].I + ((opcode & 0x0F)|((opcode>>4)&0xF0)));
                        clockTicks += MemoryLoadCycles;
                        registers[(int)(dest)].I = (uint)CPUReadHalfWordSigned(address);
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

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

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);

                        if (dest == (int)RN_PC)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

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

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);

                        if (dest == (int)RN_PC)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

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

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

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

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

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

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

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

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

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

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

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

                            uint res = (uint)(registers[(int)(baseRegister)].I & value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x100:

                    CPUUpdateCPSR();
                    registers[(int)((opcode >> 12) & 0x0F)].I = (uint)(registers[(int)RN_CPSR].I);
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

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

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);

                        if (dest == (int)RN_PC)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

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

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);

                        if (dest == (int)RN_PC)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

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

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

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

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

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

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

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

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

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

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;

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

                            uint res = (uint)(registers[(int)(baseRegister)].I ^ value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((res & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((res)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x120:
                    {

                        CPUUpdateCPSR();
                        uint value = (uint)(registers[(int)(opcode & 15)].I);
                        uint newValue = (uint)(registers[(int)RN_CPSR].I);
                        if (ArmMode > UserMode)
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
                        newValue |= (uint)UserMode;
                        CPUSwitchMode((int)(newValue & 0x1f), false);
                        registers[(int)RN_CPSR].I = (uint)(newValue);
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
                        if (dest == (int)RN_PC)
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
                        if (dest == (int)RN_PC)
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
                        if (dest == (int)RN_PC)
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
                        if (dest == (int)RN_PC)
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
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

                    registers[(int)((opcode >> 12) & 0x0F)].I = (uint)(registers[(int)RN_SPSR].I);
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
                        if (dest == (int)RN_PC)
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
                        if (dest == (int)RN_PC)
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
                        if (dest == (int)RN_PC)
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
                        if (dest == (int)RN_PC)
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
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
                        if (ArmMode > UserMode && ArmMode < SystemMode)
                        {
                            if ((opcode & 0x00010000) != 0)
                            registers[(int)RN_SPSR].I = (uint)((registers[(int)RN_SPSR].I & 0xFFFFFF00) | (value & 0x000000FF));
                            if ((opcode & 0x00020000) != 0)
                            registers[(int)RN_SPSR].I = (uint)((registers[(int)RN_SPSR].I & 0xFFFF00FF) | (value & 0x0000FF00));
                            if ((opcode & 0x00040000) != 0)
                            registers[(int)RN_SPSR].I = (uint)((registers[(int)RN_SPSR].I & 0xFF00FFFF) | (value & 0x00FF0000));
                            if ((opcode & 0x00080000) != 0)
                            registers[(int)RN_SPSR].I = (uint)((registers[(int)RN_SPSR].I & 0x00FFFFFF) | (value & 0xFF000000));
                        }
                    }
                    break;

                    case 0x180:
                    case 0x188:
                    {

                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);

                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);

                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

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

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                        }
                    }
                    break;
                    case 0x181:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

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

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                        }
                    }
                    break;
                    case 0x183:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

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

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                        }
                    }
                    break;
                    case 0x185:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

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

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                        }
                    }
                    break;
                    case 0x187:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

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

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);

                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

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

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);

                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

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

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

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

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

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

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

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

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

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

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);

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

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I | value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(value);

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

                            registers[(int)(dest)].I = (uint)(value);
                        }
                    }
                    break;
                    case 0x1a2:
                    case 0x1aa:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);

                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(value);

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

                            registers[(int)(dest)].I = (uint)(value);
                        }
                    }
                    break;
                    case 0x1a4:
                    case 0x1ac:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);

                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(value);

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

                            registers[(int)(dest)].I = (uint)(value);
                        }
                    }
                    break;
                    case 0x1a6:
                    case 0x1ae:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(value);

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

                            registers[(int)(dest)].I = (uint)(value);
                        }
                    }
                    break;
                    case 0x1a1:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(value);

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

                            registers[(int)(dest)].I = (uint)(value);
                        }
                    }
                    break;
                    case 0x1a3:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(value);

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

                            registers[(int)(dest)].I = (uint)(value);
                        }
                    }
                    break;
                    case 0x1a5:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(value);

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

                            registers[(int)(dest)].I = (uint)(value);
                        }
                    }
                    break;
                    case 0x1a7:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(value);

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

                            registers[(int)(dest)].I = (uint)(value);
                        }
                    }
                    break;
                    case 0x1b0:
                    case 0x1b8:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(value);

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

                            registers[(int)(dest)].I = (uint)(value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);

                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(value);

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

                            registers[(int)(dest)].I = (uint)(value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);

                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(value);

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

                            registers[(int)(dest)].I = (uint)(value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(value);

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

                            registers[(int)(dest)].I = (uint)(value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1b1:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(value);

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

                            registers[(int)(dest)].I = (uint)(value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1b3:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(value);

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

                            registers[(int)(dest)].I = (uint)(value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1b5:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(value);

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

                            registers[(int)(dest)].I = (uint)(value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1b7:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(value);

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

                            registers[(int)(dest)].I = (uint)(value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);

                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);

                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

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

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                        }
                    }
                    break;
                    case 0x1c1:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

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

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                        }
                    }
                    break;
                    case 0x1c3:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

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

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                        }
                    }
                    break;
                    case 0x1c5:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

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

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                        }
                    }
                    break;
                    case 0x1c7:
                    {

                        clockTicks++;
                        int baseRegister = (int)((opcode >> 16) & 0x0F);
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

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

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);

                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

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

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);

                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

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

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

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

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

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

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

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

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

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

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));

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

                            registers[(int)(dest)].I = (uint)(registers[(int)(baseRegister)].I & (~value));
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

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

                            registers[(int)(dest)].I = (uint)(~value);
                        }
                    }
                    break;
                    case 0x1e2:
                    case 0x1ea:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);

                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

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

                            registers[(int)(dest)].I = (uint)(~value);
                        }
                    }
                    break;
                    case 0x1e4:
                    case 0x1ec:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);

                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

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

                            registers[(int)(dest)].I = (uint)(~value);
                        }
                    }
                    break;
                    case 0x1e6:
                    case 0x1ee:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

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

                            registers[(int)(dest)].I = (uint)(~value);
                        }
                    }
                    break;
                    case 0x1e1:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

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

                            registers[(int)(dest)].I = (uint)(~value);
                        }
                    }
                    break;
                    case 0x1e3:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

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

                            registers[(int)(dest)].I = (uint)(~value);
                        }
                    }
                    break;
                    case 0x1e5:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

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

                            registers[(int)(dest)].I = (uint)(~value);
                        }
                    }
                    break;
                    case 0x1e7:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out _);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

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

                            registers[(int)(dest)].I = (uint)(~value);
                        }
                    }
                    break;
                    case 0x1f0:
                    case 0x1f8:
                    {

                        int shift = (int)((opcode >> 7) & 0x1F);
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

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

                            registers[(int)(dest)].I = (uint)(~value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);

                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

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

                            registers[(int)(dest)].I = (uint)(~value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);

                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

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

                            registers[(int)(dest)].I = (uint)(~value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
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
                        uint value = ShiftImmediate(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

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

                            registers[(int)(dest)].I = (uint)(~value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1f1:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 0, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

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

                            registers[(int)(dest)].I = (uint)(~value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1f3:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 1, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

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

                            registers[(int)(dest)].I = (uint)(~value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1f5:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 2, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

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

                            registers[(int)(dest)].I = (uint)(~value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    case 0x1f7:
                    {

                        clockTicks++;
                        int shift = (int)(registers[(int)((opcode >> 8)&15)].B.B0);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        int dest = (int)((opcode>>12) & 15);
                        uint value = ShiftRegister(registers[(int)(opcode & 15)].I, 3, shift, registers[(int)RN_PSR_FLAGS].FLG.C, out bool C_OUT);
                        if (dest == (int)RN_PC)
                        {

                            registers[(int)(dest)].I = (uint)(~value);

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

                            registers[(int)(dest)].I = (uint)(~value);
                            registers[(int)RN_PSR_FLAGS].FLG.N = ((registers[(int)(dest)].I & CompilationConstants.Negative)) != 0;
                            registers[(int)RN_PSR_FLAGS].FLG.Z = ((registers[(int)(dest)].I)) == 0;
                            registers[(int)RN_PSR_FLAGS].FLG.C = C_OUT;
                        }
                    }
                    break;
                    default:
                        CPUUndefinedException();
                        break;
            }
        }
    }
}
