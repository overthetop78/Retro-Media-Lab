namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

internal static class HollyDiagnostics
{
    internal const string WriteSBSTAGInvalidAddress = " Write_SB_STAG: Invalid address ";
    internal const string WriteSBSTARInvalidAddress = " Write_SB_STAR: Invalid address ";
    internal const string InvalidSrcAddress = ": Invalid src address ";
    internal const string InvalidDstAddress = ": Invalid dst address ";
    internal const string OverrunAddress = ": Overrun address ";
    internal const string LengthLabel = " len ";
    internal const string DMAWriteTo = ": DMA Write to ";
    internal const string SourceLabel = " from ";
    internal const string Space = " ";
    internal const string Bytes = " bytes";
    internal const string AICADMAInvalidSrcAddress = "AICA-DMA : Invalid src address ";
    internal const string AICADMAInvalidDstAddress = "AICA-DMA : Invalid dst address ";
    internal const string AICADMAOverrunAddress = "AICA-DMA : Overrun address ";
    internal const string AICADMASBADDIR1DMAReadTo0x = "AICA-DMA : SB_ADDIR==1 DMA Read to 0x";
    internal const string From0x = " from 0x";
    internal const string AICADMASBADDIR0DMAWriteTo0x = "AICA-DMA : SB_ADDIR==0:DMA Write to 0x";
    internal const string MapleDMAReplyCount = "Maple DMA reply count";
    internal const string MapleDMAReplyLength = "Maple DMA reply length";
    internal const string MapleDMAReplyPayload = "Maple DMA reply payload";
    internal const string MapleDMAAbort = "Maple DMA abort ?";
    internal const string MAPLEERRORInvalidAddress = "MAPLE ERROR : Invalid address: ";
    internal const string SBMDAPRO = ". SB_MDAPRO: ";
    internal const string MapleDMAReplyTotal = "Maple DMA reply total";
    internal const string DDTVblankResetPending = "DDT vblank ; reset pending";
    internal const string WARNINGMAPLEDMAABORT = "WARNING: MAPLE DMA ABORT";
    internal const string MapleDoMapleDmaSBMDSTAR = "Maple: DoMapleDma SB_MDSTAR=";
    internal const string DMAErrorDestinationNotInSystemRam = "DMA Error: destination not in system ram: ";
    internal const string MAPLEERRORINVALIDSBMDSTARValue0x = "MAPLE ERROR : INVALID SB_MDSTAR value 0x";
    internal const string MAPLEUnknownDeviceBus = "MAPLE: Unknown device bus ";
    internal const string Port = " port ";
    internal const string Cmd = " cmd ";
    internal const string Reci = " reci ";
    internal const string MAPLEUnknownMapleOp = "MAPLE: Unknown maple_op == ";
    internal const string Length = " length ";
    internal const string DMACDMAORHasInvalidSettings = "DMAC: DMAOR has invalid settings (";
    internal const string Separator = ") !";
    internal const string DMACInvalidSourceAddress = "DMAC: invalid source address ";
    internal const string DestinationLabel = " dest ";
    internal const string DMACCh2DMASRC = ">> DMAC: Ch2 DMA SRC=";
    internal const string DST = " DST=";
    internal const string LEN = " LEN=";
    internal const string SortDMASBSDSTAW = "Sort-DMA SB_SDSTAW ";
    internal const string SBSDDIV = " SB_SDDIV ";
    internal const string SBSDBAAW = " SB_SDBAAW ";
    internal const string SortDMACyclicListAt = "Sort-DMA cyclic list at ";
    internal const string Table = ", table ";
    internal const string SortDMAInvalidDataSizeAt = "Sort-DMA invalid data size at ";
    internal const string PVRDMA = "PVR-DMA ";
    internal const string ReadArrow = "<-";
    internal const string WriteArrow = "->";
    internal const string ERRORNonZeroWriteOnRegisterOffset = "ERROR: non-zero write on register; offset=";
    internal const string Data = ", data=";
    internal const string ERRORUnexpectedGDROMUnlockCode = "ERROR: Unexpected GD-ROM unlock code: ";
    internal const string SBHOLLYSystemResetRequested = "SB/HOLLY: System reset requested";
    internal const string RegisterReadPrefix = "read ";
    internal const string DotSeparator = ".";
    internal const string EqualitySeparator = " == ";
    internal const string RegisterWritePrefix = "write ";
    internal const string AssignmentSeparator = " = ";
    internal const string SBFFST = "SB_FFST";
    internal const string UnknownRegisterPrefix = "?";
}

internal sealed partial class HollyG1Port
{
    private const string InvalidLength = "\n!\tGDROM: SB_GDLEN has invalid size !\n";
    private const string InvalidResponseLength = "GDROM: DMA source returned {0} bytes for a request of {1}";
    private const string InvalidOperation = "GDROM: DMAOR has invalid settings ({0:X})";
    private const string EmptyTransfer = "GDROM: Len: {0:X}, Abnormal Termination !";
    private const string ReverseTransfer = "GDROM: SB_GDDIR {0:X} (TO AICA WAVE MEM?)";
    private const string StartTransfer = "GDROM-DMA start addr {0:X8} len {1} fad {2:x}";
    private const string AbortedTransfer = "GD-DMA aborted";
}

public sealed partial class HollyG2Dma
{
    internal const string AicaTag = "G2-AICA DMA";
    internal const string Ext1Tag = "G2-EXT1 DMA";
    internal const string Ext2Tag = "G2-EXT2 DMA";
    internal const string DdevTag = "G2-DDev DMA";
}
