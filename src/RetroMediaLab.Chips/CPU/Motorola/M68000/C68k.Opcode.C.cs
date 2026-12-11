namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    // ANDaD
    private static OpcodeExit OpC000(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 0) & 7];
                res = (byte)cpu._data[(opcode >> 9) & 7];
                res &= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDaD
    private static OpcodeExit OpC010(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                src = cpu.ReadByteFast(adr);
                res = (byte)cpu._data[(opcode >> 9) & 7];
                res &= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDaD
    private static OpcodeExit OpC018(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                cpu.PreIo(cycles);
                src = cpu.ReadByteFast(adr);
                res = (byte)cpu._data[(opcode >> 9) & 7];
                res &= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDaD
    private static OpcodeExit OpC020(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadByteFast(adr);
                res = (byte)cpu._data[(opcode >> 9) & 7];
                res &= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDaD
    private static OpcodeExit OpC028(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                src = cpu.ReadByteFast(adr);
                res = (byte)cpu._data[(opcode >> 9) & 7];
                res &= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDaD
    private static OpcodeExit OpC030(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                src = cpu.ReadByteFast(adr);
                res = (byte)cpu._data[(opcode >> 9) & 7];
                res &= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDaD
    private static OpcodeExit OpC038(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                src = cpu.ReadByteFast(adr);
                res = (byte)cpu._data[(opcode >> 9) & 7];
                res &= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDaD
    private static OpcodeExit OpC039(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                src = cpu.ReadByteFast(adr);
                res = (byte)cpu._data[(opcode >> 9) & 7];
                res &= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDaD
    private static OpcodeExit OpC03A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadByteFast(adr);
                res = (byte)cpu._data[(opcode >> 9) & 7];
                res &= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDaD
    private static OpcodeExit OpC03B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                src = cpu.ReadByteFast(adr);
                res = (byte)cpu._data[(opcode >> 9) & 7];
                res &= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDaD
    private static OpcodeExit OpC03C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                res = (byte)cpu._data[(opcode >> 9) & 7];
                res &= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDaD
    private static OpcodeExit OpC01F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                src = cpu.ReadByteFast(adr);
                res = (byte)cpu._data[(opcode >> 9) & 7];
                res &= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDaD
    private static OpcodeExit OpC027(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                src = cpu.ReadByteFast(adr);
                res = (byte)cpu._data[(opcode >> 9) & 7];
                res &= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDaD
    private static OpcodeExit OpC040(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res &= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDaD
    private static OpcodeExit OpC050(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res &= src;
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

    // ANDaD
    private static OpcodeExit OpC058(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res &= src;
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

    // ANDaD
    private static OpcodeExit OpC060(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res &= src;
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

    // ANDaD
    private static OpcodeExit OpC068(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res &= src;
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

    // ANDaD
    private static OpcodeExit OpC070(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res &= src;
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

    // ANDaD
    private static OpcodeExit OpC078(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res &= src;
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

    // ANDaD
    private static OpcodeExit OpC079(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res &= src;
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

    // ANDaD
    private static OpcodeExit OpC07A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res &= src;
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

    // ANDaD
    private static OpcodeExit OpC07B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res &= src;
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

    // ANDaD
    private static OpcodeExit OpC07C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res &= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDaD
    private static OpcodeExit OpC05F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res &= src;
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

    // ANDaD
    private static OpcodeExit OpC067(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res &= src;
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

    // ANDaD
    private static OpcodeExit OpC080(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (uint)cpu._data[(opcode >> 0) & 7];
                res = (uint)cpu._data[(opcode >> 9) & 7];
                res &= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDaD
    private static OpcodeExit OpC090(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                src = cpu.ReadLongFast(adr);
                res = (uint)cpu._data[(opcode >> 9) & 7];
                res &= src;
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

    // ANDaD
    private static OpcodeExit OpC098(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 4;
                cpu.PreIo(cycles);
                src = cpu.ReadLongFast(adr);
                res = (uint)cpu._data[(opcode >> 9) & 7];
                res &= src;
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

    // ANDaD
    private static OpcodeExit OpC0A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7] - 4;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadLongFast(adr);
                res = (uint)cpu._data[(opcode >> 9) & 7];
                res &= src;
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

    // ANDaD
    private static OpcodeExit OpC0A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                src = cpu.ReadLongFast(adr);
                res = (uint)cpu._data[(opcode >> 9) & 7];
                res &= src;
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

    // ANDaD
    private static OpcodeExit OpC0B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                src = cpu.ReadLongFast(adr);
                res = (uint)cpu._data[(opcode >> 9) & 7];
                res &= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDaD
    private static OpcodeExit OpC0B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                src = cpu.ReadLongFast(adr);
                res = (uint)cpu._data[(opcode >> 9) & 7];
                res &= src;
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

    // ANDaD
    private static OpcodeExit OpC0B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                src = cpu.ReadLongFast(adr);
                res = (uint)cpu._data[(opcode >> 9) & 7];
                res &= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDaD
    private static OpcodeExit OpC0BA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadLongFast(adr);
                res = (uint)cpu._data[(opcode >> 9) & 7];
                res &= src;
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

    // ANDaD
    private static OpcodeExit OpC0BB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                src = cpu.ReadLongFast(adr);
                res = (uint)cpu._data[(opcode >> 9) & 7];
                res &= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDaD
    private static OpcodeExit OpC0BC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
                res = (uint)cpu._data[(opcode >> 9) & 7];
                res &= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDaD
    private static OpcodeExit OpC09F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.PreIo(cycles);
                src = cpu.ReadLongFast(adr);
                res = (uint)cpu._data[(opcode >> 9) & 7];
                res &= src;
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

    // ANDaD
    private static OpcodeExit OpC0A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                src = cpu.ReadLongFast(adr);
                res = (uint)cpu._data[(opcode >> 9) & 7];
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC110(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC118(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC120(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC128(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC130(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC138(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC139(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC11F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC127(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC150(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC158(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC160(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC168(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC170(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC178(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC179(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC15F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC167(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC190(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC198(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC1A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC1A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC1B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC1B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC1B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC19F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ANDDa
    private static OpcodeExit OpC1A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res &= src;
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

    // ABCD
    private static OpcodeExit OpC100(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (byte)cpu._data[(opcode >> 0) & 7];
                dst = (byte)cpu._data[(opcode >> 9) & 7];
                res = (dst & 0xF) + (src & 0xF) + ((cpu._extend >> ExtendShift) & 1);
                if (res > 9) res += 6;
                res += (dst & 0xF0) + (src & 0xF0);
                if (res > 0x99)
                {
                    res -= 0xA0;
                    cpu._extend = cpu._carry = Carry;
                }
                else cpu._extend = cpu._carry = 0;
                cpu._notZero |= res & 0xFF;
                cpu._negative = res;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ABCDM
    private static OpcodeExit OpC108(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (dst & 0xF) + (src & 0xF) + ((cpu._extend >> ExtendShift) & 1);
                if (res > 9) res += 6;
                res += (dst & 0xF0) + (src & 0xF0);
                if (res > 0x99)
                {
                    res -= 0xA0;
                    cpu._extend = cpu._carry = Carry;
                }
                else cpu._extend = cpu._carry = 0;
                cpu._notZero |= res & 0xFF;
                cpu._negative = res;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ABCD7M
    private static OpcodeExit OpC10F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (dst & 0xF) + (src & 0xF) + ((cpu._extend >> ExtendShift) & 1);
                if (res > 9) res += 6;
                res += (dst & 0xF0) + (src & 0xF0);
                if (res > 0x99)
                {
                    res -= 0xA0;
                    cpu._extend = cpu._carry = Carry;
                }
                else cpu._extend = cpu._carry = 0;
                cpu._notZero |= res & 0xFF;
                cpu._negative = res;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ABCDM7
    private static OpcodeExit OpCF08(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (dst & 0xF) + (src & 0xF) + ((cpu._extend >> ExtendShift) & 1);
                if (res > 9) res += 6;
                res += (dst & 0xF0) + (src & 0xF0);
                if (res > 0x99)
                {
                    res -= 0xA0;
                    cpu._extend = cpu._carry = Carry;
                }
                else cpu._extend = cpu._carry = 0;
                cpu._notZero |= res & 0xFF;
                cpu._negative = res;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ABCD7M7
    private static OpcodeExit OpCF0F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (dst & 0xF) + (src & 0xF) + ((cpu._extend >> ExtendShift) & 1);
                if (res > 9) res += 6;
                res += (dst & 0xF0) + (src & 0xF0);
                if (res > 0x99)
                {
                    res -= 0xA0;
                    cpu._extend = cpu._carry = Carry;
                }
                else cpu._extend = cpu._carry = 0;
                cpu._notZero |= res & 0xFF;
                cpu._negative = res;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULU
    private static OpcodeExit OpC0C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 50) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULU
    private static OpcodeExit OpC0D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 54) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULU
    private static OpcodeExit OpC0D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 54) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULU
    private static OpcodeExit OpC0E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 56) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULU
    private static OpcodeExit OpC0E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 58) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULU
    private static OpcodeExit OpC0F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 60) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULU
    private static OpcodeExit OpC0F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 58) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULU
    private static OpcodeExit OpC0F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 62) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULU
    private static OpcodeExit OpC0FA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 58) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULU
    private static OpcodeExit OpC0FB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                src = cpu.ReadWordFast(adr);
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 60) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULU
    private static OpcodeExit OpC0FC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 54) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULU
    private static OpcodeExit OpC0DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 54) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULU
    private static OpcodeExit OpC0E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 56) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULS
    private static OpcodeExit OpC1C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (uint)(int)(short)cpu._data[(opcode >> 0) & 7];
                res = (uint)(int)(short)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 50) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULS
    private static OpcodeExit OpC1D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                src = (uint)cpu.ReadSignedWordFast(adr);
                res = (uint)(int)(short)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 54) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULS
    private static OpcodeExit OpC1D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                src = (uint)cpu.ReadSignedWordFast(adr);
                res = (uint)(int)(short)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 54) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULS
    private static OpcodeExit OpC1E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                src = (uint)cpu.ReadSignedWordFast(adr);
                res = (uint)(int)(short)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 56) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULS
    private static OpcodeExit OpC1E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                src = (uint)cpu.ReadSignedWordFast(adr);
                res = (uint)(int)(short)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 58) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULS
    private static OpcodeExit OpC1F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                src = (uint)cpu.ReadSignedWordFast(adr);
                res = (uint)(int)(short)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 60) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULS
    private static OpcodeExit OpC1F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                src = (uint)cpu.ReadSignedWordFast(adr);
                res = (uint)(int)(short)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 58) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULS
    private static OpcodeExit OpC1F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                src = (uint)cpu.ReadSignedWordFast(adr);
                res = (uint)(int)(short)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 62) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULS
    private static OpcodeExit OpC1FA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                src = (uint)cpu.ReadSignedWordFast(adr);
                res = (uint)(int)(short)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 58) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULS
    private static OpcodeExit OpC1FB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                src = (uint)cpu.ReadSignedWordFast(adr);
                res = (uint)(int)(short)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 60) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULS
    private static OpcodeExit OpC1FC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                res = (uint)(int)(short)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 54) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULS
    private static OpcodeExit OpC1DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                src = (uint)cpu.ReadSignedWordFast(adr);
                res = (uint)(int)(short)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 54) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MULS
    private static OpcodeExit OpC1E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                src = (uint)cpu.ReadSignedWordFast(adr);
                res = (uint)(int)(short)cpu._data[(opcode >> 9) & 7];
                res *= src;
                cpu._negative = res >> 24;
                cpu._notZero = res;
                cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 9) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 56) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EXGDD
    private static OpcodeExit OpC140(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                res = (uint)cpu._data[(opcode >> 0) & 7];
                src = (uint)cpu._data[(opcode >> 9) & 7];
                cpu._data[(opcode >> 9) & 7] = res;
                res = (uint)src;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EXGAA
    private static OpcodeExit OpC148(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                res = (uint)cpu._address[(opcode >> 0) & 7];
                src = (uint)cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] = res;
                res = (uint)src;
                cpu._address[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EXGAD
    private static OpcodeExit OpC188(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                res = (uint)cpu._address[(opcode >> 0) & 7];
                src = (uint)cpu._data[(opcode >> 9) & 7];
                cpu._data[(opcode >> 9) & 7] = res;
                res = (uint)src;
                cpu._address[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }
}
