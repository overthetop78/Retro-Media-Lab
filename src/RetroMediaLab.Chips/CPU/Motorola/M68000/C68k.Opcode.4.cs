namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    // NEGX
    private static OpcodeExit Op4000(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 0) & 7];
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._overflow = res & (uint)src;
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._notZero |= res & 0xFF;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op4010(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._overflow = res & (uint)src;
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._notZero |= res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op4018(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._overflow = res & (uint)src;
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._notZero |= res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op4020(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._overflow = res & (uint)src;
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._notZero |= res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op4028(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._overflow = res & (uint)src;
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._notZero |= res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op4030(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._overflow = res & (uint)src;
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._notZero |= res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op4038(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._overflow = res & (uint)src;
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._notZero |= res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op4039(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._overflow = res & (uint)src;
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._notZero |= res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op401F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._overflow = res & (uint)src;
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._notZero |= res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op4027(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._overflow = res & (uint)src;
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._notZero |= res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op4040(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._overflow = (res & (uint)src) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero |= res & 0xFFFF;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op4050(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._overflow = (res & (uint)src) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero |= res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op4058(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._overflow = (res & (uint)src) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero |= res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op4060(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._overflow = (res & (uint)src) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero |= res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op4068(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._overflow = (res & (uint)src) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero |= res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op4070(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._overflow = (res & (uint)src) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero |= res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op4078(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._overflow = (res & (uint)src) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero |= res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op4079(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._overflow = (res & (uint)src) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero |= res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op405F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._overflow = (res & (uint)src) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero |= res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op4067(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._overflow = (res & (uint)src) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero |= res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op4080(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (uint)cpu._data[(opcode >> 0) & 7];
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._notZero |= res;
                cpu._overflow = (res & (uint)src) >> 24;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op4090(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._notZero |= res;
                cpu._overflow = (res & (uint)src) >> 24;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op4098(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._notZero |= res;
                cpu._overflow = (res & (uint)src) >> 24;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op40A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._notZero |= res;
                cpu._overflow = (res & (uint)src) >> 24;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op40A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._notZero |= res;
                cpu._overflow = (res & (uint)src) >> 24;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op40B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._notZero |= res;
                cpu._overflow = (res & (uint)src) >> 24;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op40B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._notZero |= res;
                cpu._overflow = (res & (uint)src) >> 24;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op40B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._notZero |= res;
                cpu._overflow = (res & (uint)src) >> 24;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op409F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._notZero |= res;
                cpu._overflow = (res & (uint)src) >> 24;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEGX
    private static OpcodeExit Op40A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src - ((cpu._extend >> 8) & 1);
                cpu._notZero |= res;
                cpu._overflow = (res & (uint)src) >> 24;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op4200(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op4210(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op4218(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op4220(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op4228(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op4230(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op4238(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op4239(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op421F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op4227(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op4240(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op4250(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op4258(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op4260(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op4268(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op4270(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op4278(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op4279(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op425F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op4267(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op4280(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op4290(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op4298(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 4;
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op42A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 4;
                cpu._address[(opcode >> 0) & 7] = adr;
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op42A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op42B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op42B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op42B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op429F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CLR
    private static OpcodeExit Op42A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                res = 0;
                cpu._negative = cpu._notZero = cpu._overflow = cpu._carry = 0;
                cpu.PreIo(cycles);
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op4400(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 0) & 7];
                res = 0u - src;
                cpu._overflow = res & (uint)src;
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op4410(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._overflow = res & (uint)src;
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op4418(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._overflow = res & (uint)src;
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op4420(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._overflow = res & (uint)src;
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op4428(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._overflow = res & (uint)src;
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op4430(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._overflow = res & (uint)src;
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op4438(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._overflow = res & (uint)src;
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op4439(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._overflow = res & (uint)src;
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op441F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._overflow = res & (uint)src;
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op4427(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._overflow = res & (uint)src;
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op4440(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                res = 0u - src;
                cpu._overflow = (res & (uint)src) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op4450(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._overflow = (res & (uint)src) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op4458(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._overflow = (res & (uint)src) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op4460(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._overflow = (res & (uint)src) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op4468(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._overflow = (res & (uint)src) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op4470(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._overflow = (res & (uint)src) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op4478(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._overflow = (res & (uint)src) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op4479(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._overflow = (res & (uint)src) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op445F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._overflow = (res & (uint)src) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op4467(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._overflow = (res & (uint)src) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op4480(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (uint)cpu._data[(opcode >> 0) & 7];
                res = 0u - src;
                cpu._notZero = res;
                cpu._overflow = (res & (uint)src) >> 24;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op4490(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._notZero = res;
                cpu._overflow = (res & (uint)src) >> 24;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op4498(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._notZero = res;
                cpu._overflow = (res & (uint)src) >> 24;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op44A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._notZero = res;
                cpu._overflow = (res & (uint)src) >> 24;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op44A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._notZero = res;
                cpu._overflow = (res & (uint)src) >> 24;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op44B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._notZero = res;
                cpu._overflow = (res & (uint)src) >> 24;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op44B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._notZero = res;
                cpu._overflow = (res & (uint)src) >> 24;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op44B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._notZero = res;
                cpu._overflow = (res & (uint)src) >> 24;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op449F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._notZero = res;
                cpu._overflow = (res & (uint)src) >> 24;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NEG
    private static OpcodeExit Op44A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = 0u - src;
                cpu._notZero = res;
                cpu._overflow = (res & (uint)src) >> 24;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._negative = res >> 24;
                cpu.WriteLongFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NOT
    private static OpcodeExit Op4600(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 0) & 7];
                res = ~(uint)src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._negative = res;
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NOT
    private static OpcodeExit Op4610(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._negative = res;
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NOT
    private static OpcodeExit Op4618(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._negative = res;
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NOT
    private static OpcodeExit Op4620(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._negative = res;
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NOT
    private static OpcodeExit Op4628(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._negative = res;
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NOT
    private static OpcodeExit Op4630(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._negative = res;
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NOT
    private static OpcodeExit Op4638(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._negative = res;
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NOT
    private static OpcodeExit Op4639(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._negative = res;
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NOT
    private static OpcodeExit Op461F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._negative = res;
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NOT
    private static OpcodeExit Op4627(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._negative = res;
                cpu._notZero = res & 0xFF;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NOT
    private static OpcodeExit Op4640(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                res = ~(uint)src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res & 0xFFFF;
                cpu._negative = res >> 8;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NOT
    private static OpcodeExit Op4650(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res & 0xFFFF;
                cpu._negative = res >> 8;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NOT
    private static OpcodeExit Op4658(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res & 0xFFFF;
                cpu._negative = res >> 8;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NOT
    private static OpcodeExit Op4660(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res & 0xFFFF;
                cpu._negative = res >> 8;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NOT
    private static OpcodeExit Op4668(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res & 0xFFFF;
                cpu._negative = res >> 8;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NOT
    private static OpcodeExit Op4670(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res & 0xFFFF;
                cpu._negative = res >> 8;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NOT
    private static OpcodeExit Op4678(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res & 0xFFFF;
                cpu._negative = res >> 8;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NOT
    private static OpcodeExit Op4679(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res & 0xFFFF;
                cpu._negative = res >> 8;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NOT
    private static OpcodeExit Op465F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res & 0xFFFF;
                cpu._negative = res >> 8;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NOT
    private static OpcodeExit Op4667(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res & 0xFFFF;
                cpu._negative = res >> 8;
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NOT
    private static OpcodeExit Op4680(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (uint)cpu._data[(opcode >> 0) & 7];
                res = ~(uint)src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NOT
    private static OpcodeExit Op4690(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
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

    // NOT
    private static OpcodeExit Op4698(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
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

    // NOT
    private static OpcodeExit Op46A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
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

    // NOT
    private static OpcodeExit Op46A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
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

    // NOT
    private static OpcodeExit Op46B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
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

    // NOT
    private static OpcodeExit Op46B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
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

    // NOT
    private static OpcodeExit Op46B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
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

    // NOT
    private static OpcodeExit Op469F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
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

    // NOT
    private static OpcodeExit Op46A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = ~(uint)src;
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

    // MOVESRa
    private static OpcodeExit Op40C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = cpu.GetStatusRegisterBits();
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVESRa
    private static OpcodeExit Op40D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.GetStatusRegisterBits();
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVESRa
    private static OpcodeExit Op40D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.GetStatusRegisterBits();
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVESRa
    private static OpcodeExit Op40E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.GetStatusRegisterBits();
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVESRa
    private static OpcodeExit Op40E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.GetStatusRegisterBits();
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVESRa
    private static OpcodeExit Op40F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.GetStatusRegisterBits();
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVESRa
    private static OpcodeExit Op40F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.GetStatusRegisterBits();
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVESRa
    private static OpcodeExit Op40F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.GetStatusRegisterBits();
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVESRa
    private static OpcodeExit Op40DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.GetStatusRegisterBits();
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVESRa
    private static OpcodeExit Op40E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.GetStatusRegisterBits();
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                cpu.WriteWordFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEaCCR
    private static OpcodeExit Op44C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = (ushort)cpu._data[(opcode >> 0) & 7];
                cpu.SetConditionCodes(res);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEaCCR
    private static OpcodeExit Op44D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadWordFast(adr);
                cpu.SetConditionCodes(res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEaCCR
    private static OpcodeExit Op44D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.SetConditionCodes(res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEaCCR
    private static OpcodeExit Op44E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.SetConditionCodes(res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEaCCR
    private static OpcodeExit Op44E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.SetConditionCodes(res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEaCCR
    private static OpcodeExit Op44F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.SetConditionCodes(res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEaCCR
    private static OpcodeExit Op44F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.SetConditionCodes(res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEaCCR
    private static OpcodeExit Op44F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.SetConditionCodes(res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEaCCR
    private static OpcodeExit Op44FA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.SetConditionCodes(res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEaCCR
    private static OpcodeExit Op44FB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.SetConditionCodes(res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEaCCR
    private static OpcodeExit Op44FC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = cpu.FetchWord(pc);
                pc += 2;
                cpu.SetConditionCodes(res);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEaCCR
    private static OpcodeExit Op44DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.SetConditionCodes(res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEaCCR
    private static OpcodeExit Op44E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.SetConditionCodes(res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEaSR
    private static OpcodeExit Op46C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if (cpu._supervisor != 0)
                {
                    res = (ushort)cpu._data[(opcode >> 0) & 7];
                    cpu.SetStatusRegisterBits(res);
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._address[7];
                        cpu._address[7] = cpu._usp;
                        cpu._usp = res;
                    }
                }
                else
                {
                    res = cpu._usp;
                    cpu._usp = cpu._address[7];
                    cpu._address[7] = res;
                    res = PrivilegeViolationException;
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
            }
            cpu.PostIo(ref cycles);
            cycles -= 12;
            return OpcodeExit.End;
        }
    }

    // MOVEaSR
    private static OpcodeExit Op46D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                if (cpu._supervisor != 0)
                {
                    adr = cpu._address[(opcode >> 0) & 7];
                    cpu.PreIo(cycles);
                    res = cpu.ReadWordFast(adr);
                    cpu.SetStatusRegisterBits(res);
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._address[7];
                        cpu._address[7] = cpu._usp;
                        cpu._usp = res;
                    }
                }
                else
                {
                    res = cpu._usp;
                    cpu._usp = cpu._address[7];
                    cpu._address[7] = res;
                    res = PrivilegeViolationException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
            }
            cpu.PostIo(ref cycles);
            cycles -= 16;
            return OpcodeExit.End;
        }
    }

    // MOVEaSR
    private static OpcodeExit Op46D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                if (cpu._supervisor != 0)
                {
                    adr = cpu._address[(opcode >> 0) & 7];
                    cpu._address[(opcode >> 0) & 7] += 2;
                    cpu.PreIo(cycles);
                    res = cpu.ReadWordFast(adr);
                    cpu.SetStatusRegisterBits(res);
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._address[7];
                        cpu._address[7] = cpu._usp;
                        cpu._usp = res;
                    }
                }
                else
                {
                    res = cpu._usp;
                    cpu._usp = cpu._address[7];
                    cpu._address[7] = res;
                    res = PrivilegeViolationException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
            }
            cpu.PostIo(ref cycles);
            cycles -= 16;
            return OpcodeExit.End;
        }
    }

    // MOVEaSR
    private static OpcodeExit Op46E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                if (cpu._supervisor != 0)
                {
                    adr = cpu._address[(opcode >> 0) & 7] - 2;
                    cpu._address[(opcode >> 0) & 7] = adr;
                    cpu.PreIo(cycles);
                    res = cpu.ReadWordFast(adr);
                    cpu.SetStatusRegisterBits(res);
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._address[7];
                        cpu._address[7] = cpu._usp;
                        cpu._usp = res;
                    }
                }
                else
                {
                    res = cpu._usp;
                    cpu._usp = cpu._address[7];
                    cpu._address[7] = res;
                    res = PrivilegeViolationException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
            }
            cpu.PostIo(ref cycles);
            cycles -= 18;
            return OpcodeExit.End;
        }
    }

    // MOVEaSR
    private static OpcodeExit Op46E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                if (cpu._supervisor != 0)
                {
                    adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                    pc += 2;
                    cpu.PreIo(cycles);
                    res = cpu.ReadWordFast(adr);
                    cpu.SetStatusRegisterBits(res);
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._address[7];
                        cpu._address[7] = cpu._usp;
                        cpu._usp = res;
                    }
                }
                else
                {
                    res = cpu._usp;
                    cpu._usp = cpu._address[7];
                    cpu._address[7] = res;
                    res = PrivilegeViolationException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
            }
            cpu.PostIo(ref cycles);
            cycles -= 20;
            return OpcodeExit.End;
        }
    }

    // MOVEaSR
    private static OpcodeExit Op46F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                if (cpu._supervisor != 0)
                {
                    adr = cpu._address[(opcode >> 0) & 7];
                    cpu.DecodeExtensionWord(ref pc, ref adr);
                    cpu.PreIo(cycles);
                    res = cpu.ReadWordFast(adr);
                    cpu.SetStatusRegisterBits(res);
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._address[7];
                        cpu._address[7] = cpu._usp;
                        cpu._usp = res;
                    }
                }
                else
                {
                    res = cpu._usp;
                    cpu._usp = cpu._address[7];
                    cpu._address[7] = res;
                    res = PrivilegeViolationException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
            }
            cpu.PostIo(ref cycles);
            cycles -= 22;
            return OpcodeExit.End;
        }
    }

    // MOVEaSR
    private static OpcodeExit Op46F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                if (cpu._supervisor != 0)
                {
                    adr = (uint)(int)(short)cpu.FetchWord(pc);
                    pc += 2;
                    cpu.PreIo(cycles);
                    res = cpu.ReadWordFast(adr);
                    cpu.SetStatusRegisterBits(res);
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._address[7];
                        cpu._address[7] = cpu._usp;
                        cpu._usp = res;
                    }
                }
                else
                {
                    res = cpu._usp;
                    cpu._usp = cpu._address[7];
                    cpu._address[7] = res;
                    res = PrivilegeViolationException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
            }
            cpu.PostIo(ref cycles);
            cycles -= 20;
            return OpcodeExit.End;
        }
    }

    // MOVEaSR
    private static OpcodeExit Op46F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                if (cpu._supervisor != 0)
                {
                    adr = (uint)cpu.FetchLong(pc);
                    pc += 4;
                    cpu.PreIo(cycles);
                    res = cpu.ReadWordFast(adr);
                    cpu.SetStatusRegisterBits(res);
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._address[7];
                        cpu._address[7] = cpu._usp;
                        cpu._usp = res;
                    }
                }
                else
                {
                    res = cpu._usp;
                    cpu._usp = cpu._address[7];
                    cpu._address[7] = res;
                    res = PrivilegeViolationException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
            }
            cpu.PostIo(ref cycles);
            cycles -= 24;
            return OpcodeExit.End;
        }
    }

    // MOVEaSR
    private static OpcodeExit Op46FA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                if (cpu._supervisor != 0)
                {
                    adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                    pc += 2;
                    cpu.PreIo(cycles);
                    res = cpu.ReadWordFast(adr);
                    cpu.SetStatusRegisterBits(res);
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._address[7];
                        cpu._address[7] = cpu._usp;
                        cpu._usp = res;
                    }
                }
                else
                {
                    res = cpu._usp;
                    cpu._usp = cpu._address[7];
                    cpu._address[7] = res;
                    res = PrivilegeViolationException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
            }
            cpu.PostIo(ref cycles);
            cycles -= 20;
            return OpcodeExit.End;
        }
    }

    // MOVEaSR
    private static OpcodeExit Op46FB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                if (cpu._supervisor != 0)
                {
                    adr = (uint)(pc - cpu._basePc.Bias);
                    cpu.DecodeExtensionWord(ref pc, ref adr);
                    cpu.PreIo(cycles);
                    res = cpu.ReadWordFast(adr);
                    cpu.SetStatusRegisterBits(res);
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._address[7];
                        cpu._address[7] = cpu._usp;
                        cpu._usp = res;
                    }
                }
                else
                {
                    res = cpu._usp;
                    cpu._usp = cpu._address[7];
                    cpu._address[7] = res;
                    res = PrivilegeViolationException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
            }
            cpu.PostIo(ref cycles);
            cycles -= 22;
            return OpcodeExit.End;
        }
    }

    // MOVEaSR
    private static OpcodeExit Op46FC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if (cpu._supervisor != 0)
                {
                    res = cpu.FetchWord(pc);
                    pc += 2;
                    cpu.SetStatusRegisterBits(res);
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._address[7];
                        cpu._address[7] = cpu._usp;
                        cpu._usp = res;
                    }
                }
                else
                {
                    res = cpu._usp;
                    cpu._usp = cpu._address[7];
                    cpu._address[7] = res;
                    res = PrivilegeViolationException;
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
            }
            cpu.PostIo(ref cycles);
            cycles -= 16;
            return OpcodeExit.End;
        }
    }

    // MOVEaSR
    private static OpcodeExit Op46DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                if (cpu._supervisor != 0)
                {
                    adr = cpu._address[7];
                    cpu._address[7] += 2;
                    cpu.PreIo(cycles);
                    res = cpu.ReadWordFast(adr);
                    cpu.SetStatusRegisterBits(res);
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._address[7];
                        cpu._address[7] = cpu._usp;
                        cpu._usp = res;
                    }
                }
                else
                {
                    res = cpu._usp;
                    cpu._usp = cpu._address[7];
                    cpu._address[7] = res;
                    res = PrivilegeViolationException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
            }
            cpu.PostIo(ref cycles);
            cycles -= 16;
            return OpcodeExit.End;
        }
    }

    // MOVEaSR
    private static OpcodeExit Op46E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                if (cpu._supervisor != 0)
                {
                    adr = cpu._address[7] - 2;
                    cpu._address[7] = adr;
                    cpu.PreIo(cycles);
                    res = cpu.ReadWordFast(adr);
                    cpu.SetStatusRegisterBits(res);
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._address[7];
                        cpu._address[7] = cpu._usp;
                        cpu._usp = res;
                    }
                }
                else
                {
                    res = cpu._usp;
                    cpu._usp = cpu._address[7];
                    cpu._address[7] = res;
                    res = PrivilegeViolationException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
            }
            cpu.PostIo(ref cycles);
            cycles -= 18;
            return OpcodeExit.End;
        }
    }

    // NBCD
    private static OpcodeExit Op4800(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = (byte)cpu._data[(opcode >> 0) & 7];
                res = 0x9a - res - ((cpu._extend >> ExtendShift) & 1);

                if (res != 0x9a)
                {
                    if ((res & 0x0f) == 0xa) res = (res & 0xf0) + 0x10;
                    res &= 0xFF;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                    cpu._notZero |= res;
                    cpu._extend = cpu._carry = Carry;
                }
                else cpu._extend = cpu._carry = 0;
                cpu._negative = res;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NBCD
    private static OpcodeExit Op4810(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                res = 0x9a - res - ((cpu._extend >> ExtendShift) & 1);

                if (res != 0x9a)
                {
                    if ((res & 0x0f) == 0xa) res = (res & 0xf0) + 0x10;
                    res &= 0xFF;
                    cpu.WriteByteFast(adr, res);
                    cpu._notZero |= res;
                    cpu._extend = cpu._carry = Carry;
                }
                else cpu._extend = cpu._carry = 0;
                cpu._negative = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NBCD
    private static OpcodeExit Op4818(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                res = 0x9a - res - ((cpu._extend >> ExtendShift) & 1);

                if (res != 0x9a)
                {
                    if ((res & 0x0f) == 0xa) res = (res & 0xf0) + 0x10;
                    res &= 0xFF;
                    cpu.WriteByteFast(adr, res);
                    cpu._notZero |= res;
                    cpu._extend = cpu._carry = Carry;
                }
                else cpu._extend = cpu._carry = 0;
                cpu._negative = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NBCD
    private static OpcodeExit Op4820(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                res = 0x9a - res - ((cpu._extend >> ExtendShift) & 1);

                if (res != 0x9a)
                {
                    if ((res & 0x0f) == 0xa) res = (res & 0xf0) + 0x10;
                    res &= 0xFF;
                    cpu.WriteByteFast(adr, res);
                    cpu._notZero |= res;
                    cpu._extend = cpu._carry = Carry;
                }
                else cpu._extend = cpu._carry = 0;
                cpu._negative = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NBCD
    private static OpcodeExit Op4828(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                res = 0x9a - res - ((cpu._extend >> ExtendShift) & 1);

                if (res != 0x9a)
                {
                    if ((res & 0x0f) == 0xa) res = (res & 0xf0) + 0x10;
                    res &= 0xFF;
                    cpu.WriteByteFast(adr, res);
                    cpu._notZero |= res;
                    cpu._extend = cpu._carry = Carry;
                }
                else cpu._extend = cpu._carry = 0;
                cpu._negative = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NBCD
    private static OpcodeExit Op4830(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                res = 0x9a - res - ((cpu._extend >> ExtendShift) & 1);

                if (res != 0x9a)
                {
                    if ((res & 0x0f) == 0xa) res = (res & 0xf0) + 0x10;
                    res &= 0xFF;
                    cpu.WriteByteFast(adr, res);
                    cpu._notZero |= res;
                    cpu._extend = cpu._carry = Carry;
                }
                else cpu._extend = cpu._carry = 0;
                cpu._negative = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NBCD
    private static OpcodeExit Op4838(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                res = 0x9a - res - ((cpu._extend >> ExtendShift) & 1);

                if (res != 0x9a)
                {
                    if ((res & 0x0f) == 0xa) res = (res & 0xf0) + 0x10;
                    res &= 0xFF;
                    cpu.WriteByteFast(adr, res);
                    cpu._notZero |= res;
                    cpu._extend = cpu._carry = Carry;
                }
                else cpu._extend = cpu._carry = 0;
                cpu._negative = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NBCD
    private static OpcodeExit Op4839(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                res = 0x9a - res - ((cpu._extend >> ExtendShift) & 1);

                if (res != 0x9a)
                {
                    if ((res & 0x0f) == 0xa) res = (res & 0xf0) + 0x10;
                    res &= 0xFF;
                    cpu.WriteByteFast(adr, res);
                    cpu._notZero |= res;
                    cpu._extend = cpu._carry = Carry;
                }
                else cpu._extend = cpu._carry = 0;
                cpu._negative = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NBCD
    private static OpcodeExit Op481F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                res = 0x9a - res - ((cpu._extend >> ExtendShift) & 1);

                if (res != 0x9a)
                {
                    if ((res & 0x0f) == 0xa) res = (res & 0xf0) + 0x10;
                    res &= 0xFF;
                    cpu.WriteByteFast(adr, res);
                    cpu._notZero |= res;
                    cpu._extend = cpu._carry = Carry;
                }
                else cpu._extend = cpu._carry = 0;
                cpu._negative = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NBCD
    private static OpcodeExit Op4827(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                res = 0x9a - res - ((cpu._extend >> ExtendShift) & 1);

                if (res != 0x9a)
                {
                    if ((res & 0x0f) == 0xa) res = (res & 0xf0) + 0x10;
                    res &= 0xFF;
                    cpu.WriteByteFast(adr, res);
                    cpu._notZero |= res;
                    cpu._extend = cpu._carry = Carry;
                }
                else cpu._extend = cpu._carry = 0;
                cpu._negative = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // PEA
    private static OpcodeExit Op4850(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                cpu.PushLongFast(adr);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // PEA
    private static OpcodeExit Op4868(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.PushLongFast(adr);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // PEA
    private static OpcodeExit Op4870(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                cpu.PushLongFast(adr);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // PEA
    private static OpcodeExit Op4878(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.PushLongFast(adr);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // PEA
    private static OpcodeExit Op4879(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                cpu.PushLongFast(adr);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // PEA
    private static OpcodeExit Op487A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.PushLongFast(adr);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // PEA
    private static OpcodeExit Op487B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                cpu.PushLongFast(adr);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SWAP
    private static OpcodeExit Op4840(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = (uint)cpu._data[(opcode >> 0) & 7];
                res = (res >> 16) | (res << 16);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMRa
    private static OpcodeExit Op4890(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7];
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.WriteWordFast(adr, (ushort)cpu.ReadMovemRegister(src));
                        adr += 2;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMRa
    private static OpcodeExit Op48A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7];
                src = 15;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        adr -= 2;
                        cpu.WriteWordFast(adr, (ushort)cpu.ReadMovemRegister(src));
                    }
                    src -= 1;
                } while ((res >>= 1) != 0);
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PostIo(ref cycles);
                cycles -= (int)(((uint)dst - adr) * 2);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMRa
    private static OpcodeExit Op48A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.WriteWordFast(adr, (ushort)cpu.ReadMovemRegister(src));
                        adr += 2;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMRa
    private static OpcodeExit Op48B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.WriteWordFast(adr, (ushort)cpu.ReadMovemRegister(src));
                        adr += 2;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMRa
    private static OpcodeExit Op48B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.WriteWordFast(adr, (ushort)cpu.ReadMovemRegister(src));
                        adr += 2;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMRa
    private static OpcodeExit Op48B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.WriteWordFast(adr, (ushort)cpu.ReadMovemRegister(src));
                        adr += 2;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMRa
    private static OpcodeExit Op48A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[7];
                src = 15;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        adr -= 2;
                        cpu.WriteWordFast(adr, (ushort)cpu.ReadMovemRegister(src));
                    }
                    src -= 1;
                } while ((res >>= 1) != 0);
                cpu._address[7] = adr;
                cpu.PostIo(ref cycles);
                cycles -= (int)(((uint)dst - adr) * 2);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMRa
    private static OpcodeExit Op48D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7];
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.WriteLongFast(adr, cpu.ReadMovemRegister(src));
                        adr += 4;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMRa
    private static OpcodeExit Op48E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7];
                src = 15;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        adr -= 4;
                        cpu.WriteLongDecrementFast(adr, cpu.ReadMovemRegister(src));
                    }
                    src -= 1;
                } while ((res >>= 1) != 0);
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PostIo(ref cycles);
                cycles -= (int)(((uint)dst - adr) * 2);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMRa
    private static OpcodeExit Op48E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.WriteLongFast(adr, cpu.ReadMovemRegister(src));
                        adr += 4;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMRa
    private static OpcodeExit Op48F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.WriteLongFast(adr, cpu.ReadMovemRegister(src));
                        adr += 4;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMRa
    private static OpcodeExit Op48F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.WriteLongFast(adr, cpu.ReadMovemRegister(src));
                        adr += 4;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMRa
    private static OpcodeExit Op48F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.WriteLongFast(adr, cpu.ReadMovemRegister(src));
                        adr += 4;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 32) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMRa
    private static OpcodeExit Op48E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[7];
                src = 15;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        adr -= 4;
                        cpu.WriteLongDecrementFast(adr, cpu.ReadMovemRegister(src));
                    }
                    src -= 1;
                } while ((res >>= 1) != 0);
                cpu._address[7] = adr;
                cpu.PostIo(ref cycles);
                cycles -= (int)(((uint)dst - adr) * 2);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EXT
    private static OpcodeExit Op4880(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = (uint)(int)(sbyte)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EXT
    private static OpcodeExit Op48C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = (uint)(int)(short)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4A00(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = (byte)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4A10(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4A18(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4A20(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4A28(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4A30(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4A38(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4A39(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4A1F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4A27(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4A40(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4A50(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4A58(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4A60(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4A68(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4A70(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4A78(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4A79(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4A5F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4A67(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4A80(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4A90(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4A98(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4AA0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4AA8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4AB0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4AB8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4AB9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4A9F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TST
    private static OpcodeExit Op4AA7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TAS
    private static OpcodeExit Op4AC0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = (byte)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                res |= 0x80;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TAS
    private static OpcodeExit Op4AD0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                res |= 0x80;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TAS
    private static OpcodeExit Op4AD8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                res |= 0x80;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TAS
    private static OpcodeExit Op4AE0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                res |= 0x80;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TAS
    private static OpcodeExit Op4AE8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                res |= 0x80;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TAS
    private static OpcodeExit Op4AF0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                res |= 0x80;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TAS
    private static OpcodeExit Op4AF8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                res |= 0x80;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TAS
    private static OpcodeExit Op4AF9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                res |= 0x80;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TAS
    private static OpcodeExit Op4ADF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                res |= 0x80;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TAS
    private static OpcodeExit Op4AE7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                res |= 0x80;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ILLEGAL
    private static OpcodeExit Op4AFC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if ((cpu._supervisor == 0))
                {
                    res = cpu._usp;
                    cpu._usp = cpu._address[7];
                    cpu._address[7] = res;
                }
                res = IllegalInstructionException;
                cycles -= ExceptionCycles[(int)res];
                cpu.PreIo(cycles);
                cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                cpu.PushWordFast(cpu.GetStatusRegisterBits());
                cpu._supervisor = Supervisor;
                pc = cpu.ReadLongFast(res * 4);
                cpu.SetExecutionProgramCounter(ref pc, pc);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMaR
    private static OpcodeExit Op4C90(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7];
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.StoreMovemRegister(src, (uint)cpu.ReadSignedWordFast(adr));
                        adr += 2;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMaR
    private static OpcodeExit Op4C98(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7];
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.StoreMovemRegister(src, (uint)cpu.ReadSignedWordFast(adr));
                        adr += 2;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMaR
    private static OpcodeExit Op4CA8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.StoreMovemRegister(src, (uint)cpu.ReadSignedWordFast(adr));
                        adr += 2;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMaR
    private static OpcodeExit Op4CB0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.StoreMovemRegister(src, (uint)cpu.ReadSignedWordFast(adr));
                        adr += 2;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMaR
    private static OpcodeExit Op4CB8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.StoreMovemRegister(src, (uint)cpu.ReadSignedWordFast(adr));
                        adr += 2;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMaR
    private static OpcodeExit Op4CB9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.StoreMovemRegister(src, (uint)cpu.ReadSignedWordFast(adr));
                        adr += 2;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 32) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMaR
    private static OpcodeExit Op4CBA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.StoreMovemRegister(src, (uint)cpu.ReadSignedWordFast(adr));
                        adr += 2;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMaR
    private static OpcodeExit Op4CBB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.StoreMovemRegister(src, (uint)cpu.ReadSignedWordFast(adr));
                        adr += 2;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMaR
    private static OpcodeExit Op4C9F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[7];
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.StoreMovemRegister(src, (uint)cpu.ReadSignedWordFast(adr));
                        adr += 2;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu._address[7] = adr;
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMaR
    private static OpcodeExit Op4CD0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7];
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.StoreMovemRegister(src, cpu.ReadLongFast(adr));
                        adr += 4;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMaR
    private static OpcodeExit Op4CD8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7];
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.StoreMovemRegister(src, cpu.ReadLongFast(adr));
                        adr += 4;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMaR
    private static OpcodeExit Op4CE8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.StoreMovemRegister(src, cpu.ReadLongFast(adr));
                        adr += 4;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMaR
    private static OpcodeExit Op4CF0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.StoreMovemRegister(src, cpu.ReadLongFast(adr));
                        adr += 4;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 32) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMaR
    private static OpcodeExit Op4CF8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.StoreMovemRegister(src, cpu.ReadLongFast(adr));
                        adr += 4;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMaR
    private static OpcodeExit Op4CF9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.StoreMovemRegister(src, cpu.ReadLongFast(adr));
                        adr += 4;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 36) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMaR
    private static OpcodeExit Op4CFA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.StoreMovemRegister(src, cpu.ReadLongFast(adr));
                        adr += 4;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMaR
    private static OpcodeExit Op4CFB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.StoreMovemRegister(src, cpu.ReadLongFast(adr));
                        adr += 4;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 32) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEMaR
    private static OpcodeExit Op4CDF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                res = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[7];
                src = 0;
                dst = adr;
                cpu.PreIo(cycles);
                do
                {
                    if ((res & 1) != 0)
                    {
                        cpu.StoreMovemRegister(src, cpu.ReadLongFast(adr));
                        adr += 4;
                    }
                    src += 1;
                } while ((res >>= 1) != 0);
                cpu._address[7] = adr;
                cpu.PostIo(ref cycles);
                cycles -= (int)((adr - (uint)dst) * 2);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TRAP
    private static OpcodeExit Op4E40(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if ((cpu._supervisor == 0))
                {
                    res = cpu._usp;
                    cpu._usp = cpu._address[7];
                    cpu._address[7] = res;
                }
                res = (uint)(TrapBaseException + (opcode & 0xF));
                cycles -= ExceptionCycles[(int)res];
                cpu.PreIo(cycles);
                cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                cpu.PushWordFast(cpu.GetStatusRegisterBits());
                cpu._supervisor = Supervisor;
                pc = cpu.ReadLongFast(res * 4);
                cpu.SetExecutionProgramCounter(ref pc, pc);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LINK
    private static OpcodeExit Op4E50(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = (uint)cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                cpu.PushLongFast(res);
                res = cpu._address[7];
                cpu._address[(opcode >> 0) & 7] = res;
                cpu._address[7] += (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LINKA7
    private static OpcodeExit Op4E57(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                cpu._address[7] -= 4;
                cpu.PreIo(cycles);
                cpu.WriteLongDecrementFast(cpu._address[7], cpu._address[7]);
                cpu._address[7] += (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ULNK
    private static OpcodeExit Op4E58(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (uint)cpu._address[(opcode >> 0) & 7];
                cpu._address[7] = (uint)src + 4;
                cpu.PreIo(cycles);
                res = cpu.ReadLongFast((uint)src);
                cpu._address[(opcode >> 0) & 7] = res;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ULNKA7
    private static OpcodeExit Op4E5F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                cpu.PreIo(cycles);
                cpu._address[7] = cpu.ReadLongFast(cpu._address[7]);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEAUSP
    private static OpcodeExit Op4E60(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if ((cpu._supervisor == 0))
                {
                    res = cpu._usp;
                    cpu._usp = cpu._address[7];
                    cpu._address[7] = res;
                    res = PrivilegeViolationException;
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = (uint)cpu._address[(opcode >> 0) & 7];
                cpu._usp = res;
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEUSPA
    private static OpcodeExit Op4E68(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if ((cpu._supervisor == 0))
                {
                    res = cpu._usp;
                    cpu._usp = cpu._address[7];
                    cpu._address[7] = res;
                    res = PrivilegeViolationException;
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = cpu._usp;
                cpu._address[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // RESET
    private static OpcodeExit Op4E70(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if ((cpu._supervisor == 0))
                {
                    res = cpu._usp;
                    cpu._usp = cpu._address[7];
                    cpu._address[7] = res;
                    res = PrivilegeViolationException;
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
                }
                cpu.PreIo(cycles);
                cpu._resetCallback();
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 132) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // NOP
    private static OpcodeExit Op4E71(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // STOP
    private static OpcodeExit Op4E72(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if ((cpu._supervisor == 0))
                {
                    pc += 2;
                    res = cpu._usp;
                    cpu._usp = cpu._address[7];
                    cpu._address[7] = res;
                    res = PrivilegeViolationException;
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = cpu.FetchWord(pc) & StatusRegisterMask;
                pc += 2;
                cpu.SetStatusRegisterBits(res);
                if ((cpu._supervisor == 0))
                {
                    res = cpu._address[7];
                    cpu._address[7] = cpu._usp;
                    cpu._usp = res;
                }
                cpu._status |= Halted;
                cycles = 0;
            }
            cycles -= 4;
            return OpcodeExit.End;
        }
    }

    // RTE
    private static OpcodeExit Op4E73(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if ((cpu._supervisor == 0))
                {
                    res = cpu._usp;
                    cpu._usp = cpu._address[7];
                    cpu._address[7] = res;
                    res = PrivilegeViolationException;
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
                }
                cpu.PreIo(cycles);
                res = cpu.PopWordFast();
                cpu.SetStatusRegisterBits(res);
                res = cpu.PopLongFast();
                cpu.SetExecutionProgramCounter(ref pc, res);
                if ((cpu._supervisor == 0))
                {
                    res = cpu._address[7];
                    cpu._address[7] = cpu._usp;
                    cpu._usp = res;
                }
            }
            cpu.PostIo(ref cycles);
            cycles -= 20;
            return OpcodeExit.End;
        }
    }

    // RTS
    private static OpcodeExit Op4E75(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                cpu.PreIo(cycles);
                res = cpu.PopLongFast();
                cpu.SetExecutionProgramCounter(ref pc, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // TRAPV
    private static OpcodeExit Op4E76(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if ((cpu._overflow & 0x80) != 0)
                {
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = TrapOverflowException;
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // RTR
    private static OpcodeExit Op4E77(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                cpu.PreIo(cycles);
                res = cpu.PopWordFast();
                cpu.SetConditionCodes(res);
                res = cpu.PopLongFast();
                cpu.SetExecutionProgramCounter(ref pc, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // JSR
    private static OpcodeExit Op4E90(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                cpu.SetExecutionProgramCounter(ref pc, adr);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // JSR
    private static OpcodeExit Op4EA8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                cpu.SetExecutionProgramCounter(ref pc, adr);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // JSR
    private static OpcodeExit Op4EB0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                cpu.SetExecutionProgramCounter(ref pc, adr);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // JSR
    private static OpcodeExit Op4EB8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                cpu.SetExecutionProgramCounter(ref pc, adr);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // JSR
    private static OpcodeExit Op4EB9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                cpu.SetExecutionProgramCounter(ref pc, adr);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // JSR
    private static OpcodeExit Op4EBA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                cpu.SetExecutionProgramCounter(ref pc, adr);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // JSR
    private static OpcodeExit Op4EBB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                cpu.SetExecutionProgramCounter(ref pc, adr);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // JMP
    private static OpcodeExit Op4ED0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.SetExecutionProgramCounter(ref pc, adr);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // JMP
    private static OpcodeExit Op4EE8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.SetExecutionProgramCounter(ref pc, adr);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // JMP
    private static OpcodeExit Op4EF0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.SetExecutionProgramCounter(ref pc, adr);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // JMP
    private static OpcodeExit Op4EF8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.SetExecutionProgramCounter(ref pc, adr);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // JMP
    private static OpcodeExit Op4EF9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.SetExecutionProgramCounter(ref pc, adr);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // JMP
    private static OpcodeExit Op4EFA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.SetExecutionProgramCounter(ref pc, adr);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // JMP
    private static OpcodeExit Op4EFB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.SetExecutionProgramCounter(ref pc, adr);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CHK
    private static OpcodeExit Op4180(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (ushort)cpu._data[(opcode >> 0) & 7];
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                if (((int)res < 0) || (res > src))
                {
                    cpu._negative = res >> 8;
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = CheckException;
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CHK
    private static OpcodeExit Op4190(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (((int)res < 0) || (res > src))
                {
                    cpu._negative = res >> 8;
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = CheckException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CHK
    private static OpcodeExit Op4198(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (((int)res < 0) || (res > src))
                {
                    cpu._negative = res >> 8;
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = CheckException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CHK
    private static OpcodeExit Op41A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (((int)res < 0) || (res > src))
                {
                    cpu._negative = res >> 8;
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = CheckException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CHK
    private static OpcodeExit Op41A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (((int)res < 0) || (res > src))
                {
                    cpu._negative = res >> 8;
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = CheckException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CHK
    private static OpcodeExit Op41B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (((int)res < 0) || (res > src))
                {
                    cpu._negative = res >> 8;
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = CheckException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CHK
    private static OpcodeExit Op41B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (((int)res < 0) || (res > src))
                {
                    cpu._negative = res >> 8;
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = CheckException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CHK
    private static OpcodeExit Op41B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (((int)res < 0) || (res > src))
                {
                    cpu._negative = res >> 8;
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = CheckException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CHK
    private static OpcodeExit Op41BA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (((int)res < 0) || (res > src))
                {
                    cpu._negative = res >> 8;
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = CheckException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CHK
    private static OpcodeExit Op41BB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (((int)res < 0) || (res > src))
                {
                    cpu._negative = res >> 8;
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = CheckException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CHK
    private static OpcodeExit Op41BC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
                res = (ushort)cpu._data[(opcode >> 9) & 7];
                if (((int)res < 0) || (res > src))
                {
                    cpu._negative = res >> 8;
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = CheckException;
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CHK
    private static OpcodeExit Op419F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (((int)res < 0) || (res > src))
                {
                    cpu._negative = res >> 8;
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = CheckException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CHK
    private static OpcodeExit Op41A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                if (((int)res < 0) || (res > src))
                {
                    cpu._negative = res >> 8;
                    if ((cpu._supervisor == 0))
                    {
                        res = cpu._usp;
                        cpu._usp = cpu._address[7];
                        cpu._address[7] = res;
                    }
                    res = CheckException;
                    cpu.PostIo(ref cycles);
                    cycles -= ExceptionCycles[(int)res];
                    cpu.PreIo(cycles);
                    cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                    cpu.PushWordFast(cpu.GetStatusRegisterBits());
                    cpu._supervisor = Supervisor;
                    pc = cpu.ReadLongFast(res * 4);
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                }
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LEA
    private static OpcodeExit Op41D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                res = adr;
                cpu._address[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LEA
    private static OpcodeExit Op41E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                res = adr;
                cpu._address[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LEA
    private static OpcodeExit Op41F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                res = adr;
                cpu._address[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LEA
    private static OpcodeExit Op41F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                res = adr;
                cpu._address[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LEA
    private static OpcodeExit Op41F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                res = adr;
                cpu._address[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LEA
    private static OpcodeExit Op41FA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                res = adr;
                cpu._address[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // LEA
    private static OpcodeExit Op41FB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                res = adr;
                cpu._address[(opcode >> 9) & 7] = res;
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    private uint ReadMovemRegister(uint index) => index < 8 ? _data[index] : _address[index - 8];

    private void StoreMovemRegister(uint index, uint value)
    {
        if (index < 8)
            _data[index] = value;
        else
            _address[index - 8] = value;
    }
}
