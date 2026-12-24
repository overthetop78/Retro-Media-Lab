using static RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed partial class Arm7Di
{
    private void DispatchDataImmediateLow(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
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
                    default:
                        CPUUndefinedException();
                        break;
            }
        }
    }
}
