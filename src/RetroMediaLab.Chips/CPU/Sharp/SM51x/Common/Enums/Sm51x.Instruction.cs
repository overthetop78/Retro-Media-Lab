namespace RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Enums;

/// <summary>Opérations du programme fixe ; les registres et leur exécution restent dans le MCU.</summary>
public enum Sm51xInstruction : byte
{
    Illegal, Skip, Atbp, Sbm, Atpl, Rm, Sm, Add, Add11, Coma, Exbla,
    Exc, Exci, Excd, Lda, Lax, Adx, Lb, Lbl, Tb, Tc, Tam, Tmi, Tis,
    Atl, Atx, Ta0, Tabl, Cend, Tal, Atfc, Atr, Wr, Ws, Ptw, Incb,
    Idiv, Rc, Sc, Tf1, Tf4, Kta, Rot, Decb, Bdc, Rtn0, Rtn1,
    T, Tl, Tml, Tm, Rme, Sme, Tmel, Pre, Dr, Dta, Clkhi, Clklo
}

internal enum Sm51xModel : byte { Sm510, Sm511, Sm512 }
