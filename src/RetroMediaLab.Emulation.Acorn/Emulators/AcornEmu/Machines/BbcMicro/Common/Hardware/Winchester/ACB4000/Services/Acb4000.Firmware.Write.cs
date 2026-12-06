using B = RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants.Aic300RegisterConstants;
using F = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000AicFirmwareConstants;
using R = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010RegisterConstants;
using S = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010SequencerConstants;
using Read = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000ReadSequencerConstants;
using Write = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000WriteSequencerConstants;
using BusTime = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000BusConstants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public sealed partial class Acb4000
{
    private void BeginNativeWrite()
    {
        _sequencerBuffer.TryWrite(B.ReadPointerLow, 0);
        _sequencerBuffer.TryWrite(B.ReadPointerHigh, 0);
        _sequencerBuffer.TryWrite(B.DmaControl, Acb4000FirmwareBufferConstants.FirmwareDmaControl);
        _aic.TryWrite((byte)(S.RamBase + Write.EccState), Write.CompletionState);
        _aic.TryWrite((byte)(S.RamBase + S.ColumnStride + Write.DataState), Write.DataControl);
        _aic.Sequencer.WriteOperation((byte)(_aic.Sequencer.ReadOperation() & Read.ReadOperationMask));
        _writeChannel.BeginSequenced();
    }

}
