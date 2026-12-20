using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

internal sealed partial class FloppyController
{
    public FloppyControllerPrecompensation Precompensation => _writer.Precompensation;
    public bool Preshift0 => Precompensation == FloppyControllerPrecompensation.Early;
    public bool Preshift1 => Precompensation == FloppyControllerPrecompensation.Late;
    public Action<ulong, FloppyControllerPrecompensation>? PrecompensationChanged { get; set; }

    // No host acknowledge, request, CRC reset or sequencer mutation is permitted here.
    private (byte Value, FloppyControllerWriteWordKind Kind)? PreviewNextWriteWord()
    {
        if (!Active || _resetAsserted || _closeAfterWord) return null;
        return _writePhase switch
        {
            FloppyControllerWritePhase.Sync or FloppyControllerWritePhase.FormatIndexSync or FloppyControllerWritePhase.FormatIdSync
                or FloppyControllerWritePhase.FormatDataSync => (0, FloppyControllerWriteWordKind.Data),
            FloppyControllerWritePhase.A1 or FloppyControllerWritePhase.FormatIdA1 or FloppyControllerWritePhase.FormatDataA1
                => (FloppyConstants.SyncA1, FloppyControllerWriteWordKind.SyncA1),
            FloppyControllerWritePhase.FormatIndexC2 => (FloppyConstants.SyncC2, FloppyControllerWriteWordKind.SyncC2),
            FloppyControllerWritePhase.Mark => Mark(_command == FloppyControllerCommand.WriteDeleted ? FloppyConstants.DeletedAddressMark : FloppyConstants.DataAddressMark),
            FloppyControllerWritePhase.FormatIdMark => Mark(FloppyConstants.IdAddressMark),
            FloppyControllerWritePhase.FormatDataMark => Mark(FloppyConstants.DataAddressMark),
            FloppyControllerWritePhase.FormatIndexMark => (FloppyConstants.IndexAddressMark, Mfm ? FloppyControllerWriteWordKind.Data : FloppyControllerWriteWordKind.FmIndex),
            FloppyControllerWritePhase.Data when _hostDataReady => (_hostData, FloppyControllerWriteWordKind.Data),
            FloppyControllerWritePhase.Data when _terminalCount || _offset >= _hostLength => (0, FloppyControllerWriteWordKind.Data),
            FloppyControllerWritePhase.FormatId when _hostDataReady => (_hostData, FloppyControllerWriteWordKind.Data),
            FloppyControllerWritePhase.FormatFill => (_parameters[FloppyConstants.FormatFillParameter], FloppyControllerWriteWordKind.Data),
            FloppyControllerWritePhase.CrcHigh or FloppyControllerWritePhase.FormatIdCrcHigh or FloppyControllerWritePhase.FormatDataCrcHigh
                => ((byte)(_writer.CrcAtWordEnd >> FloppyConstants.BitsPerByte), FloppyControllerWriteWordKind.Data),
            FloppyControllerWritePhase.CrcLow or FloppyControllerWritePhase.FormatIdCrcLow or FloppyControllerWritePhase.FormatDataCrcLow
                => ((byte)_writeCrc, FloppyControllerWriteWordKind.Data),
            FloppyControllerWritePhase.Tail or FloppyControllerWritePhase.FormatLead or FloppyControllerWritePhase.FormatGap1
                or FloppyControllerWritePhase.FormatGap2 or FloppyControllerWritePhase.FormatGap3 or FloppyControllerWritePhase.FormatTail
                => (GapByte, FloppyControllerWriteWordKind.Data),
            _ => null
        };
    }

    private (byte, FloppyControllerWriteWordKind) Mark(byte value) =>
        (value, Mfm ? FloppyControllerWriteWordKind.Data : FloppyControllerWriteWordKind.FmAddress);
}
