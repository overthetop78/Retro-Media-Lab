namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    // ORaD
    private static OpcodeExit Op8000(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 0) & 7];
                res = (byte)cpu._data[(opcode >> 9) & 7];
                res |= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORaD
    private static OpcodeExit Op8010(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op8018(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op8020(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op8028(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op8030(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op8038(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op8039(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op803A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op803B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op803C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                res = (byte)cpu._data[(opcode >> 9) & 7];
                res |= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORaD
    private static OpcodeExit Op801F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op8027(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op8040(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res |= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORaD
    private static OpcodeExit Op8050(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op8058(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op8060(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op8068(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op8070(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op8078(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op8079(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op807A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op807B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op807C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                res |= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORaD
    private static OpcodeExit Op805F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op8067(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op8080(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (uint)cpu._data[(opcode >> 0) & 7];
                res = (uint)cpu._data[(opcode >> 9) & 7];
                res |= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORaD
    private static OpcodeExit Op8090(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op8098(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op80A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op80A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op80B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op80B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op80B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op80BA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op80BB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op80BC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
                res = (uint)cpu._data[(opcode >> 9) & 7];
                res |= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORaD
    private static OpcodeExit Op809F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORaD
    private static OpcodeExit Op80A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op8110(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op8118(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op8120(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op8128(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op8130(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op8138(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op8139(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op811F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op8127(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op8150(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op8158(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op8160(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op8168(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op8170(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op8178(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op8179(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op815F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op8167(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op8190(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op8198(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op81A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op81A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op81B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op81B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op81B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op819F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // ORDa
    private static OpcodeExit Op81A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res |= src;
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

    // SBCD
    private static OpcodeExit Op8100(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (byte)cpu._data[(opcode >> 0) & 7];
                dst = (byte)cpu._data[(opcode >> 9) & 7];
                res = (dst & 0xF) - (src & 0xF) - ((cpu._extend >> ExtendShift) & 1);
                if (res > 9) res -= 6;
                res += (dst & 0xF0) - (src & 0xF0);
                if (res > 0x99)
                {
                    res += 0xA0;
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

    // SBCDM
    private static OpcodeExit Op8108(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (dst & 0xF) - (src & 0xF) - ((cpu._extend >> ExtendShift) & 1);
                if (res > 9) res -= 6;
                res += (dst & 0xF0) - (src & 0xF0);
                if (res > 0x99)
                {
                    res += 0xA0;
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

    // SBCD7M
    private static OpcodeExit Op810F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (dst & 0xF) - (src & 0xF) - ((cpu._extend >> ExtendShift) & 1);
                if (res > 9) res -= 6;
                res += (dst & 0xF0) - (src & 0xF0);
                if (res > 0x99)
                {
                    res += 0xA0;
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

    // SBCDM7
    private static OpcodeExit Op8F08(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (dst & 0xF) - (src & 0xF) - ((cpu._extend >> ExtendShift) & 1);
                if (res > 9) res -= 6;
                res += (dst & 0xF0) - (src & 0xF0);
                if (res > 0x99)
                {
                    res += 0xA0;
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

    // SBCD7M7
    private static OpcodeExit Op8F0F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = (dst & 0xF) - (src & 0xF) - ((cpu._extend >> ExtendShift) & 1);
                if (res > 9) res -= 6;
                res += (dst & 0xF0) - (src & 0xF0);
                if (res > 0x99)
                {
                    res += 0xA0;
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

    // DIVU
    private static OpcodeExit Op80C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                {
                    uint q, r;

                    q = (uint)dst / (uint)src;
                    r = (uint)dst % (uint)src;

                    if ((q & 0xFFFF0000) != 0)
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 70) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = q;
                    cpu._negative = q >> 8;
                    cpu._overflow = cpu._carry = 0;
                    res = q | (r << 16);
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 90) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DIVU
    private static OpcodeExit Op80D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                {
                    uint q, r;

                    q = (uint)dst / (uint)src;
                    r = (uint)dst % (uint)src;

                    if ((q & 0xFFFF0000) != 0)
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 74) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = q;
                    cpu._negative = q >> 8;
                    cpu._overflow = cpu._carry = 0;
                    res = q | (r << 16);
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 94) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DIVU
    private static OpcodeExit Op80D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                {
                    uint q, r;

                    q = (uint)dst / (uint)src;
                    r = (uint)dst % (uint)src;

                    if ((q & 0xFFFF0000) != 0)
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 74) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = q;
                    cpu._negative = q >> 8;
                    cpu._overflow = cpu._carry = 0;
                    res = q | (r << 16);
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 94) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DIVU
    private static OpcodeExit Op80E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                {
                    uint q, r;

                    q = (uint)dst / (uint)src;
                    r = (uint)dst % (uint)src;

                    if ((q & 0xFFFF0000) != 0)
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 76) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = q;
                    cpu._negative = q >> 8;
                    cpu._overflow = cpu._carry = 0;
                    res = q | (r << 16);
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 96) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DIVU
    private static OpcodeExit Op80E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                {
                    uint q, r;

                    q = (uint)dst / (uint)src;
                    r = (uint)dst % (uint)src;

                    if ((q & 0xFFFF0000) != 0)
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 78) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = q;
                    cpu._negative = q >> 8;
                    cpu._overflow = cpu._carry = 0;
                    res = q | (r << 16);
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 98) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DIVU
    private static OpcodeExit Op80F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                {
                    uint q, r;

                    q = (uint)dst / (uint)src;
                    r = (uint)dst % (uint)src;

                    if ((q & 0xFFFF0000) != 0)
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 80) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = q;
                    cpu._negative = q >> 8;
                    cpu._overflow = cpu._carry = 0;
                    res = q | (r << 16);
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 100) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DIVU
    private static OpcodeExit Op80F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                {
                    uint q, r;

                    q = (uint)dst / (uint)src;
                    r = (uint)dst % (uint)src;

                    if ((q & 0xFFFF0000) != 0)
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 78) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = q;
                    cpu._negative = q >> 8;
                    cpu._overflow = cpu._carry = 0;
                    res = q | (r << 16);
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 98) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DIVU
    private static OpcodeExit Op80F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                {
                    uint q, r;

                    q = (uint)dst / (uint)src;
                    r = (uint)dst % (uint)src;

                    if ((q & 0xFFFF0000) != 0)
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 82) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = q;
                    cpu._negative = q >> 8;
                    cpu._overflow = cpu._carry = 0;
                    res = q | (r << 16);
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 102) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DIVU
    private static OpcodeExit Op80FA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                {
                    uint q, r;

                    q = (uint)dst / (uint)src;
                    r = (uint)dst % (uint)src;

                    if ((q & 0xFFFF0000) != 0)
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 78) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = q;
                    cpu._negative = q >> 8;
                    cpu._overflow = cpu._carry = 0;
                    res = q | (r << 16);
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 98) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DIVU
    private static OpcodeExit Op80FB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                {
                    uint q, r;

                    q = (uint)dst / (uint)src;
                    r = (uint)dst % (uint)src;

                    if ((q & 0xFFFF0000) != 0)
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 80) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = q;
                    cpu._negative = q >> 8;
                    cpu._overflow = cpu._carry = 0;
                    res = q | (r << 16);
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 100) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DIVU
    private static OpcodeExit Op80FC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                {
                    uint q, r;

                    q = (uint)dst / (uint)src;
                    r = (uint)dst % (uint)src;

                    if ((q & 0xFFFF0000) != 0)
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 74) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = q;
                    cpu._negative = q >> 8;
                    cpu._overflow = cpu._carry = 0;
                    res = q | (r << 16);
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 94) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DIVU
    private static OpcodeExit Op80DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                {
                    uint q, r;

                    q = (uint)dst / (uint)src;
                    r = (uint)dst % (uint)src;

                    if ((q & 0xFFFF0000) != 0)
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 74) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = q;
                    cpu._negative = q >> 8;
                    cpu._overflow = cpu._carry = 0;
                    res = q | (r << 16);
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 94) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DIVU
    private static OpcodeExit Op80E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                {
                    uint q, r;

                    q = (uint)dst / (uint)src;
                    r = (uint)dst % (uint)src;

                    if ((q & 0xFFFF0000) != 0)
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 76) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = q;
                    cpu._negative = q >> 8;
                    cpu._overflow = cpu._carry = 0;
                    res = q | (r << 16);
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 96) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DIVS
    private static OpcodeExit Op81C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)(int)(short)cpu._data[(opcode >> 0) & 7];
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                if ((dst == 0x80000000) && ((int)src == -1))
                {
                    cpu._notZero = cpu._negative = 0;
                    cpu._overflow = cpu._carry = 0;
                    res = 0;
                    cpu._data[(opcode >> 9) & 7] = res;
                    return Ret(ref cycles, 50) ? OpcodeExit.Next : OpcodeExit.End;
                }
                {
                    int q, r;

                    q = (int)dst / (int)src;
                    r = (int)dst % (int)src;

                    if ((q > 0x7FFF) || (q < -0x8000))
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 80) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = (uint)q;
                    cpu._negative = (uint)(q >> 8);
                    cpu._overflow = cpu._carry = 0;
                    res = (uint)(q | (r << 16));
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 108) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DIVS
    private static OpcodeExit Op81D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                if ((dst == 0x80000000) && ((int)src == -1))
                {
                    cpu._notZero = cpu._negative = 0;
                    cpu._overflow = cpu._carry = 0;
                    res = 0;
                    cpu._data[(opcode >> 9) & 7] = res;
                    return Ret(ref cycles, 54) ? OpcodeExit.Next : OpcodeExit.End;
                }
                {
                    int q, r;

                    q = (int)dst / (int)src;
                    r = (int)dst % (int)src;

                    if ((q > 0x7FFF) || (q < -0x8000))
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 84) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = (uint)q;
                    cpu._negative = (uint)(q >> 8);
                    cpu._overflow = cpu._carry = 0;
                    res = (uint)(q | (r << 16));
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 112) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DIVS
    private static OpcodeExit Op81D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                if ((dst == 0x80000000) && ((int)src == -1))
                {
                    cpu._notZero = cpu._negative = 0;
                    cpu._overflow = cpu._carry = 0;
                    res = 0;
                    cpu._data[(opcode >> 9) & 7] = res;
                    return Ret(ref cycles, 54) ? OpcodeExit.Next : OpcodeExit.End;
                }
                {
                    int q, r;

                    q = (int)dst / (int)src;
                    r = (int)dst % (int)src;

                    if ((q > 0x7FFF) || (q < -0x8000))
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 84) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = (uint)q;
                    cpu._negative = (uint)(q >> 8);
                    cpu._overflow = cpu._carry = 0;
                    res = (uint)(q | (r << 16));
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 112) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DIVS
    private static OpcodeExit Op81E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                if ((dst == 0x80000000) && ((int)src == -1))
                {
                    cpu._notZero = cpu._negative = 0;
                    cpu._overflow = cpu._carry = 0;
                    res = 0;
                    cpu._data[(opcode >> 9) & 7] = res;
                    return Ret(ref cycles, 56) ? OpcodeExit.Next : OpcodeExit.End;
                }
                {
                    int q, r;

                    q = (int)dst / (int)src;
                    r = (int)dst % (int)src;

                    if ((q > 0x7FFF) || (q < -0x8000))
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 86) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = (uint)q;
                    cpu._negative = (uint)(q >> 8);
                    cpu._overflow = cpu._carry = 0;
                    res = (uint)(q | (r << 16));
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 114) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DIVS
    private static OpcodeExit Op81E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                if ((dst == 0x80000000) && ((int)src == -1))
                {
                    cpu._notZero = cpu._negative = 0;
                    cpu._overflow = cpu._carry = 0;
                    res = 0;
                    cpu._data[(opcode >> 9) & 7] = res;
                    return Ret(ref cycles, 58) ? OpcodeExit.Next : OpcodeExit.End;
                }
                {
                    int q, r;

                    q = (int)dst / (int)src;
                    r = (int)dst % (int)src;

                    if ((q > 0x7FFF) || (q < -0x8000))
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 88) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = (uint)q;
                    cpu._negative = (uint)(q >> 8);
                    cpu._overflow = cpu._carry = 0;
                    res = (uint)(q | (r << 16));
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 116) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DIVS
    private static OpcodeExit Op81F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                if ((dst == 0x80000000) && ((int)src == -1))
                {
                    cpu._notZero = cpu._negative = 0;
                    cpu._overflow = cpu._carry = 0;
                    res = 0;
                    cpu._data[(opcode >> 9) & 7] = res;
                    return Ret(ref cycles, 60) ? OpcodeExit.Next : OpcodeExit.End;
                }
                {
                    int q, r;

                    q = (int)dst / (int)src;
                    r = (int)dst % (int)src;

                    if ((q > 0x7FFF) || (q < -0x8000))
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 90) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = (uint)q;
                    cpu._negative = (uint)(q >> 8);
                    cpu._overflow = cpu._carry = 0;
                    res = (uint)(q | (r << 16));
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 118) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DIVS
    private static OpcodeExit Op81F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                if ((dst == 0x80000000) && ((int)src == -1))
                {
                    cpu._notZero = cpu._negative = 0;
                    cpu._overflow = cpu._carry = 0;
                    res = 0;
                    cpu._data[(opcode >> 9) & 7] = res;
                    return Ret(ref cycles, 58) ? OpcodeExit.Next : OpcodeExit.End;
                }
                {
                    int q, r;

                    q = (int)dst / (int)src;
                    r = (int)dst % (int)src;

                    if ((q > 0x7FFF) || (q < -0x8000))
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 88) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = (uint)q;
                    cpu._negative = (uint)(q >> 8);
                    cpu._overflow = cpu._carry = 0;
                    res = (uint)(q | (r << 16));
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 116) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DIVS
    private static OpcodeExit Op81F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                if ((dst == 0x80000000) && ((int)src == -1))
                {
                    cpu._notZero = cpu._negative = 0;
                    cpu._overflow = cpu._carry = 0;
                    res = 0;
                    cpu._data[(opcode >> 9) & 7] = res;
                    return Ret(ref cycles, 62) ? OpcodeExit.Next : OpcodeExit.End;
                }
                {
                    int q, r;

                    q = (int)dst / (int)src;
                    r = (int)dst % (int)src;

                    if ((q > 0x7FFF) || (q < -0x8000))
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 92) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = (uint)q;
                    cpu._negative = (uint)(q >> 8);
                    cpu._overflow = cpu._carry = 0;
                    res = (uint)(q | (r << 16));
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 120) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DIVS
    private static OpcodeExit Op81FA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                if ((dst == 0x80000000) && ((int)src == -1))
                {
                    cpu._notZero = cpu._negative = 0;
                    cpu._overflow = cpu._carry = 0;
                    res = 0;
                    cpu._data[(opcode >> 9) & 7] = res;
                    return Ret(ref cycles, 58) ? OpcodeExit.Next : OpcodeExit.End;
                }
                {
                    int q, r;

                    q = (int)dst / (int)src;
                    r = (int)dst % (int)src;

                    if ((q > 0x7FFF) || (q < -0x8000))
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 88) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = (uint)q;
                    cpu._negative = (uint)(q >> 8);
                    cpu._overflow = cpu._carry = 0;
                    res = (uint)(q | (r << 16));
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 116) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DIVS
    private static OpcodeExit Op81FB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                if ((dst == 0x80000000) && ((int)src == -1))
                {
                    cpu._notZero = cpu._negative = 0;
                    cpu._overflow = cpu._carry = 0;
                    res = 0;
                    cpu._data[(opcode >> 9) & 7] = res;
                    return Ret(ref cycles, 60) ? OpcodeExit.Next : OpcodeExit.End;
                }
                {
                    int q, r;

                    q = (int)dst / (int)src;
                    r = (int)dst % (int)src;

                    if ((q > 0x7FFF) || (q < -0x8000))
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 90) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = (uint)q;
                    cpu._negative = (uint)(q >> 8);
                    cpu._overflow = cpu._carry = 0;
                    res = (uint)(q | (r << 16));
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 118) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DIVS
    private static OpcodeExit Op81FC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                if ((dst == 0x80000000) && ((int)src == -1))
                {
                    cpu._notZero = cpu._negative = 0;
                    cpu._overflow = cpu._carry = 0;
                    res = 0;
                    cpu._data[(opcode >> 9) & 7] = res;
                    return Ret(ref cycles, 54) ? OpcodeExit.Next : OpcodeExit.End;
                }
                {
                    int q, r;

                    q = (int)dst / (int)src;
                    r = (int)dst % (int)src;

                    if ((q > 0x7FFF) || (q < -0x8000))
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 84) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = (uint)q;
                    cpu._negative = (uint)(q >> 8);
                    cpu._overflow = cpu._carry = 0;
                    res = (uint)(q | (r << 16));
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 112) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DIVS
    private static OpcodeExit Op81DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                if ((dst == 0x80000000) && ((int)src == -1))
                {
                    cpu._notZero = cpu._negative = 0;
                    cpu._overflow = cpu._carry = 0;
                    res = 0;
                    cpu._data[(opcode >> 9) & 7] = res;
                    return Ret(ref cycles, 54) ? OpcodeExit.Next : OpcodeExit.End;
                }
                {
                    int q, r;

                    q = (int)dst / (int)src;
                    r = (int)dst % (int)src;

                    if ((q > 0x7FFF) || (q < -0x8000))
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 84) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = (uint)q;
                    cpu._negative = (uint)(q >> 8);
                    cpu._overflow = cpu._carry = 0;
                    res = (uint)(q | (r << 16));
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 112) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DIVS
    private static OpcodeExit Op81E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (src == 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = ZeroDivideException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                dst = (uint)cpu._data[(opcode >> 9) & 7];
                if ((dst == 0x80000000) && ((int)src == -1))
                {
                    cpu._notZero = cpu._negative = 0;
                    cpu._overflow = cpu._carry = 0;
                    res = 0;
                    cpu._data[(opcode >> 9) & 7] = res;
                    return Ret(ref cycles, 56) ? OpcodeExit.Next : OpcodeExit.End;
                }
                {
                    int q, r;

                    q = (int)dst / (int)src;
                    r = (int)dst % (int)src;

                    if ((q > 0x7FFF) || (q < -0x8000))
                    {
                        cpu._overflow = Overflow;
                        return Ret(ref cycles, 86) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                    q &= 0x0000FFFF;
                    cpu._notZero = (uint)q;
                    cpu._negative = (uint)(q >> 8);
                    cpu._overflow = cpu._carry = 0;
                    res = (uint)(q | (r << 16));
                    cpu._data[(opcode >> 9) & 7] = res;
                }
            }
            return Ret(ref cycles, 114) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }
}
