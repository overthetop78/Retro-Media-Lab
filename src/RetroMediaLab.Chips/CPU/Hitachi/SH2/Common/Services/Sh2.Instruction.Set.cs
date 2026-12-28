using InstructionKind = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Enums.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;

internal static class Sh2InstructionSet
{
    private static readonly InstructionKind[] Kinds =
    [
        InstructionKind.Movbs0, InstructionKind.Movws0, InstructionKind.Movls0, InstructionKind.Mull,
        InstructionKind.Movbl0, InstructionKind.Movwl0, InstructionKind.Movll0, InstructionKind.Macl,
        InstructionKind.Movls4, InstructionKind.Movbs, InstructionKind.Movws, InstructionKind.Movls,
        InstructionKind.Movbm, InstructionKind.Movwm, InstructionKind.Movlm, InstructionKind.Div0s,
        InstructionKind.Tst, InstructionKind.And, InstructionKind.Xor, InstructionKind.Or,
        InstructionKind.Cmpstr, InstructionKind.Xtrct, InstructionKind.Mulu, InstructionKind.Muls,
        InstructionKind.Cmpeq, InstructionKind.Cmphs, InstructionKind.Cmpge, InstructionKind.Div1,
        InstructionKind.Dmulu, InstructionKind.Cmphi, InstructionKind.Cmpgt, InstructionKind.Sub,
        InstructionKind.Subc, InstructionKind.Subv, InstructionKind.Add, InstructionKind.Dmuls,
        InstructionKind.Addc, InstructionKind.Addv, InstructionKind.Macw, InstructionKind.Movll4,
        InstructionKind.Movbl, InstructionKind.Movwl, InstructionKind.Movll, InstructionKind.Mov,
        InstructionKind.Movbp, InstructionKind.Movwp, InstructionKind.Movlp, InstructionKind.Not,
        InstructionKind.Swapb, InstructionKind.Swapw, InstructionKind.Negc, InstructionKind.Neg,
        InstructionKind.Extub, InstructionKind.Extuw, InstructionKind.Extsb, InstructionKind.Extsw,
        InstructionKind.Addi, InstructionKind.Movwi, InstructionKind.Bra, InstructionKind.Bsr,
        InstructionKind.Movli, InstructionKind.Movi, InstructionKind.Movbs4, InstructionKind.Movws4,
        InstructionKind.Movbl4, InstructionKind.Movwl4, InstructionKind.Cmpim, InstructionKind.Bt,
        InstructionKind.Bf, InstructionKind.Bts, InstructionKind.Bfs, InstructionKind.Movbsg,
        InstructionKind.Movwsg, InstructionKind.Movlsg, InstructionKind.Trapa, InstructionKind.Movblg,
        InstructionKind.Movwlg, InstructionKind.Movllg, InstructionKind.Mova, InstructionKind.Tsti,
        InstructionKind.Andi, InstructionKind.Xori, InstructionKind.Ori, InstructionKind.Tstm,
        InstructionKind.Andm, InstructionKind.Xorm, InstructionKind.Orm, InstructionKind.Stcsr,
        InstructionKind.Bsrf, InstructionKind.Stsmach, InstructionKind.Stcgbr, InstructionKind.Stsmacl,
        InstructionKind.Stcvbr, InstructionKind.Braf, InstructionKind.Movt, InstructionKind.Stspr,
        InstructionKind.Shll, InstructionKind.Shlr, InstructionKind.Stsmmach, InstructionKind.Stcmsr,
        InstructionKind.Rotl, InstructionKind.Rotr, InstructionKind.Ldsmmach, InstructionKind.Ldcmsr,
        InstructionKind.Shll2, InstructionKind.Shlr2, InstructionKind.Ldsmach, InstructionKind.Jsr,
        InstructionKind.Ldcsr, InstructionKind.Dt, InstructionKind.Cmppz, InstructionKind.Stsmmacl,
        InstructionKind.Stcmgbr, InstructionKind.Cmppl, InstructionKind.Ldsmmacl, InstructionKind.Ldcmgbr,
        InstructionKind.Shll8, InstructionKind.Shlr8, InstructionKind.Ldsmacl, InstructionKind.Tas,
        InstructionKind.Ldcgbr, InstructionKind.Shal, InstructionKind.Shar, InstructionKind.Stsmpr,
        InstructionKind.Stcmvbr, InstructionKind.Rotcl, InstructionKind.Rotcr, InstructionKind.Ldsmpr,
        InstructionKind.Ldcmvbr, InstructionKind.Shll16, InstructionKind.Shlr16, InstructionKind.Ldspr,
        InstructionKind.Jmp, InstructionKind.Ldcvbr, InstructionKind.Clrt, InstructionKind.Nop,
        InstructionKind.Rts, InstructionKind.Sett, InstructionKind.Div0u, InstructionKind.Sleep,
        InstructionKind.Clrmac, InstructionKind.Rte, InstructionKind.Undecoded,
    ];

    // Instruction latency excluding bus waits, taken branches and sleep.
    // RTE pays the remaining branch cycle in delaySlot / ScheduleBranch.
    private static readonly byte[] BaseClocks = CreateBaseClocks();
    private static readonly bool[] RegisterOperations = Array.ConvertAll(Kinds, IsRegisterKind);
    private static readonly bool[] DelayedBranches = Array.ConvertAll(Kinds, kind =>
        kind is InstructionKind.Bts or InstructionKind.Bfs or InstructionKind.Bra or InstructionKind.Bsr
            or InstructionKind.Braf or InstructionKind.Bsrf or InstructionKind.Jmp or InstructionKind.Jsr
            or InstructionKind.Rts);

    private static byte[] CreateBaseClocks()
    {
        ReadOnlySpan<InstructionKind> kinds = Kinds;
        var clocks = new byte[kinds.Length];
        for (int i = 0; i < kinds.Length; i++)
            clocks[i] = kinds[i] switch
            {
                InstructionKind.Mull or InstructionKind.Dmuls or InstructionKind.Dmulu or
                InstructionKind.Stcmsr or InstructionKind.Stcmgbr or InstructionKind.Stcmvbr => 2,
                InstructionKind.Macl or InstructionKind.Macw or InstructionKind.Rte or
                InstructionKind.Ldcmsr or InstructionKind.Ldcmgbr or InstructionKind.Ldcmvbr or
                InstructionKind.Tstm or InstructionKind.Andm or InstructionKind.Orm or InstructionKind.Xorm => 3,
                InstructionKind.Tas => 4,
                _ => 1
            };
        return clocks;
    }

    internal static int InstructionClocks(byte type) => BaseClocks[type];

    // Only instructions which cannot touch memory, change interrupt state, branch,
    // trap, or observe the current PC can share one completion boundary.
    internal static bool IsRegisterOperation(ushort opcode)
        => RegisterOperations[Sh2OpcodeTable.Types[opcode]];

    internal static bool IsDelayedBranch(ushort opcode)
        => DelayedBranches[Sh2OpcodeTable.Types[opcode]];

    internal static bool IsSequenceEnd(ushort opcode, bool waitForRead, bool polling)
    {
        byte type = Sh2OpcodeTable.Types[opcode];
        if (BaseClocks[type] != 1) return false;
        return Kinds[type] switch
        {
            InstructionKind.Bt or InstructionKind.Bf or InstructionKind.Bts or InstructionKind.Bfs
                or InstructionKind.Bra or InstructionKind.Bsr or InstructionKind.Bsrf or InstructionKind.Braf
                or InstructionKind.Jmp or InstructionKind.Jsr or InstructionKind.Rts => true,
            InstructionKind.Movwl or InstructionKind.Movll => !waitForRead,
            InstructionKind.Movblg or InstructionKind.Movbl => !polling,
            InstructionKind.Movwi or InstructionKind.Movli or InstructionKind.Mova
                or InstructionKind.Movbp or InstructionKind.Movwp or InstructionKind.Movlp
                or InstructionKind.Movbl0 or InstructionKind.Movwl0 or InstructionKind.Movll0
                or InstructionKind.Movbl4 or InstructionKind.Movwl4 or InstructionKind.Movll4
                or InstructionKind.Movwlg or InstructionKind.Movllg
                or InstructionKind.Movbs or InstructionKind.Movws or InstructionKind.Movls
                or InstructionKind.Movbs0 or InstructionKind.Movws0 or InstructionKind.Movls0
                or InstructionKind.Movbs4 or InstructionKind.Movws4 or InstructionKind.Movls4
                or InstructionKind.Movbsg or InstructionKind.Movwsg or InstructionKind.Movlsg
                or InstructionKind.Movbm or InstructionKind.Movwm or InstructionKind.Movlm => true,
            _ => false
        };
    }

    private static bool IsRegisterKind(InstructionKind kind)
        => kind is InstructionKind.Nop or InstructionKind.Mov or InstructionKind.Movi or InstructionKind.Movt
            or InstructionKind.Add or InstructionKind.Addi or InstructionKind.Sub or InstructionKind.Neg
            or InstructionKind.And or InstructionKind.Or or InstructionKind.Xor or InstructionKind.Not
            or InstructionKind.Andi or InstructionKind.Ori or InstructionKind.Xori
            or InstructionKind.Tst or InstructionKind.Tsti or InstructionKind.Cmpeq or InstructionKind.Cmpim
            or InstructionKind.Cmpgt or InstructionKind.Cmphi or InstructionKind.Cmpge or InstructionKind.Cmphs
            or InstructionKind.Cmppl or InstructionKind.Cmppz or InstructionKind.Shll2 or InstructionKind.Shlr2
            or InstructionKind.Shll8 or InstructionKind.Shlr8 or InstructionKind.Shll16 or InstructionKind.Shlr16
            or InstructionKind.Extsb or InstructionKind.Extsw or InstructionKind.Extub or InstructionKind.Extuw
            or InstructionKind.Addc or InstructionKind.Subc or InstructionKind.Negc or InstructionKind.Addv or InstructionKind.Subv
            or InstructionKind.Mull or InstructionKind.Mulu or InstructionKind.Muls or InstructionKind.Dmuls or InstructionKind.Dmulu
            or InstructionKind.Cmpstr or InstructionKind.Swapb or InstructionKind.Swapw or InstructionKind.Xtrct
            or InstructionKind.Shll or InstructionKind.Shal or InstructionKind.Shlr or InstructionKind.Shar
            or InstructionKind.Rotl or InstructionKind.Rotr or InstructionKind.Rotcl or InstructionKind.Rotcr
            or InstructionKind.Div0u or InstructionKind.Div0s or InstructionKind.Div1
            or InstructionKind.Clrt or InstructionKind.Sett or InstructionKind.Clrmac or InstructionKind.Dt
            or InstructionKind.Stsmach or InstructionKind.Stsmacl or InstructionKind.Stspr
            or InstructionKind.Stcgbr or InstructionKind.Stcvbr or InstructionKind.Stcsr
            or InstructionKind.Ldsmach or InstructionKind.Ldsmacl or InstructionKind.Ldspr
            or InstructionKind.Ldcgbr or InstructionKind.Ldcvbr;

    internal static InstructionKind Decode(ushort opcode)
        => Kinds[Sh2OpcodeTable.Types[opcode]];

    internal static InstructionKind Decode(bool isSh1, ushort opcode)
    {
        InstructionKind kind = Decode(opcode);
        if (!isSh1) return kind;
        return kind switch
        {
            InstructionKind.Bsrf or InstructionKind.Braf or InstructionKind.Mull or
            InstructionKind.Macl or InstructionKind.Dmulu or InstructionKind.Dmuls or
            InstructionKind.Dt or InstructionKind.Bts or InstructionKind.Bfs
                => InstructionKind.Undecoded,
            _ => kind
        };
    }
}
