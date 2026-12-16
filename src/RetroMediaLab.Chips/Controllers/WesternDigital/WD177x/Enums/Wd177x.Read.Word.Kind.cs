namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums;

/// <summary>Reconnaissance interne du détecteur de marques ; ces valeurs ne sont pas des registres CPU.</summary>
internal enum Wd177xReadWordKind
{
    Data,
    SyncA1,
    SyncC2,
    AddressMark,
    IndexMark
}
