namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    // STCC
    private static OpcodeExit Op50C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = 0xFF;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op51C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = 0;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op52C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if (cpu._notZero != 0 && ((cpu._carry & 0x100) == 0))
                {
                    res = 0xFF;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op53C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if (((cpu._notZero == 0)) || ((cpu._carry & 0x100) != 0))
                {
                    res = 0xFF;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op54C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if ((cpu._carry & 0x100) == 0)
                {
                    res = 0xFF;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op55C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if ((cpu._carry & 0x100) != 0)
                {
                    res = 0xFF;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op56C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if (cpu._notZero != 0)
                {
                    res = 0xFF;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op57C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if ((cpu._notZero == 0))
                {
                    res = 0xFF;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op58C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if ((cpu._overflow & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op59C0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if ((cpu._overflow & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5AC0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if ((cpu._negative & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5BC0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if ((cpu._negative & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5CC0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if (((cpu._negative ^ cpu._overflow) & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5DC0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if (((cpu._negative ^ cpu._overflow) & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5EC0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if (cpu._notZero != 0 && (((cpu._negative ^ cpu._overflow) & 0x80) == 0))
                {
                    res = 0xFF;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5FC0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if (((cpu._notZero == 0)) || (((cpu._negative ^ cpu._overflow) & 0x80) != 0))
                {
                    res = 0xFF;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                    return Ret(ref cycles, 6) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
                return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op50D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                res = 0xFF;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op51D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op52D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                if (cpu._notZero != 0 && ((cpu._carry & 0x100) == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op53D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                if (((cpu._notZero == 0)) || ((cpu._carry & 0x100) != 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op54D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                if ((cpu._carry & 0x100) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op55D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                if ((cpu._carry & 0x100) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op56D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                if (cpu._notZero != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op57D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                if ((cpu._notZero == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op58D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                if ((cpu._overflow & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op59D0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                if ((cpu._overflow & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5AD0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                if ((cpu._negative & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5BD0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                if ((cpu._negative & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5CD0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                if (((cpu._negative ^ cpu._overflow) & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5DD0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                if (((cpu._negative ^ cpu._overflow) & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5ED0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                if (cpu._notZero != 0 && (((cpu._negative ^ cpu._overflow) & 0x80) == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5FD0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                if (((cpu._notZero == 0)) || (((cpu._negative ^ cpu._overflow) & 0x80) != 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op50D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                res = 0xFF;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op51D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op52D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                if (cpu._notZero != 0 && ((cpu._carry & 0x100) == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op53D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                if (((cpu._notZero == 0)) || ((cpu._carry & 0x100) != 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op54D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                if ((cpu._carry & 0x100) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op55D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                if ((cpu._carry & 0x100) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op56D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                if (cpu._notZero != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op57D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                if ((cpu._notZero == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op58D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                if ((cpu._overflow & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op59D8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                if ((cpu._overflow & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5AD8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                if ((cpu._negative & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5BD8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                if ((cpu._negative & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5CD8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                if (((cpu._negative ^ cpu._overflow) & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5DD8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                if (((cpu._negative ^ cpu._overflow) & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5ED8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                if (cpu._notZero != 0 && (((cpu._negative ^ cpu._overflow) & 0x80) == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5FD8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu._address[(opcode >> 0) & 7] += 1;
                if (((cpu._notZero == 0)) || (((cpu._negative ^ cpu._overflow) & 0x80) != 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op50E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                res = 0xFF;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op51E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op52E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                if (cpu._notZero != 0 && ((cpu._carry & 0x100) == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op53E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                if (((cpu._notZero == 0)) || ((cpu._carry & 0x100) != 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op54E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                if ((cpu._carry & 0x100) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op55E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                if ((cpu._carry & 0x100) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op56E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                if (cpu._notZero != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op57E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                if ((cpu._notZero == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op58E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                if ((cpu._overflow & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op59E0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                if ((cpu._overflow & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5AE0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                if ((cpu._negative & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5BE0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                if ((cpu._negative & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5CE0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                if (((cpu._negative ^ cpu._overflow) & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5DE0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                if (((cpu._negative ^ cpu._overflow) & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5EE0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                if (cpu._notZero != 0 && (((cpu._negative ^ cpu._overflow) & 0x80) == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5FE0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] - 1;
                cpu._address[(opcode >> 0) & 7] = adr;
                if (((cpu._notZero == 0)) || (((cpu._negative ^ cpu._overflow) & 0x80) != 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op50E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                res = 0xFF;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op51E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op52E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if (cpu._notZero != 0 && ((cpu._carry & 0x100) == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op53E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if (((cpu._notZero == 0)) || ((cpu._carry & 0x100) != 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op54E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if ((cpu._carry & 0x100) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op55E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if ((cpu._carry & 0x100) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op56E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if (cpu._notZero != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op57E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if ((cpu._notZero == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op58E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if ((cpu._overflow & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op59E8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if ((cpu._overflow & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5AE8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if ((cpu._negative & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5BE8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if ((cpu._negative & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5CE8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if (((cpu._negative ^ cpu._overflow) & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5DE8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if (((cpu._negative ^ cpu._overflow) & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5EE8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if (cpu._notZero != 0 && (((cpu._negative ^ cpu._overflow) & 0x80) == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5FE8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7] + (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if (((cpu._notZero == 0)) || (((cpu._negative ^ cpu._overflow) & 0x80) != 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op50F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                res = 0xFF;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op51F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op52F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                if (cpu._notZero != 0 && ((cpu._carry & 0x100) == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op53F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                if (((cpu._notZero == 0)) || ((cpu._carry & 0x100) != 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op54F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                if ((cpu._carry & 0x100) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op55F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                if ((cpu._carry & 0x100) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op56F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                if (cpu._notZero != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op57F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                if ((cpu._notZero == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op58F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                if ((cpu._overflow & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op59F0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                if ((cpu._overflow & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5AF0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                if ((cpu._negative & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5BF0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                if ((cpu._negative & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5CF0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                if (((cpu._negative ^ cpu._overflow) & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5DF0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                if (((cpu._negative ^ cpu._overflow) & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5EF0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                if (cpu._notZero != 0 && (((cpu._negative ^ cpu._overflow) & 0x80) == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5FF0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[(opcode >> 0) & 7];
                cpu.DecodeExtensionWord(ref pc, ref adr);
                if (((cpu._notZero == 0)) || (((cpu._negative ^ cpu._overflow) & 0x80) != 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op50F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                res = 0xFF;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op51F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op52F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if (cpu._notZero != 0 && ((cpu._carry & 0x100) == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op53F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if (((cpu._notZero == 0)) || ((cpu._carry & 0x100) != 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op54F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if ((cpu._carry & 0x100) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op55F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if ((cpu._carry & 0x100) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op56F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if (cpu._notZero != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op57F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if ((cpu._notZero == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op58F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if ((cpu._overflow & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op59F8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if ((cpu._overflow & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5AF8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if ((cpu._negative & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5BF8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if ((cpu._negative & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5CF8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if (((cpu._negative ^ cpu._overflow) & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5DF8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if (((cpu._negative ^ cpu._overflow) & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5EF8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if (cpu._notZero != 0 && (((cpu._negative ^ cpu._overflow) & 0x80) == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5FF8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)(int)(short)cpu.FetchWord(pc);
                pc += 2;
                if (((cpu._notZero == 0)) || (((cpu._negative ^ cpu._overflow) & 0x80) != 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 16) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op50F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                res = 0xFF;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op51F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op52F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                if (cpu._notZero != 0 && ((cpu._carry & 0x100) == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op53F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                if (((cpu._notZero == 0)) || ((cpu._carry & 0x100) != 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op54F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                if ((cpu._carry & 0x100) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op55F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                if ((cpu._carry & 0x100) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op56F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                if (cpu._notZero != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op57F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                if ((cpu._notZero == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op58F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                if ((cpu._overflow & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op59F9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                if ((cpu._overflow & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5AF9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                if ((cpu._negative & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5BF9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                if ((cpu._negative & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5CF9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                if (((cpu._negative ^ cpu._overflow) & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5DF9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                if (((cpu._negative ^ cpu._overflow) & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5EF9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                if (cpu._notZero != 0 && (((cpu._negative ^ cpu._overflow) & 0x80) == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5FF9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = (uint)cpu.FetchLong(pc);
                pc += 4;
                if (((cpu._notZero == 0)) || (((cpu._negative ^ cpu._overflow) & 0x80) != 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 20) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op50DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                res = 0xFF;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op51DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op52DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                if (cpu._notZero != 0 && ((cpu._carry & 0x100) == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op53DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                if (((cpu._notZero == 0)) || ((cpu._carry & 0x100) != 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op54DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                if ((cpu._carry & 0x100) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op55DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                if ((cpu._carry & 0x100) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op56DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                if (cpu._notZero != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op57DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                if ((cpu._notZero == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op58DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                if ((cpu._overflow & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op59DF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                if ((cpu._overflow & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5ADF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                if ((cpu._negative & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5BDF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                if ((cpu._negative & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5CDF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                if (((cpu._negative ^ cpu._overflow) & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5DDF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                if (((cpu._negative ^ cpu._overflow) & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5EDF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                if (cpu._notZero != 0 && (((cpu._negative ^ cpu._overflow) & 0x80) == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5FDF(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7];
                cpu._address[7] += 2;
                if (((cpu._notZero == 0)) || (((cpu._negative ^ cpu._overflow) & 0x80) != 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op50E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                res = 0xFF;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op51E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op52E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                if (cpu._notZero != 0 && ((cpu._carry & 0x100) == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op53E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                if (((cpu._notZero == 0)) || ((cpu._carry & 0x100) != 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op54E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                if ((cpu._carry & 0x100) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op55E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                if ((cpu._carry & 0x100) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op56E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                if (cpu._notZero != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op57E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                if ((cpu._notZero == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op58E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                if ((cpu._overflow & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op59E7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                if ((cpu._overflow & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5AE7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                if ((cpu._negative & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5BE7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                if ((cpu._negative & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5CE7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                if (((cpu._negative ^ cpu._overflow) & 0x80) == 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5DE7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                if (((cpu._negative ^ cpu._overflow) & 0x80) != 0)
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5EE7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                if (cpu._notZero != 0 && (((cpu._negative ^ cpu._overflow) & 0x80) == 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // STCC
    private static OpcodeExit Op5FE7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                adr = cpu._address[7] - 2;
                cpu._address[7] = adr;
                if (((cpu._notZero == 0)) || (((cpu._negative ^ cpu._overflow) & 0x80) != 0))
                {
                    res = 0xFF;
                    cpu.PreIo(cycles);
                    cpu.WriteByteFast(adr, res);
                    cpu.PostIo(ref cycles);
                    return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
                }
                res = 0;
                cpu.PreIo(cycles);
                cpu.WriteByteFast(adr, res);
                cpu.PostIo(ref cycles);
                return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
            }
        }
    }

    // DBCC
    private static OpcodeExit Op50C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                pc += 2;
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DBCC
    private static OpcodeExit Op51C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = (ushort)cpu._data[(opcode >> 0) & 7];
                res--;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                if ((int)res != -1)
                {
                    pc += (uint)(int)(short)cpu.FetchWord(pc);
                    pc -= cpu._basePc.Bias;
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DBCC
    private static OpcodeExit Op52C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if (((cpu._notZero == 0)) || ((cpu._carry & 0x100) != 0))
                {
                    res = (ushort)cpu._data[(opcode >> 0) & 7];
                    res--;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                    if ((int)res != -1)
                    {
                        pc += (uint)(int)(short)cpu.FetchWord(pc);
                        pc -= cpu._basePc.Bias;
                        cpu.SetExecutionProgramCounter(ref pc, pc);
                        return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                }
                else
                {
                    pc += 2;
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DBCC
    private static OpcodeExit Op53C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if (cpu._notZero != 0 && ((cpu._carry & 0x100) == 0))
                {
                    res = (ushort)cpu._data[(opcode >> 0) & 7];
                    res--;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                    if ((int)res != -1)
                    {
                        pc += (uint)(int)(short)cpu.FetchWord(pc);
                        pc -= cpu._basePc.Bias;
                        cpu.SetExecutionProgramCounter(ref pc, pc);
                        return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                }
                else
                {
                    pc += 2;
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DBCC
    private static OpcodeExit Op54C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if ((cpu._carry & 0x100) != 0)
                {
                    res = (ushort)cpu._data[(opcode >> 0) & 7];
                    res--;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                    if ((int)res != -1)
                    {
                        pc += (uint)(int)(short)cpu.FetchWord(pc);
                        pc -= cpu._basePc.Bias;
                        cpu.SetExecutionProgramCounter(ref pc, pc);
                        return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                }
                else
                {
                    pc += 2;
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DBCC
    private static OpcodeExit Op55C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if ((cpu._carry & 0x100) == 0)
                {
                    res = (ushort)cpu._data[(opcode >> 0) & 7];
                    res--;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                    if ((int)res != -1)
                    {
                        pc += (uint)(int)(short)cpu.FetchWord(pc);
                        pc -= cpu._basePc.Bias;
                        cpu.SetExecutionProgramCounter(ref pc, pc);
                        return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                }
                else
                {
                    pc += 2;
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DBCC
    private static OpcodeExit Op56C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if ((cpu._notZero == 0))
                {
                    res = (ushort)cpu._data[(opcode >> 0) & 7];
                    res--;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                    if ((int)res != -1)
                    {
                        pc += (uint)(int)(short)cpu.FetchWord(pc);
                        pc -= cpu._basePc.Bias;
                        cpu.SetExecutionProgramCounter(ref pc, pc);
                        return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                }
                else
                {
                    pc += 2;
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DBCC
    private static OpcodeExit Op57C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if (cpu._notZero != 0)
                {
                    res = (ushort)cpu._data[(opcode >> 0) & 7];
                    res--;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                    if ((int)res != -1)
                    {
                        pc += (uint)(int)(short)cpu.FetchWord(pc);
                        pc -= cpu._basePc.Bias;
                        cpu.SetExecutionProgramCounter(ref pc, pc);
                        return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                }
                else
                {
                    pc += 2;
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DBCC
    private static OpcodeExit Op58C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if ((cpu._overflow & 0x80) != 0)
                {
                    res = (ushort)cpu._data[(opcode >> 0) & 7];
                    res--;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                    if ((int)res != -1)
                    {
                        pc += (uint)(int)(short)cpu.FetchWord(pc);
                        pc -= cpu._basePc.Bias;
                        cpu.SetExecutionProgramCounter(ref pc, pc);
                        return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                }
                else
                {
                    pc += 2;
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DBCC
    private static OpcodeExit Op59C8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if ((cpu._overflow & 0x80) == 0)
                {
                    res = (ushort)cpu._data[(opcode >> 0) & 7];
                    res--;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                    if ((int)res != -1)
                    {
                        pc += (uint)(int)(short)cpu.FetchWord(pc);
                        pc -= cpu._basePc.Bias;
                        cpu.SetExecutionProgramCounter(ref pc, pc);
                        return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                }
                else
                {
                    pc += 2;
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DBCC
    private static OpcodeExit Op5AC8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if ((cpu._negative & 0x80) != 0)
                {
                    res = (ushort)cpu._data[(opcode >> 0) & 7];
                    res--;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                    if ((int)res != -1)
                    {
                        pc += (uint)(int)(short)cpu.FetchWord(pc);
                        pc -= cpu._basePc.Bias;
                        cpu.SetExecutionProgramCounter(ref pc, pc);
                        return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                }
                else
                {
                    pc += 2;
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DBCC
    private static OpcodeExit Op5BC8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if ((cpu._negative & 0x80) == 0)
                {
                    res = (ushort)cpu._data[(opcode >> 0) & 7];
                    res--;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                    if ((int)res != -1)
                    {
                        pc += (uint)(int)(short)cpu.FetchWord(pc);
                        pc -= cpu._basePc.Bias;
                        cpu.SetExecutionProgramCounter(ref pc, pc);
                        return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                }
                else
                {
                    pc += 2;
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DBCC
    private static OpcodeExit Op5CC8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if (((cpu._negative ^ cpu._overflow) & 0x80) != 0)
                {
                    res = (ushort)cpu._data[(opcode >> 0) & 7];
                    res--;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                    if ((int)res != -1)
                    {
                        pc += (uint)(int)(short)cpu.FetchWord(pc);
                        pc -= cpu._basePc.Bias;
                        cpu.SetExecutionProgramCounter(ref pc, pc);
                        return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                }
                else
                {
                    pc += 2;
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DBCC
    private static OpcodeExit Op5DC8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if (((cpu._negative ^ cpu._overflow) & 0x80) == 0)
                {
                    res = (ushort)cpu._data[(opcode >> 0) & 7];
                    res--;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                    if ((int)res != -1)
                    {
                        pc += (uint)(int)(short)cpu.FetchWord(pc);
                        pc -= cpu._basePc.Bias;
                        cpu.SetExecutionProgramCounter(ref pc, pc);
                        return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                }
                else
                {
                    pc += 2;
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DBCC
    private static OpcodeExit Op5EC8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if (((cpu._notZero == 0)) || (((cpu._negative ^ cpu._overflow) & 0x80) != 0))
                {
                    res = (ushort)cpu._data[(opcode >> 0) & 7];
                    res--;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                    if ((int)res != -1)
                    {
                        pc += (uint)(int)(short)cpu.FetchWord(pc);
                        pc -= cpu._basePc.Bias;
                        cpu.SetExecutionProgramCounter(ref pc, pc);
                        return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                }
                else
                {
                    pc += 2;
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // DBCC
    private static OpcodeExit Op5FC8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                if (cpu._notZero != 0 && (((cpu._negative ^ cpu._overflow) & 0x80) == 0))
                {
                    res = (ushort)cpu._data[(opcode >> 0) & 7];
                    res--;
                    cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
                    if ((int)res != -1)
                    {
                        pc += (uint)(int)(short)cpu.FetchWord(pc);
                        pc -= cpu._basePc.Bias;
                        cpu.SetExecutionProgramCounter(ref pc, pc);
                        return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                    }
                }
                else
                {
                    pc += 2;
                    return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 14) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDQ
    private static OpcodeExit Op5000(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
                dst = (byte)cpu._data[(opcode >> 0) & 7];
                res = (uint)(dst + src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = (uint)((src ^ res) & (dst ^ res));
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDQ
    private static OpcodeExit Op5010(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op5018(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op5020(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op5028(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op5030(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op5038(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op5039(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op501F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op5027(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op5040(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
                dst = (ushort)cpu._data[(opcode >> 0) & 7];
                res = (uint)(dst + src);
                cpu._overflow = (uint)((src ^ res) & (dst ^ res)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDQ
    private static OpcodeExit Op5048(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
                dst = (uint)cpu._address[(opcode >> 0) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDQ
    private static OpcodeExit Op5050(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op5058(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op5060(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op5068(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op5070(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op5078(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op5079(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op505F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op5067(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op5080(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
                dst = (uint)cpu._data[(opcode >> 0) & 7];
                res = (uint)(dst + src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & (uint)dst & 1) + ((uint)src >> 1) + ((uint)dst >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ res) & ((uint)dst ^ res)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDQ
    private static OpcodeExit Op5088(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
                dst = (uint)cpu._address[(opcode >> 0) & 7];
                res = (uint)(dst + src);
                cpu._address[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // ADDQ
    private static OpcodeExit Op5090(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op5098(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op50A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op50A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op50B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op50B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op50B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op509F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // ADDQ
    private static OpcodeExit Op50A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op5100(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
                dst = (byte)cpu._data[(opcode >> 0) & 7];
                res = (uint)(dst - src);
                cpu._negative = cpu._extend = cpu._carry = res;
                cpu._overflow = ((uint)src ^ (uint)dst) & (res ^ (uint)dst);
                cpu._notZero = res & 0xFF;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFFFF00u) | ((byte)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBQ
    private static OpcodeExit Op5110(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op5118(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op5120(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op5128(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op5130(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op5138(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op5139(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op511F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op5127(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op5140(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
                dst = (ushort)cpu._data[(opcode >> 0) & 7];
                res = (uint)(dst - src);
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 8;
                cpu._negative = cpu._extend = cpu._carry = res >> 8;
                cpu._notZero = res & 0xFFFF;
                cpu._data[(opcode >> 0) & 7] = (cpu._data[(opcode >> 0) & 7] & 0xFFFF0000u) | ((ushort)res);
            }
            return Ret(ref cycles, 4) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBQ
    private static OpcodeExit Op5148(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
                dst = (uint)cpu._address[(opcode >> 0) & 7];
                res = (uint)(dst - src);
                cpu._address[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBQ
    private static OpcodeExit Op5150(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op5158(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op5160(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op5168(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op5170(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op5178(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op5179(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op515F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op5167(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op5180(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
                dst = (uint)cpu._data[(opcode >> 0) & 7];
                res = (uint)(dst - src);
                cpu._notZero = res;
                cpu._extend = cpu._carry = (((uint)src & res & 1) + ((uint)src >> 1) + (res >> 1)) >> 23;
                cpu._overflow = (((uint)src ^ (uint)dst) & (res ^ (uint)dst)) >> 24;
                cpu._negative = res >> 24;
                cpu._data[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBQ
    private static OpcodeExit Op5188(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
                dst = (uint)cpu._address[(opcode >> 0) & 7];
                res = (uint)(dst - src);
                cpu._address[(opcode >> 0) & 7] = res;
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // SUBQ
    private static OpcodeExit Op5190(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op5198(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op51A0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op51A8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op51B0(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op51B8(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op51B9(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op519F(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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

    // SUBQ
    private static OpcodeExit Op51A7(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint adr;
                uint res;
                uint dst;
                uint src;
                src = (uint)((((opcode >> 9) - 1) & 7) + 1);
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
}
