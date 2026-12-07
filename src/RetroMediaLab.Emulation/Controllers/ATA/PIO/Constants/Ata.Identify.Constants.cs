namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants;

public static partial class AtaConstants
{
    public const int ConfigurationWord = 0;
    public const ushort FixedDrive = 0x0040;
    public const int CylindersWord = 1;
    public const int HeadsWord = 3;
    public const int SectorsPerTrackWord = 6;
    public const int BufferSizeWord = 21;
    public const int FirmwareWord = 23;
    public const int FirmwareCharacters = 8;
    public const string FirmwareRevision = "1.0";
    public const int ModelWord = 27;
    public const int ModelCharacters = 40;
    public const string ModelName = "Retro Media Lab ATA";
    public const int MultipleMaximumWord = 47;
    public const int CapabilitiesWord = 49;
    public const ushort LbaSupported = 0x0200;
    public const int ValidGeometryWord = 53;
    public const ushort GeometryValid = 1;
    public const int CurrentCylindersWord = 54;
    public const int CurrentHeadsWord = 55;
    public const int CurrentSectorsWord = 56;
    public const int CurrentCapacityWord = 57;
    public const int MultipleCurrentWord = 59;
    public const ushort MultipleValid = 0x0100;
    public const int LbaCapacityWord = 60;
    public const byte Space = 0x20;
}
