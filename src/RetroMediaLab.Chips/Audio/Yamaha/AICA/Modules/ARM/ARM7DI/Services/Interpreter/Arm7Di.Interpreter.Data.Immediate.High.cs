using static RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed partial class Arm7Di
{
    private void DispatchDataImmediateHigh(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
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
                        uint value;
                        if ((shift) != 0)
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        else
                        {
                            value = (uint)(opcode & 0xff);
                        }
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
                        uint value;
                        if ((shift) != 0)
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        else
                        {
                            value = (uint)(opcode & 0xff);
                        }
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
                        uint value;
                        if ((shift) != 0)
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        else
                        {
                            value = (uint)(opcode & 0xff);
                        }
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
                        uint value;
                        if ((shift) != 0)
                        {

                            {
                                uint v = (uint)(opcode & 0xff);
                                value = (uint)(((v << (32 - shift)) |
                                (v >> shift)));
                            }
                        }
                        else
                        {
                            value = (uint)(opcode & 0xff);
                        }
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

                        if (ArmMode > UserMode && ArmMode < SystemMode)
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

                    default:
                        CPUUndefinedException();
                        break;
            }
        }
    }
}
