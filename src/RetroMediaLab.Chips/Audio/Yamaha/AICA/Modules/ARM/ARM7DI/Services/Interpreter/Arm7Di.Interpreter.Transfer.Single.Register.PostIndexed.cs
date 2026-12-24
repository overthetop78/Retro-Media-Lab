using static RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed partial class Arm7Di
{
    private void DispatchSingleRegisterPostIndexed(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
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
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        registers[(int)(baseRegister)].I = (uint)(address - offset);
                        clockTicks += 2 + MemoryAccessCycles;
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
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        registers[(int)(baseRegister)].I = (uint)(address - offset);
                        clockTicks += 2 + MemoryAccessCycles;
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
                        else if ((registers[(int)(opcode & 15)].I & CompilationConstants.Negative) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        registers[(int)(baseRegister)].I = (uint)(address - offset);
                        clockTicks += 2 + MemoryAccessCycles;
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
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        registers[(int)(baseRegister)].I = (uint)(address - value);
                        clockTicks += 2 + MemoryAccessCycles;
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
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        registers[(int)(baseRegister)].I = (uint)(address + offset);
                        clockTicks += 2 + MemoryAccessCycles;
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
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        registers[(int)(baseRegister)].I = (uint)(address + offset);
                        clockTicks += 2 + MemoryAccessCycles;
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
                        else if ((registers[(int)(opcode & 15)].I & CompilationConstants.Negative) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        registers[(int)(baseRegister)].I = (uint)(address + offset);
                        clockTicks += 2 + MemoryAccessCycles;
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
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        registers[(int)(baseRegister)].I = (uint)(address + value);
                        clockTicks += 2 + MemoryAccessCycles;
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
                        clockTicks += MemoryLoadCycles;
                        if (dest == (int)RN_PC)
                        {
                            clockTicks += 2;
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        clockTicks += MemoryLoadCycles;
                        if (dest == (int)RN_PC)
                        {
                            clockTicks += 2;
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        else if ((registers[(int)(opcode & 15)].I & CompilationConstants.Negative) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address - offset);
                        clockTicks += MemoryLoadCycles;
                        if (dest == (int)RN_PC)
                        {
                            clockTicks += 2;
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        clockTicks += MemoryLoadCycles;
                        if (dest == (int)RN_PC)
                        {
                            clockTicks += 2;
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        clockTicks += MemoryLoadCycles;
                        if (dest == (int)RN_PC)
                        {
                            clockTicks += 2;
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        clockTicks += MemoryLoadCycles;
                        if (dest == (int)RN_PC)
                        {
                            clockTicks += 2;
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        else if ((registers[(int)(opcode & 15)].I & CompilationConstants.Negative) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address + offset);
                        clockTicks += MemoryLoadCycles;
                        if (dest == (int)RN_PC)
                        {
                            clockTicks += 2;
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        clockTicks += MemoryLoadCycles;
                        if (dest == (int)RN_PC)
                        {
                            clockTicks += 2;
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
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
                        clockTicks += 2 + MemoryAccessCycles;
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
                        clockTicks += 2 + MemoryAccessCycles;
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
                        else if ((registers[(int)(opcode & 15)].I & CompilationConstants.Negative) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        registers[(int)(baseRegister)].I = (uint)(address - offset);
                        clockTicks += 2 + MemoryAccessCycles;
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
                        clockTicks += 2 + MemoryAccessCycles;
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
                        clockTicks += 2 + MemoryAccessCycles;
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
                        clockTicks += 2 + MemoryAccessCycles;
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
                        else if ((registers[(int)(opcode & 15)].I & CompilationConstants.Negative) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        registers[(int)(baseRegister)].I = (uint)(address + offset);
                        clockTicks += 2 + MemoryAccessCycles;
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
                        clockTicks += 2 + MemoryAccessCycles;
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
                        clockTicks += MemoryLoadCycles;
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
                        clockTicks += MemoryLoadCycles;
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
                        else if ((registers[(int)(opcode & 15)].I & CompilationConstants.Negative) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address - offset);
                        clockTicks += MemoryLoadCycles;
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
                        clockTicks += MemoryLoadCycles;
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
                        clockTicks += MemoryLoadCycles;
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
                        clockTicks += MemoryLoadCycles;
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
                        else if ((registers[(int)(opcode & 15)].I & CompilationConstants.Negative) != 0)
                        offset = (int)0xFFFFFFFFu;
                        else
                        offset = 0;
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address + offset);
                        clockTicks += MemoryLoadCycles;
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
                        clockTicks += MemoryLoadCycles;
                    }
                    break;
                    default:
                        CPUUndefinedException();
                        break;
            }
        }
    }
}
