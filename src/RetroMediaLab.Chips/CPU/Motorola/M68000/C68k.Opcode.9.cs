namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    // SUBaD
    private static OpcodeExit Op9000(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op9008(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        // can't read byte from Ax registers !
        cpu._status |= Faulted;
        cycles = 0;
        return OpcodeExit.ReallyEnd;
    }

    // SUBaD
    private static OpcodeExit Op9010(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op9018(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op9020(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op9028(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op9030(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op9038(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op9039(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op903A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op903B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op903C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op901F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op9027(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op9040(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op9048(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op9050(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op9058(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op9060(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op9068(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op9070(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op9078(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op9079(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op907A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op907B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op907C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op905F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op9067(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op9080(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op9088(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op9090(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op9098(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op90A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op90A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op90B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op90B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op90B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op90BA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op90BB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op90BC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op909F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBaD
    private static OpcodeExit Op90A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op9110(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op9118(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op9120(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op9128(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op9130(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op9138(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op9139(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op911F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op9127(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op9150(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op9158(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op9160(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op9168(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op9170(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op9178(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op9179(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op915F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op9167(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op9190(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op9198(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op91A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op91A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op91B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op91B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op91B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op919F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBDa
    private static OpcodeExit Op91A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBX
    private static OpcodeExit Op9100(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (byte)cpu._data[(opcode >> 0) & 7];
                dst = (byte)cpu._data[(opcode >> 9) & 7];
                res = (uint)dst - (uint)src - ((cpu._extend >> 8) & 1);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero |= res & 0xFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBX
    private static OpcodeExit Op9140(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                dst = (ushort)cpu._data[(opcode >> 9) & 7];
                res = (uint)dst - (uint)src - ((cpu._extend >> 8) & 1);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero |= res & 0xFFFF;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBX
    private static OpcodeExit Op9180(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)cpu._data[(opcode >> 0) & 7];
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                res = (uint)dst - (uint)src - ((cpu._extend >> 8) & 1);
                cpu._notZero |= res;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBXM
    private static OpcodeExit Op9108(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)dst - (uint)src - ((cpu._extend >> 8) & 1);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero |= res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBXM
    private static OpcodeExit Op9148(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)dst - (uint)src - ((cpu._extend >> 8) & 1);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero |= res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBXM
    private static OpcodeExit Op9188(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)dst - (uint)src - ((cpu._extend >> 8) & 1);
                cpu._notZero |= res;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBX7M
    private static OpcodeExit Op910F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)dst - (uint)src - ((cpu._extend >> 8) & 1);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero |= res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBX7M
    private static OpcodeExit Op914F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)dst - (uint)src - ((cpu._extend >> 8) & 1);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero |= res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBX7M
    private static OpcodeExit Op918F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)dst - (uint)src - ((cpu._extend >> 8) & 1);
                cpu._notZero |= res;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBXM7
    private static OpcodeExit Op9F08(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)dst - (uint)src - ((cpu._extend >> 8) & 1);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero |= res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBXM7
    private static OpcodeExit Op9F48(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)dst - (uint)src - ((cpu._extend >> 8) & 1);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero |= res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBXM7
    private static OpcodeExit Op9F88(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)dst - (uint)src - ((cpu._extend >> 8) & 1);
                cpu._notZero |= res;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBX7M7
    private static OpcodeExit Op9F0F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)dst - (uint)src - ((cpu._extend >> 8) & 1);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero |= res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBX7M7
    private static OpcodeExit Op9F4F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)dst - (uint)src - ((cpu._extend >> 8) & 1);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero |= res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBX7M7
    private static OpcodeExit Op9F8F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (uint)dst - (uint)src - ((cpu._extend >> 8) & 1);
                cpu._notZero |= res;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op90C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op90C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op90D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op90D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op90E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op90E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op90F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op90F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op90F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op90FA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op90FB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op90FC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op90DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op90E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op91C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op91C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op91D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op91D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op91E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op91E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op91F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op91F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op91F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op91FA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op91FB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op91FC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op91DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBA
    private static OpcodeExit Op91E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }
}
