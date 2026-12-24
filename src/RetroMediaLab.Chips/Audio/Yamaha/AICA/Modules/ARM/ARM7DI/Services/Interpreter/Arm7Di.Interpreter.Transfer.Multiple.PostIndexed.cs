using System.Numerics;
using static RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed partial class Arm7Di
{
    private void DispatchMultipleTransferPostIndexed(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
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
                        uint address = (uint)((temp + 4) & CompilationConstants.InstructionAddressMask);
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
                        uint address = (uint)((temp+4) & CompilationConstants.InstructionAddressMask);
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
                        uint address = (uint)((temp+4) & CompilationConstants.InstructionAddressMask);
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
                        uint address = (uint)((temp+4) & CompilationConstants.InstructionAddressMask);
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
                        uint address = (uint)(registers[(int)(baseRegister)].I & CompilationConstants.InstructionAddressMask);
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
                        uint address = (uint)(registers[(int)(baseRegister)].I & CompilationConstants.InstructionAddressMask);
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
                        uint address = (uint)(registers[(int)(baseRegister)].I & CompilationConstants.InstructionAddressMask);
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
                        uint address = (uint)(registers[(int)(baseRegister)].I & CompilationConstants.InstructionAddressMask);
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
                        uint address = (uint)((temp + 4) & CompilationConstants.InstructionAddressMask);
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
                        uint address = (uint)((temp + 4) & CompilationConstants.InstructionAddressMask);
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
                        uint address = (uint)((temp + 4) & CompilationConstants.InstructionAddressMask);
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
                        uint address = (uint)((temp + 4) & CompilationConstants.InstructionAddressMask);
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
                        uint address = (uint)(registers[(int)(baseRegister)].I & CompilationConstants.InstructionAddressMask);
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
                        uint address = (uint)(registers[(int)(baseRegister)].I & CompilationConstants.InstructionAddressMask);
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
                        uint address = (uint)(registers[(int)(baseRegister)].I & CompilationConstants.InstructionAddressMask);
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
                        uint address = (uint)(registers[(int)(baseRegister)].I & CompilationConstants.InstructionAddressMask);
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
