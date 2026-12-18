namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

internal enum Sh2InstructionKind
{
    Add,
    Addc,
    Addi,
    Addv,
    And,
    Andi,
    Andm,
    Bf,
    Bfs,
    Bra,
    Braf,
    Bsr,
    Bsrf,
    Bt,
    Bts,
    Clrmac,
    Clrt,
    Cmpeq,
    Cmpge,
    Cmpgt,
    Cmphi,
    Cmphs,
    Cmpim,
    Cmppl,
    Cmppz,
    Cmpstr,
    Div0s,
    Div0u,
    Div1,
    Dmuls,
    Dmulu,
    Dt,
    Extsb,
    Extsw,
    Extub,
    Extuw,
    Jmp,
    Jsr,
    Ldcgbr,
    Ldcmgbr,
    Ldcmsr,
    Ldcmvbr,
    Ldcsr,
    Ldcvbr,
    Ldsmach,
    Ldsmacl,
    Ldsmmach,
    Ldsmmacl,
    Ldsmpr,
    Ldspr,
    Macl,
    Macw,
    Mov,
    Mova,
    Movbl,
    Movbl0,
    Movbl4,
    Movblg,
    Movbm,
    Movbp,
    Movbs,
    Movbs0,
    Movbs4,
    Movbsg,
    Movi,
    Movli,
    Movll,
    Movll0,
    Movll4,
    Movllg,
    Movlm,
    Movlp,
    Movls,
    Movls0,
    Movls4,
    Movlsg,
    Movt,
    Movwi,
    Movwl,
    Movwl0,
    Movwl4,
    Movwlg,
    Movwm,
    Movwp,
    Movws,
    Movws0,
    Movws4,
    Movwsg,
    Mull,
    Muls,
    Mulu,
    Neg,
    Negc,
    Nop,
    Not,
    Or,
    Ori,
    Orm,
    Rotcl,
    Rotcr,
    Rotl,
    Rotr,
    Rte,
    Rts,
    Sett,
    Shal,
    Shar,
    Shll,
    Shll16,
    Shll2,
    Shll8,
    Shlr,
    Shlr16,
    Shlr2,
    Shlr8,
    Sleep,
    Stcgbr,
    Stcmgbr,
    Stcmsr,
    Stcmvbr,
    Stcsr,
    Stcvbr,
    Stsmach,
    Stsmacl,
    Stsmmach,
    Stsmmacl,
    Stsmpr,
    Stspr,
    Sub,
    Subc,
    Subv,
    Swapb,
    Swapw,
    Tas,
    Trapa,
    Tst,
    Tsti,
    Tstm,
    Undecoded,
    Xor,
    Xori,
    Xorm,
    Xtrct,
}

internal static class Sh2InstructionSet
{
    internal static Sh2InstructionKind Decode(bool isSh1, ushort instruction)
    {
        switch ((instruction >> 12))
        {
            case 0:
                switch ((instruction & 0xF))
                {
                    case 2:
                        switch (((instruction >> 4) & 0xF))
                        {
                            case 0: return Sh2InstructionKind.Stcsr;
                            case 1: return Sh2InstructionKind.Stcgbr;
                            case 2: return Sh2InstructionKind.Stcvbr;
                            default: return Sh2InstructionKind.Undecoded;
                        }

                    case 3:
                        if (isSh1)
                            return Sh2InstructionKind.Undecoded;
                        else
                        {
                            switch (((instruction >> 4) & 0xF))
                            {
                                case 0: return Sh2InstructionKind.Bsrf;
                                case 2: return Sh2InstructionKind.Braf;
                                default: return Sh2InstructionKind.Undecoded;
                            }
                        }
                    case 4: return Sh2InstructionKind.Movbs0;
                    case 5: return Sh2InstructionKind.Movws0;
                    case 6: return Sh2InstructionKind.Movls0;
                    case 7: return isSh1 ? Sh2InstructionKind.Undecoded : Sh2InstructionKind.Mull;
                    case 8:
                        switch (((instruction >> 4) & 0xF))
                        {
                            case 0: return Sh2InstructionKind.Clrt;
                            case 1: return Sh2InstructionKind.Sett;
                            case 2: return Sh2InstructionKind.Clrmac;
                            default: return Sh2InstructionKind.Undecoded;
                        }
                    case 9:
                        switch (((instruction >> 4) & 0xF))
                        {
                            case 0: return Sh2InstructionKind.Nop;
                            case 1: return Sh2InstructionKind.Div0u;
                            case 2: return Sh2InstructionKind.Movt;
                            default: return Sh2InstructionKind.Undecoded;
                        }
                    case 10:
                        switch (((instruction >> 4) & 0xF))
                        {
                            case 0: return Sh2InstructionKind.Stsmach;
                            case 1: return Sh2InstructionKind.Stsmacl;
                            case 2: return Sh2InstructionKind.Stspr;
                            default: return Sh2InstructionKind.Undecoded;
                        }
                    case 11:
                        switch (((instruction >> 4) & 0xF))
                        {
                            case 0: return Sh2InstructionKind.Rts;
                            case 1: return Sh2InstructionKind.Sleep;
                            case 2: return Sh2InstructionKind.Rte;
                            default: return Sh2InstructionKind.Undecoded;
                        }
                    case 12: return Sh2InstructionKind.Movbl0;
                    case 13: return Sh2InstructionKind.Movwl0;
                    case 14: return Sh2InstructionKind.Movll0;
                    case 15: return isSh1 ? Sh2InstructionKind.Undecoded : Sh2InstructionKind.Macl;
                    default: return Sh2InstructionKind.Undecoded;
                }

            case 1: return Sh2InstructionKind.Movls4;
            case 2:
                switch ((instruction & 0xF))
                {
                    case 0: return Sh2InstructionKind.Movbs;
                    case 1: return Sh2InstructionKind.Movws;
                    case 2: return Sh2InstructionKind.Movls;
                    case 4: return Sh2InstructionKind.Movbm;
                    case 5: return Sh2InstructionKind.Movwm;
                    case 6: return Sh2InstructionKind.Movlm;
                    case 7: return Sh2InstructionKind.Div0s;
                    case 8: return Sh2InstructionKind.Tst;
                    case 9: return Sh2InstructionKind.And;
                    case 10: return Sh2InstructionKind.Xor;
                    case 11: return Sh2InstructionKind.Or;
                    case 12: return Sh2InstructionKind.Cmpstr;
                    case 13: return Sh2InstructionKind.Xtrct;
                    case 14: return Sh2InstructionKind.Mulu;
                    case 15: return Sh2InstructionKind.Muls;
                    default: return Sh2InstructionKind.Undecoded;
                }

            case 3:
                switch ((instruction & 0xF))
                {
                    case 0: return Sh2InstructionKind.Cmpeq;
                    case 2: return Sh2InstructionKind.Cmphs;
                    case 3: return Sh2InstructionKind.Cmpge;
                    case 4: return Sh2InstructionKind.Div1;
                    case 5: return isSh1 ? Sh2InstructionKind.Undecoded : Sh2InstructionKind.Dmulu;
                    case 6: return Sh2InstructionKind.Cmphi;
                    case 7: return Sh2InstructionKind.Cmpgt;
                    case 8: return Sh2InstructionKind.Sub;
                    case 10: return Sh2InstructionKind.Subc;
                    case 11: return Sh2InstructionKind.Subv;
                    case 12: return Sh2InstructionKind.Add;
                    case 13: return isSh1 ? Sh2InstructionKind.Undecoded : Sh2InstructionKind.Dmuls;
                    case 14: return Sh2InstructionKind.Addc;
                    case 15: return Sh2InstructionKind.Addv;
                    default: return Sh2InstructionKind.Undecoded;
                }

            case 4:
                switch ((instruction & 0xF))
                {
                    case 0:
                        switch (((instruction >> 4) & 0xF))
                        {
                            case 0: return Sh2InstructionKind.Shll;
                            case 1: return isSh1 ? Sh2InstructionKind.Undecoded : Sh2InstructionKind.Dt;
                            case 2: return Sh2InstructionKind.Shal;
                            default: return Sh2InstructionKind.Undecoded;
                        }
                    case 1:
                        switch (((instruction >> 4) & 0xF))
                        {
                            case 0: return Sh2InstructionKind.Shlr;
                            case 1: return Sh2InstructionKind.Cmppz;
                            case 2: return Sh2InstructionKind.Shar;
                            default: return Sh2InstructionKind.Undecoded;
                        }
                    case 2:
                        switch (((instruction >> 4) & 0xF))
                        {
                            case 0: return Sh2InstructionKind.Stsmmach;
                            case 1: return Sh2InstructionKind.Stsmmacl;
                            case 2: return Sh2InstructionKind.Stsmpr;
                            default: return Sh2InstructionKind.Undecoded;
                        }
                    case 3:
                        switch (((instruction >> 4) & 0xF))
                        {
                            case 0: return Sh2InstructionKind.Stcmsr;
                            case 1: return Sh2InstructionKind.Stcmgbr;
                            case 2: return Sh2InstructionKind.Stcmvbr;
                            default: return Sh2InstructionKind.Undecoded;
                        }
                    case 4:
                        switch (((instruction >> 4) & 0xF))
                        {
                            case 0: return Sh2InstructionKind.Rotl;
                            case 2: return Sh2InstructionKind.Rotcl;
                            default: return Sh2InstructionKind.Undecoded;
                        }
                    case 5:
                        switch (((instruction >> 4) & 0xF))
                        {
                            case 0: return Sh2InstructionKind.Rotr;
                            case 1: return Sh2InstructionKind.Cmppl;
                            case 2: return Sh2InstructionKind.Rotcr;
                            default: return Sh2InstructionKind.Undecoded;
                        }
                    case 6:
                        switch (((instruction >> 4) & 0xF))
                        {
                            case 0: return Sh2InstructionKind.Ldsmmach;
                            case 1: return Sh2InstructionKind.Ldsmmacl;
                            case 2: return Sh2InstructionKind.Ldsmpr;
                            default: return Sh2InstructionKind.Undecoded;
                        }
                    case 7:
                        switch (((instruction >> 4) & 0xF))
                        {
                            case 0: return Sh2InstructionKind.Ldcmsr;
                            case 1: return Sh2InstructionKind.Ldcmgbr;
                            case 2: return Sh2InstructionKind.Ldcmvbr;
                            default: return Sh2InstructionKind.Undecoded;
                        }
                    case 8:
                        switch (((instruction >> 4) & 0xF))
                        {
                            case 0: return Sh2InstructionKind.Shll2;
                            case 1: return Sh2InstructionKind.Shll8;
                            case 2: return Sh2InstructionKind.Shll16;
                            default: return Sh2InstructionKind.Undecoded;
                        }
                    case 9:
                        switch (((instruction >> 4) & 0xF))
                        {
                            case 0: return Sh2InstructionKind.Shlr2;
                            case 1: return Sh2InstructionKind.Shlr8;
                            case 2: return Sh2InstructionKind.Shlr16;
                            default: return Sh2InstructionKind.Undecoded;
                        }
                    case 10:
                        switch (((instruction >> 4) & 0xF))
                        {
                            case 0: return Sh2InstructionKind.Ldsmach;
                            case 1: return Sh2InstructionKind.Ldsmacl;
                            case 2: return Sh2InstructionKind.Ldspr;
                            default: return Sh2InstructionKind.Undecoded;
                        }
                    case 11:
                        switch (((instruction >> 4) & 0xF))
                        {
                            case 0: return Sh2InstructionKind.Jsr;
                            case 1: return Sh2InstructionKind.Tas;
                            case 2: return Sh2InstructionKind.Jmp;
                            default: return Sh2InstructionKind.Undecoded;
                        }
                    case 14:
                        switch (((instruction >> 4) & 0xF))
                        {
                            case 0: return Sh2InstructionKind.Ldcsr;
                            case 1: return Sh2InstructionKind.Ldcgbr;
                            case 2: return Sh2InstructionKind.Ldcvbr;
                            default: return Sh2InstructionKind.Undecoded;
                        }
                    case 15: return Sh2InstructionKind.Macw;
                    default: return Sh2InstructionKind.Undecoded;
                }
            case 5: return Sh2InstructionKind.Movll4;
            case 6:
                switch ((instruction & 0xF))
                {
                    case 0: return Sh2InstructionKind.Movbl;
                    case 1: return Sh2InstructionKind.Movwl;
                    case 2: return Sh2InstructionKind.Movll;
                    case 3: return Sh2InstructionKind.Mov;
                    case 4: return Sh2InstructionKind.Movbp;
                    case 5: return Sh2InstructionKind.Movwp;
                    case 6: return Sh2InstructionKind.Movlp;
                    case 7: return Sh2InstructionKind.Not;
                    case 8: return Sh2InstructionKind.Swapb;
                    case 9: return Sh2InstructionKind.Swapw;
                    case 10: return Sh2InstructionKind.Negc;
                    case 11: return Sh2InstructionKind.Neg;
                    case 12: return Sh2InstructionKind.Extub;
                    case 13: return Sh2InstructionKind.Extuw;
                    case 14: return Sh2InstructionKind.Extsb;
                    case 15: return Sh2InstructionKind.Extsw;
                    default: return Sh2InstructionKind.Undecoded;
                }

            case 7: return Sh2InstructionKind.Addi;
            case 8:
                switch (((instruction >> 8) & 0xF))
                {
                    case 0: return Sh2InstructionKind.Movbs4;
                    case 1: return Sh2InstructionKind.Movws4;
                    case 4: return Sh2InstructionKind.Movbl4;
                    case 5: return Sh2InstructionKind.Movwl4;
                    case 8: return Sh2InstructionKind.Cmpim;
                    case 9: return Sh2InstructionKind.Bt;
                    case 11: return Sh2InstructionKind.Bf;
                    case 13: return isSh1 ? Sh2InstructionKind.Undecoded : Sh2InstructionKind.Bts;
                    case 15: return isSh1 ? Sh2InstructionKind.Undecoded : Sh2InstructionKind.Bfs;
                    default: return Sh2InstructionKind.Undecoded;
                }
            case 9: return Sh2InstructionKind.Movwi;
            case 10: return Sh2InstructionKind.Bra;
            case 11: return Sh2InstructionKind.Bsr;
            case 12:
                switch (((instruction >> 8) & 0xF))
                {
                    case 0: return Sh2InstructionKind.Movbsg;
                    case 1: return Sh2InstructionKind.Movwsg;
                    case 2: return Sh2InstructionKind.Movlsg;
                    case 3: return Sh2InstructionKind.Trapa;
                    case 4: return Sh2InstructionKind.Movblg;
                    case 5: return Sh2InstructionKind.Movwlg;
                    case 6: return Sh2InstructionKind.Movllg;
                    case 7: return Sh2InstructionKind.Mova;
                    case 8: return Sh2InstructionKind.Tsti;
                    case 9: return Sh2InstructionKind.Andi;
                    case 10: return Sh2InstructionKind.Xori;
                    case 11: return Sh2InstructionKind.Ori;
                    case 12: return Sh2InstructionKind.Tstm;
                    case 13: return Sh2InstructionKind.Andm;
                    case 14: return Sh2InstructionKind.Xorm;
                    case 15: return Sh2InstructionKind.Orm;
                    default: return Sh2InstructionKind.Undecoded;
                }

            case 13: return Sh2InstructionKind.Movli;
            case 14: return Sh2InstructionKind.Movi;
            default: return Sh2InstructionKind.Undecoded;
        }
    }
}
