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
    private bool _nativeReadOperation;

    private void BeginNativeReadBuffer()
    {
        _nativeReadOperation = true;
        _sequencerBuffer.TryWrite(B.ResetControl, 0);
        _sequencerBuffer.TryWrite(B.DmaControl, Acb4000FirmwareBufferConstants.HostReadPreparation);
        _aic.Sequencer.WriteOperation((byte)(_aic.Sequencer.ReadOperation() & Read.ReadOperationMask));
    }

    private void MaintainNativeReadCounter()
    {
        var sequencer = _aic.Sequencer;
        if (_stage is not (Acb4000Stage.Read or Acb4000Stage.Write or Acb4000Stage.Format)
            || sequencer.State != Read.DataState || !sequencer.TransferEnabled || sequencer.CarryInhibited) return;
        // Carry belongs to the serial field counter, not the later RAM completion.
        var transferred = sequencer.FieldDataByteCount;
        if (transferred >= (ulong)BlockSize || (ulong)BlockSize - transferred <= Read.DataChunkBytes) return;
        sequencer.WriteOperation((byte)(sequencer.ReadOperation() | S.InhibitCarry));
    }

    private void BeginNativeDataRead()
    {
        _sequencerBuffer.TryWrite(B.WritePointerLow, 0);
        _sequencerBuffer.TryWrite(B.WritePointerHigh, 0);
        _readChannel.BeginDataRead();
    }

    private void EndNativeRead()
    {
        if (!_nativeReadOperation) return;
        _readChannel.StopRead();
        _nativeReadOperation = false;
    }

}
