namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    // MOVEB
    private static OpcodeExit Op1000(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1080(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (byte)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op10C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (byte)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 1;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1100(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (byte)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[(opcode >> 9) & 7] - 1;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1140(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (byte)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1180(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (byte)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op11C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (byte)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op13C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (byte)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1EC0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (byte)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1F00(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = (byte)cpu._data[(opcode >> 0) & 7];
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1008(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        // can't read byte from Ax registers !
        cpu._status |= Faulted;
        cycles = 0;
        return OpcodeExit.ReallyEnd;
    }

    // MOVEB
    private static OpcodeExit Op1088(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        // can't read byte from Ax registers !
        cpu._status |= Faulted;
        cycles = 0;
        return OpcodeExit.ReallyEnd;
    }

    // MOVEB
    private static OpcodeExit Op10C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        // can't read byte from Ax registers !
        cpu._status |= Faulted;
        cycles = 0;
        return OpcodeExit.ReallyEnd;
    }

    // MOVEB
    private static OpcodeExit Op1108(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        // can't read byte from Ax registers !
        cpu._status |= Faulted;
        cycles = 0;
        return OpcodeExit.ReallyEnd;
    }

    // MOVEB
    private static OpcodeExit Op1148(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        // can't read byte from Ax registers !
        cpu._status |= Faulted;
        cycles = 0;
        return OpcodeExit.ReallyEnd;
    }

    // MOVEB
    private static OpcodeExit Op1188(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        // can't read byte from Ax registers !
        cpu._status |= Faulted;
        cycles = 0;
        return OpcodeExit.ReallyEnd;
    }

    // MOVEB
    private static OpcodeExit Op11C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        // can't read byte from Ax registers !
        cpu._status |= Faulted;
        cycles = 0;
        return OpcodeExit.ReallyEnd;
    }

    // MOVEB
    private static OpcodeExit Op13C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        // can't read byte from Ax registers !
        cpu._status |= Faulted;
        cycles = 0;
        return OpcodeExit.ReallyEnd;
    }

    // MOVEB
    private static OpcodeExit Op1EC8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        // can't read byte from Ax registers !
        cpu._status |= Faulted;
        cycles = 0;
        return OpcodeExit.ReallyEnd;
    }

    // MOVEB
    private static OpcodeExit Op1F08(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        // can't read byte from Ax registers !
        cpu._status |= Faulted;
        cycles = 0;
        return OpcodeExit.ReallyEnd;
    }

    // MOVEB
    private static OpcodeExit Op1010(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1090(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op10D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 1;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1110(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7] - 1;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1150(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1190(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op11D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op13D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1ED0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1F10(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1018(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1098(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op10D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 1;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1118(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7] - 1;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1158(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1198(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op11D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op13D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1ED8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1F18(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1020(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op10A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op10E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 1;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1120(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7] - 1;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1160(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op11A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op11E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op13E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1EE0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1F20(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1028(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op10A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op10E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 1;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1128(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7] - 1;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1168(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op11A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op11E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op13E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1EE8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1F28(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1030(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op10B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op10F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 1;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1130(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7] - 1;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1170(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op11B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op11F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op13F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1EF0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1F30(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1038(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op10B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op10F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 1;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1138(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7] - 1;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1178(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op11B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op11F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op13F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1EF8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1F38(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1039(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op10B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op10F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 1;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1139(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7] - 1;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1179(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op11B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op11F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op13F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 28) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1EF9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1F39(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op103A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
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

    // MOVEB
    private static OpcodeExit Op10BA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op10FA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 1;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op113A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[(opcode >> 9) & 7] - 1;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op117A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op11BA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op11FA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op13FA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1EFA(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1F3A(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias) + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op103B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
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

    // MOVEB
    private static OpcodeExit Op10BB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op10FB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 1;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op113B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[(opcode >> 9) & 7] - 1;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op117B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op11BB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 24) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op11FB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op13FB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 26) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1EFB(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1F3B(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(pc - cpu._basePc.Bias);
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                res = cpu.ReadByteFast(adr);
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op103C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = cpu.FetchByte(pc);
                pc += 2;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op10BC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchByte(pc);
                pc += 2;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op10FC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchByte(pc);
                pc += 2;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 1;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op113C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchByte(pc);
                pc += 2;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[(opcode >> 9) & 7] - 1;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op117C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchByte(pc);
                pc += 2;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op11BC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchByte(pc);
                pc += 2;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op11FC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchByte(pc);
                pc += 2;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op13FC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchByte(pc);
                pc += 2;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1EFC(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchByte(pc);
                pc += 2;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1F3C(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                res = cpu.FetchByte(pc);
                pc += 2;
                cpu._carry = 0;
                cpu._overflow = 0;
                cpu._notZero = res;
                cpu._negative = res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op101F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op109F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op10DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 1;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op111F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7] - 1;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op115F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op119F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op11DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op13DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1EDF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1F1F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1027(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                cpu._data[(opcode >> 9) & 7] = (cpu._data[(opcode >> 9) & 7] & 0xFFFFFF00u) | ((byte)res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op10A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op10E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu._address[(opcode >> 9) & 7] += 1;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1127(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7] - 1;
                cpu._address[(opcode >> 9) & 7] = adr;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1167(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op11A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[(opcode >> 9) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op11E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op13E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 22) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1EE7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[7];
                cpu._address[7] += 2;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // MOVEB
    private static OpcodeExit Op1F27(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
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
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }
}
