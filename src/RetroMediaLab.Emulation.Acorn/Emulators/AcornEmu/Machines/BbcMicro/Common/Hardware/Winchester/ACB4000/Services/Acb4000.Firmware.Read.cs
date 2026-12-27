using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Enums;
using Acb4000AicFirmwareConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000AicFirmwareConstants;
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
        _sequencerBuffer.TryWrite((byte)Aic300Register.ResetControl, 0);
        _sequencerBuffer.TryWrite((byte)Aic300Register.DmaControl, Acb4000FirmwareBufferConstants.HostReadPreparation);
        _aic.SequencerWriteOperation((byte)(_aic.SequencerReadOperation() & Read.ReadOperationMask));
    }

    private void MaintainNativeReadCounter()
    {
        var controller = _aic;
        if (_stage is not (Acb4000Stage.Read or Acb4000Stage.Write or Acb4000Stage.Format)
            || controller.SequencerState != Read.DataState || !controller.SequencerTransferEnabled || controller.SequencerCarryInhibited) return;
        // Carry belongs to the serial field counter, not the later RAM completion.
        var transferred = controller.SequencerFieldDataByteCount;
        if (transferred >= (ulong)BlockSize || (ulong)BlockSize - transferred <= Read.DataChunkBytes) return;
        controller.SequencerWriteOperation((byte)(controller.SequencerReadOperation() | (byte)Aic010OperationControl.InhibitCarry));
    }

    private void BeginNativeDataRead()
    {
        _sequencerBuffer.TryWrite((byte)Aic300Register.WritePointerLow, 0);
        _sequencerBuffer.TryWrite((byte)Aic300Register.WritePointerHigh, 0);
        _readChannel.BeginDataRead();
    }

    private void EndNativeRead()
    {
        if (!_nativeReadOperation) return;
        _readChannel.StopRead();
        _nativeReadOperation = false;
    }

}
