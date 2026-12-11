namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    // CMP
    private static OpcodeExit OpB000(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (byte)cpu._data[(opcode >> 0) & 7];
                dst = (byte)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst - src);
                cpu._negative = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB008(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        // can't read byte from Ax registers !
        cpu._status |= Faulted;
        cycles = 0;
        return OpcodeExit.ReallyEnd;
    }

    // CMP
    private static OpcodeExit OpB010(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._negative = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB018(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._negative = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB020(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._negative = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB028(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._negative = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB030(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._negative = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB038(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._negative = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB039(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._negative = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB03A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._negative = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB03B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._negative = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB03C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._negative = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB01F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._negative = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB027(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._negative = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB040(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                dst = (ushort)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB048(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (ushort)cpu._address[(opcode >> 0) & 7];
                dst = (ushort)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB050(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB058(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB060(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB068(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB070(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB078(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB079(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB07A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB07B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB07C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB05F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB067(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB080(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)cpu._data[(opcode >> 0) & 7];
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB088(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)cpu._address[(opcode >> 0) & 7];
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB090(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB098(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB0A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB0A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB0B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB0B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB0B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB0BA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB0BB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB0BC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB09F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP
    private static OpcodeExit OpB0A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPM
    private static OpcodeExit OpB108(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 1;
                dst = cpu.ReadByteFast(adr);
                res = (uint)(dst - src);
                cpu._negative = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPM
    private static OpcodeExit OpB148(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 2;
                dst = cpu.ReadWordFast(adr);
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPM
    private static OpcodeExit OpB188(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 4;
                dst = cpu.ReadLongFast(adr);
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP7M
    private static OpcodeExit OpB10F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 1;
                dst = cpu.ReadByteFast(adr);
                res = (uint)(dst - src);
                cpu._negative = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP7M
    private static OpcodeExit OpB14F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 2;
                dst = cpu.ReadWordFast(adr);
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP7M
    private static OpcodeExit OpB18F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 4;
                dst = cpu.ReadLongFast(adr);
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPM7
    private static OpcodeExit OpBF08(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[7];
                cpu._address[7] += 2;
                dst = cpu.ReadByteFast(adr);
                res = (uint)(dst - src);
                cpu._negative = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPM7
    private static OpcodeExit OpBF48(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[7];
                cpu._address[7] += 2;
                dst = cpu.ReadWordFast(adr);
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPM7
    private static OpcodeExit OpBF88(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[7];
                cpu._address[7] += 4;
                dst = cpu.ReadLongFast(adr);
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP7M7
    private static OpcodeExit OpBF0F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[7];
                cpu._address[7] += 2;
                dst = cpu.ReadByteFast(adr);
                res = (uint)(dst - src);
                cpu._negative = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP7M7
    private static OpcodeExit OpBF4F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[7];
                cpu._address[7] += 2;
                dst = cpu.ReadWordFast(adr);
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMP7M7
    private static OpcodeExit OpBF8F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[7];
                cpu._address[7] += 4;
                dst = cpu.ReadLongFast(adr);
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB100(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                res = (byte)cpu._data[(opcode >> 0) & 7];
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB110(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB118(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB120(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB128(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB130(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB138(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB139(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB11F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB127(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB140(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (ushort)cpu._data[(opcode >> 9) & 7];
                res = (ushort)cpu._data[(opcode >> 0) & 7];
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB150(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (ushort)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB158(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (ushort)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB160(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (ushort)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB168(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (ushort)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB170(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (ushort)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB178(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (ushort)cpu._data[(opcode >> 9) & 7];
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB179(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (ushort)cpu._data[(opcode >> 9) & 7];
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB15F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (ushort)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB167(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (ushort)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB180(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (uint)cpu._data[(opcode >> 9) & 7];
                res = (uint)cpu._data[(opcode >> 0) & 7];
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB190(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (uint)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB198(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (uint)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB1A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (uint)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7] - 4;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB1A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (uint)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB1B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (uint)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB1B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (uint)cpu._data[(opcode >> 9) & 7];
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB1B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (uint)cpu._data[(opcode >> 9) & 7];
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB19F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (uint)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORDa
    private static OpcodeExit OpB1A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (uint)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB0C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)(int)(short)cpu._data[(opcode >> 0) & 7];
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB0C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)(int)(short)cpu._address[(opcode >> 0) & 7];
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB0D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB0D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB0E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB0E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB0F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB0F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB0F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB0FA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB0FB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB0FC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB0DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB0E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB1C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)(uint)cpu._data[(opcode >> 0) & 7];
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB1C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)(uint)cpu._address[(opcode >> 0) & 7];
                dst = (uint)cpu._address[(opcode >> 9) & 7];
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB1D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB1D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB1E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB1E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB1F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB1F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB1F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB1FA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB1FB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB1FC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB1DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPA
    private static OpcodeExit OpB1E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }
}
