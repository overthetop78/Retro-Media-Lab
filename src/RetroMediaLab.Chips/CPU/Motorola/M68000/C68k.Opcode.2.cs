namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    // MOVEL
    private static OpcodeExit Op2000(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = (uint)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2080(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (uint)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op20C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (uint)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 4;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2100(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (uint)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] - 4;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2140(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (uint)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2180(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (uint)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op21C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (uint)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op23C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (uint)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2EC0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (uint)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2F00(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (uint)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2008(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = (uint)cpu._address[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2088(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (uint)cpu._address[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op20C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (uint)cpu._address[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 4;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2108(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (uint)cpu._address[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] - 4;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2148(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (uint)cpu._address[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2188(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (uint)cpu._address[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op21C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (uint)cpu._address[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op23C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (uint)cpu._address[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2EC8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (uint)cpu._address[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2F08(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (uint)cpu._address[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2010(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2090(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op20D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2110(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] - 4;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2150(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2190(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op21D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op23D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2ED0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2F10(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2018(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2098(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op20D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2118(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] - 4;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2158(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2198(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op21D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op23D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2ED8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2F18(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2020(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 4;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op20A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 4;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op20E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 4;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2120(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 4;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] - 4;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2160(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 4;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op21A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 4;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op21E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 4;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op23E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 4;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2EE0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 4;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2F20(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 4;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2028(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op20A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op20E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2128(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] - 4;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2168(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op21A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op21E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op23E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 32) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2EE8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2F28(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2030(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op20B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op20F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2130(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] - 4;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2170(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op21B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 32) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op21F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op23F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 34) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2EF0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2F30(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2038(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op20B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op20F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2138(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] - 4;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2178(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op21B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op21F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op23F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 32) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2EF8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2F38(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2039(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op20B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op20F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2139(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] - 4;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2179(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 32) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op21B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 34) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op21F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 32) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op23F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 36) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2EF9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2F39(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op203A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op20BA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op20FA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op213A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] - 4;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op217A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op21BA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op21FA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op23FA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 32) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2EFA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2F3A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op203B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op20BB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op20FB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op213B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] - 4;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op217B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op21BB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 32) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op21FB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op23FB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 34) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2EFB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2F3B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op203C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = cpu.FetchLong(pc);
                pc += 4;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op20BC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchLong(pc);
                pc += 4;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op20FC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchLong(pc);
                pc += 4;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 4;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op213C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchLong(pc);
                pc += 4;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] - 4;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op217C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchLong(pc);
                pc += 4;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op21BC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchLong(pc);
                pc += 4;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op21FC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchLong(pc);
                pc += 4;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op23FC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchLong(pc);
                pc += 4;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2EFC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchLong(pc);
                pc += 4;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2F3C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchLong(pc);
                pc += 4;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op201F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op209F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op20DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op211F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] - 4;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op215F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op219F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op21DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op23DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2EDF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2F1F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2027(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op20A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op20E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2127(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] - 4;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2167(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op21A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op21E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op23E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2EE7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEL
    private static OpcodeExit Op2F27(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAL
    private static OpcodeExit Op2040(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = (uint)(uint)cpu._data[(opcode >> 0) & 7];
                cpu._address[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAL
    private static OpcodeExit Op2048(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = (uint)(uint)cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAL
    private static OpcodeExit Op2050(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = (uint)cpu.ReadSignedLongFast(adr);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAL
    private static OpcodeExit Op2058(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 4;
                cpu.PreIo(cycles);
                res = (uint)cpu.ReadSignedLongFast(adr);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAL
    private static OpcodeExit Op2060(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 4;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = (uint)cpu.ReadSignedLongFast(adr);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAL
    private static OpcodeExit Op2068(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = (uint)cpu.ReadSignedLongFast(adr);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAL
    private static OpcodeExit Op2070(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = (uint)cpu.ReadSignedLongFast(adr);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAL
    private static OpcodeExit Op2078(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = (uint)cpu.ReadSignedLongFast(adr);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAL
    private static OpcodeExit Op2079(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = (uint)cpu.ReadSignedLongFast(adr);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAL
    private static OpcodeExit Op207A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = (uint)cpu.ReadSignedLongFast(adr);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAL
    private static OpcodeExit Op207B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = (uint)cpu.ReadSignedLongFast(adr);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAL
    private static OpcodeExit Op207C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = (uint)(uint)cpu.FetchLong(pc);
                pc += 4;
                cpu._address[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAL
    private static OpcodeExit Op205F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.PreIo(cycles);
                res = (uint)cpu.ReadSignedLongFast(adr);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAL
    private static OpcodeExit Op2067(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = (uint)cpu.ReadSignedLongFast(adr);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }
}
