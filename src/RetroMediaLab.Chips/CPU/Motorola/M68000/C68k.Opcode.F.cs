namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    // 1111
    private static OpcodeExit OpF000(C68k cpu, ushort opcode, ref uint pc, ref int cycles)
    {
        unchecked
        {
            {
                uint res;
                pc -= 2;
                if ((cpu._supervisor == 0))
                {
                    res = cpu._usp;
                    cpu._usp = cpu._address[7];
                    cpu._address[7] = res;
                }
                res = LineFException;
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
}
