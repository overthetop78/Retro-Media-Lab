namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    // ORI
    private static OpcodeExit Op0000(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                res = (byte)cpu._data[(opcode >> 0) & 7];
                res |= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op0010(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op0018(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op0020(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op0028(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op0030(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op0038(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op0039(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op001F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op0027(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op0040(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
                res = (ushort)cpu._data[(opcode >> 0) & 7];
                res |= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op0050(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op0058(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op0060(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op0068(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op0070(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op0078(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op0079(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op005F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op0067(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op0080(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
                res = (uint)cpu._data[(opcode >> 0) & 7];
                res |= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op0090(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op0098(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op00A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op00A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 32) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op00B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 34) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op00B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 32) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op00B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 36) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op009F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORI
    private static OpcodeExit Op00A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORICCR
    private static OpcodeExit Op003C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = cpu.FetchByte(pc) & ConditionCodeMask;
                pc += 2;
                res |= cpu.GetConditionCodes();
                cpu.SetConditionCodes(res);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ORISR
    private static OpcodeExit Op007C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if (cpu._supervisor != 0)
                {
                    res = cpu.FetchWord(pc) & StatusRegisterMask;
                    pc += 2;
                    res |= cpu.GetStatusRegisterBits();
                    cpu.SetStatusRegisterBits(res);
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
            cycles -= 20;
            return OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op0200(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                res = (byte)cpu._data[(opcode >> 0) & 7];
                res &= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op0210(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op0218(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op0220(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op0228(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op0230(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op0238(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op0239(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op021F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op0227(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op0240(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
                res = (ushort)cpu._data[(opcode >> 0) & 7];
                res &= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op0250(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op0258(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op0260(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op0268(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op0270(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op0278(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op0279(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op025F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op0267(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op0280(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
                res = (uint)cpu._data[(opcode >> 0) & 7];
                res &= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op0290(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op0298(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op02A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op02A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 32) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op02B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 34) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op02B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 32) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op02B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 36) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op029F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDI
    private static OpcodeExit Op02A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDICCR
    private static OpcodeExit Op023C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = cpu.FetchByte(pc) & ConditionCodeMask;
                pc += 2;
                res &= cpu.GetConditionCodes();
                cpu.SetConditionCodes(res);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ANDISR
    private static OpcodeExit Op027C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if (cpu._supervisor != 0)
                {
                    res = cpu.FetchWord(pc) & StatusRegisterMask;
                    pc += 2;
                    res &= cpu.GetStatusRegisterBits();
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
            cycles -= 20;
            return OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0A00(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                res = (byte)cpu._data[(opcode >> 0) & 7];
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0A10(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0A18(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0A20(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0A28(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0A30(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0A38(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0A39(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0A1F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0A27(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0A40(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
                res = (ushort)cpu._data[(opcode >> 0) & 7];
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 8;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0A50(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0A58(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0A60(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0A68(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0A70(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0A78(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0A79(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0A5F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0A67(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0A80(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
                res = (uint)cpu._data[(opcode >> 0) & 7];
                res ^= src;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0A90(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0A98(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0AA0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0AA8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 32) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0AB0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 34) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0AB8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 32) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0AB9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 36) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0A9F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORI
    private static OpcodeExit Op0AA7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORICCR
    private static OpcodeExit Op0A3C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = cpu.FetchByte(pc) & ConditionCodeMask;
                pc += 2;
                res ^= cpu.GetConditionCodes();
                cpu.SetConditionCodes(res);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // EORISR
    private static OpcodeExit Op0A7C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if (cpu._supervisor != 0)
                {
                    res = cpu.FetchWord(pc) & StatusRegisterMask;
                    pc += 2;
                    res ^= cpu.GetStatusRegisterBits();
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
            cycles -= 20;
            return OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op0400(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                dst = (byte)cpu._data[(opcode >> 0) & 7];
                res = (uint)(dst - src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op0410(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op0418(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op0420(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op0428(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op0430(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op0438(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op0439(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op041F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op0427(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op0440(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
                dst = (ushort)cpu._data[(opcode >> 0) & 7];
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op0450(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op0458(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op0460(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op0468(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op0470(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op0478(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op0479(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op045F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op0467(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op0480(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
                dst = (uint)cpu._data[(opcode >> 0) & 7];
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op0490(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op0498(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op04A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op04A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 32) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op04B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 34) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op04B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 32) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op04B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 36) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op049F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBI
    private static OpcodeExit Op04A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op0600(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                dst = (byte)cpu._data[(opcode >> 0) & 7];
                res = (uint)(dst + src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op0610(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op0618(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op0620(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op0628(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op0630(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op0638(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op0639(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op061F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op0627(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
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
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op0640(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
                dst = (ushort)cpu._data[(opcode >> 0) & 7];
                res = (uint)(dst + src);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op0650(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op0658(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op0660(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op0668(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op0670(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op0678(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op0679(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op065F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op0667(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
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
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op0680(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
                dst = (uint)cpu._data[(opcode >> 0) & 7];
                res = (uint)(dst + src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & (uint)dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op0690(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op0698(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op06A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op06A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 32) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op06B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 34) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op06B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 32) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op06B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 36) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op069F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDI
    private static OpcodeExit Op06A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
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
            return Ret(ref cycles, 30) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPI
    private static OpcodeExit Op0C00(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                dst = (byte)cpu._data[(opcode >> 0) & 7];
                res = (uint)(dst - src);
                cpu._negative = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPI
    private static OpcodeExit Op0C10(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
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

    // CMPI
    private static OpcodeExit Op0C18(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                cpu.PreIo(cycles);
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

    // CMPI
    private static OpcodeExit Op0C20(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                dst = cpu.ReadByteFast(adr);
                res = (uint)(dst - src);
                cpu._negative = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPI
    private static OpcodeExit Op0C28(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                dst = cpu.ReadByteFast(adr);
                res = (uint)(dst - src);
                cpu._negative = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPI
    private static OpcodeExit Op0C30(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                dst = cpu.ReadByteFast(adr);
                res = (uint)(dst - src);
                cpu._negative = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPI
    private static OpcodeExit Op0C38(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                dst = cpu.ReadByteFast(adr);
                res = (uint)(dst - src);
                cpu._negative = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPI
    private static OpcodeExit Op0C39(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                dst = cpu.ReadByteFast(adr);
                res = (uint)(dst - src);
                cpu._negative = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPI
    private static OpcodeExit Op0C1F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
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

    // CMPI
    private static OpcodeExit Op0C27(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                dst = cpu.ReadByteFast(adr);
                res = (uint)(dst - src);
                cpu._negative = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPI
    private static OpcodeExit Op0C40(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
                dst = (ushort)cpu._data[(opcode >> 0) & 7];
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPI
    private static OpcodeExit Op0C50(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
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

    // CMPI
    private static OpcodeExit Op0C58(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 2;
                cpu.PreIo(cycles);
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

    // CMPI
    private static OpcodeExit Op0C60(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7] - 2;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                dst = cpu.ReadWordFast(adr);
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPI
    private static OpcodeExit Op0C68(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                dst = cpu.ReadWordFast(adr);
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPI
    private static OpcodeExit Op0C70(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                dst = cpu.ReadWordFast(adr);
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPI
    private static OpcodeExit Op0C78(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                dst = cpu.ReadWordFast(adr);
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPI
    private static OpcodeExit Op0C79(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                dst = cpu.ReadWordFast(adr);
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPI
    private static OpcodeExit Op0C5F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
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

    // CMPI
    private static OpcodeExit Op0C67(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchWord(pc);
                pc += 2;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                dst = cpu.ReadWordFast(adr);
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPI
    private static OpcodeExit Op0C80(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
                dst = (uint)cpu._data[(opcode >> 0) & 7];
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPI
    private static OpcodeExit Op0C90(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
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

    // CMPI
    private static OpcodeExit Op0C98(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 4;
                cpu.PreIo(cycles);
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

    // CMPI
    private static OpcodeExit Op0CA0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
                adr = cpu._address[(opcode >> 0) & 7] - 4;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                dst = cpu.ReadLongFast(adr);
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

    // CMPI
    private static OpcodeExit Op0CA8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                dst = cpu.ReadLongFast(adr);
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

    // CMPI
    private static OpcodeExit Op0CB0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                dst = cpu.ReadLongFast(adr);
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPI
    private static OpcodeExit Op0CB8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                dst = cpu.ReadLongFast(adr);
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

    // CMPI
    private static OpcodeExit Op0CB9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                dst = cpu.ReadLongFast(adr);
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // CMPI
    private static OpcodeExit Op0C9F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
                adr = cpu._address[7];
                cpu._address[7] += 4;
                cpu.PreIo(cycles);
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

    // CMPI
    private static OpcodeExit Op0CA7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = cpu.FetchLong(pc);
                pc += 4;
                adr = cpu._address[7] - 4;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                dst = cpu.ReadLongFast(adr);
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

    // BTSTn
    private static OpcodeExit Op0800(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 31));
                res = (uint)cpu._data[(opcode >> 0) & 7];
                cpu._notZero = res & src;
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BTSTn
    private static OpcodeExit Op0810(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BTSTn
    private static OpcodeExit Op0818(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BTSTn
    private static OpcodeExit Op0820(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BTSTn
    private static OpcodeExit Op0828(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BTSTn
    private static OpcodeExit Op0830(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BTSTn
    private static OpcodeExit Op0838(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BTSTn
    private static OpcodeExit Op0839(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BTSTn
    private static OpcodeExit Op083A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BTSTn
    private static OpcodeExit Op083B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BTSTn
    private static OpcodeExit Op081F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BTSTn
    private static OpcodeExit Op0827(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCHGn
    private static OpcodeExit Op0840(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 31));
                res = (uint)cpu._data[(opcode >> 0) & 7];
                cpu._notZero = res & src;
                res ^= src;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCHGn
    private static OpcodeExit Op0850(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res ^= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCHGn
    private static OpcodeExit Op0858(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res ^= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCHGn
    private static OpcodeExit Op0860(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res ^= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCHGn
    private static OpcodeExit Op0868(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res ^= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCHGn
    private static OpcodeExit Op0870(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res ^= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCHGn
    private static OpcodeExit Op0878(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res ^= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCHGn
    private static OpcodeExit Op0879(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res ^= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCHGn
    private static OpcodeExit Op085F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res ^= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCHGn
    private static OpcodeExit Op0867(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res ^= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCLRn
    private static OpcodeExit Op0880(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 31));
                res = (uint)cpu._data[(opcode >> 0) & 7];
                cpu._notZero = res & src;
                res &= ~src;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCLRn
    private static OpcodeExit Op0890(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res &= ~src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCLRn
    private static OpcodeExit Op0898(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res &= ~src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCLRn
    private static OpcodeExit Op08A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res &= ~src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCLRn
    private static OpcodeExit Op08A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res &= ~src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCLRn
    private static OpcodeExit Op08B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res &= ~src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCLRn
    private static OpcodeExit Op08B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res &= ~src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCLRn
    private static OpcodeExit Op08B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res &= ~src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCLRn
    private static OpcodeExit Op089F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res &= ~src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCLRn
    private static OpcodeExit Op08A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res &= ~src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BSETn
    private static OpcodeExit Op08C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 31));
                res = (uint)cpu._data[(opcode >> 0) & 7];
                cpu._notZero = res & src;
                res |= src;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BSETn
    private static OpcodeExit Op08D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res |= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BSETn
    private static OpcodeExit Op08D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res |= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BSETn
    private static OpcodeExit Op08E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res |= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BSETn
    private static OpcodeExit Op08E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res |= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BSETn
    private static OpcodeExit Op08F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res |= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BSETn
    private static OpcodeExit Op08F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res |= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BSETn
    private static OpcodeExit Op08F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res |= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BSETn
    private static OpcodeExit Op08DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res |= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BSETn
    private static OpcodeExit Op08E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = cpu.FetchByte(pc);
                pc += 2;
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res |= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BTST
    private static OpcodeExit Op0100(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (uint)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 31));
                res = (uint)cpu._data[(opcode >> 0) & 7];
                cpu._notZero = res & src;
            }
            return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BTST
    private static OpcodeExit Op0110(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BTST
    private static OpcodeExit Op0118(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BTST
    private static OpcodeExit Op0120(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BTST
    private static OpcodeExit Op0128(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BTST
    private static OpcodeExit Op0130(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BTST
    private static OpcodeExit Op0138(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BTST
    private static OpcodeExit Op0139(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BTST
    private static OpcodeExit Op013A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BTST
    private static OpcodeExit Op013B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BTST
    private static OpcodeExit Op013C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                res = cpu.FetchByte(pc);
                pc += 2;
                cpu._notZero = res & src;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BTST
    private static OpcodeExit Op011F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BTST
    private static OpcodeExit Op0127(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCHG
    private static OpcodeExit Op0140(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (uint)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 31));
                res = (uint)cpu._data[(opcode >> 0) & 7];
                cpu._notZero = res & src;
                res ^= src;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCHG
    private static OpcodeExit Op0150(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res ^= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCHG
    private static OpcodeExit Op0158(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res ^= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCHG
    private static OpcodeExit Op0160(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res ^= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCHG
    private static OpcodeExit Op0168(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res ^= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCHG
    private static OpcodeExit Op0170(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res ^= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCHG
    private static OpcodeExit Op0178(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res ^= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCHG
    private static OpcodeExit Op0179(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res ^= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCHG
    private static OpcodeExit Op015F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res ^= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCHG
    private static OpcodeExit Op0167(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res ^= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCLR
    private static OpcodeExit Op0180(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (uint)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 31));
                res = (uint)cpu._data[(opcode >> 0) & 7];
                cpu._notZero = res & src;
                res &= ~src;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCLR
    private static OpcodeExit Op0190(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res &= ~src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCLR
    private static OpcodeExit Op0198(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res &= ~src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCLR
    private static OpcodeExit Op01A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res &= ~src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCLR
    private static OpcodeExit Op01A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res &= ~src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCLR
    private static OpcodeExit Op01B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res &= ~src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCLR
    private static OpcodeExit Op01B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res &= ~src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCLR
    private static OpcodeExit Op01B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res &= ~src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCLR
    private static OpcodeExit Op019F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res &= ~src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCLR
    private static OpcodeExit Op01A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res &= ~src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BSET
    private static OpcodeExit Op01C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint src;
                src = (uint)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 31));
                res = (uint)cpu._data[(opcode >> 0) & 7];
                cpu._notZero = res & src;
                res |= src;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BSET
    private static OpcodeExit Op01D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res |= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BSET
    private static OpcodeExit Op01D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res |= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BSET
    private static OpcodeExit Op01E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res |= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BSET
    private static OpcodeExit Op01E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res |= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BSET
    private static OpcodeExit Op01F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res |= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BSET
    private static OpcodeExit Op01F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res |= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BSET
    private static OpcodeExit Op01F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res |= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BSET
    private static OpcodeExit Op01DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res |= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BSET
    private static OpcodeExit Op01E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint src;
                src = (byte)cpu._data[(opcode >> 9) & 7];
                src = (uint)(1 << (int)(src & 7));
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._notZero = res & src;
                res |= src;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEPWaD
    private static OpcodeExit Op0108(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = cpu.ReadByteFast(adr + 0);
                src = cpu.ReadByteFast(adr + 2);
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFF0000u) | (ushort)((res << 8) | (ushort)src);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEPLaD
    private static OpcodeExit Op0148(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                res = cpu.ReadByteFast(adr);
                res <<= 24;
                adr += 2;
                src = cpu.ReadByteFast(adr);
                res |= src << 16;
                adr += 2;
                src = cpu.ReadByteFast(adr);
                res |= src << 8;
                adr += 2;
                src = cpu.ReadByteFast(adr);
                cpu._data[(opcode >> 9) & 7] = res | (uint)src;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 32) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEPWDa
    private static OpcodeExit Op0188(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (uint)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr + 0, res >> 8);
                cpu.WriteByteFast(adr + 2, res >> 0);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEPLDa
    private static OpcodeExit Op01C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (uint)cpu._data[(opcode >> 9) & 7];
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res >> 24);
                adr += 2;
                cpu.WriteByteFast(adr, res >> 16);
                adr += 2;
                cpu.WriteByteFast(adr, res >> 8);
                adr += 2;
                cpu.WriteByteFast(adr, res >> 0);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 32) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }
}
