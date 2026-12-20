using Sh2InstructionSet = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Sh2InstructionSet;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Enums;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

internal static partial class Sh2Interpreter
{
    private delegate void Opcode(Sh2State state, Sh2Bus memory);

    private static readonly Opcode[] Sh2Opcodes = InitializeOpcodes(false);

    private static class Sh1Tables
    {
        internal static readonly Opcode[] Opcodes = InitializeOpcodes(true);
    }

    private static Opcode[] InitializeOpcodes(bool isSh1)
    {
        var opcodes = new Opcode[0x10000];
        for (int i = 0; i < opcodes.Length; i++)
            opcodes[i] = Decode(isSh1, (ushort)i);
        return opcodes;
    }

    internal static ushort FetchInstruction(Sh2Bus memory, uint address)
    {
        if (memory.CacheEmulationEnabled && (address & 0xC0000000) == 0xC0000000)
            return memory.ReadDataArrayInstruction(address);

        return memory.InstructionFetchList[(address >> 20) & 0xFF](memory, address);
    }

    private static void Delay(Sh2State state, Sh2Bus memory, uint address)
    {
        if (memory.Sh1 is not null)
        {
            state.Instruction = FetchInstruction(memory, address);
            Sh1Tables.Opcodes[state.Instruction](state, memory);
        }
        else
        {
            state.Instruction = FetchInstruction(memory, address);
            Sh2Opcodes[state.Instruction](state, memory);
        }
        state.PC = unchecked(state.PC - 2);
    }

    internal static bool CheckWait(uint address, int size, Func<uint, int, bool> checkABusWait, uint addressMask, uint addressValue)
    {
        if ((address & addressMask) == addressValue)
        {
            if (checkABusWait(address, size))
                return true;
        }

        return false;
    }

    private static void Add(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            state.R[((state.Instruction & 0x0F00) >> 8)] += state.R[((state.Instruction & 0x00F0) >> 4)];
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Addi(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int cd = (int)(sbyte)(state.Instruction & 0x00FF);
            int b = (state.Instruction & 0x0F00) >> 8;

            state.R[b] += (uint)cd;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Addc(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint tmp0, tmp1;
            int source = (state.Instruction & 0x00F0) >> 4;
            int dest = (state.Instruction & 0x0F00) >> 8;

            tmp1 = state.R[source] + state.R[dest];
            tmp0 = state.R[dest];

            state.R[dest] = tmp1 + state.SR.T;
            if (tmp0 > tmp1)
                state.SR.T = 1;
            else
                state.SR.T = 0;
            if (tmp1 > state.R[dest])
                state.SR.T = 1;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Addv(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int dest, src, ans;
            int n = (state.Instruction & 0x0F00) >> 8;
            int m = (state.Instruction & 0x00F0) >> 4;

            if ((int) state.R[n] >= 0)
                dest = 0;
            else
                dest = 1;

            if ((int) state.R[m] >= 0)
                src = 0;
            else
                src = 1;

            src += dest;
            state.R[n] += state.R[m];

            if ((int) state.R[n] >= 0)
                ans = 0;
            else
                ans = 1;

            ans += dest;

            if (src == 0 || src == 2)
                if (ans == 1)
                    state.SR.T = 1;
                else
                    state.SR.T = 0;
            else
                state.SR.T = 0;

            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void And(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            state.R[((state.Instruction & 0x0F00) >> 8)] &= state.R[((state.Instruction & 0x00F0) >> 4)];
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Andi(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            state.R[0] &= (uint)(state.Instruction & 0x00FF);
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Bf(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            if (state.SR.T == 0)
            {
                int disp = (int)(sbyte)state.Instruction;

                state.PC = state.PC + (uint)(disp << 1) + 4;
                state.Cycles += 3;
            }
            else
            {
                state.PC += 2;
                state.Cycles++;
            }
        }
    }

    private static void Bt(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            if (state.SR.T == 1)
            {
                int disp = (int)(sbyte)state.Instruction;

                state.PC = state.PC + (uint)(disp << 1) + 4;
                state.Cycles += 3;
            }
            else
            {
                state.PC += 2;
                state.Cycles++;
            }
        }
    }

    private static void Clrmac(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            state.MACH = 0;
            state.MACL = 0;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Clrt(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            state.SR.T = 0;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Cmpeq(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            if (state.R[((state.Instruction & 0x0F00) >> 8)] == state.R[((state.Instruction & 0x00F0) >> 4)])
                state.SR.T = 1;
            else
                state.SR.T = 0;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Cmpge(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            if ((int)state.R[((state.Instruction & 0x0F00) >> 8)] >=
                (int)state.R[((state.Instruction & 0x00F0) >> 4)])
                state.SR.T = 1;
            else
                state.SR.T = 0;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Cmpgt(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            if ((int)state.R[((state.Instruction & 0x0F00) >> 8)]>(int)state.R[((state.Instruction & 0x00F0) >> 4)])
                state.SR.T = 1;
            else
                state.SR.T = 0;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Cmphi(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            if ((uint)state.R[((state.Instruction & 0x0F00) >> 8)] >
                (uint)state.R[((state.Instruction & 0x00F0) >> 4)])
                state.SR.T = 1;
            else
                state.SR.T = 0;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Cmphs(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            if ((uint)state.R[((state.Instruction & 0x0F00) >> 8)] >=
                (uint)state.R[((state.Instruction & 0x00F0) >> 4)])
                state.SR.T = 1;
            else
                state.SR.T = 0;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Cmpim(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int imm;
            int i = (state.Instruction & 0x00FF);

            imm = (int)(sbyte)i;

            if (state.R[0] == (uint) imm)
                state.SR.T = 1;
            else
                state.SR.T = 0;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Cmppl(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            if ((int)state.R[((state.Instruction & 0x0F00) >> 8)]>0)
                state.SR.T = 1;
            else
                state.SR.T = 0;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Cmppz(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            if ((int)state.R[((state.Instruction & 0x0F00) >> 8)] >= 0)
                state.SR.T = 1;
            else
                state.SR.T = 0;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Cmpstr(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint temp;
            uint HH, HL, LH, LL;
            int m = (state.Instruction & 0x00F0) >> 4;
            int n = (state.Instruction & 0x0F00) >> 8;
            temp = state.R[n] ^ state.R[m];
            HH = (temp >> 24) & 0x000000FF;
            HL = (temp >> 16) & 0x000000FF;
            LH = (temp >> 8) & 0x000000FF;
            LL = temp & 0x000000FF;
            HH = HH != 0 && HL != 0 && LH != 0 && LL != 0 ? 1u : 0u;
            if (HH == 0)
                state.SR.T = 1;
            else
                state.SR.T = 0;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Div0s(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = (state.Instruction & 0x00F0) >> 4;
            int n = (state.Instruction & 0x0F00) >> 8;
            if ((state.R[n] & 0x80000000) == 0)
                state.SR.Q = 0;
            else
            state.SR.Q = 1;
            if ((state.R[m] & 0x80000000) == 0)
                state.SR.M = 0;
            else
            state.SR.M = 1;
            state.SR.T = state.SR.M != state.SR.Q ? 1u : 0u;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Div0u(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            state.SR.M = state.SR.Q = state.SR.T = 0;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Div1(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint tmp0;
            byte oldQ, tmp1;
            int m = (state.Instruction & 0x00F0) >> 4;
            int n = (state.Instruction & 0x0F00) >> 8;

            oldQ = (byte)state.SR.Q;
            state.SR.Q = (0x80000000 & state.R[n]) != 0 ? 1u : 0u;
            state.R[n] <<= 1;
            state.R[n] |= (uint) state.SR.T;

            switch (oldQ)
            {
                case 0:
                    switch (state.SR.M)
                    {
                        case 0:
                            tmp0 = state.R[n];
                            state.R[n] -= state.R[m];
                            tmp1 = state.R[n] > tmp0 ? (byte)1 : (byte)0;
                            switch (state.SR.Q)
                            {
                                case 0:
                                    state.SR.Q = tmp1;
                                    break;
                                case 1:
                                    state.SR.Q = tmp1 == 0 ? 1u : 0u;
                                    break;
                            }
                            break;
                        case 1:
                            tmp0 = state.R[n];
                            state.R[n] += state.R[m];
                            tmp1 = state.R[n] < tmp0 ? (byte)1 : (byte)0;
                            switch (state.SR.Q)
                            {
                                case 0:
                                    state.SR.Q = tmp1 == 0 ? 1u : 0u;
                                    break;
                                case 1:
                                    state.SR.Q = tmp1;
                                    break;
                            }
                            break;
                    }
                    break;
                case 1:
                    switch (state.SR.M)
                    {
                        case 0:
                            tmp0 = state.R[n];
                            state.R[n] += state.R[m];
                            tmp1 = state.R[n] < tmp0 ? (byte)1 : (byte)0;
                            switch (state.SR.Q)
                            {
                                case 0:
                                    state.SR.Q = tmp1;
                                    break;
                                case 1:
                                    state.SR.Q = tmp1 == 0 ? 1u : 0u;
                                    break;
                            }
                            break;
                        case 1:
                            tmp0 = state.R[n];
                            state.R[n] -= state.R[m];
                            tmp1 = state.R[n] > tmp0 ? (byte)1 : (byte)0;
                            switch (state.SR.Q)
                            {
                                case 0:
                                    state.SR.Q = tmp1 == 0 ? 1u : 0u;
                                    break;
                                case 1:
                                    state.SR.Q = tmp1;
                                    break;
                            }
                            break;
                    }
                    break;
            }
            state.SR.T = state.SR.Q == state.SR.M ? 1u : 0u;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Dmuls(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint RnL, RnH, RmL, RmH, Res0, Res1, Res2;
            uint temp0, temp1, temp2, temp3;
            int tempm, tempn, fnLmL;
            int m = (state.Instruction & 0x00F0) >> 4;
            int n = (state.Instruction & 0x0F00) >> 8;

            tempn = (int)state.R[n];
            tempm = (int)state.R[m];
            if (tempn < 0)
                tempn = 0 - tempn;
            if (tempm < 0)
                tempm = 0 - tempm;
            if ((int) (state.R[n] ^ state.R[m]) < 0)
                fnLmL = -1;
            else
                fnLmL = 0;

            temp1 = (uint) tempn;
            temp2 = (uint) tempm;

            RnL = temp1 & 0x0000FFFF;
            RnH = (temp1 >> 16) & 0x0000FFFF;
            RmL = temp2 & 0x0000FFFF;
            RmH = (temp2 >> 16) & 0x0000FFFF;

            temp0 = RmL * RnL;
            temp1 = RmH * RnL;
            temp2 = RmL * RnH;
            temp3 = RmH * RnH;

            Res2 = 0;
            Res1 = temp1 + temp2;
            if (Res1 < temp1)
                Res2 += 0x00010000;

            temp1 = (Res1 << 16) & 0xFFFF0000;
            Res0 = temp0 + temp1;
            if (Res0 < temp0)
                Res2++;

            Res2 = Res2 + ((Res1 >> 16) & 0x0000FFFF) + temp3;

            if (fnLmL < 0)
            {
                Res2 = ~Res2;
                if (Res0 == 0)
                    Res2++;
                else
                    Res0 =(~Res0) + 1;
            }
            state.MACH = Res2;
            state.MACL = Res0;
            state.PC += 2;
            state.Cycles += 2;
        }
    }

    private static void Dmulu(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint RnL, RnH, RmL, RmH, Res0, Res1, Res2;
            uint temp0, temp1, temp2, temp3;
            int m = (state.Instruction & 0x00F0) >> 4;
            int n = (state.Instruction & 0x0F00) >> 8;

            RnL = state.R[n] & 0x0000FFFF;
            RnH = (state.R[n] >> 16) & 0x0000FFFF;
            RmL = state.R[m] & 0x0000FFFF;
            RmH = (state.R[m] >> 16) & 0x0000FFFF;

            temp0 = RmL * RnL;
            temp1 = RmH * RnL;
            temp2 = RmL * RnH;
            temp3 = RmH * RnH;

            Res2 = 0;
            Res1 = temp1 + temp2;
            if (Res1 < temp1)
                Res2 += 0x00010000;

            temp1 = (Res1 << 16) & 0xFFFF0000;
            Res0 = temp0 + temp1;
            if (Res0 < temp0)
                Res2++;

            Res2 = Res2 + ((Res1 >> 16) & 0x0000FFFF) + temp3;

            state.MACH = Res2;
            state.MACL = Res0;
            state.PC += 2;
            state.Cycles += 2;
        }
    }

    private static void Dt(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int n = (state.Instruction & 0x0F00) >> 8;

            state.R[n]--;
            if (state.R[n] == 0)
                state.SR.T = 1;
            else
                state.SR.T = 0;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Extsb(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = (state.Instruction & 0x00F0) >> 4;
            int n = (state.Instruction & 0x0F00) >> 8;

            state.R[n] = (uint)(sbyte)state.R[m];
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Extsw(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = (state.Instruction & 0x00F0) >> 4;
            int n = (state.Instruction & 0x0F00) >> 8;

            state.R[n] = (uint)(short)state.R[m];
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Extub(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = (state.Instruction & 0x00F0) >> 4;
            int n = (state.Instruction & 0x0F00) >> 8;

            state.R[n] = (uint)(byte)state.R[m];
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Extuw(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = (state.Instruction & 0x00F0) >> 4;
            int n = (state.Instruction & 0x0F00) >> 8;

            state.R[n] = (uint)(ushort)state.R[m];
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Ldcgbr(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            state.GBR = state.R[((state.Instruction & 0x0F00) >> 8)];
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Ldcsr(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            state.SR.All = state.R[((state.Instruction & 0x0F00) >> 8)] & 0x000003F3;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Ldcvbr(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = (state.Instruction & 0x0F00) >> 8;

            state.VBR = state.R[m];
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Ldsmach(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            state.MACH = state.R[((state.Instruction & 0x0F00) >> 8)];
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Ldsmacl(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            state.MACL = state.R[((state.Instruction & 0x0F00) >> 8)];
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Ldspr(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            state.PR = state.R[((state.Instruction & 0x0F00) >> 8)];
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Mov(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            state.R[((state.Instruction & 0x0F00) >> 8)] = state.R[((state.Instruction & 0x00F0) >> 4)];
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Mova(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int disp = (state.Instruction & 0x00FF);

            state.R[0] = ((state.PC + 4) & 0xFFFFFFFC) + (uint)(disp << 2);
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Movi(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int i = (state.Instruction & 0x00FF);
            int n = (state.Instruction & 0x0F00) >> 8;

            state.R[n] = (uint)(sbyte)i;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Movt(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            state.R[((state.Instruction & 0x0F00) >> 8)] = (0x00000001 & state.SR.All);
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Mull(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = (state.Instruction & 0x00F0) >> 4;
            int n = (state.Instruction & 0x0F00) >> 8;

            state.MACL = state.R[n] * state.R[m];
            state.PC += 2;
            state.Cycles += 2;
        }
    }

    private static void Muls(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = (state.Instruction & 0x00F0) >> 4;
            int n = (state.Instruction & 0x0F00) >> 8;

            state.MACL = (uint)((int)(short)state.R[n] * (int)(short)state.R[m]);
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Mulu(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = (state.Instruction & 0x00F0) >> 4;
            int n = (state.Instruction & 0x0F00) >> 8;

            state.MACL = ((uint)(ushort)state.R[n] * (uint)(ushort)state.R[m]);
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Neg(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            state.R[((state.Instruction & 0x0F00) >> 8)] = 0 - state.R[((state.Instruction & 0x00F0) >> 4)];
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Negc(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint temp;
            int m = (state.Instruction & 0x00F0) >> 4;
            int n = (state.Instruction & 0x0F00) >> 8;

            temp = 0 - state.R[m];
            state.R[n] = temp - state.SR.T;
            if (0 < temp)
                state.SR.T = 1;
            else
                state.SR.T = 0;
            if (temp < state.R[n])
                state.SR.T = 1;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Nop(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Not(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            state.R[((state.Instruction & 0x0F00) >> 8)] = ~state.R[((state.Instruction & 0x00F0) >> 4)];
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Or(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            state.R[((state.Instruction & 0x0F00) >> 8)] |= state.R[((state.Instruction & 0x00F0) >> 4)];
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Ori(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            state.R[0] |= (uint)(state.Instruction & 0x00FF);
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Rotcl(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int temp;
            int n = (state.Instruction & 0x0F00) >> 8;

            if ((state.R[n] & 0x80000000) == 0)
                temp = 0;
            else
                temp = 1;

            state.R[n] <<= 1;

            if (state.SR.T == 1)
                state.R[n] |= 0x00000001;
            else
                state.R[n] &= 0xFFFFFFFE;

            if (temp == 1)
                state.SR.T = 1;
            else
                state.SR.T = 0;

            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Rotcr(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int temp;
            int n = (state.Instruction & 0x0F00) >> 8;

            if ((state.R[n] & 0x00000001) == 0)
                temp = 0;
            else
                temp = 1;

            state.R[n] >>= 1;

            if (state.SR.T == 1)
                state.R[n] |= 0x80000000;
            else
                state.R[n] &= 0x7FFFFFFF;

            if (temp == 1)
                state.SR.T = 1;
            else
                state.SR.T = 0;

            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Rotl(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int n = (state.Instruction & 0x0F00) >> 8;

            if ((state.R[n] & 0x80000000) == 0)
                state.SR.T = 0;
            else
                state.SR.T = 1;

            state.R[n] <<= 1;

            if (state.SR.T == 1)
                state.R[n] |= 0x00000001;
            else
                state.R[n] &= 0xFFFFFFFE;

            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Rotr(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int n = (state.Instruction & 0x0F00) >> 8;

            if ((state.R[n] & 0x00000001) == 0)
                state.SR.T = 0;
            else
                state.SR.T = 1;

            state.R[n] >>= 1;

            if (state.SR.T == 1)
                state.R[n] |= 0x80000000;
            else
                state.R[n] &= 0x7FFFFFFF;

            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Sett(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            state.SR.T = 1;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Shal(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int n = (state.Instruction & 0x0F00) >> 8;
            if ((state.R[n] & 0x80000000) == 0)
                state.SR.T = 0;
            else
                state.SR.T = 1;
            state.R[n] <<= 1;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Shar(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int temp;
            int n = (state.Instruction & 0x0F00) >> 8;

            if ((state.R[n] & 0x00000001) == 0)
                state.SR.T = 0;
            else
                state.SR.T = 1;

            if ((state.R[n] & 0x80000000) == 0)
                temp = 0;
            else
                temp = 1;

            state.R[n] >>= 1;

            if (temp == 1)
                state.R[n] |= 0x80000000;
            else
                state.R[n] &= 0x7FFFFFFF;

            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Shll(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int n = (state.Instruction & 0x0F00) >> 8;

            if ((state.R[n] & 0x80000000) == 0)
                state.SR.T = 0;
            else
                state.SR.T = 1;

            state.R[n] <<= 1;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Shll2(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            state.R[((state.Instruction & 0x0F00) >> 8)] <<= 2;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Shll8(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            state.R[((state.Instruction & 0x0F00) >> 8)] <<= 8;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Shll16(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            state.R[((state.Instruction & 0x0F00) >> 8)] <<= 16;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Shlr(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int n = (state.Instruction & 0x0F00) >> 8;

            if ((state.R[n] & 0x00000001) == 0)
                state.SR.T = 0;
            else
                state.SR.T = 1;

            state.R[n] >>= 1;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Shlr2(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int n = (state.Instruction & 0x0F00) >> 8;
            state.R[n] >>= 2;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Shlr8(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int n = (state.Instruction & 0x0F00) >> 8;
            state.R[n] >>= 8;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Shlr16(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int n = (state.Instruction & 0x0F00) >> 8;
            state.R[n] >>= 16;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Stcgbr(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int n = (state.Instruction & 0x0F00) >> 8;
            state.R[n] = state.GBR;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Stcsr(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int n = (state.Instruction & 0x0F00) >> 8;
            state.R[n] = state.SR.All;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Stcvbr(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int n = (state.Instruction & 0x0F00) >> 8;
            state.R[n] = state.VBR;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Stsmach(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int n = (state.Instruction & 0x0F00) >> 8;
            state.R[n] = state.MACH;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Stsmacl(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int n = (state.Instruction & 0x0F00) >> 8;
            state.R[n] = state.MACL;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Stspr(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int n = (state.Instruction & 0x0F00) >> 8;
            state.R[n] = state.PR;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Sub(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = (state.Instruction & 0x00F0) >> 4;
            int n = (state.Instruction & 0x0F00) >> 8;
            state.R[n] -= state.R[m];
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Subc(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = (state.Instruction & 0x00F0) >> 4;
            int n = (state.Instruction & 0x0F00) >> 8;
            uint tmp0, tmp1;

            tmp1 = state.R[n] - state.R[m];
            tmp0 = state.R[n];
            state.R[n] = tmp1 - state.SR.T;

            if (tmp0 < tmp1)
                state.SR.T = 1;
            else
                state.SR.T = 0;

            if (tmp1 < state.R[n])
                state.SR.T = 1;

            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Subv(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = (state.Instruction & 0x00F0) >> 4;
            int n = (state.Instruction & 0x0F00) >> 8;
            int dest, src, ans;

            if ((int)state.R[n] >= 0)
                dest = 0;
            else
                dest = 1;

            if ((int)state.R[m] >= 0)
                src = 0;
            else
                src = 1;

            src += dest;
            state.R[n] -= state.R[m];

            if ((int)state.R[n] >= 0)
                ans = 0;
            else
                ans = 1;

            ans += dest;

            if (src == 1)
            {
            if (ans == 1)
                state.SR.T = 1;
            else
                state.SR.T = 0;
            }
            else
                state.SR.T = 0;

            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Swapb(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint temp0, temp1;
            int m = (state.Instruction & 0x00F0) >> 4;
            int n = (state.Instruction & 0x0F00) >> 8;

            temp0 = state.R[m] & 0xffff0000;
            temp1 = (state.R[m] & 0x000000ff) << 8;
            state.R[n] = (state.R[m] >> 8) & 0x000000ff;
            state.R[n] = state.R[n] | temp1 | temp0;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Swapw(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint temp;
            int m = (state.Instruction & 0x00F0) >> 4;
            int n = (state.Instruction & 0x0F00) >> 8;
            temp = (state.R[m] >> 16) & 0x0000FFFF;
            state.R[n] = state.R[m] << 16;
            state.R[n] |= temp;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Tst(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = (state.Instruction & 0x00F0) >> 4;
            int n = (state.Instruction & 0x0F00) >> 8;

            if ((state.R[n] & state.R[m]) == 0)
                state.SR.T = 1;
            else
                state.SR.T = 0;

            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Tsti(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int temp;
            int i = (state.Instruction & 0x00FF);

            temp = (int)(state.R[0] & (uint)i);

            if (temp == 0)
                state.SR.T = 1;
            else
                state.SR.T = 0;

            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Xor(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int b = (state.Instruction & 0x0F00) >> 8;
            int c = (state.Instruction & 0x00F0) >> 4;

            state.R[b] ^= state.R[c];
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Xori(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int source = (state.Instruction & 0x00FF);
            state.R[0] ^= (uint)source;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Xtrct(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint temp;
            int m = (state.Instruction & 0x00F0) >> 4;
            int n = (state.Instruction & 0x0F00) >> 8;

            temp = (state.R[m] << 16) & 0xFFFF0000;
            state.R[n] = (state.R[n] >> 16) & 0x0000FFFF;
            state.R[n] |= temp;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Sleep(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            state.Cycles += 3;
        }
    }

    private static void Undecoded(Sh2State state, Sh2Bus memory)
    {
        if (memory.HandleBiosFunction())
            return;

        unchecked
        {
            uint vectnum;

            state.R[15]-=4;
            memory.Write32(state.R[15], state.SR.All);

            state.R[15]-=4;
            memory.Write32(state.R[15], state.PC + 2);

            vectnum = 4;

            state.PC = memory.Read32(state.VBR + (vectnum << 2));
            state.Cycles++;
        }
    }

    private static void Andm(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int temp;
            int source = (state.Instruction & 0x00FF);

            temp = (int)memory.Read8(state.GBR + state.R[0]);
            temp &= source;
            memory.Write8((state.GBR + state.R[0]), (byte)temp);
            state.PC += 2;
            state.Cycles += 3;
        }
    }

    private static void Bfs(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            if (state.SR.T == 0)
            {
                int disp = (int)(sbyte)state.Instruction;
                uint temp = state.PC;

                state.PC = state.PC + (uint)(disp << 1) + 4;

                state.Cycles += 2;
                Delay(state, memory, temp + 2);
            }
            else
            {
                state.PC += 2;
                state.Cycles++;
            }
        }
    }

    private static void Bra(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int disp = (state.Instruction & 0x0FFF);
            uint temp = state.PC;

            if ((disp & 0x800) != 0)
                disp |= (int)0xFFFFF000;

            state.PC = state.PC + (uint)(disp << 1) + 4;

            state.Cycles += 2;
            Delay(state, memory, temp + 2);
        }
    }

    private static void Braf(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint temp;
            int m = ((state.Instruction & 0x0F00) >> 8);

            temp = state.PC;
            state.PC += state.R[m] + 4;

            state.Cycles += 2;
            Delay(state, memory, temp + 2);
        }
    }

    private static void Bsr(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint temp;
            int disp = (state.Instruction & 0x0FFF);

            temp = state.PC;
            if ((disp & 0x800) != 0) disp |= (int)0xFFFFF000;
            state.PR = state.PC + 4;
            state.PC = state.PC + (uint)(disp << 1) + 4;

            state.Cycles += 2;
            Delay(state, memory, temp + 2);
        }
    }

    private static void Bsrf(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint temp = state.PC;
            state.PR = state.PC + 4;
            state.PC += state.R[((state.Instruction & 0x0F00) >> 8)] + 4;
            state.Cycles += 2;
            Delay(state, memory, temp + 2);
        }
    }

    private static void Bts(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            if (state.SR.T != 0)
            {
                int disp = (int)(sbyte)state.Instruction;
                uint temp = state.PC;

                state.PC += (uint)((disp << 1) + 4);
                state.Cycles += 2;
                Delay(state, memory, temp + 2);
            }
            else
            {
                state.PC+=2;
                state.Cycles++;
            }
        }
    }

    private static void Jmp(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint temp;
            int m = ((state.Instruction & 0x0F00) >> 8);

            temp = state.PC;
            state.PC = state.R[m];
            state.Cycles += 2;
            Delay(state, memory, temp + 2);
        }
    }

    private static void Jsr(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint temp;
            int m = ((state.Instruction & 0x0F00) >> 8);

            temp = state.PC;
            state.PR = state.PC + 4;
            state.PC = state.R[m];
            state.Cycles += 2;
            Delay(state, memory, temp + 2);
        }
    }

    private static void Ldcmgbr(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = ((state.Instruction & 0x0F00) >> 8);

            state.GBR = memory.Read32(state.R[m]);
            state.R[m] += 4;
            state.PC += 2;
            state.Cycles += 3;
        }
    }

    private static void Ldcmsr(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = ((state.Instruction & 0x0F00) >> 8);

            state.SR.All = memory.Read32(state.R[m]) & 0x000003F3;
            state.R[m] += 4;
            state.PC += 2;
            state.Cycles += 3;
        }
    }

    private static void Ldcmvbr(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = ((state.Instruction & 0x0F00) >> 8);

            state.VBR = memory.Read32(state.R[m]);
            state.R[m] += 4;
            state.PC += 2;
            state.Cycles += 3;
        }
    }

    private static void Ldsmmach(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = ((state.Instruction & 0x0F00) >> 8);
            state.MACH = memory.Read32(state.R[m]);
            state.R[m] += 4;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Ldsmmacl(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = ((state.Instruction & 0x0F00) >> 8);
            state.MACL = memory.Read32(state.R[m]);
            state.R[m] += 4;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Ldsmpr(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = ((state.Instruction & 0x0F00) >> 8);
            state.PR = memory.Read32(state.R[m]);
            state.R[m] += 4;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Macl(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint RnL, RnH, RmL, RmH, Res0, Res1, Res2;
            uint temp0, temp1, temp2, temp3;
            int tempm, tempn, fnLmL;
            int m = ((state.Instruction & 0x00F0) >> 4);
            int n = ((state.Instruction & 0x0F00) >> 8);

            tempn = (int)memory.Read32(state.R[n]);
            state.R[n] += 4;
            tempm = (int)memory.Read32(state.R[m]);
            state.R[m] += 4;

            if ((int) (tempn ^ tempm) < 0)
                fnLmL = -1;
            else
                fnLmL = 0;
            if (tempn < 0)
                tempn = 0 - tempn;
            if (tempm < 0)
                tempm = 0 - tempm;

            temp1 = (uint) tempn;
            temp2 = (uint) tempm;

            RnL = temp1 & 0x0000FFFF;
            RnH = (temp1 >> 16) & 0x0000FFFF;
            RmL = temp2 & 0x0000FFFF;
            RmH = (temp2 >> 16) & 0x0000FFFF;

            temp0 = RmL * RnL;
            temp1 = RmH * RnL;
            temp2 = RmL * RnH;
            temp3 = RmH * RnH;

            Res2 = 0;
            Res1 = temp1 + temp2;
            if (Res1 < temp1)
                Res2 += 0x00010000;

            temp1 = (Res1 << 16) & 0xFFFF0000;
            Res0 = temp0 + temp1;
            if (Res0 < temp0)
                Res2++;

            Res2 = Res2 + ((Res1 >> 16) & 0x0000FFFF) + temp3;

            if (fnLmL < 0)
            {
                Res2 = ~Res2;
                if (Res0==0)
                    Res2++;
                else
                    Res0 = (~Res0) + 1;
            }
            if (state.SR.S == 1)
            {
                Res0 = state.MACL + Res0;
                if (state.MACL>Res0)
                    Res2++;
                if ((state.MACH & 0x00008000) == 0)
                    Res2 += state.MACH | 0xFFFF0000;
                Res2+=(state.MACH & 0x0000FFFF);
                if (((int)Res2<0)&& (Res2<0xFFFF8000))
                {
                    Res2 = 0x00008000;
                    Res0 = 0x00000000;
                }
                if (((int)Res2>0)&& (Res2>0x00007FFF))
                {
                    Res2 = 0x00007FFF;
                    Res0 = 0xFFFFFFFF;
                }

                state.MACH = Res2;
                state.MACL = Res0;
            }
            else
            {
                Res0 = state.MACL + Res0;
                if (state.MACL>Res0)
                    Res2++;
                Res2+=state.MACH;

                state.MACH = Res2;
                state.MACL = Res0;
            }

            state.PC+=2;
            state.Cycles += 3;
        }
    }

    private static void Macw(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int tempm, tempn, dest, src, ans;
            uint templ;
            int m = ((state.Instruction & 0x00F0) >> 4);
            int n = ((state.Instruction & 0x0F00) >> 8);

            tempn = (int)memory.Read16(state.R[n]);
            state.R[n]+=2;
            tempm = (int)memory.Read16(state.R[m]);
            state.R[m]+=2;
            templ = state.MACL;
            tempm = ((int)(short)tempn * (int)(short)tempm);

            if ((int)state.MACL>=0)
                dest = 0;
            else
                dest = 1;
            if ((int)tempm>=0)
            {
                src = 0;
                tempn = 0;
            }
            else
            {
                src = 1;
                tempn = -1;
            }
            src+=dest;
            state.MACL += (uint)tempm;
            if ((int)state.MACL>=0)
                ans = 0;
            else
                ans = 1;
            ans+=dest;
            if (state.SR.S == 1)
            {
                if (ans==1)
                {
                    if (src==0)
                        state.MACL = 0x7FFFFFFF;
                    if (src==2)
                        state.MACL = 0x80000000;
                }
            }
            else
            {
                state.MACH += (uint)tempn;
                if (templ>state.MACL)
                    state.MACH+=1;
            }
            state.PC+=2;
            state.Cycles += 3;
        }
    }

    private static void Movbl(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = ((state.Instruction & 0x00F0) >> 4);
            int n = ((state.Instruction & 0x0F00) >> 8);

            state.R[n] = (uint)(sbyte)memory.Read8(state.R[m]);
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Movbl0(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = ((state.Instruction & 0x00F0) >> 4);
            int n = ((state.Instruction & 0x0F00) >> 8);

            state.R[n] = (uint)(sbyte)memory.Read8(state.R[m] + state.R[0]);
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Movbl4(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = ((state.Instruction & 0x00F0) >> 4);
            uint disp = (uint)(state.Instruction & 0x000F);

            state.R[0] = (uint)(sbyte)memory.Read8(state.R[m] + disp);
            state.PC+=2;
            state.Cycles++;
        }
    }

    private static void Movblg(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint disp = (uint)(state.Instruction & 0x00FF);

            state.R[0] = (uint)(sbyte)memory.Read8(state.GBR + disp);
            state.PC+=2;
            state.Cycles++;
        }
    }

    private static void Movbm(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = ((state.Instruction & 0x00F0) >> 4);
            int n = ((state.Instruction & 0x0F00) >> 8);

            memory.Write8((state.R[n] - 1), (byte)state.R[m]);
            state.R[n] -= 1;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Movbp(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = ((state.Instruction & 0x00F0) >> 4);
            int n = ((state.Instruction & 0x0F00) >> 8);

            state.R[n] = (uint)(sbyte)memory.Read8(state.R[m]);
            if (n != m)
            state.R[m] += 1;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Movbs(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int b = ((state.Instruction & 0x0F00) >> 8);
            int c = ((state.Instruction & 0x00F0) >> 4);

            memory.Write8(state.R[b], (byte)state.R[c]);
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Movbs0(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            memory.Write8(state.R[((state.Instruction & 0x0F00) >> 8)] + state.R[0], (byte)state.R[((state.Instruction & 0x00F0) >> 4)]);
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Movbs4(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint disp = (uint)(state.Instruction & 0x000F);
            int n = ((state.Instruction & 0x00F0) >> 4);

            memory.Write8(state.R[n] + disp, (byte)state.R[0]);
            state.PC+=2;
            state.Cycles++;
        }
    }

    private static void Movbsg(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint disp = (uint)(state.Instruction & 0x00FF);

            memory.Write8(state.GBR + disp, (byte)state.R[0]);
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Movli(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint disp = (uint)(state.Instruction & 0x00FF);
            int n = ((state.Instruction & 0x0F00) >> 8);

            state.R[n] = memory.Read32(((state.PC + 4) & 0xFFFFFFFC) + (disp << 2));
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Movll(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint addr = state.R[((state.Instruction & 0x00F0) >> 4)];

            if (memory.CheckWait(addr, 2))
            {
                state.Cycles++;
                return;
            }

            state.R[((state.Instruction & 0x0F00) >> 8)] = memory.Read32(addr);
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Movll0(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            state.R[((state.Instruction & 0x0F00) >> 8)] = memory.Read32(state.R[((state.Instruction & 0x00F0) >> 4)] + state.R[0]);
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Movll4(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = ((state.Instruction & 0x00F0) >> 4);
            uint disp = (uint)(state.Instruction & 0x000F);
            int n = ((state.Instruction & 0x0F00) >> 8);

            state.R[n] = memory.Read32(state.R[m] + (disp << 2));
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Movllg(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint disp = (uint)(state.Instruction & 0x00FF);

            state.R[0] = memory.Read32(state.GBR + (disp << 2));
            state.PC+=2;
            state.Cycles++;
        }
    }

    private static void Movlm(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = ((state.Instruction & 0x00F0) >> 4);
            int n = ((state.Instruction & 0x0F00) >> 8);

            memory.Write32(state.R[n] - 4, state.R[m]);
            state.R[n] -= 4;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Movlp(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = ((state.Instruction & 0x00F0) >> 4);
            int n = ((state.Instruction & 0x0F00) >> 8);

            state.R[n] = memory.Read32(state.R[m]);
            if (n != m) state.R[m] += 4;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Movls(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int b = ((state.Instruction & 0x0F00) >> 8);
            int c = ((state.Instruction & 0x00F0) >> 4);

            memory.Write32(state.R[b], state.R[c]);
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Movls0(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            memory.Write32(state.R[((state.Instruction & 0x0F00) >> 8)] + state.R[0], state.R[((state.Instruction & 0x00F0) >> 4)]);
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Movls4(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = ((state.Instruction & 0x00F0) >> 4);
            uint disp = (uint)(state.Instruction & 0x000F);
            int n = ((state.Instruction & 0x0F00) >> 8);

            memory.Write32(state.R[n] + (disp << 2), state.R[m]);
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Movlsg(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint disp = (uint)(state.Instruction & 0x00FF);

            memory.Write32(state.GBR + (disp << 2), state.R[0]);
            state.PC+=2;
            state.Cycles++;
        }
    }

    private static void Movwi(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint disp = (uint)(state.Instruction & 0x00FF);
            int n = ((state.Instruction & 0x0F00) >> 8);

            state.R[n] = (uint)(short)memory.Read16(state.PC + (disp << 1) + 4);
            state.PC+=2;
            state.Cycles++;
        }
    }

    private static void Movwl(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = ((state.Instruction & 0x00F0) >> 4);
            int n = ((state.Instruction & 0x0F00) >> 8);
            uint addr = state.R[m];

            if (memory.CheckWait(addr, 1))
            {
                state.Cycles++;
                return;
            }

            state.R[n] = (uint)(short)memory.Read16(addr);
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Movwl0(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = ((state.Instruction & 0x00F0) >> 4);
            int n = ((state.Instruction & 0x0F00) >> 8);

            state.R[n] = (uint)(short)memory.Read16(state.R[m] + state.R[0]);
            state.PC+=2;
            state.Cycles++;
        }
    }

    private static void Movwl4(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = ((state.Instruction & 0x00F0) >> 4);
            uint disp = (uint)(state.Instruction & 0x000F);

            state.R[0] = (uint)(short)memory.Read16(state.R[m] + (disp << 1));
            state.PC+=2;
            state.Cycles++;
        }
    }

    private static void Movwlg(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint disp = (uint)(state.Instruction & 0x00FF);

            state.R[0] = (uint)(short)memory.Read16(state.GBR + (disp << 1));
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Movwm(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = ((state.Instruction & 0x00F0) >> 4);
            int n = ((state.Instruction & 0x0F00) >> 8);

            memory.Write16(state.R[n] - 2, (ushort)state.R[m]);
            state.R[n] -= 2;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Movwp(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = ((state.Instruction & 0x00F0) >> 4);
            int n = ((state.Instruction & 0x0F00) >> 8);

            state.R[n] = (uint)(short)memory.Read16(state.R[m]);
            if (n != m)
                state.R[m] += 2;
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Movws(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int m = ((state.Instruction & 0x00F0) >> 4);
            int n = ((state.Instruction & 0x0F00) >> 8);

            memory.Write16(state.R[n], (ushort)state.R[m]);
            state.PC += 2;
            state.Cycles++;
        }
    }

    private static void Movws0(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            memory.Write16(state.R[((state.Instruction & 0x0F00) >> 8)] + state.R[0], (ushort)state.R[((state.Instruction & 0x00F0) >> 4)]);
            state.PC+=2;
            state.Cycles++;
        }
    }

    private static void Movws4(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint disp = (uint)(state.Instruction & 0x000F);
            int n = ((state.Instruction & 0x00F0) >> 4);

            memory.Write16(state.R[n] + (disp << 1), (ushort)state.R[0]);
            state.PC+=2;
            state.Cycles++;
        }
    }

    private static void Movwsg(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint disp = (uint)(state.Instruction & 0x00FF);

            memory.Write16(state.GBR + (disp << 1), (ushort)state.R[0]);
            state.PC+=2;
            state.Cycles++;
        }
    }

    private static void Orm(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int temp;
            int source = (state.Instruction & 0x00FF);

            temp = (int)memory.Read8(state.GBR + state.R[0]);
            temp |= source;
            memory.Write8(state.GBR + state.R[0], (byte)temp);
            state.PC += 2;
            state.Cycles += 3;
        }
    }

    private static void Rte(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint temp;
            temp = state.PC;
            state.PC = memory.Read32(state.R[15]);
            state.R[15] += 4;
            state.SR.All = memory.Read32(state.R[15]) & 0x000003F3;
            state.R[15] += 4;
            state.Cycles += 4;
            Delay(state, memory, temp + 2);
        }
    }

    private static void Rts(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint temp;

            temp = state.PC;
            state.PC = state.PR;

            state.Cycles += 2;
            Delay(state, memory, temp + 2);
        }
    }

    private static void Stcmgbr(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int n = ((state.Instruction & 0x0F00) >> 8);
            state.R[n]-=4;
            memory.Write32(state.R[n], state.GBR);
            state.PC+=2;
            state.Cycles += 2;
        }
    }

    private static void Stcmsr(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int n = ((state.Instruction & 0x0F00) >> 8);
            state.R[n]-=4;
            memory.Write32(state.R[n], state.SR.All);
            state.PC+=2;
            state.Cycles += 2;
        }
    }

    private static void Stcmvbr(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int n = ((state.Instruction & 0x0F00) >> 8);
            state.R[n]-=4;
            memory.Write32(state.R[n], state.VBR);
            state.PC+=2;
            state.Cycles += 2;
        }
    }

    private static void Stsmmach(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int n = ((state.Instruction & 0x0F00) >> 8);
            state.R[n] -= 4;
            memory.Write32(state.R[n], state.MACH);
            state.PC+=2;
            state.Cycles++;
        }
    }

    private static void Stsmmacl(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int n = ((state.Instruction & 0x0F00) >> 8);
            state.R[n] -= 4;
            memory.Write32(state.R[n], state.MACL);
            state.PC+=2;
            state.Cycles++;
        }
    }

    private static void Stsmpr(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int n = ((state.Instruction & 0x0F00) >> 8);
            state.R[n] -= 4;
            memory.Write32(state.R[n], state.PR);
            state.PC+=2;
            state.Cycles++;
        }
    }

    private static void Tas(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int temp;
            int n = ((state.Instruction & 0x0F00) >> 8);

            temp = (int)memory.Read8(state.R[n]);

            if (temp==0)
                state.SR.T = 1;
            else
                state.SR.T = 0;

            temp|=0x00000080;
            memory.Write8(state.R[n], (byte)temp);
            state.PC+=2;
            state.Cycles += 4;
        }
    }

    private static void Trapa(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            uint imm = (uint)(state.Instruction & 0x00FF);

            state.R[15]-=4;
            memory.Write32(state.R[15], state.SR.All);
            state.R[15]-=4;
            memory.Write32(state.R[15], state.PC + 2);
            state.PC = memory.Read32(state.VBR + (imm << 2));
            state.Cycles += 8;
        }
    }

    private static void Tstm(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int temp;
            int i = (state.Instruction & 0x00FF);

            temp = (int)memory.Read8(state.GBR + state.R[0]);
            temp&=i;

            if (temp==0)
                state.SR.T = 1;
            else
                state.SR.T = 0;

            state.PC+=2;
            state.Cycles += 3;
        }
    }

    private static void Xorm(Sh2State state, Sh2Bus memory)
    {
        unchecked
        {
            int source = (state.Instruction & 0x00FF);
            int temp;

            temp = (int)memory.Read8(state.GBR + state.R[0]);
            temp ^= source;
            memory.Write8(state.GBR + state.R[0], (byte)temp);
            state.PC += 2;
            state.Cycles += 3;
        }
    }

    private static Opcode Decode(bool isSh1, ushort instruction)
        => Sh2InstructionSet.Decode(isSh1, instruction) switch
        {
            Sh2InstructionKind.Add => Add,
            Sh2InstructionKind.Addc => Addc,
            Sh2InstructionKind.Addi => Addi,
            Sh2InstructionKind.Addv => Addv,
            Sh2InstructionKind.And => And,
            Sh2InstructionKind.Andi => Andi,
            Sh2InstructionKind.Andm => Andm,
            Sh2InstructionKind.Bf => Bf,
            Sh2InstructionKind.Bfs => Bfs,
            Sh2InstructionKind.Bra => Bra,
            Sh2InstructionKind.Braf => Braf,
            Sh2InstructionKind.Bsr => Bsr,
            Sh2InstructionKind.Bsrf => Bsrf,
            Sh2InstructionKind.Bt => Bt,
            Sh2InstructionKind.Bts => Bts,
            Sh2InstructionKind.Clrmac => Clrmac,
            Sh2InstructionKind.Clrt => Clrt,
            Sh2InstructionKind.Cmpeq => Cmpeq,
            Sh2InstructionKind.Cmpge => Cmpge,
            Sh2InstructionKind.Cmpgt => Cmpgt,
            Sh2InstructionKind.Cmphi => Cmphi,
            Sh2InstructionKind.Cmphs => Cmphs,
            Sh2InstructionKind.Cmpim => Cmpim,
            Sh2InstructionKind.Cmppl => Cmppl,
            Sh2InstructionKind.Cmppz => Cmppz,
            Sh2InstructionKind.Cmpstr => Cmpstr,
            Sh2InstructionKind.Div0s => Div0s,
            Sh2InstructionKind.Div0u => Div0u,
            Sh2InstructionKind.Div1 => Div1,
            Sh2InstructionKind.Dmuls => Dmuls,
            Sh2InstructionKind.Dmulu => Dmulu,
            Sh2InstructionKind.Dt => Dt,
            Sh2InstructionKind.Extsb => Extsb,
            Sh2InstructionKind.Extsw => Extsw,
            Sh2InstructionKind.Extub => Extub,
            Sh2InstructionKind.Extuw => Extuw,
            Sh2InstructionKind.Jmp => Jmp,
            Sh2InstructionKind.Jsr => Jsr,
            Sh2InstructionKind.Ldcgbr => Ldcgbr,
            Sh2InstructionKind.Ldcmgbr => Ldcmgbr,
            Sh2InstructionKind.Ldcmsr => Ldcmsr,
            Sh2InstructionKind.Ldcmvbr => Ldcmvbr,
            Sh2InstructionKind.Ldcsr => Ldcsr,
            Sh2InstructionKind.Ldcvbr => Ldcvbr,
            Sh2InstructionKind.Ldsmach => Ldsmach,
            Sh2InstructionKind.Ldsmacl => Ldsmacl,
            Sh2InstructionKind.Ldsmmach => Ldsmmach,
            Sh2InstructionKind.Ldsmmacl => Ldsmmacl,
            Sh2InstructionKind.Ldsmpr => Ldsmpr,
            Sh2InstructionKind.Ldspr => Ldspr,
            Sh2InstructionKind.Macl => Macl,
            Sh2InstructionKind.Macw => Macw,
            Sh2InstructionKind.Mov => Mov,
            Sh2InstructionKind.Mova => Mova,
            Sh2InstructionKind.Movbl => Movbl,
            Sh2InstructionKind.Movbl0 => Movbl0,
            Sh2InstructionKind.Movbl4 => Movbl4,
            Sh2InstructionKind.Movblg => Movblg,
            Sh2InstructionKind.Movbm => Movbm,
            Sh2InstructionKind.Movbp => Movbp,
            Sh2InstructionKind.Movbs => Movbs,
            Sh2InstructionKind.Movbs0 => Movbs0,
            Sh2InstructionKind.Movbs4 => Movbs4,
            Sh2InstructionKind.Movbsg => Movbsg,
            Sh2InstructionKind.Movi => Movi,
            Sh2InstructionKind.Movli => Movli,
            Sh2InstructionKind.Movll => Movll,
            Sh2InstructionKind.Movll0 => Movll0,
            Sh2InstructionKind.Movll4 => Movll4,
            Sh2InstructionKind.Movllg => Movllg,
            Sh2InstructionKind.Movlm => Movlm,
            Sh2InstructionKind.Movlp => Movlp,
            Sh2InstructionKind.Movls => Movls,
            Sh2InstructionKind.Movls0 => Movls0,
            Sh2InstructionKind.Movls4 => Movls4,
            Sh2InstructionKind.Movlsg => Movlsg,
            Sh2InstructionKind.Movt => Movt,
            Sh2InstructionKind.Movwi => Movwi,
            Sh2InstructionKind.Movwl => Movwl,
            Sh2InstructionKind.Movwl0 => Movwl0,
            Sh2InstructionKind.Movwl4 => Movwl4,
            Sh2InstructionKind.Movwlg => Movwlg,
            Sh2InstructionKind.Movwm => Movwm,
            Sh2InstructionKind.Movwp => Movwp,
            Sh2InstructionKind.Movws => Movws,
            Sh2InstructionKind.Movws0 => Movws0,
            Sh2InstructionKind.Movws4 => Movws4,
            Sh2InstructionKind.Movwsg => Movwsg,
            Sh2InstructionKind.Mull => Mull,
            Sh2InstructionKind.Muls => Muls,
            Sh2InstructionKind.Mulu => Mulu,
            Sh2InstructionKind.Neg => Neg,
            Sh2InstructionKind.Negc => Negc,
            Sh2InstructionKind.Nop => Nop,
            Sh2InstructionKind.Not => Not,
            Sh2InstructionKind.Or => Or,
            Sh2InstructionKind.Ori => Ori,
            Sh2InstructionKind.Orm => Orm,
            Sh2InstructionKind.Rotcl => Rotcl,
            Sh2InstructionKind.Rotcr => Rotcr,
            Sh2InstructionKind.Rotl => Rotl,
            Sh2InstructionKind.Rotr => Rotr,
            Sh2InstructionKind.Rte => Rte,
            Sh2InstructionKind.Rts => Rts,
            Sh2InstructionKind.Sett => Sett,
            Sh2InstructionKind.Shal => Shal,
            Sh2InstructionKind.Shar => Shar,
            Sh2InstructionKind.Shll => Shll,
            Sh2InstructionKind.Shll16 => Shll16,
            Sh2InstructionKind.Shll2 => Shll2,
            Sh2InstructionKind.Shll8 => Shll8,
            Sh2InstructionKind.Shlr => Shlr,
            Sh2InstructionKind.Shlr16 => Shlr16,
            Sh2InstructionKind.Shlr2 => Shlr2,
            Sh2InstructionKind.Shlr8 => Shlr8,
            Sh2InstructionKind.Sleep => Sleep,
            Sh2InstructionKind.Stcgbr => Stcgbr,
            Sh2InstructionKind.Stcmgbr => Stcmgbr,
            Sh2InstructionKind.Stcmsr => Stcmsr,
            Sh2InstructionKind.Stcmvbr => Stcmvbr,
            Sh2InstructionKind.Stcsr => Stcsr,
            Sh2InstructionKind.Stcvbr => Stcvbr,
            Sh2InstructionKind.Stsmach => Stsmach,
            Sh2InstructionKind.Stsmacl => Stsmacl,
            Sh2InstructionKind.Stsmmach => Stsmmach,
            Sh2InstructionKind.Stsmmacl => Stsmmacl,
            Sh2InstructionKind.Stsmpr => Stsmpr,
            Sh2InstructionKind.Stspr => Stspr,
            Sh2InstructionKind.Sub => Sub,
            Sh2InstructionKind.Subc => Subc,
            Sh2InstructionKind.Subv => Subv,
            Sh2InstructionKind.Swapb => Swapb,
            Sh2InstructionKind.Swapw => Swapw,
            Sh2InstructionKind.Tas => Tas,
            Sh2InstructionKind.Trapa => Trapa,
            Sh2InstructionKind.Tst => Tst,
            Sh2InstructionKind.Tsti => Tsti,
            Sh2InstructionKind.Tstm => Tstm,
            Sh2InstructionKind.Xor => Xor,
            Sh2InstructionKind.Xori => Xori,
            Sh2InstructionKind.Xorm => Xorm,
            Sh2InstructionKind.Xtrct => Xtrct,
            _ => Undecoded,
        };

    internal static void HandleInterrupts(Sh2State state, Sh2Bus memory)
    {
        if (state.NumberOfInterrupts == 0)
            return;

        Sh2State.Interrupt interrupt = state.Interrupts[state.NumberOfInterrupts - 1];
        if (interrupt.Level <= state.SR.I)
            return;

        state.R[15] -= 4;
        memory.Write32(state.R[15], state.SR.All);
        state.R[15] -= 4;
        memory.Write32(state.R[15], state.PC);
        state.SR.I = interrupt.Level;
        state.PC = memory.Read32(state.VBR + ((uint)interrupt.Vector << 2));
        state.NumberOfInterrupts--;
        state.IsIdle = false;
    }

    internal static void Execute(Sh2State state, Sh2Bus memory, uint cycles)
    {
        HandleInterrupts(state, memory);

        if (!memory.CacheEmulationEnabled)
        {
            if (state.IsIdle)
                ParseIdle(state, memory, cycles);
            else
                CheckIdle(state, memory, cycles);
        }

        while (state.Cycles < cycles && !state.ExecutionExitRequested)
        {
            state.Instruction = FetchInstruction(memory, state.PC);
            Sh2Opcodes[state.Instruction](state, memory);
        }

    }

    internal static void ExecuteSh1(Sh2State state, Sh2Bus memory, uint cycles)
    {
        var sh1 = memory.Sh1!;
        HandleInterrupts(state, memory);

        while (state.Cycles < cycles && !state.ExecutionExitRequested)
        {
            uint cyclesBefore = state.Cycles;
            state.Instruction = FetchInstruction(memory, state.PC);
            Sh1Tables.Opcodes[state.Instruction](state, memory);
            sh1.ExecuteDma(unchecked((int)(state.Cycles - cyclesBefore)));
        }
    }

    internal static void SendInterrupt(Sh2State state, byte vector, byte level)
    {
        for (uint i = 0; i < state.NumberOfInterrupts; i++)
        {
            if (state.Interrupts[i].Vector == vector)
                return;
        }

        state.Interrupts[state.NumberOfInterrupts] = new Sh2State.Interrupt(vector, level);
        state.NumberOfInterrupts++;

        for (uint i = 0; i < state.NumberOfInterrupts - 1; i++)
        {
            for (uint j = i + 1; j < state.NumberOfInterrupts; j++)
            {
                if (state.Interrupts[i].Level > state.Interrupts[j].Level)
                {
                    Sh2State.Interrupt interrupt = state.Interrupts[i];
                    state.Interrupts[i] = state.Interrupts[j];
                    state.Interrupts[j] = interrupt;
                }
            }
        }
    }
    internal static void PrepareNativeExecution(Sh2State state, Sh2Bus memory, uint cycles, bool isSh1)
    {
        HandleInterrupts(state, memory);
        if (!isSh1 && !memory.CacheEmulationEnabled)
        {
            if (state.IsIdle) ParseIdle(state, memory, cycles);
            else CheckIdle(state, memory, cycles);
        }
    }
    internal static void ExecuteAcquiredCold(Sh2State state, Sh2Bus memory, bool isSh1)
    {
        if (isSh1) Sh1Tables.Opcodes[state.Instruction](state, memory);
        else Sh2Opcodes[state.Instruction](state, memory);
    }

}
