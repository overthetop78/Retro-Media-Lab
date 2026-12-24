using static RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed partial class Arm7Di
{
    private void DispatchSingleRegisterPreIndexed(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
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
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        clockTicks += 2 + MemoryAccessCycles;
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
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        clockTicks += 2 + MemoryAccessCycles;
                    }
                    break;
                    case 0x704:
                    case 0x70c:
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
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        clockTicks += 2 + MemoryAccessCycles;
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
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        clockTicks += 2 + MemoryAccessCycles;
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
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        clockTicks += 2 + MemoryAccessCycles;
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
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        clockTicks += 2 + MemoryAccessCycles;
                    }
                    break;
                    case 0x724:
                    case 0x72c:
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
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        clockTicks += 2 + MemoryAccessCycles;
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
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        clockTicks += 2 + MemoryAccessCycles;
                    }
                    break;
                    case 0x780:
                    case 0x788:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        clockTicks += 2 + MemoryAccessCycles;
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
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        clockTicks += 2 + MemoryAccessCycles;
                    }
                    break;
                    case 0x784:
                    case 0x78c:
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
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        clockTicks += 2 + MemoryAccessCycles;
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
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        clockTicks += 2 + MemoryAccessCycles;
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
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        clockTicks += 2 + MemoryAccessCycles;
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
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        clockTicks += 2 + MemoryAccessCycles;
                    }
                    break;
                    case 0x7a4:
                    case 0x7ac:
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
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        clockTicks += 2 + MemoryAccessCycles;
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
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        clockTicks += 2 + MemoryAccessCycles;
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
                    case 0x712:
                    case 0x71a:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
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
                    case 0x714:
                    case 0x71c:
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
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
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
                    case 0x734:
                    case 0x73c:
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
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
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
                    case 0x790:
                    case 0x798:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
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
                    case 0x792:
                    case 0x79a:
                    {

                        int shift = (int)((opcode >> 7) & 31);
                        int offset = (int)(shift != 0 ? registers[(int)(opcode & 15)].I >> shift : 0);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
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
                    case 0x794:
                    case 0x79c:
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
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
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
                    case 0x7b4:
                    case 0x7bc:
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
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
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
                    case 0x740:
                    case 0x748:
                    {

                        int offset = (int)(registers[(int)(opcode & 15)].I << (int)((opcode >> 7) & 31));
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + MemoryAccessCycles;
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
                        clockTicks += 2 + MemoryAccessCycles;
                    }
                    break;
                    case 0x744:
                    case 0x74c:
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
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + MemoryAccessCycles;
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
                        clockTicks += 2 + MemoryAccessCycles;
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
                        clockTicks += 2 + MemoryAccessCycles;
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
                        clockTicks += 2 + MemoryAccessCycles;
                    }
                    break;
                    case 0x764:
                    case 0x76c:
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
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + MemoryAccessCycles;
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
                        clockTicks += 2 + MemoryAccessCycles;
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
                        clockTicks += 2 + MemoryAccessCycles;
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
                        clockTicks += 2 + MemoryAccessCycles;
                    }
                    break;
                    case 0x7c4:
                    case 0x7cc:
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
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + MemoryAccessCycles;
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
                        clockTicks += 2 + MemoryAccessCycles;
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
                        clockTicks += 2 + MemoryAccessCycles;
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
                        clockTicks += 2 + MemoryAccessCycles;
                    }
                    break;
                    case 0x7e4:
                    case 0x7ec:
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
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + MemoryAccessCycles;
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
                        clockTicks += 2 + MemoryAccessCycles;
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
                        clockTicks += MemoryLoadCycles;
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
                        clockTicks += MemoryLoadCycles;
                    }
                    break;
                    case 0x754:
                    case 0x75c:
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
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        clockTicks += MemoryLoadCycles;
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
                        clockTicks += MemoryLoadCycles;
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
                        clockTicks += MemoryLoadCycles;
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
                        clockTicks += MemoryLoadCycles;
                    }
                    break;
                    case 0x774:
                    case 0x77c:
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
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                        clockTicks += MemoryLoadCycles;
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
                        clockTicks += MemoryLoadCycles;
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
                        clockTicks += MemoryLoadCycles;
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
                        clockTicks += MemoryLoadCycles;
                    }
                    break;
                    case 0x7d4:
                    case 0x7dc:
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
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        clockTicks += MemoryLoadCycles;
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
                        clockTicks += MemoryLoadCycles;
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
                        clockTicks += MemoryLoadCycles;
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
                        clockTicks += MemoryLoadCycles;
                    }
                    break;
                    case 0x7f4:
                    case 0x7fc:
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
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                        clockTicks += MemoryLoadCycles;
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
