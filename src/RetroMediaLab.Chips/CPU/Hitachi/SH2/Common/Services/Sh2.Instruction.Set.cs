using InstructionKind = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Enums.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;

internal static class Sh2InstructionSet
{
    private static ReadOnlySpan<InstructionKind> Kinds =>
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
