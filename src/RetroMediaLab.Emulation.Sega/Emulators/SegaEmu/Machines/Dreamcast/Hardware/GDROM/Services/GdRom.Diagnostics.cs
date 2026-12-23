using RetroMediaLab.Emulation.Sega.Common.Constants;
using RetroMediaLab.Emulation.Sega.Common.Exceptions;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;

internal static class GdRomDiagnostics
{
    internal static string InvalidInternalState => ExceptionText.Get(CoreErrorResourceKeys.GdRomInvalidInternalState);
    internal static string InvalidControlContext => ExceptionText.Get(CoreErrorResourceKeys.GdRomInvalidControlContext);
    internal static string ATAIDENTIFYDEVOffsetLen => ExceptionText.Get(CoreErrorResourceKeys.GdRomATAIDENTIFYDEVOffsetLen);
    internal static string UnknownATACommand => ExceptionText.Get(CoreErrorResourceKeys.GdRomUnknownATACommand);
    internal static string UnhandledGDROMState => ExceptionText.Get(CoreErrorResourceKeys.GdRomUnhandledGDROMState);
    internal static string InvalidGDROMDMABufferSize => ExceptionText.Get(CoreErrorResourceKeys.GdRomInvalidGDROMDMABufferSize);
    internal static string InvalidOpticalTrackCount => ExceptionText.Get(CoreErrorResourceKeys.GdRomInvalidOpticalTrackCount);
    internal static string InvalidGDROMPIOBufferState => ExceptionText.Get(CoreErrorResourceKeys.GdRomInvalidGDROMPIOBufferState);
    internal static string GDROMReadFromGDBYCTLLO => ExceptionText.Get(CoreErrorResourceKeys.GdRomGDROMReadFromGDBYCTLLO);
    internal static string GDROMReadFromGDBYCTLHI => ExceptionText.Get(CoreErrorResourceKeys.GdRomGDROMReadFromGDBYCTLHI);
    internal static string GDROMBadSizeOnDATAREGRead => ExceptionText.Get(CoreErrorResourceKeys.GdRomGDROMBadSizeOnDATAREGRead);
    internal static string GDROMIllegalReadFromDATAUnderflow => ExceptionText.Get(CoreErrorResourceKeys.GdRomGDROMIllegalReadFromDATAUnderflow);
    internal static string GDROMReadFromDriveSel => ExceptionText.Get(CoreErrorResourceKeys.GdRomGDROMReadFromDriveSel);
    internal static string GDROMReadFromERRORRegister => ExceptionText.Get(CoreErrorResourceKeys.GdRomGDROMReadFromERRORRegister);
    internal static string GDROMReadFromINTREASONRegister => ExceptionText.Get(CoreErrorResourceKeys.GdRomGDROMReadFromINTREASONRegister);
    internal static string GDROMUnhandledReadFromAddressSize => ExceptionText.Get(CoreErrorResourceKeys.GdRomGDROMUnhandledReadFromAddressSize);
    internal static string GDROMWriteToGDBYCTLLOSize => ExceptionText.Get(CoreErrorResourceKeys.GdRomGDROMWriteToGDBYCTLLOSize);
    internal static string GDROMWriteToGDBYCTLHISize => ExceptionText.Get(CoreErrorResourceKeys.GdRomGDROMWriteToGDBYCTLHISize);
    internal static string GDROMBadSizeOnDATAREG => ExceptionText.Get(CoreErrorResourceKeys.GdRomGDROMBadSizeOnDATAREG);
    internal static string GDROMIllegalWriteToDATA => ExceptionText.Get(CoreErrorResourceKeys.GdRomGDROMIllegalWriteToDATA);
    internal static string GDDRVSELSlaveDriveSelected => ExceptionText.Get(CoreErrorResourceKeys.GdRomGDDRVSELSlaveDriveSelected);
    internal static string GDROMWriteToGDFEATURES => ExceptionText.Get(CoreErrorResourceKeys.GdRomGDROMWriteToGDFEATURES);
    internal static string GDROMWriteToSecCount => ExceptionText.Get(CoreErrorResourceKeys.GdRomGDROMWriteToSecCount);
    internal static string GDROMWriteToSecNumNotPossible => ExceptionText.Get(CoreErrorResourceKeys.GdRomGDROMWriteToSecNumNotPossible);
    internal static string GDROMBadSizeOnGDCOMMANDReg => ExceptionText.Get(CoreErrorResourceKeys.GdRomGDROMBadSizeOnGDCOMMANDReg);
    internal static string ATACommandToSlaveDriveIgnored => ExceptionText.Get(CoreErrorResourceKeys.GdRomATACommandToSlaveDriveIgnored);
    internal static string GDROMUnhandledWriteToAddressSize => ExceptionText.Get(CoreErrorResourceKeys.GdRomGDROMUnhandledWriteToAddressSize);
    internal static string Sense => ExceptionText.Get(CoreErrorResourceKeys.GdRomSense);
    internal static string SPICommand => ExceptionText.Get(CoreErrorResourceKeys.GdRomSPICommand);
    internal static string Params => ExceptionText.Get(CoreErrorResourceKeys.GdRomParams);
    internal static string SPIUnknownX70 => ExceptionText.Get(CoreErrorResourceKeys.GdRomSPIUnknownX70);
    internal static string SPIUnknownX71 => ExceptionText.Get(CoreErrorResourceKeys.GdRomSPIUnknownX71);
    internal static string GDROMUnhandledSegaSPIFrame => ExceptionText.Get(CoreErrorResourceKeys.GdRomGDROMUnhandledSegaSPIFrame);
    internal static string SPIREQMODECdRomSpeedFlags => ExceptionText.Get(CoreErrorResourceKeys.GdRomSPIREQMODECdRomSpeedFlags);
    internal static string SPICDPLAYParamType => ExceptionText.Get(CoreErrorResourceKeys.GdRomSPICDPLAYParamType);
    internal static string CDDAStartAddrEndAddrRepeatsStatusCurrAddr => ExceptionText.Get(CoreErrorResourceKeys.GdRomCDDAStartAddrEndAddrRepeatsStatusCurrAddr);
    internal static string SPICDREADSectorSizeDMA => ExceptionText.Get(CoreErrorResourceKeys.GdRomSPICDREADSectorSizeDMA);
    internal static string SPICDSEEKParamType => ExceptionText.Get(CoreErrorResourceKeys.GdRomSPICDSEEKParamType);
    internal static string GdGetSubcode => ExceptionText.Get(CoreErrorResourceKeys.GdRomGdGetSubcode);
    internal static string GdGetSubcodeFormatMediaCatalogNumber => ExceptionText.Get(CoreErrorResourceKeys.GdRomGdGetSubcodeFormatMediaCatalogNumber);
    internal static string SPIREQSTATStatusFmtFad => ExceptionText.Get(CoreErrorResourceKeys.GdRomSPIREQSTATStatusFmtFad);
    internal static string SPIREQSESStatus => ExceptionText.Get(CoreErrorResourceKeys.GdRomSPIREQSESStatus);
    internal static string InvalidGDROMCDDASampleIndex => ExceptionText.Get(CoreErrorResourceKeys.GdRomInvalidGDROMCDDASampleIndex);
}
