namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants;

internal static partial class Wd177xConstants
{
    public const int IdBytes = 4;
    public const int IdCylinder = 0;
    public const int IdSector = 2;
    public const int IdSize = 3;
    public const int SectorSizeMask = 3;
    public const int MfmDataSearchBytes = 43;
    public const int FmDataSearchBytes = 30;
    public const int WriteTrackPrimeBytes = 3;
    public const int InitialWriteRequestByte = 2;
    public const int InitialWriteDeadlineByte = 11;
    public const int MfmWriteGateByte = 23;
    public const int FmWriteGateByte = 12;
    public const int MfmLeadBytes = 12;
    public const int FmLeadBytes = 6;
    public const int SectorSizeBase = 128;
    public const int MaximumSectorSizeCode = 7;
}
