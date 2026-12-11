namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    // MOVEW
    private static OpcodeExit Op3000(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = (ushort)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3080(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (ushort)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op30C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (ushort)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 2;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3100(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (ushort)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] - 2;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3140(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (ushort)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3180(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (ushort)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op31C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (ushort)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op33C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (ushort)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3EC0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (ushort)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3F00(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (ushort)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3008(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = (ushort)cpu._address[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3088(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (ushort)cpu._address[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op30C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (ushort)cpu._address[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 2;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3108(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (ushort)cpu._address[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] - 2;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3148(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (ushort)cpu._address[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3188(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (ushort)cpu._address[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op31C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (ushort)cpu._address[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op33C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (ushort)cpu._address[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3EC8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (ushort)cpu._address[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3F08(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (ushort)cpu._address[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3010(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3090(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op30D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3110(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] - 2;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3150(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3190(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op31D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op33D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3ED0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3F10(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3018(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3098(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op30D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3118(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] - 2;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3158(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3198(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op31D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op33D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3ED8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3F18(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3020(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op30A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op30E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3120(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] - 2;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3160(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op31A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op31E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op33E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3EE0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3F20(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3028(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op30A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op30E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3128(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] - 2;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3168(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op31A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op31E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op33E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3EE8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3F28(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3030(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op30B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op30F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3130(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] - 2;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3170(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op31B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op31F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op33F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3EF0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3F30(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3038(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op30B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op30F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3138(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] - 2;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3178(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op31B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op31F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op33F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3EF8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3F38(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3039(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op30B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op30F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3139(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] - 2;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3179(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op31B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op31F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op33F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3EF9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3F39(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op303A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op30BA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op30FA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op313A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] - 2;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op317A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op31BA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op31FA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op33FA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3EFA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3F3A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op303B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op30BB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op30FB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op313B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] - 2;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op317B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op31BB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op31FB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op33FB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3EFB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3F3B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op303C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = cpu.FetchWord(pc);
                pc += 2;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op30BC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchWord(pc);
                pc += 2;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op30FC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchWord(pc);
                pc += 2;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 2;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op313C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchWord(pc);
                pc += 2;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] - 2;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op317C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchWord(pc);
                pc += 2;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op31BC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchWord(pc);
                pc += 2;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op31FC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchWord(pc);
                pc += 2;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op33FC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchWord(pc);
                pc += 2;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3EFC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchWord(pc);
                pc += 2;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3F3C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchWord(pc);
                pc += 2;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op301F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op309F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op30DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op311F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] - 2;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op315F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op319F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op31DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op33DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3EDF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3F1F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3027(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op30A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op30E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3127(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] - 2;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3167(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op31A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op31E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op33E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3EE7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEW
    private static OpcodeExit Op3F27(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAW
    private static OpcodeExit Op3040(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = (uint)(int)(short)cpu._data[(opcode >> 0) & 7];
                cpu._address[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAW
    private static OpcodeExit Op3048(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = (uint)(int)(short)cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAW
    private static OpcodeExit Op3050(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = (uint)cpu.ReadSignedWordFast(adr);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAW
    private static OpcodeExit Op3058(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                cpu.PreIo(cycles);
                res = (uint)cpu.ReadSignedWordFast(adr);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAW
    private static OpcodeExit Op3060(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = (uint)cpu.ReadSignedWordFast(adr);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAW
    private static OpcodeExit Op3068(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = (uint)cpu.ReadSignedWordFast(adr);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAW
    private static OpcodeExit Op3070(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = (uint)cpu.ReadSignedWordFast(adr);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAW
    private static OpcodeExit Op3078(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = (uint)cpu.ReadSignedWordFast(adr);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAW
    private static OpcodeExit Op3079(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = (uint)cpu.ReadSignedWordFast(adr);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAW
    private static OpcodeExit Op307A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = (uint)cpu.ReadSignedWordFast(adr);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAW
    private static OpcodeExit Op307B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = (uint)cpu.ReadSignedWordFast(adr);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAW
    private static OpcodeExit Op307C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu._address[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAW
    private static OpcodeExit Op305F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                res = (uint)cpu.ReadSignedWordFast(adr);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAW
    private static OpcodeExit Op3067(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = (uint)cpu.ReadSignedWordFast(adr);
                cpu._address[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }
}
