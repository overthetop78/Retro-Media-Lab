namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    // ADDaD
    private static OpcodeExit OpD000(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (byte)cpu._data[(opcode >> 0) & 7];
                dst = (byte)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD008(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        // can't read byte from Ax registers !
        cpu._status |= Faulted;
        cycles = 0;
        return OpcodeExit.ReallyEnd;
    }

    // ADDaD
    private static OpcodeExit OpD010(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                src = cpu.ReadByteFast(adr);
                dst = (byte)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD018(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                cpu.PreIo(cycles);
                src = cpu.ReadByteFast(adr);
                dst = (byte)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD020(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadByteFast(adr);
                dst = (byte)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD028(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadByteFast(adr);
                dst = (byte)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD030(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                src = cpu.ReadByteFast(adr);
                dst = (byte)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD038(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadByteFast(adr);
                dst = (byte)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD039(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                src = cpu.ReadByteFast(adr);
                dst = (byte)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD03A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadByteFast(adr);
                dst = (byte)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD03B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                src = cpu.ReadByteFast(adr);
                dst = (byte)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD03C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                dst = (byte)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD01F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadByteFast(adr);
                dst = (byte)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD027(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadByteFast(adr);
                dst = (byte)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD040(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                dst = (ushort)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD048(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (ushort)cpu._address[(opcode >> 0) & 7];
                dst = (ushort)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD050(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                dst = (ushort)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD058(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                dst = (ushort)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD060(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                dst = (ushort)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD068(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                dst = (ushort)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD070(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                dst = (ushort)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD078(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                dst = (ushort)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD079(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                dst = (ushort)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD07A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                dst = (ushort)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD07B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                dst = (ushort)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD07C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
                dst = (ushort)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD05F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                dst = (ushort)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD067(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                dst = (ushort)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD080(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)cpu._data[(opcode >> 0) & 7];
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & (uint)dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD088(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)cpu._address[(opcode >> 0) & 7];
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & (uint)dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD090(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                src = cpu.ReadLongFast(adr);
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & (uint)dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD098(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 4;
                cpu.PreIo(cycles);
                src = cpu.ReadLongFast(adr);
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & (uint)dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD0A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] - 4;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadLongFast(adr);
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & (uint)dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD0A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadLongFast(adr);
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & (uint)dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD0B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                src = cpu.ReadLongFast(adr);
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & (uint)dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD0B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadLongFast(adr);
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & (uint)dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD0B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                src = cpu.ReadLongFast(adr);
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & (uint)dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD0BA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadLongFast(adr);
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & (uint)dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD0BB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                src = cpu.ReadLongFast(adr);
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & (uint)dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD0BC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & (uint)dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD09F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.PreIo(cycles);
                src = cpu.ReadLongFast(adr);
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & (uint)dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDaD
    private static OpcodeExit OpD0A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadLongFast(adr);
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & (uint)dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD110(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                dst = cpu.ReadByteFast(adr);
                res = (uint)(dst + src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD118(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                cpu.PreIo(cycles);
                dst = cpu.ReadByteFast(adr);
                res = (uint)(dst + src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD120(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                dst = cpu.ReadByteFast(adr);
                res = (uint)(dst + src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD128(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                dst = cpu.ReadByteFast(adr);
                res = (uint)(dst + src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD130(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                dst = cpu.ReadByteFast(adr);
                res = (uint)(dst + src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD138(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                dst = cpu.ReadByteFast(adr);
                res = (uint)(dst + src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD139(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                dst = cpu.ReadByteFast(adr);
                res = (uint)(dst + src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD11F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                dst = cpu.ReadByteFast(adr);
                res = (uint)(dst + src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD127(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                dst = cpu.ReadByteFast(adr);
                res = (uint)(dst + src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD150(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (ushort)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                dst = cpu.ReadWordFast(adr);
                res = (uint)(dst + src);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD158(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (ushort)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                cpu.PreIo(cycles);
                dst = cpu.ReadWordFast(adr);
                res = (uint)(dst + src);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD160(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (ushort)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                dst = cpu.ReadWordFast(adr);
                res = (uint)(dst + src);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD168(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (ushort)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                dst = cpu.ReadWordFast(adr);
                res = (uint)(dst + src);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD170(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (ushort)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                dst = cpu.ReadWordFast(adr);
                res = (uint)(dst + src);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD178(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (ushort)cpu._data[(opcode >> 9) & 7];
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                dst = cpu.ReadWordFast(adr);
                res = (uint)(dst + src);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD179(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (ushort)cpu._data[(opcode >> 9) & 7];
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                dst = cpu.ReadWordFast(adr);
                res = (uint)(dst + src);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD15F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (ushort)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                dst = cpu.ReadWordFast(adr);
                res = (uint)(dst + src);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD167(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (ushort)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                dst = cpu.ReadWordFast(adr);
                res = (uint)(dst + src);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD190(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                dst = cpu.ReadLongFast(adr);
                res = (uint)(dst + src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & (uint)dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD198(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 4;
                cpu.PreIo(cycles);
                dst = cpu.ReadLongFast(adr);
                res = (uint)(dst + src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & (uint)dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD1A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7] - 4;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                dst = cpu.ReadLongFast(adr);
                res = (uint)(dst + src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & (uint)dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD1A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                dst = cpu.ReadLongFast(adr);
                res = (uint)(dst + src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & (uint)dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD1B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                dst = cpu.ReadLongFast(adr);
                res = (uint)(dst + src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & (uint)dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD1B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)cpu._data[(opcode >> 9) & 7];
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                dst = cpu.ReadLongFast(adr);
                res = (uint)(dst + src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & (uint)dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD1B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)cpu._data[(opcode >> 9) & 7];
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                dst = cpu.ReadLongFast(adr);
                res = (uint)(dst + src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & (uint)dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD19F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.PreIo(cycles);
                dst = cpu.ReadLongFast(adr);
                res = (uint)(dst + src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & (uint)dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDDa
    private static OpcodeExit OpD1A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                dst = cpu.ReadLongFast(adr);
                res = (uint)(dst + src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & (uint)dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDX
    private static OpcodeExit OpD100(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (byte)cpu._data[(opcode >> 0) & 7];
                dst = (byte)cpu._data[(opcode >> 9) & 7];
                res = (uint)dst + (uint)src + ((cpu._extend >> 8) & 1);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero |= res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDX
    private static OpcodeExit OpD140(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                dst = (ushort)cpu._data[(opcode >> 9) & 7];
                res = (uint)dst + (uint)src + ((cpu._extend >> 8) & 1);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero |= res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDX
    private static OpcodeExit OpD180(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)cpu._data[(opcode >> 0) & 7];
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                res = (uint)dst + (uint)src + ((cpu._extend >> 8) & 1);
                cpu._notZero |= res;
                cpu._extend = cpu._carry = (((uint)src & dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDXM
    private static OpcodeExit OpD108(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadByteFast(adr);
                adr = cpu._address[(opcode >> 9) & 7] - 1;
                cpu._address[(opcode >> 9) & 7] = adr;
                dst = cpu.ReadByteFast(adr);
                res = (uint)dst + (uint)src + ((cpu._extend >> 8) & 1);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero |= res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDXM
    private static OpcodeExit OpD148(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                adr = cpu._address[(opcode >> 9) & 7] - 2;
                cpu._address[(opcode >> 9) & 7] = adr;
                dst = cpu.ReadWordFast(adr);
                res = (uint)dst + (uint)src + ((cpu._extend >> 8) & 1);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero |= res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDXM
    private static OpcodeExit OpD188(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] - 4;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadLongFast(adr);
                adr = cpu._address[(opcode >> 9) & 7] - 4;
                cpu._address[(opcode >> 9) & 7] = adr;
                dst = cpu.ReadLongFast(adr);
                res = (uint)dst + (uint)src + ((cpu._extend >> 8) & 1);
                cpu._notZero |= res;
                cpu._extend = cpu._carry = (((uint)src & dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDX7M
    private static OpcodeExit OpD10F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadByteFast(adr);
                adr = cpu._address[(opcode >> 9) & 7] - 1;
                cpu._address[(opcode >> 9) & 7] = adr;
                dst = cpu.ReadByteFast(adr);
                res = (uint)dst + (uint)src + ((cpu._extend >> 8) & 1);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero |= res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDX7M
    private static OpcodeExit OpD14F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                adr = cpu._address[(opcode >> 9) & 7] - 2;
                cpu._address[(opcode >> 9) & 7] = adr;
                dst = cpu.ReadWordFast(adr);
                res = (uint)dst + (uint)src + ((cpu._extend >> 8) & 1);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero |= res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDX7M
    private static OpcodeExit OpD18F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadLongFast(adr);
                adr = cpu._address[(opcode >> 9) & 7] - 4;
                cpu._address[(opcode >> 9) & 7] = adr;
                dst = cpu.ReadLongFast(adr);
                res = (uint)dst + (uint)src + ((cpu._extend >> 8) & 1);
                cpu._notZero |= res;
                cpu._extend = cpu._carry = (((uint)src & dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDXM7
    private static OpcodeExit OpDF08(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadByteFast(adr);
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                dst = cpu.ReadByteFast(adr);
                res = (uint)dst + (uint)src + ((cpu._extend >> 8) & 1);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero |= res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDXM7
    private static OpcodeExit OpDF48(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                dst = cpu.ReadWordFast(adr);
                res = (uint)dst + (uint)src + ((cpu._extend >> 8) & 1);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero |= res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDXM7
    private static OpcodeExit OpDF88(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] - 4;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadLongFast(adr);
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                dst = cpu.ReadLongFast(adr);
                res = (uint)dst + (uint)src + ((cpu._extend >> 8) & 1);
                cpu._notZero |= res;
                cpu._extend = cpu._carry = (((uint)src & dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDX7M7
    private static OpcodeExit OpDF0F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadByteFast(adr);
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                dst = cpu.ReadByteFast(adr);
                res = (uint)dst + (uint)src + ((cpu._extend >> 8) & 1);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero |= res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDX7M7
    private static OpcodeExit OpDF4F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                dst = cpu.ReadWordFast(adr);
                res = (uint)dst + (uint)src + ((cpu._extend >> 8) & 1);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero |= res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDX7M7
    private static OpcodeExit OpDF8F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadLongFast(adr);
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                dst = cpu.ReadLongFast(adr);
                res = (uint)dst + (uint)src + ((cpu._extend >> 8) & 1);
                cpu._notZero |= res;
                cpu._extend = cpu._carry = (((uint)src & dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD0C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)(int)(short)cpu._data[(opcode >> 0) & 7];
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD0C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)(int)(short)cpu._address[(opcode >> 0) & 7];
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD0D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                src = (uint)cpu.ReadSignedWordFast(adr);
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD0D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                cpu.PreIo(cycles);
                src = (uint)cpu.ReadSignedWordFast(adr);
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD0E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                src = (uint)cpu.ReadSignedWordFast(adr);
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD0E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = (uint)cpu.ReadSignedWordFast(adr);
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD0F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                src = (uint)cpu.ReadSignedWordFast(adr);
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD0F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = (uint)cpu.ReadSignedWordFast(adr);
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD0F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                src = (uint)cpu.ReadSignedWordFast(adr);
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD0FA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = (uint)cpu.ReadSignedWordFast(adr);
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD0FB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                src = (uint)cpu.ReadSignedWordFast(adr);
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD0FC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD0DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                src = (uint)cpu.ReadSignedWordFast(adr);
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD0E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                src = (uint)cpu.ReadSignedWordFast(adr);
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD1C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)(uint)cpu._data[(opcode >> 0) & 7];
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD1C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)(uint)cpu._address[(opcode >> 0) & 7];
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD1D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                src = (uint)cpu.ReadSignedLongFast(adr);
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD1D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 4;
                cpu.PreIo(cycles);
                src = (uint)cpu.ReadSignedLongFast(adr);
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD1E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] - 4;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                src = (uint)cpu.ReadSignedLongFast(adr);
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD1E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = (uint)cpu.ReadSignedLongFast(adr);
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD1F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                src = (uint)cpu.ReadSignedLongFast(adr);
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD1F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = (uint)cpu.ReadSignedLongFast(adr);
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD1F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                src = (uint)cpu.ReadSignedLongFast(adr);
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD1FA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = (uint)cpu.ReadSignedLongFast(adr);
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD1FB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                src = (uint)cpu.ReadSignedLongFast(adr);
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD1FC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)(uint)cpu.FetchLong(pc);
                pc += 4;
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD1DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.PreIo(cycles);
                src = (uint)cpu.ReadSignedLongFast(adr);
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDA
    private static OpcodeExit OpD1E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                src = (uint)cpu.ReadSignedLongFast(adr);
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }
}
