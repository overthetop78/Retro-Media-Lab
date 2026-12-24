using System.Numerics;
using static RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed partial class Arm7Di
{
    private void DispatchMultipleTransferPreIndexed(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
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
                        uint address = (uint)(temp & CompilationConstants.InstructionAddressMask);
                        clockTicks += 2;

                        uint mask = opcode & 0x7FFFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            CPUWriteMemory(address, registers[register].I);
                            clockTicks += 1 + MemoryAccessCycles;
                            address += (uint)CompilationConstants.InstructionBytes;
                        }
                        if ((opcode & 32768) != 0)
                        {
                            CPUWriteMemory(address, registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes);
                            clockTicks += 1 + MemoryAccessCycles;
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
                        uint address = (uint)(temp & CompilationConstants.InstructionAddressMask);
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
                                clockTicks += 1 + MemoryAccessCycles;
                                offset = 1;
                            }
                            else
                            {
                                clockTicks += 1 + MemoryAccessCycles;
                            }
                            address += (uint)CompilationConstants.InstructionBytes;
                        }
                        if ((opcode & 32768) != 0)
                        {
                            CPUWriteMemory(address, registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes);
                            clockTicks += 1 + MemoryAccessCycles;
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
                        uint address = (uint)(temp & CompilationConstants.InstructionAddressMask);
                        clockTicks += 2;

                        uint mask = opcode & 0x00FFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            CPUWriteMemory(address, registers[register].I);
                            clockTicks += 1 + MemoryAccessCycles;
                            address += (uint)CompilationConstants.InstructionBytes;
                        }

                        if (ArmMode == FiqMode)
                        {

                            uint maskR8ToR12 = opcode & 0x1F00u;
                            while (maskR8ToR12 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                maskR8ToR12 &= maskR8ToR12 - 1;
                                CPUWriteMemory(address, registers[(int)R8_FIQ + (register - 8)].I);
                                clockTicks += 1 + MemoryAccessCycles;
                                address += (uint)CompilationConstants.InstructionBytes;
                            }
                        }
                        else
                        {

                            uint maskR8ToR12 = opcode & 0x1F00u;
                            while (maskR8ToR12 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                maskR8ToR12 &= maskR8ToR12 - 1;
                                CPUWriteMemory(address, registers[register].I);
                                clockTicks += 1 + MemoryAccessCycles;
                                address += (uint)CompilationConstants.InstructionBytes;
                            }
                        }

                        if (ArmMode != UserMode && ArmMode != SystemMode)
                        {

                            uint maskR13ToR14 = opcode & 0x6000u;
                            while (maskR13ToR14 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                maskR13ToR14 &= maskR13ToR14 - 1;
                                CPUWriteMemory(address, registers[(int)R13_USR + (register - 13)].I);
                                clockTicks += 1 + MemoryAccessCycles;
                                address += (uint)CompilationConstants.InstructionBytes;
                            }
                        }
                        else
                        {

                            uint maskR13ToR14 = opcode & 0x6000u;
                            while (maskR13ToR14 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                maskR13ToR14 &= maskR13ToR14 - 1;
                                CPUWriteMemory(address, registers[register].I);
                                clockTicks += 1 + MemoryAccessCycles;
                                address += (uint)CompilationConstants.InstructionBytes;
                            }
                        }

                        if ((opcode & 32768) != 0)
                        {
                            CPUWriteMemory(address, registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes);
                            clockTicks += 1 + MemoryAccessCycles;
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
                        uint address = (uint)(temp & CompilationConstants.InstructionAddressMask);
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
                                clockTicks += 1 + MemoryAccessCycles;
                                offset = 1;
                            }
                            else
                            {
                                clockTicks += 1 + MemoryAccessCycles;
                            }
                            address += (uint)CompilationConstants.InstructionBytes;
                        }

                        if (ArmMode == FiqMode)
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
                                    clockTicks += 1 + MemoryAccessCycles;
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + MemoryAccessCycles;
                                }
                                address += (uint)CompilationConstants.InstructionBytes;
                            }
                        }
                        else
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
                                    clockTicks += 1 + MemoryAccessCycles;
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + MemoryAccessCycles;
                                }
                                address += (uint)CompilationConstants.InstructionBytes;
                            }
                        }

                        if (ArmMode != UserMode && ArmMode != SystemMode)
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
                                    clockTicks += 1 + MemoryAccessCycles;
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + MemoryAccessCycles;
                                }
                                address += (uint)CompilationConstants.InstructionBytes;
                            }
                        }
                        else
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
                                    clockTicks += 1 + MemoryAccessCycles;
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + MemoryAccessCycles;
                                }
                                address += (uint)CompilationConstants.InstructionBytes;
                            }
                        }

                        if ((opcode & 32768) != 0)
                        {
                            CPUWriteMemory(address, registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes);
                            clockTicks += 1 + MemoryAccessCycles;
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
                        uint address = (uint)((registers[(int)(baseRegister)].I+4) & CompilationConstants.InstructionAddressMask);
                        clockTicks += 2;

                        uint mask = opcode & 0x7FFFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            CPUWriteMemory(address, registers[register].I);
                            clockTicks += 1 + MemoryAccessCycles;
                            address += (uint)CompilationConstants.InstructionBytes;
                        }
                        if ((opcode & 32768) != 0)
                        {
                            CPUWriteMemory(address, registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes);
                            clockTicks += 1 + MemoryAccessCycles;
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
                        uint address = (uint)((registers[(int)(baseRegister)].I+4) & CompilationConstants.InstructionAddressMask);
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
                                clockTicks += 1 + MemoryAccessCycles;
                                offset = 1;
                            }
                            else
                            {
                                clockTicks += 1 + MemoryAccessCycles;
                            }
                            address += (uint)CompilationConstants.InstructionBytes;
                        }
                        if ((opcode & 32768) != 0)
                        {
                            CPUWriteMemory(address, registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes);
                            if ((offset == 0))
                            {
                                registers[(int)(baseRegister)].I = (uint)(temp);
                                clockTicks += 1 + MemoryAccessCycles;
                            }
                            else
                            clockTicks += 1 + MemoryAccessCycles;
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
                        uint address = (uint)((registers[(int)(baseRegister)].I+4) & CompilationConstants.InstructionAddressMask);
                        clockTicks += 2;

                        uint mask = opcode & 0x00FFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            CPUWriteMemory(address, registers[register].I);
                            clockTicks += 1 + MemoryAccessCycles;
                            address += (uint)CompilationConstants.InstructionBytes;
                        }

                        if (ArmMode == FiqMode)
                        {

                            uint maskR8ToR12 = opcode & 0x1F00u;
                            while (maskR8ToR12 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                maskR8ToR12 &= maskR8ToR12 - 1;
                                CPUWriteMemory(address, registers[(int)R8_FIQ + (register - 8)].I);
                                clockTicks += 1 + MemoryAccessCycles;
                                address += (uint)CompilationConstants.InstructionBytes;
                            }
                        }
                        else
                        {

                            uint maskR8ToR12 = opcode & 0x1F00u;
                            while (maskR8ToR12 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                maskR8ToR12 &= maskR8ToR12 - 1;
                                CPUWriteMemory(address, registers[register].I);
                                clockTicks += 1 + MemoryAccessCycles;
                                address += (uint)CompilationConstants.InstructionBytes;
                            }
                        }

                        if (ArmMode != UserMode && ArmMode != SystemMode)
                        {

                            uint maskR13ToR14 = opcode & 0x6000u;
                            while (maskR13ToR14 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                maskR13ToR14 &= maskR13ToR14 - 1;
                                CPUWriteMemory(address, registers[(int)R13_USR + (register - 13)].I);
                                clockTicks += 1 + MemoryAccessCycles;
                                address += (uint)CompilationConstants.InstructionBytes;
                            }
                        }
                        else
                        {

                            uint maskR13ToR14 = opcode & 0x6000u;
                            while (maskR13ToR14 != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                maskR13ToR14 &= maskR13ToR14 - 1;
                                CPUWriteMemory(address, registers[register].I);
                                clockTicks += 1 + MemoryAccessCycles;
                                address += (uint)CompilationConstants.InstructionBytes;
                            }
                        }
                        if ((opcode & 32768) != 0)
                        {
                            CPUWriteMemory(address, registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes);
                            clockTicks += 1 + MemoryAccessCycles;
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
                        uint address = (uint)((registers[(int)(baseRegister)].I+4) & CompilationConstants.InstructionAddressMask);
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
                                clockTicks += 1 + MemoryAccessCycles;
                                offset = 1;
                            }
                            else
                            {
                                clockTicks += 1 + MemoryAccessCycles;
                            }
                            address += (uint)CompilationConstants.InstructionBytes;
                        }

                        if (ArmMode == FiqMode)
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
                                    clockTicks += 1 + MemoryAccessCycles;
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + MemoryAccessCycles;
                                }
                                address += (uint)CompilationConstants.InstructionBytes;
                            }
                        }
                        else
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
                                    clockTicks += 1 + MemoryAccessCycles;
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + MemoryAccessCycles;
                                }
                                address += (uint)CompilationConstants.InstructionBytes;
                            }
                        }

                        if (ArmMode != UserMode && ArmMode != SystemMode)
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
                                    clockTicks += 1 + MemoryAccessCycles;
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + MemoryAccessCycles;
                                }
                                address += (uint)CompilationConstants.InstructionBytes;
                            }
                        }
                        else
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
                                    clockTicks += 1 + MemoryAccessCycles;
                                    offset = 1;
                                }
                                else
                                {
                                    clockTicks += 1 + MemoryAccessCycles;
                                }
                                address += (uint)CompilationConstants.InstructionBytes;
                            }
                        }
                        if ((opcode & 32768) != 0)
                        {
                            CPUWriteMemory(address, registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes);
                            if ((offset == 0))
                            {
                                registers[(int)(baseRegister)].I = (uint)(temp);
                                clockTicks += 1 + MemoryAccessCycles;
                            }
                            else
                            clockTicks += 1 + MemoryAccessCycles;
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
                        uint address = (uint)(temp & CompilationConstants.InstructionAddressMask);
                        clockTicks += 2;

                        uint mask = opcode & 0x7FFFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            registers[register].I = (uint)(CPUReadMemory(address));
                            clockTicks += 1 + MemoryAccessCycles;
                            address += (uint)CompilationConstants.InstructionBytes;
                        }
                        if ((opcode & 32768) != 0)
                        {
                            registers[(int)RN_PC].I = (uint)(CPUReadMemory(address));
                            clockTicks += 2 + MemoryAccessCycles;
                            ArmNextPC = registers[(int)RN_PC].I & CompilationConstants.InstructionAddressMask;
                            registers[(int)RN_PC].I = ArmNextPC + (uint)CompilationConstants.InstructionBytes;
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
                        uint address = (uint)(temp & CompilationConstants.InstructionAddressMask);
                        clockTicks += 2;

                        uint mask = opcode & 0x7FFFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            registers[register].I = (uint)(CPUReadMemory(address));
                            clockTicks += 1 + MemoryAccessCycles;
                            address += (uint)CompilationConstants.InstructionBytes;
                        }
                        if ((opcode & 32768) != 0)
                        {
                            registers[(int)RN_PC].I = (uint)(CPUReadMemory(address));
                            clockTicks += 2 + MemoryAccessCycles;
                            ArmNextPC = registers[(int)RN_PC].I & CompilationConstants.InstructionAddressMask;
                            registers[(int)RN_PC].I = ArmNextPC + (uint)CompilationConstants.InstructionBytes;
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
                        uint address = (uint)(temp & CompilationConstants.InstructionAddressMask);
                        clockTicks += 2;
                        if ((opcode & 0x8000) != 0)
                        {

                            uint mask = opcode & 0x7FFFu;
                            while (mask != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(mask);
                                mask &= mask - 1;
                                registers[register].I = (uint)(CPUReadMemory(address));
                                clockTicks += 1 + MemoryAccessCycles;
                                address += (uint)CompilationConstants.InstructionBytes;
                            }

                            registers[(int)RN_PC].I = (uint)(CPUReadMemory(address));
                            clockTicks += 2 + MemoryAccessCycles;

                            CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            {
                                ArmNextPC = (uint)(registers[(int)RN_PC].I & CompilationConstants.InstructionAddressMask);
                                registers[(int)RN_PC].I = (uint)(ArmNextPC + (uint)CompilationConstants.InstructionBytes);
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
                                clockTicks += 1 + MemoryAccessCycles;
                                address += (uint)CompilationConstants.InstructionBytes;
                            }

                            if (ArmMode == FiqMode)
                            {

                                uint maskR8ToR12 = opcode & 0x1F00u;
                                while (maskR8ToR12 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                    maskR8ToR12 &= maskR8ToR12 - 1;
                                    registers[(int)R8_FIQ + (register - 8)].I = (uint)(CPUReadMemory(address));
                                    clockTicks += 1 + MemoryAccessCycles;
                                    address += (uint)CompilationConstants.InstructionBytes;
                                }
                            }
                            else
                            {

                                uint maskR8ToR12 = opcode & 0x1F00u;
                                while (maskR8ToR12 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                    maskR8ToR12 &= maskR8ToR12 - 1;
                                    registers[register].I = (uint)(CPUReadMemory(address));
                                    clockTicks += 1 + MemoryAccessCycles;
                                    address += (uint)CompilationConstants.InstructionBytes;
                                }
                            }

                            if (ArmMode != UserMode && ArmMode != SystemMode)
                            {

                                uint maskR13ToR14 = opcode & 0x6000u;
                                while (maskR13ToR14 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                    maskR13ToR14 &= maskR13ToR14 - 1;
                                    registers[(int)R13_USR + (register - 13)].I = (uint)(CPUReadMemory(address));
                                    clockTicks += 1 + MemoryAccessCycles;
                                    address += (uint)CompilationConstants.InstructionBytes;
                                }
                            }
                            else
                            {

                                uint maskR13ToR14 = opcode & 0x6000u;
                                while (maskR13ToR14 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                    maskR13ToR14 &= maskR13ToR14 - 1;
                                    registers[register].I = (uint)(CPUReadMemory(address));
                                    clockTicks += 1 + MemoryAccessCycles;
                                    address += (uint)CompilationConstants.InstructionBytes;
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
                        uint address = (uint)(temp & CompilationConstants.InstructionAddressMask);
                        clockTicks += 2;
                        if ((opcode & 0x8000) != 0)
                        {

                            uint mask = opcode & 0x7FFFu;
                            while (mask != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(mask);
                                mask &= mask - 1;
                                registers[register].I = (uint)(CPUReadMemory(address));
                                clockTicks += 1 + MemoryAccessCycles;
                                address += (uint)CompilationConstants.InstructionBytes;
                            }

                            registers[(int)RN_PC].I = (uint)(CPUReadMemory(address));
                            clockTicks += 2 + MemoryAccessCycles;

                            if (!((opcode & (1u << baseRegister)) != 0))
                            registers[(int)(baseRegister)].I = (uint)(temp);

                            CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            {
                                ArmNextPC = (uint)(registers[(int)RN_PC].I & CompilationConstants.InstructionAddressMask);
                                registers[(int)RN_PC].I = (uint)(ArmNextPC + (uint)CompilationConstants.InstructionBytes);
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
                                clockTicks += 1 + MemoryAccessCycles;
                                address += (uint)CompilationConstants.InstructionBytes;
                            }

                            if (ArmMode == FiqMode)
                            {

                                uint maskR8ToR12 = opcode & 0x1F00u;
                                while (maskR8ToR12 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                    maskR8ToR12 &= maskR8ToR12 - 1;
                                    registers[(int)R8_FIQ + (register - 8)].I = (uint)(CPUReadMemory(address));
                                    clockTicks += 1 + MemoryAccessCycles;
                                    address += (uint)CompilationConstants.InstructionBytes;
                                }
                            }
                            else
                            {

                                uint maskR8ToR12 = opcode & 0x1F00u;
                                while (maskR8ToR12 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                    maskR8ToR12 &= maskR8ToR12 - 1;
                                    registers[register].I = (uint)(CPUReadMemory(address));
                                    clockTicks += 1 + MemoryAccessCycles;
                                    address += (uint)CompilationConstants.InstructionBytes;
                                }
                            }

                            if (ArmMode != UserMode && ArmMode != SystemMode)
                            {

                                uint maskR13ToR14 = opcode & 0x6000u;
                                while (maskR13ToR14 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                    maskR13ToR14 &= maskR13ToR14 - 1;
                                    registers[(int)R13_USR + (register - 13)].I = (uint)(CPUReadMemory(address));
                                    clockTicks += 1 + MemoryAccessCycles;
                                    address += (uint)CompilationConstants.InstructionBytes;
                                }
                            }
                            else
                            {

                                uint maskR13ToR14 = opcode & 0x6000u;
                                while (maskR13ToR14 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                    maskR13ToR14 &= maskR13ToR14 - 1;
                                    registers[register].I = (uint)(CPUReadMemory(address));
                                    clockTicks += 1 + MemoryAccessCycles;
                                    address += (uint)CompilationConstants.InstructionBytes;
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
                        uint address = (uint)((registers[(int)(baseRegister)].I+4) & CompilationConstants.InstructionAddressMask);
                        clockTicks += 2;

                        uint mask = opcode & 0x7FFFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            registers[register].I = (uint)(CPUReadMemory(address));
                            clockTicks += 1 + MemoryAccessCycles;
                            address += (uint)CompilationConstants.InstructionBytes;
                        }
                        if ((opcode & 32768) != 0)
                        {
                            registers[(int)RN_PC].I = (uint)(CPUReadMemory(address));
                            clockTicks += 2 + MemoryAccessCycles;
                            ArmNextPC = registers[(int)RN_PC].I & CompilationConstants.InstructionAddressMask;
                            registers[(int)RN_PC].I = ArmNextPC + (uint)CompilationConstants.InstructionBytes;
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
                        uint address = (uint)((registers[(int)(baseRegister)].I+4) & CompilationConstants.InstructionAddressMask);
                        clockTicks += 2;

                        uint mask = opcode & 0x7FFFu;
                        while (mask != 0)
                        {
                            int register = BitOperations.TrailingZeroCount(mask);
                            mask &= mask - 1;
                            registers[register].I = (uint)(CPUReadMemory(address));
                            clockTicks += 1 + MemoryAccessCycles;
                            address += (uint)CompilationConstants.InstructionBytes;
                        }
                        if ((opcode & 32768) != 0)
                        {
                            registers[(int)RN_PC].I = (uint)(CPUReadMemory(address));
                            clockTicks += 2 + MemoryAccessCycles;
                            ArmNextPC = registers[(int)RN_PC].I & CompilationConstants.InstructionAddressMask;
                            registers[(int)RN_PC].I = ArmNextPC + (uint)CompilationConstants.InstructionBytes;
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
                        uint address = (uint)((registers[(int)(baseRegister)].I+4) & CompilationConstants.InstructionAddressMask);
                        clockTicks += 2;
                        if ((opcode & 0x8000) != 0)
                        {

                            uint mask = opcode & 0x7FFFu;
                            while (mask != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(mask);
                                mask &= mask - 1;
                                registers[register].I = (uint)(CPUReadMemory(address));
                                clockTicks += 1 + MemoryAccessCycles;
                                address += (uint)CompilationConstants.InstructionBytes;
                            }

                            registers[(int)RN_PC].I = (uint)(CPUReadMemory(address));
                            clockTicks += 2 + MemoryAccessCycles;

                            CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            {
                                ArmNextPC = (uint)(registers[(int)RN_PC].I & CompilationConstants.InstructionAddressMask);
                                registers[(int)RN_PC].I = (uint)(ArmNextPC + (uint)CompilationConstants.InstructionBytes);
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
                                clockTicks += 1 + MemoryAccessCycles;
                                address += (uint)CompilationConstants.InstructionBytes;
                            }

                            if (ArmMode == FiqMode)
                            {

                                uint maskR8ToR12 = opcode & 0x1F00u;
                                while (maskR8ToR12 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                    maskR8ToR12 &= maskR8ToR12 - 1;
                                    registers[(int)R8_FIQ + (register - 8)].I = (uint)(CPUReadMemory(address));
                                    clockTicks += 1 + MemoryAccessCycles;
                                    address += (uint)CompilationConstants.InstructionBytes;
                                }
                            }
                            else
                            {

                                uint maskR8ToR12 = opcode & 0x1F00u;
                                while (maskR8ToR12 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                    maskR8ToR12 &= maskR8ToR12 - 1;
                                    registers[register].I = (uint)(CPUReadMemory(address));
                                    clockTicks += 1 + MemoryAccessCycles;
                                    address += (uint)CompilationConstants.InstructionBytes;
                                }
                            }

                            if (ArmMode != UserMode && ArmMode != SystemMode)
                            {

                                uint maskR13ToR14 = opcode & 0x6000u;
                                while (maskR13ToR14 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                    maskR13ToR14 &= maskR13ToR14 - 1;
                                    registers[(int)R13_USR + (register - 13)].I = (uint)(CPUReadMemory(address));
                                    clockTicks += 1 + MemoryAccessCycles;
                                    address += (uint)CompilationConstants.InstructionBytes;
                                }
                            }
                            else
                            {

                                uint maskR13ToR14 = opcode & 0x6000u;
                                while (maskR13ToR14 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                    maskR13ToR14 &= maskR13ToR14 - 1;
                                    registers[register].I = (uint)(CPUReadMemory(address));
                                    clockTicks += 1 + MemoryAccessCycles;
                                    address += (uint)CompilationConstants.InstructionBytes;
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
                        uint address = (uint)((registers[(int)(baseRegister)].I+4) & CompilationConstants.InstructionAddressMask);
                        clockTicks += 2;
                        if ((opcode & 0x8000) != 0)
                        {

                            uint mask = opcode & 0x7FFFu;
                            while (mask != 0)
                            {
                                int register = BitOperations.TrailingZeroCount(mask);
                                mask &= mask - 1;
                                registers[register].I = (uint)(CPUReadMemory(address));
                                clockTicks += 1 + MemoryAccessCycles;
                                address += (uint)CompilationConstants.InstructionBytes;
                            }

                            registers[(int)RN_PC].I = (uint)(CPUReadMemory(address));
                            clockTicks += 2 + MemoryAccessCycles;

                            if (!((opcode & (1u << baseRegister)) != 0))
                            registers[(int)(baseRegister)].I = (uint)(temp);

                            CPUSwitchMode((int)(registers[(int)RN_SPSR].I & 0x1f), false);
                            {
                                ArmNextPC = (uint)(registers[(int)RN_PC].I & CompilationConstants.InstructionAddressMask);
                                registers[(int)RN_PC].I = (uint)(ArmNextPC + (uint)CompilationConstants.InstructionBytes);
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
                                clockTicks += 1 + MemoryAccessCycles;
                                address += (uint)CompilationConstants.InstructionBytes;
                            }

                            if (ArmMode == FiqMode)
                            {

                                uint maskR8ToR12 = opcode & 0x1F00u;
                                while (maskR8ToR12 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                    maskR8ToR12 &= maskR8ToR12 - 1;
                                    registers[(int)R8_FIQ + (register - 8)].I = (uint)(CPUReadMemory(address));
                                    clockTicks += 1 + MemoryAccessCycles;
                                    address += (uint)CompilationConstants.InstructionBytes;
                                }
                            }
                            else
                            {

                                uint maskR8ToR12 = opcode & 0x1F00u;
                                while (maskR8ToR12 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR8ToR12);
                                    maskR8ToR12 &= maskR8ToR12 - 1;
                                    registers[register].I = (uint)(CPUReadMemory(address));
                                    clockTicks += 1 + MemoryAccessCycles;
                                    address += (uint)CompilationConstants.InstructionBytes;
                                }
                            }

                            if (ArmMode != UserMode && ArmMode != SystemMode)
                            {

                                uint maskR13ToR14 = opcode & 0x6000u;
                                while (maskR13ToR14 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                    maskR13ToR14 &= maskR13ToR14 - 1;
                                    registers[(int)R13_USR + (register - 13)].I = (uint)(CPUReadMemory(address));
                                    clockTicks += 1 + MemoryAccessCycles;
                                    address += (uint)CompilationConstants.InstructionBytes;
                                }
                            }
                            else
                            {

                                uint maskR13ToR14 = opcode & 0x6000u;
                                while (maskR13ToR14 != 0)
                                {
                                    int register = BitOperations.TrailingZeroCount(maskR13ToR14);
                                    maskR13ToR14 &= maskR13ToR14 - 1;
                                    registers[register].I = (uint)(CPUReadMemory(address));
                                    clockTicks += 1 + MemoryAccessCycles;
                                    address += (uint)CompilationConstants.InstructionBytes;
                                }
                            }

                            if (!((opcode & (1u << baseRegister)) != 0))
                            registers[(int)(baseRegister)].I = (uint)(temp);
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
