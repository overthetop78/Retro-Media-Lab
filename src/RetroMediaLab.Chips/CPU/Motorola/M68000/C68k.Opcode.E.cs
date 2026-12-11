namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    // ASRk
    private static OpcodeExit OpE000(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (((opcode >> 9) - 1) & 7) + 1;
                cycles -= sft * 2;
                src = (uint)(int)(sbyte)cpu._data[(opcode >> 0) & 7];
                cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << ((CarryShift + 1) - sft);
                res = (uint)((int)src >> sft);
                cpu._negative = res >> 0;
                cpu._notZero = res;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASRk
    private static OpcodeExit OpE040(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (((opcode >> 9) - 1) & 7) + 1;
                cycles -= sft * 2;
                src = (uint)(int)(short)cpu._data[(opcode >> 0) & 7];
                cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << ((CarryShift + 1) - sft);
                res = (uint)((int)src >> sft);
                cpu._negative = res >> 8;
                cpu._notZero = res;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASRk
    private static OpcodeExit OpE080(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (((opcode >> 9) - 1) & 7) + 1;
                cycles -= sft * 2;
                src = (uint)(uint)cpu._data[(opcode >> 0) & 7];
                cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << ((CarryShift + 1) - sft);
                res = (uint)((int)src >> sft);
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSRk
    private static OpcodeExit OpE008(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (((opcode >> 9) - 1) & 7) + 1;
                cycles -= sft * 2;
                src = (byte)cpu._data[(opcode >> 0) & 7];
                cpu._negative = cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << ((CarryShift + 1) - sft);
                res = (uint)src >> sft;
                cpu._notZero = res;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSRk
    private static OpcodeExit OpE048(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (((opcode >> 9) - 1) & 7) + 1;
                cycles -= sft * 2;
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                cpu._negative = cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << ((CarryShift + 1) - sft);
                res = (uint)src >> sft;
                cpu._notZero = res;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSRk
    private static OpcodeExit OpE088(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (((opcode >> 9) - 1) & 7) + 1;
                cycles -= sft * 2;
                src = (uint)cpu._data[(opcode >> 0) & 7];
                cpu._negative = cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << ((CarryShift + 1) - sft);
                res = (uint)src >> sft;
                cpu._notZero = res;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXRk
    private static OpcodeExit OpE010(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (((opcode >> 9) - 1) & 7) + 1;
                cycles -= sft * 2;
                src = (byte)cpu._data[(opcode >> 0) & 7];
                src |= (cpu._extend & Extend) << 0;
                res = ((uint)src >> sft) | ((uint)src << (9 - sft));
                cpu._extend = cpu._carry = res >> 0;
                cpu._overflow = 0;
                cpu._negative = res >> 0;
                cpu._notZero = res & 0x000000FF;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXRk
    private static OpcodeExit OpE050(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (((opcode >> 9) - 1) & 7) + 1;
                cycles -= sft * 2;
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                src |= (cpu._extend & Extend) << 8;
                res = ((uint)src >> sft) | ((uint)src << (17 - sft));
                cpu._extend = cpu._carry = res >> 8;
                cpu._overflow = 0;
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXRk
    private static OpcodeExit OpE090(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (((opcode >> 9) - 1) & 7) + 1;
                cycles -= sft * 2;
                src = (uint)cpu._data[(opcode >> 0) & 7];
                cpu._carry = (uint)src << ((CarryShift + 1) - sft);
                if (sft == 1) res = ((uint)src >> 1) | ((cpu._extend & Extend) << (32 - (ExtendShift + 1)));
                else res = ((uint)src >> sft) | ((uint)src << (33 - sft)) | ((cpu._extend & Extend) << (32 - (ExtendShift + sft)));
                cpu._extend = cpu._carry;
                cpu._overflow = 0;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // RORk
    private static OpcodeExit OpE018(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (((opcode >> 9) - 1) & 7) + 1;
                cycles -= sft * 2;
                src = (byte)cpu._data[(opcode >> 0) & 7];
                cpu._overflow = 0;
                cpu._carry = (uint)src << ((CarryShift + 1) - sft);
                res = ((uint)src >> sft) | ((uint)src << (8 - sft));
                cpu._negative = res >> 0;
                cpu._notZero = res & 0x000000FF;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // RORk
    private static OpcodeExit OpE058(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (((opcode >> 9) - 1) & 7) + 1;
                cycles -= sft * 2;
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                cpu._overflow = 0;
                cpu._carry = (uint)src << ((CarryShift + 1) - sft);
                res = ((uint)src >> sft) | ((uint)src << (16 - sft));
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // RORk
    private static OpcodeExit OpE098(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (((opcode >> 9) - 1) & 7) + 1;
                cycles -= sft * 2;
                src = (uint)cpu._data[(opcode >> 0) & 7];
                cpu._overflow = 0;
                cpu._carry = (uint)src << ((CarryShift + 1) - sft);
                res = ((uint)src >> sft) | ((uint)src << (32 - sft));
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASLk
    private static OpcodeExit OpE100(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (((opcode >> 9) - 1) & 7) + 1;
                cycles -= sft * 2;
                src = (byte)cpu._data[(opcode >> 0) & 7];
                if (sft < 8)
                {
                    cpu._extend = cpu._carry = (uint)src << (0 + sft);
                    res = (uint)src << sft;
                    cpu._negative = res >> 0;
                    cpu._notZero = res & 0x000000FF;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                    cpu._overflow = 0;
                    if (sft > 7 && src != 0) cpu._overflow = Overflow;
                    else
                    {
                        uint msk = (uint)((int)0x80000000u >> (sft + 24)) & 0x000000FF;
                        src &= msk;
                        if (src != 0 && src != msk) cpu._overflow = Overflow;
                    }
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }

                if (src != 0) cpu._overflow = Overflow;
                else cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << CarryShift;
                res = 0;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu._negative = 0;
                cpu._notZero = 0;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASLk
    private static OpcodeExit OpE140(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (((opcode >> 9) - 1) & 7) + 1;
                cycles -= sft * 2;
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                cpu._extend = cpu._carry = (uint)src >> (8 - sft);
                res = (uint)src << sft;
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu._overflow = 0;
                {
                    uint msk = (uint)((int)0x80000000u >> (sft + 16)) & 0x0000FFFF;
                    src &= msk;
                    if (src != 0 && src != msk) cpu._overflow = Overflow;
                }
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASLk
    private static OpcodeExit OpE180(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (((opcode >> 9) - 1) & 7) + 1;
                cycles -= sft * 2;
                src = (uint)cpu._data[(opcode >> 0) & 7];
                cpu._extend = cpu._carry = (uint)src >> (24 - sft);
                res = (uint)src << sft;
                cpu._negative = res >> 24;
                cpu._notZero = res & 0xFFFFFFFF;
                cpu._data[(opcode >> 0) & 7] = res;
                cpu._overflow = 0;
                {
                    uint msk = (uint)((int)0x80000000u >> (sft + 0)) & 0xFFFFFFFF;
                    src &= msk;
                    if (src != 0 && src != msk) cpu._overflow = Overflow;
                }
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSLk
    private static OpcodeExit OpE108(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (((opcode >> 9) - 1) & 7) + 1;
                cycles -= sft * 2;
                src = (byte)cpu._data[(opcode >> 0) & 7];
                cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << (0 + sft);
                res = (uint)src << sft;
                cpu._negative = res >> 0;
                cpu._notZero = res & 0x000000FF;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSLk
    private static OpcodeExit OpE148(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (((opcode >> 9) - 1) & 7) + 1;
                cycles -= sft * 2;
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src >> (8 - sft);
                res = (uint)src << sft;
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSLk
    private static OpcodeExit OpE188(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (((opcode >> 9) - 1) & 7) + 1;
                cycles -= sft * 2;
                src = (uint)cpu._data[(opcode >> 0) & 7];
                cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src >> (24 - sft);
                res = (uint)src << sft;
                cpu._negative = res >> 24;
                cpu._notZero = res & 0xFFFFFFFF;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXLk
    private static OpcodeExit OpE110(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (((opcode >> 9) - 1) & 7) + 1;
                cycles -= sft * 2;
                src = (byte)cpu._data[(opcode >> 0) & 7];
                src |= (cpu._extend & Extend) << 0;
                res = ((uint)src << sft) | ((uint)src >> (9 - sft));
                cpu._extend = cpu._carry = res >> 0;
                cpu._overflow = 0;
                cpu._negative = res >> 0;
                cpu._notZero = res & 0x000000FF;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXLk
    private static OpcodeExit OpE150(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (((opcode >> 9) - 1) & 7) + 1;
                cycles -= sft * 2;
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                src |= (cpu._extend & Extend) << 8;
                res = ((uint)src << sft) | ((uint)src >> (17 - sft));
                cpu._extend = cpu._carry = res >> 8;
                cpu._overflow = 0;
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXLk
    private static OpcodeExit OpE190(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (((opcode >> 9) - 1) & 7) + 1;
                cycles -= sft * 2;
                src = (uint)cpu._data[(opcode >> 0) & 7];
                cpu._carry = (uint)src >> ((32 - CarryShift) - sft);
                if (sft == 1) res = ((uint)src << 1) | ((cpu._extend & Extend) >> ((ExtendShift + 1) - 1));
                else res = ((uint)src << sft) | ((uint)src >> (33 - sft)) | ((cpu._extend & Extend) >> ((ExtendShift + 1) - sft));
                cpu._extend = cpu._carry;
                cpu._overflow = 0;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROLk
    private static OpcodeExit OpE118(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (((opcode >> 9) - 1) & 7) + 1;
                cycles -= sft * 2;
                src = (byte)cpu._data[(opcode >> 0) & 7];
                cpu._overflow = 0;
                cpu._carry = (uint)src << (0 + sft);
                res = ((uint)src << sft) | ((uint)src >> (8 - sft));
                cpu._negative = res >> 0;
                cpu._notZero = res & 0x000000FF;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROLk
    private static OpcodeExit OpE158(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (((opcode >> 9) - 1) & 7) + 1;
                cycles -= sft * 2;
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                cpu._overflow = 0;
                cpu._carry = (uint)src >> (8 - sft);
                res = ((uint)src << sft) | ((uint)src >> (16 - sft));
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROLk
    private static OpcodeExit OpE198(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (((opcode >> 9) - 1) & 7) + 1;
                cycles -= sft * 2;
                src = (uint)cpu._data[(opcode >> 0) & 7];
                cpu._overflow = 0;
                cpu._carry = (uint)src >> (24 - sft);
                res = ((uint)src << sft) | ((uint)src >> (32 - sft));
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASRD
    private static OpcodeExit OpE020(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (int)(cpu._data[(opcode >> 9) & 7] & 0x3F);
                src = (uint)(int)(sbyte)cpu._data[(opcode >> 0) & 7];
                if (sft != 0)
                {
                    cycles -= sft * 2;
                    if (sft < 8)
                    {
                        cpu._overflow = 0;
                        cpu._extend = cpu._carry = (uint)src << ((CarryShift + 1) - sft);
                        res = (uint)((int)src >> sft);
                        cpu._negative = res >> 0;
                        cpu._notZero = res;
                        cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                        return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                    }

                    if ((src & (1u << 7)) != 0)
                    {
                        cpu._negative = Negative;
                        cpu._notZero = 1;
                        cpu._overflow = 0;
                        cpu._carry = Carry;
                        cpu._extend = Extend;
                        res = 0x000000FF;
                        cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                        return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                    }

                    cpu._negative = 0;
                    cpu._notZero = 0;
                    cpu._overflow = 0;
                    cpu._carry = 0;
                    cpu._extend = 0;
                    res = 0;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }

                cpu._overflow = 0;
                cpu._carry = 0;
                cpu._negative = (uint)src >> 0;
                cpu._notZero = (uint)src;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASRD
    private static OpcodeExit OpE060(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (int)(cpu._data[(opcode >> 9) & 7] & 0x3F);
                src = (uint)(int)(short)cpu._data[(opcode >> 0) & 7];
                if (sft != 0)
                {
                    cycles -= sft * 2;
                    if (sft < 16)
                    {
                        cpu._overflow = 0;
                        cpu._extend = cpu._carry = ((uint)src >> (sft - 1)) << CarryShift;
                        res = (uint)((int)src >> sft);
                        cpu._negative = res >> 8;
                        cpu._notZero = res;
                        cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                        return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                    }

                    if ((src & (1u << 15)) != 0)
                    {
                        cpu._negative = Negative;
                        cpu._notZero = 1;
                        cpu._overflow = 0;
                        cpu._carry = Carry;
                        cpu._extend = Extend;
                        res = 0x0000FFFF;
                        cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                        return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                    }

                    cpu._negative = 0;
                    cpu._notZero = 0;
                    cpu._overflow = 0;
                    cpu._carry = 0;
                    cpu._extend = 0;
                    res = 0;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }

                cpu._overflow = 0;
                cpu._carry = 0;
                cpu._negative = (uint)src >> 8;
                cpu._notZero = (uint)src;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASRD
    private static OpcodeExit OpE0A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (int)(cpu._data[(opcode >> 9) & 7] & 0x3F);
                src = (uint)(uint)cpu._data[(opcode >> 0) & 7];
                if (sft != 0)
                {
                    cycles -= sft * 2;
                    if (sft < 32)
                    {
                        cpu._overflow = 0;
                        cpu._extend = cpu._carry = ((uint)src >> (sft - 1)) << CarryShift;
                        res = (uint)((int)src >> sft);
                        cpu._negative = res >> 24;
                        cpu._notZero = res;
                        cpu._data[(opcode >> 0) & 7] = res;
                        return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
                    }

                    if ((src & (1u << 31)) != 0)
                    {
                        cpu._negative = Negative;
                        cpu._notZero = 1;
                        cpu._overflow = 0;
                        cpu._carry = Carry;
                        cpu._extend = Extend;
                        res = 0xFFFFFFFF;
                        cpu._data[(opcode >> 0) & 7] = res;
                        return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
                    }

                    cpu._negative = 0;
                    cpu._notZero = 0;
                    cpu._overflow = 0;
                    cpu._carry = 0;
                    cpu._extend = 0;
                    res = 0;
                    cpu._data[(opcode >> 0) & 7] = res;
                    return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
                }

                cpu._overflow = 0;
                cpu._carry = 0;
                cpu._negative = (uint)src >> 24;
                cpu._notZero = (uint)src;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSRD
    private static OpcodeExit OpE028(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (int)(cpu._data[(opcode >> 9) & 7] & 0x3F);
                src = (byte)cpu._data[(opcode >> 0) & 7];
                if (sft != 0)
                {
                    cycles -= sft * 2;
                    if (sft <= 8)
                    {
                        cpu._negative = cpu._overflow = 0;
                        cpu._extend = cpu._carry = (uint)src << ((CarryShift + 1) - sft);
                        res = (uint)src >> sft;
                        cpu._notZero = res;
                        cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                        return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                    }

                    cpu._extend = cpu._carry = 0;
                    cpu._negative = 0;
                    cpu._notZero = 0;
                    cpu._overflow = 0;
                    res = 0;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }

                cpu._overflow = 0;
                cpu._carry = 0;
                cpu._negative = (uint)src >> 0;
                cpu._notZero = (uint)src;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSRD
    private static OpcodeExit OpE068(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (int)(cpu._data[(opcode >> 9) & 7] & 0x3F);
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                if (sft != 0)
                {
                    cycles -= sft * 2;
                    if (sft <= 16)
                    {
                        cpu._negative = cpu._overflow = 0;
                        cpu._extend = cpu._carry = ((uint)src >> (sft - 1)) << CarryShift;
                        res = (uint)src >> sft;
                        cpu._notZero = res;
                        cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                        return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                    }

                    cpu._extend = cpu._carry = 0;
                    cpu._negative = 0;
                    cpu._notZero = 0;
                    cpu._overflow = 0;
                    res = 0;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }

                cpu._overflow = 0;
                cpu._carry = 0;
                cpu._negative = (uint)src >> 8;
                cpu._notZero = (uint)src;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSRD
    private static OpcodeExit OpE0A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (int)(cpu._data[(opcode >> 9) & 7] & 0x3F);
                src = (uint)cpu._data[(opcode >> 0) & 7];
                if (sft != 0)
                {
                    cycles -= sft * 2;
                    if (sft < 32)
                    {
                        cpu._negative = cpu._overflow = 0;
                        cpu._extend = cpu._carry = ((uint)src >> (sft - 1)) << CarryShift;
                        res = (uint)src >> sft;
                        cpu._notZero = res;
                        cpu._data[(opcode >> 0) & 7] = res;
                        return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
                    }

                    if (sft == 32) cpu._carry = (uint)src >> (31 - CarryShift);
                    else cpu._carry = 0;
                    cpu._extend = cpu._carry;
                    cpu._negative = 0;
                    cpu._notZero = 0;
                    cpu._overflow = 0;
                    res = 0;
                    cpu._data[(opcode >> 0) & 7] = res;
                    return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
                }

                cpu._overflow = 0;
                cpu._carry = 0;
                cpu._negative = (uint)src >> 24;
                cpu._notZero = (uint)src;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXRD
    private static OpcodeExit OpE030(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (int)(cpu._data[(opcode >> 9) & 7] & 0x3F);
                src = (byte)cpu._data[(opcode >> 0) & 7];
                if (sft != 0)
                {
                    cycles -= sft * 2;
                    sft %= 9;

                    src |= (cpu._extend & Extend) << 0;
                    res = ((uint)src >> sft) | ((uint)src << (9 - sft));
                    cpu._extend = cpu._carry = res >> 0;
                    cpu._overflow = 0;
                    cpu._negative = res >> 0;
                    cpu._notZero = res & 0x000000FF;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }

                cpu._overflow = 0;
                cpu._carry = cpu._extend;
                cpu._negative = (uint)src >> 0;
                cpu._notZero = (uint)src;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXRD
    private static OpcodeExit OpE070(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (int)(cpu._data[(opcode >> 9) & 7] & 0x3F);
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                if (sft != 0)
                {
                    cycles -= sft * 2;
                    sft %= 17;

                    src |= (cpu._extend & Extend) << 8;
                    res = ((uint)src >> sft) | ((uint)src << (17 - sft));
                    cpu._extend = cpu._carry = res >> 8;
                    cpu._overflow = 0;
                    cpu._negative = res >> 8;
                    cpu._notZero = res & 0x0000FFFF;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }

                cpu._overflow = 0;
                cpu._carry = cpu._extend;
                cpu._negative = (uint)src >> 8;
                cpu._notZero = (uint)src;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXRD
    private static OpcodeExit OpE0B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (int)(cpu._data[(opcode >> 9) & 7] & 0x3F);
                src = (uint)cpu._data[(opcode >> 0) & 7];
                if (sft != 0)
                {
                    cycles -= sft * 2;
                    sft %= 33;

                    if (sft != 0)
                    {
                        if (sft == 1) res = ((uint)src >> 1) | ((cpu._extend & Extend) << (32 - (ExtendShift + 1)));
                        else res = ((uint)src >> sft) | ((uint)src << (33 - sft)) | (((cpu._extend & Extend) << (32 - (ExtendShift + 1))) >> (sft - 1));
                        cpu._extend = ((uint)src >> (32 - sft)) << ExtendShift;
                    }
                    else res = (uint)src;
                    cpu._carry = cpu._extend;
                    cpu._overflow = 0;
                    cpu._negative = res >> 24;
                    cpu._notZero = res;
                    cpu._data[(opcode >> 0) & 7] = res;
                    return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
                }

                cpu._overflow = 0;
                cpu._carry = cpu._extend;
                cpu._negative = (uint)src >> 24;
                cpu._notZero = (uint)src;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // RORD
    private static OpcodeExit OpE038(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (int)(cpu._data[(opcode >> 9) & 7] & 0x3F);
                src = (byte)cpu._data[(opcode >> 0) & 7];
                if (sft != 0)
                {
                    cycles -= sft * 2;
                    sft &= 0x07;

                    cpu._carry = (uint)src << (CarryShift - ((sft - 1) & 7));
                    res = ((uint)src >> sft) | ((uint)src << (8 - sft));
                    cpu._overflow = 0;
                    cpu._negative = res >> 0;
                    cpu._notZero = res & 0x000000FF;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }

                cpu._overflow = 0;
                cpu._carry = 0;
                cpu._negative = (uint)src >> 0;
                cpu._notZero = (uint)src;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // RORD
    private static OpcodeExit OpE078(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (int)(cpu._data[(opcode >> 9) & 7] & 0x3F);
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                if (sft != 0)
                {
                    cycles -= sft * 2;
                    sft &= 0x0F;

                    cpu._carry = ((uint)src >> ((sft - 1) & 15)) << CarryShift;
                    res = ((uint)src >> sft) | ((uint)src << (16 - sft));
                    cpu._overflow = 0;
                    cpu._negative = res >> 8;
                    cpu._notZero = res & 0x0000FFFF;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }

                cpu._overflow = 0;
                cpu._carry = 0;
                cpu._negative = (uint)src >> 8;
                cpu._notZero = (uint)src;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // RORD
    private static OpcodeExit OpE0B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (int)(cpu._data[(opcode >> 9) & 7] & 0x3F);
                src = (uint)cpu._data[(opcode >> 0) & 7];
                if (sft != 0)
                {
                    cycles -= sft * 2;
                    sft &= 0x1F;

                    cpu._carry = ((uint)src >> ((sft - 1) & 31)) << CarryShift;
                    res = ((uint)src >> sft) | ((uint)src << (32 - sft));
                    cpu._overflow = 0;
                    cpu._negative = res >> 24;
                    cpu._notZero = res;
                    cpu._data[(opcode >> 0) & 7] = res;
                    return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
                }

                cpu._overflow = 0;
                cpu._carry = 0;
                cpu._negative = (uint)src >> 24;
                cpu._notZero = (uint)src;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASLD
    private static OpcodeExit OpE120(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (int)(cpu._data[(opcode >> 9) & 7] & 0x3F);
                src = (byte)cpu._data[(opcode >> 0) & 7];
                if (sft != 0)
                {
                    cycles -= sft * 2;
                    if (sft < 8)
                    {
                        cpu._extend = cpu._carry = ((uint)src << sft) >> 0;
                        res = ((uint)src << sft) & 0x000000FF;
                        cpu._negative = res >> 0;
                        cpu._notZero = res;
                        cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                        cpu._overflow = 0;
                        {
                            uint msk = (uint)((int)0x80000000u >> (sft + 24)) & 0x000000FF;
                            src &= msk;
                            if (src != 0 && src != msk) cpu._overflow = Overflow;
                        }
                        return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                    }

                    if (sft == 256) cpu._carry = (uint)src << CarryShift;
                    else cpu._carry = 0;
                    cpu._extend = cpu._carry;
                    if (src != 0) cpu._overflow = Overflow;
                    else cpu._overflow = 0;
                    res = 0;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                    cpu._negative = 0;
                    cpu._notZero = 0;
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }

                cpu._overflow = 0;
                cpu._carry = 0;
                cpu._negative = (uint)src >> 0;
                cpu._notZero = (uint)src;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASLD
    private static OpcodeExit OpE160(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (int)(cpu._data[(opcode >> 9) & 7] & 0x3F);
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                if (sft != 0)
                {
                    cycles -= sft * 2;
                    if (sft < 16)
                    {
                        cpu._extend = cpu._carry = ((uint)src << sft) >> 8;
                        res = ((uint)src << sft) & 0x0000FFFF;
                        cpu._negative = res >> 8;
                        cpu._notZero = res;
                        cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                        cpu._overflow = 0;
                        {
                            uint msk = (uint)((int)0x80000000u >> (sft + 16)) & 0x0000FFFF;
                            src &= msk;
                            if (src != 0 && src != msk) cpu._overflow = Overflow;
                        }
                        return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                    }

                    if (sft == 65536) cpu._carry = (uint)src << CarryShift;
                    else cpu._carry = 0;
                    cpu._extend = cpu._carry;
                    if (src != 0) cpu._overflow = Overflow;
                    else cpu._overflow = 0;
                    res = 0;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                    cpu._negative = 0;
                    cpu._notZero = 0;
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }

                cpu._overflow = 0;
                cpu._carry = 0;
                cpu._negative = (uint)src >> 8;
                cpu._notZero = (uint)src;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASLD
    private static OpcodeExit OpE1A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (int)(cpu._data[(opcode >> 9) & 7] & 0x3F);
                src = (uint)cpu._data[(opcode >> 0) & 7];
                if (sft != 0)
                {
                    cycles -= sft * 2;
                    if (sft < 32)
                    {
                        cpu._extend = cpu._carry = ((uint)src >> (32 - sft)) << CarryShift;
                        res = (uint)(src << sft);
                        cpu._negative = res >> 24;
                        cpu._notZero = res;
                        cpu._data[(opcode >> 0) & 7] = res;
                        cpu._overflow = 0;
                        {
                            uint msk = (uint)((int)0x80000000u >> (sft + 0)) & 0xFFFFFFFF;
                            src &= msk;
                            if (src != 0 && src != msk) cpu._overflow = Overflow;
                        }
                        return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
                    }

                    if (sft == 0) cpu._carry = (uint)src << CarryShift;
                    else cpu._carry = 0;
                    cpu._extend = cpu._carry;
                    if (src != 0) cpu._overflow = Overflow;
                    else cpu._overflow = 0;
                    res = 0;
                    cpu._data[(opcode >> 0) & 7] = res;
                    cpu._negative = 0;
                    cpu._notZero = 0;
                    return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
                }

                cpu._overflow = 0;
                cpu._carry = 0;
                cpu._negative = (uint)src >> 24;
                cpu._notZero = (uint)src;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSLD
    private static OpcodeExit OpE128(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (int)(cpu._data[(opcode >> 9) & 7] & 0x3F);
                src = (byte)cpu._data[(opcode >> 0) & 7];
                if (sft != 0)
                {
                    cycles -= sft * 2;
                    if (sft <= 8)
                    {
                        cpu._extend = cpu._carry = ((uint)src << sft) >> 0;
                        res = (src << sft) & 0x000000FF;
                        cpu._overflow = 0;
                        cpu._negative = res >> 0;
                        cpu._notZero = res;
                        cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                        return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                    }

                    cpu._extend = cpu._carry = 0;
                    cpu._negative = 0;
                    cpu._notZero = 0;
                    cpu._overflow = 0;
                    res = 0;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }

                cpu._overflow = 0;
                cpu._carry = 0;
                cpu._negative = (uint)src >> 0;
                cpu._notZero = (uint)src;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSLD
    private static OpcodeExit OpE168(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (int)(cpu._data[(opcode >> 9) & 7] & 0x3F);
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                if (sft != 0)
                {
                    cycles -= sft * 2;
                    if (sft <= 16)
                    {
                        cpu._extend = cpu._carry = ((uint)src << sft) >> 8;
                        res = (src << sft) & 0x0000FFFF;
                        cpu._overflow = 0;
                        cpu._negative = res >> 8;
                        cpu._notZero = res;
                        cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                        return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                    }

                    cpu._extend = cpu._carry = 0;
                    cpu._negative = 0;
                    cpu._notZero = 0;
                    cpu._overflow = 0;
                    res = 0;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }

                cpu._overflow = 0;
                cpu._carry = 0;
                cpu._negative = (uint)src >> 8;
                cpu._notZero = (uint)src;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSLD
    private static OpcodeExit OpE1A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (int)(cpu._data[(opcode >> 9) & 7] & 0x3F);
                src = (uint)cpu._data[(opcode >> 0) & 7];
                if (sft != 0)
                {
                    cycles -= sft * 2;
                    if (sft < 32)
                    {
                        cpu._extend = cpu._carry = ((uint)src >> (32 - sft)) << CarryShift;
                        res = (uint)(src << sft);
                        cpu._overflow = 0;
                        cpu._negative = res >> 24;
                        cpu._notZero = res;
                        cpu._data[(opcode >> 0) & 7] = res;
                        return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
                    }

                    if (sft == 32) cpu._carry = (uint)src << CarryShift;
                    else cpu._carry = 0;
                    cpu._extend = cpu._carry;
                    cpu._negative = 0;
                    cpu._notZero = 0;
                    cpu._overflow = 0;
                    res = 0;
                    cpu._data[(opcode >> 0) & 7] = res;
                    return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
                }

                cpu._overflow = 0;
                cpu._carry = 0;
                cpu._negative = (uint)src >> 24;
                cpu._notZero = (uint)src;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXLD
    private static OpcodeExit OpE130(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (int)(cpu._data[(opcode >> 9) & 7] & 0x3F);
                src = (byte)cpu._data[(opcode >> 0) & 7];
                if (sft != 0)
                {
                    cycles -= sft * 2;
                    sft %= 9;

                    src |= (cpu._extend & Extend) << 0;
                    res = ((uint)src << sft) | ((uint)src >> (9 - sft));
                    cpu._extend = cpu._carry = res >> 0;
                    cpu._overflow = 0;
                    cpu._negative = res >> 0;
                    cpu._notZero = res & 0x000000FF;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }

                cpu._overflow = 0;
                cpu._carry = cpu._extend;
                cpu._negative = (uint)src >> 0;
                cpu._notZero = (uint)src;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXLD
    private static OpcodeExit OpE170(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (int)(cpu._data[(opcode >> 9) & 7] & 0x3F);
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                if (sft != 0)
                {
                    cycles -= sft * 2;
                    sft %= 17;

                    src |= (cpu._extend & Extend) << 8;
                    res = ((uint)src << sft) | ((uint)src >> (17 - sft));
                    cpu._extend = cpu._carry = res >> 8;
                    cpu._overflow = 0;
                    cpu._negative = res >> 8;
                    cpu._notZero = res & 0x0000FFFF;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }

                cpu._overflow = 0;
                cpu._carry = cpu._extend;
                cpu._negative = (uint)src >> 8;
                cpu._notZero = (uint)src;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXLD
    private static OpcodeExit OpE1B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (int)(cpu._data[(opcode >> 9) & 7] & 0x3F);
                src = (uint)cpu._data[(opcode >> 0) & 7];
                if (sft != 0)
                {
                    cycles -= sft * 2;
                    sft %= 33;

                    if (sft != 0)
                    {
                        if (sft == 1) res = ((uint)src << 1) | ((cpu._extend >> ((ExtendShift + 1) - 1)) & 1);
                        else res = ((uint)src << sft) | ((uint)src >> (33 - sft)) | (((cpu._extend >> ((ExtendShift + 1) - 1)) & 1) << (sft - 1));
                        cpu._extend = ((uint)src >> (32 - sft)) << ExtendShift;
                    }
                    else res = (uint)src;
                    cpu._carry = cpu._extend;
                    cpu._overflow = 0;
                    cpu._negative = res >> 24;
                    cpu._notZero = res;
                    cpu._data[(opcode >> 0) & 7] = res;
                    return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
                }

                cpu._overflow = 0;
                cpu._carry = cpu._extend;
                cpu._negative = (uint)src >> 24;
                cpu._notZero = (uint)src;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROLD
    private static OpcodeExit OpE138(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (int)(cpu._data[(opcode >> 9) & 7] & 0x3F);
                src = (byte)cpu._data[(opcode >> 0) & 7];
                if (sft != 0)
                {
                    cycles -= sft * 2;
                    if ((sft &= 0x07) != 0)
                    {
                        cpu._carry = (uint)((src << sft) >> 0);
                        res = (uint)(((src << sft) | (src >> (8 - sft))) & 0x000000FF);
                        cpu._overflow = 0;
                        cpu._negative = res >> 0;
                        cpu._notZero = res;
                        cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                        return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                    }

                    cpu._overflow = 0;
                    cpu._carry = (uint)(src << CarryShift);
                    cpu._negative = (uint)src >> 0;
                    cpu._notZero = (uint)src;
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }

                cpu._overflow = 0;
                cpu._carry = 0;
                cpu._negative = (uint)src >> 0;
                cpu._notZero = (uint)src;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROLD
    private static OpcodeExit OpE178(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (int)(cpu._data[(opcode >> 9) & 7] & 0x3F);
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                if (sft != 0)
                {
                    cycles -= sft * 2;
                    if ((sft &= 0x0F) != 0)
                    {
                        cpu._carry = (uint)((src << sft) >> 8);
                        res = (uint)(((src << sft) | (src >> (16 - sft))) & 0x0000FFFF);
                        cpu._overflow = 0;
                        cpu._negative = res >> 8;
                        cpu._notZero = res;
                        cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                        return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                    }

                    cpu._overflow = 0;
                    cpu._carry = (uint)(src << CarryShift);
                    cpu._negative = (uint)src >> 8;
                    cpu._notZero = (uint)src;
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }

                cpu._overflow = 0;
                cpu._carry = 0;
                cpu._negative = (uint)src >> 8;
                cpu._notZero = (uint)src;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROLD
    private static OpcodeExit OpE1B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                int sft;

                sft = (int)(cpu._data[(opcode >> 9) & 7] & 0x3F);
                src = (uint)cpu._data[(opcode >> 0) & 7];
                if (sft != 0)
                {
                    cycles -= sft * 2;
                    if ((sft &= 0x1F) != 0)
                    {
                        cpu._carry = (uint)((src >> (32 - sft)) << CarryShift);
                        res = (uint)((src << sft) | (src >> (32 - sft)));
                        cpu._overflow = 0;
                        cpu._negative = res >> 24;
                        cpu._notZero = res;
                        cpu._data[(opcode >> 0) & 7] = res;
                        return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
                    }

                    cpu._overflow = 0;
                    cpu._carry = (uint)(src << CarryShift);
                    cpu._negative = (uint)src >> 24;
                    cpu._notZero = (uint)src;
                    return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
                }

                cpu._overflow = 0;
                cpu._carry = 0;
                cpu._negative = (uint)src >> 24;
                cpu._notZero = (uint)src;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASR
    private static OpcodeExit OpE0D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << CarryShift;
                res = ((uint)src >> 1) | ((uint)src & (1 << 15));
                cpu._negative = res >> 8;
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASR
    private static OpcodeExit OpE0D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << CarryShift;
                res = ((uint)src >> 1) | ((uint)src & (1 << 15));
                cpu._negative = res >> 8;
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASR
    private static OpcodeExit OpE0E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << CarryShift;
                res = ((uint)src >> 1) | ((uint)src & (1 << 15));
                cpu._negative = res >> 8;
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASR
    private static OpcodeExit OpE0E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << CarryShift;
                res = ((uint)src >> 1) | ((uint)src & (1 << 15));
                cpu._negative = res >> 8;
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASR
    private static OpcodeExit OpE0F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << CarryShift;
                res = ((uint)src >> 1) | ((uint)src & (1 << 15));
                cpu._negative = res >> 8;
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASR
    private static OpcodeExit OpE0F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << CarryShift;
                res = ((uint)src >> 1) | ((uint)src & (1 << 15));
                cpu._negative = res >> 8;
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASR
    private static OpcodeExit OpE0F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << CarryShift;
                res = ((uint)src >> 1) | ((uint)src & (1 << 15));
                cpu._negative = res >> 8;
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASR
    private static OpcodeExit OpE0DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << CarryShift;
                res = ((uint)src >> 1) | ((uint)src & (1 << 15));
                cpu._negative = res >> 8;
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASR
    private static OpcodeExit OpE0E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << CarryShift;
                res = ((uint)src >> 1) | ((uint)src & (1 << 15));
                cpu._negative = res >> 8;
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSR
    private static OpcodeExit OpE2D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._negative = cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << CarryShift;
                res = (uint)(src >> 1);
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSR
    private static OpcodeExit OpE2D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._negative = cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << CarryShift;
                res = (uint)(src >> 1);
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSR
    private static OpcodeExit OpE2E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._negative = cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << CarryShift;
                res = (uint)(src >> 1);
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSR
    private static OpcodeExit OpE2E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._negative = cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << CarryShift;
                res = (uint)(src >> 1);
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSR
    private static OpcodeExit OpE2F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._negative = cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << CarryShift;
                res = (uint)(src >> 1);
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSR
    private static OpcodeExit OpE2F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._negative = cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << CarryShift;
                res = (uint)(src >> 1);
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSR
    private static OpcodeExit OpE2F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._negative = cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << CarryShift;
                res = (uint)(src >> 1);
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSR
    private static OpcodeExit OpE2DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._negative = cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << CarryShift;
                res = (uint)(src >> 1);
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSR
    private static OpcodeExit OpE2E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._negative = cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)src << CarryShift;
                res = (uint)(src >> 1);
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXR
    private static OpcodeExit OpE4D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                res = ((uint)src >> 1) | ((cpu._extend & Extend) << 7);
                cpu._carry = cpu._extend = (uint)(src << CarryShift);
                cpu._negative = res >> 8;
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXR
    private static OpcodeExit OpE4D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                res = ((uint)src >> 1) | ((cpu._extend & Extend) << 7);
                cpu._carry = cpu._extend = (uint)(src << CarryShift);
                cpu._negative = res >> 8;
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXR
    private static OpcodeExit OpE4E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                res = ((uint)src >> 1) | ((cpu._extend & Extend) << 7);
                cpu._carry = cpu._extend = (uint)(src << CarryShift);
                cpu._negative = res >> 8;
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXR
    private static OpcodeExit OpE4E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                res = ((uint)src >> 1) | ((cpu._extend & Extend) << 7);
                cpu._carry = cpu._extend = (uint)(src << CarryShift);
                cpu._negative = res >> 8;
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXR
    private static OpcodeExit OpE4F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                res = ((uint)src >> 1) | ((cpu._extend & Extend) << 7);
                cpu._carry = cpu._extend = (uint)(src << CarryShift);
                cpu._negative = res >> 8;
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXR
    private static OpcodeExit OpE4F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                res = ((uint)src >> 1) | ((cpu._extend & Extend) << 7);
                cpu._carry = cpu._extend = (uint)(src << CarryShift);
                cpu._negative = res >> 8;
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXR
    private static OpcodeExit OpE4F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                res = ((uint)src >> 1) | ((cpu._extend & Extend) << 7);
                cpu._carry = cpu._extend = (uint)(src << CarryShift);
                cpu._negative = res >> 8;
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXR
    private static OpcodeExit OpE4DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                res = ((uint)src >> 1) | ((cpu._extend & Extend) << 7);
                cpu._carry = cpu._extend = (uint)(src << CarryShift);
                cpu._negative = res >> 8;
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXR
    private static OpcodeExit OpE4E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                res = ((uint)src >> 1) | ((cpu._extend & Extend) << 7);
                cpu._carry = cpu._extend = (uint)(src << CarryShift);
                cpu._negative = res >> 8;
                cpu._notZero = res;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROR
    private static OpcodeExit OpE6D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._carry = (uint)(src << CarryShift);
                res = ((uint)src >> 1) | ((uint)src << 15);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROR
    private static OpcodeExit OpE6D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._carry = (uint)(src << CarryShift);
                res = ((uint)src >> 1) | ((uint)src << 15);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROR
    private static OpcodeExit OpE6E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._carry = (uint)(src << CarryShift);
                res = ((uint)src >> 1) | ((uint)src << 15);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROR
    private static OpcodeExit OpE6E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._carry = (uint)(src << CarryShift);
                res = ((uint)src >> 1) | ((uint)src << 15);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROR
    private static OpcodeExit OpE6F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._carry = (uint)(src << CarryShift);
                res = ((uint)src >> 1) | ((uint)src << 15);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROR
    private static OpcodeExit OpE6F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._carry = (uint)(src << CarryShift);
                res = ((uint)src >> 1) | ((uint)src << 15);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROR
    private static OpcodeExit OpE6F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._carry = (uint)(src << CarryShift);
                res = ((uint)src >> 1) | ((uint)src << 15);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROR
    private static OpcodeExit OpE6DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._carry = (uint)(src << CarryShift);
                res = ((uint)src >> 1) | ((uint)src << 15);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROR
    private static OpcodeExit OpE6E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._carry = (uint)(src << CarryShift);
                res = ((uint)src >> 1) | ((uint)src << 15);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASL
    private static OpcodeExit OpE1D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._extend = cpu._carry = (uint)(src >> 7);
                res = (uint)(src << 1);
                cpu._overflow = ((uint)src ^ res) >> 8;
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASL
    private static OpcodeExit OpE1D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._extend = cpu._carry = (uint)(src >> 7);
                res = (uint)(src << 1);
                cpu._overflow = ((uint)src ^ res) >> 8;
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASL
    private static OpcodeExit OpE1E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._extend = cpu._carry = (uint)(src >> 7);
                res = (uint)(src << 1);
                cpu._overflow = ((uint)src ^ res) >> 8;
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASL
    private static OpcodeExit OpE1E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._extend = cpu._carry = (uint)(src >> 7);
                res = (uint)(src << 1);
                cpu._overflow = ((uint)src ^ res) >> 8;
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASL
    private static OpcodeExit OpE1F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._extend = cpu._carry = (uint)(src >> 7);
                res = (uint)(src << 1);
                cpu._overflow = ((uint)src ^ res) >> 8;
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASL
    private static OpcodeExit OpE1F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._extend = cpu._carry = (uint)(src >> 7);
                res = (uint)(src << 1);
                cpu._overflow = ((uint)src ^ res) >> 8;
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASL
    private static OpcodeExit OpE1F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._extend = cpu._carry = (uint)(src >> 7);
                res = (uint)(src << 1);
                cpu._overflow = ((uint)src ^ res) >> 8;
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASL
    private static OpcodeExit OpE1DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._extend = cpu._carry = (uint)(src >> 7);
                res = (uint)(src << 1);
                cpu._overflow = ((uint)src ^ res) >> 8;
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ASL
    private static OpcodeExit OpE1E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._extend = cpu._carry = (uint)(src >> 7);
                res = (uint)(src << 1);
                cpu._overflow = ((uint)src ^ res) >> 8;
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSL
    private static OpcodeExit OpE3D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)(src >> 7);
                res = (uint)(src << 1);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSL
    private static OpcodeExit OpE3D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)(src >> 7);
                res = (uint)(src << 1);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSL
    private static OpcodeExit OpE3E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)(src >> 7);
                res = (uint)(src << 1);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSL
    private static OpcodeExit OpE3E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)(src >> 7);
                res = (uint)(src << 1);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSL
    private static OpcodeExit OpE3F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)(src >> 7);
                res = (uint)(src << 1);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSL
    private static OpcodeExit OpE3F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)(src >> 7);
                res = (uint)(src << 1);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSL
    private static OpcodeExit OpE3F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)(src >> 7);
                res = (uint)(src << 1);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSL
    private static OpcodeExit OpE3DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)(src >> 7);
                res = (uint)(src << 1);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LSL
    private static OpcodeExit OpE3E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._extend = cpu._carry = (uint)(src >> 7);
                res = (uint)(src << 1);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXL
    private static OpcodeExit OpE5D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                res = (uint)(src << 1) | ((cpu._extend & Extend) >> 8);
                cpu._extend = cpu._carry = (uint)(src >> 7);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXL
    private static OpcodeExit OpE5D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                res = (uint)(src << 1) | ((cpu._extend & Extend) >> 8);
                cpu._extend = cpu._carry = (uint)(src >> 7);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXL
    private static OpcodeExit OpE5E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                res = (uint)(src << 1) | ((cpu._extend & Extend) >> 8);
                cpu._extend = cpu._carry = (uint)(src >> 7);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXL
    private static OpcodeExit OpE5E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                res = (uint)(src << 1) | ((cpu._extend & Extend) >> 8);
                cpu._extend = cpu._carry = (uint)(src >> 7);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXL
    private static OpcodeExit OpE5F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                res = (uint)(src << 1) | ((cpu._extend & Extend) >> 8);
                cpu._extend = cpu._carry = (uint)(src >> 7);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXL
    private static OpcodeExit OpE5F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                res = (uint)(src << 1) | ((cpu._extend & Extend) >> 8);
                cpu._extend = cpu._carry = (uint)(src >> 7);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXL
    private static OpcodeExit OpE5F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                res = (uint)(src << 1) | ((cpu._extend & Extend) >> 8);
                cpu._extend = cpu._carry = (uint)(src >> 7);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXL
    private static OpcodeExit OpE5DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                res = (uint)(src << 1) | ((cpu._extend & Extend) >> 8);
                cpu._extend = cpu._carry = (uint)(src >> 7);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROXL
    private static OpcodeExit OpE5E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                res = (uint)(src << 1) | ((cpu._extend & Extend) >> 8);
                cpu._extend = cpu._carry = (uint)(src >> 7);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROL
    private static OpcodeExit OpE7D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._carry = (uint)(src >> 7);
                res = ((uint)src << 1) | ((uint)src >> 15);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROL
    private static OpcodeExit OpE7D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._carry = (uint)(src >> 7);
                res = ((uint)src << 1) | ((uint)src >> 15);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROL
    private static OpcodeExit OpE7E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._carry = (uint)(src >> 7);
                res = ((uint)src << 1) | ((uint)src >> 15);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROL
    private static OpcodeExit OpE7E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._carry = (uint)(src >> 7);
                res = ((uint)src << 1) | ((uint)src >> 15);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROL
    private static OpcodeExit OpE7F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._carry = (uint)(src >> 7);
                res = ((uint)src << 1) | ((uint)src >> 15);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROL
    private static OpcodeExit OpE7F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._carry = (uint)(src >> 7);
                res = ((uint)src << 1) | ((uint)src >> 15);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROL
    private static OpcodeExit OpE7F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._carry = (uint)(src >> 7);
                res = ((uint)src << 1) | ((uint)src >> 15);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROL
    private static OpcodeExit OpE7DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._carry = (uint)(src >> 7);
                res = ((uint)src << 1) | ((uint)src >> 15);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ROL
    private static OpcodeExit OpE7E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                cpu._overflow = 0;
                cpu._carry = (uint)(src >> 7);
                res = ((uint)src << 1) | ((uint)src >> 15);
                cpu._negative = res >> 8;
                cpu._notZero = res & 0x0000FFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }
}
