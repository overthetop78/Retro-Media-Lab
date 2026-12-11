namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    // BCC
    private static OpcodeExit Op6201(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if (cpu._notZero != 0 && ((cpu._carry & 0x100) == 0))
                {
                    pc += (uint)(int)(sbyte)opcode;
                    cycles -= 2;
                }
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC
    private static OpcodeExit Op6301(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if (((cpu._notZero == 0)) || ((cpu._carry & 0x100) != 0))
                {
                    pc += (uint)(int)(sbyte)opcode;
                    cycles -= 2;
                }
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC
    private static OpcodeExit Op6401(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if ((cpu._carry & 0x100) == 0)
                {
                    pc += (uint)(int)(sbyte)opcode;
                    cycles -= 2;
                }
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC
    private static OpcodeExit Op6501(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if ((cpu._carry & 0x100) != 0)
                {
                    pc += (uint)(int)(sbyte)opcode;
                    cycles -= 2;
                }
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC
    private static OpcodeExit Op6601(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if (cpu._notZero != 0)
                {
                    pc += (uint)(int)(sbyte)opcode;
                    cycles -= 2;
                }
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC
    private static OpcodeExit Op6701(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if ((cpu._notZero == 0))
                {
                    pc += (uint)(int)(sbyte)opcode;
                    cycles -= 2;
                }
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC
    private static OpcodeExit Op6801(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if ((cpu._overflow & 0x80) == 0)
                {
                    pc += (uint)(int)(sbyte)opcode;
                    cycles -= 2;
                }
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC
    private static OpcodeExit Op6901(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if ((cpu._overflow & 0x80) != 0)
                {
                    pc += (uint)(int)(sbyte)opcode;
                    cycles -= 2;
                }
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC
    private static OpcodeExit Op6A01(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if ((cpu._negative & 0x80) == 0)
                {
                    pc += (uint)(int)(sbyte)opcode;
                    cycles -= 2;
                }
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC
    private static OpcodeExit Op6B01(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if ((cpu._negative & 0x80) != 0)
                {
                    pc += (uint)(int)(sbyte)opcode;
                    cycles -= 2;
                }
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC
    private static OpcodeExit Op6C01(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if (((cpu._negative ^ cpu._overflow) & 0x80) == 0)
                {
                    pc += (uint)(int)(sbyte)opcode;
                    cycles -= 2;
                }
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC
    private static OpcodeExit Op6D01(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if (((cpu._negative ^ cpu._overflow) & 0x80) != 0)
                {
                    pc += (uint)(int)(sbyte)opcode;
                    cycles -= 2;
                }
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC
    private static OpcodeExit Op6E01(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if (cpu._notZero != 0 && (((cpu._negative ^ cpu._overflow) & 0x80) == 0))
                {
                    pc += (uint)(int)(sbyte)opcode;
                    cycles -= 2;
                }
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC
    private static OpcodeExit Op6F01(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if (((cpu._notZero == 0)) || (((cpu._negative ^ cpu._overflow) & 0x80) != 0))
                {
                    pc += (uint)(int)(sbyte)opcode;
                    cycles -= 2;
                }
            }
            return Ret(ref cycles, 8) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC16
    private static OpcodeExit Op6200(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if (cpu._notZero != 0 && ((cpu._carry & 0x100) == 0))
                {
                    pc += (uint)(int)(short)cpu.FetchWord(pc);
                    pc -= cpu._basePc.Bias;
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC16
    private static OpcodeExit Op6300(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if (((cpu._notZero == 0)) || ((cpu._carry & 0x100) != 0))
                {
                    pc += (uint)(int)(short)cpu.FetchWord(pc);
                    pc -= cpu._basePc.Bias;
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC16
    private static OpcodeExit Op6400(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if ((cpu._carry & 0x100) == 0)
                {
                    pc += (uint)(int)(short)cpu.FetchWord(pc);
                    pc -= cpu._basePc.Bias;
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC16
    private static OpcodeExit Op6500(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if ((cpu._carry & 0x100) != 0)
                {
                    pc += (uint)(int)(short)cpu.FetchWord(pc);
                    pc -= cpu._basePc.Bias;
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC16
    private static OpcodeExit Op6600(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if (cpu._notZero != 0)
                {
                    pc += (uint)(int)(short)cpu.FetchWord(pc);
                    pc -= cpu._basePc.Bias;
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC16
    private static OpcodeExit Op6700(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if ((cpu._notZero == 0))
                {
                    pc += (uint)(int)(short)cpu.FetchWord(pc);
                    pc -= cpu._basePc.Bias;
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC16
    private static OpcodeExit Op6800(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if ((cpu._overflow & 0x80) == 0)
                {
                    pc += (uint)(int)(short)cpu.FetchWord(pc);
                    pc -= cpu._basePc.Bias;
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC16
    private static OpcodeExit Op6900(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if ((cpu._overflow & 0x80) != 0)
                {
                    pc += (uint)(int)(short)cpu.FetchWord(pc);
                    pc -= cpu._basePc.Bias;
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC16
    private static OpcodeExit Op6A00(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if ((cpu._negative & 0x80) == 0)
                {
                    pc += (uint)(int)(short)cpu.FetchWord(pc);
                    pc -= cpu._basePc.Bias;
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC16
    private static OpcodeExit Op6B00(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if ((cpu._negative & 0x80) != 0)
                {
                    pc += (uint)(int)(short)cpu.FetchWord(pc);
                    pc -= cpu._basePc.Bias;
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC16
    private static OpcodeExit Op6C00(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if (((cpu._negative ^ cpu._overflow) & 0x80) == 0)
                {
                    pc += (uint)(int)(short)cpu.FetchWord(pc);
                    pc -= cpu._basePc.Bias;
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC16
    private static OpcodeExit Op6D00(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if (((cpu._negative ^ cpu._overflow) & 0x80) != 0)
                {
                    pc += (uint)(int)(short)cpu.FetchWord(pc);
                    pc -= cpu._basePc.Bias;
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC16
    private static OpcodeExit Op6E00(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if (cpu._notZero != 0 && (((cpu._negative ^ cpu._overflow) & 0x80) == 0))
                {
                    pc += (uint)(int)(short)cpu.FetchWord(pc);
                    pc -= cpu._basePc.Bias;
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BCC16
    private static OpcodeExit Op6F00(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                if (((cpu._notZero == 0)) || (((cpu._negative ^ cpu._overflow) & 0x80) != 0))
                {
                    pc += (uint)(int)(short)cpu.FetchWord(pc);
                    pc -= cpu._basePc.Bias;
                    cpu.SetExecutionProgramCounter(ref pc, pc);
                    return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
                }
                pc += 2;
            }
            return Ret(ref cycles, 12) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BRA
    private static OpcodeExit Op6001(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                pc += (uint)(int)(sbyte)opcode;
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BRA16
    private static OpcodeExit Op6000(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                pc += (uint)(int)(short)cpu.FetchWord(pc);
                pc -= cpu._basePc.Bias;
                cpu.SetExecutionProgramCounter(ref pc, pc);
            }
            return Ret(ref cycles, 10) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BSR
    private static OpcodeExit Op6101(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                cpu.PreIo(cycles);
                cpu.PushLongFast((uint)(pc - cpu._basePc.Bias));
                pc += (uint)(int)(sbyte)opcode;
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }

    // BSR16
    private static OpcodeExit Op6100(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                res = (uint)(int)(short)cpu.FetchWord(pc);
                pc -= cpu._basePc.Bias;
                cpu.PreIo(cycles);
                cpu.PushLongFast((uint)pc + 2);
                pc += (uint) res;
                cpu.SetExecutionProgramCounter(ref pc, pc);
                cpu.PostIo(ref cycles);
            }
            return Ret(ref cycles, 18) ? OpcodeExit.Next : OpcodeExit.End;
        }
    }
}
