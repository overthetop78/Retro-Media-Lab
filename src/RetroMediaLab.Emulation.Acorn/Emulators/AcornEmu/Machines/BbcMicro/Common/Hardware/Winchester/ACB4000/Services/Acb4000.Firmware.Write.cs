using Acb4000AicFirmwareConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000AicFirmwareConstants;
using Read = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000ReadSequencerConstants;
using Write = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000WriteSequencerConstants;
using BusTime = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000BusConstants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public sealed partial class Acb4000
{
    private void BeginNativeWrite()
    {
        _sequencerBuffer.TryWrite((byte)Aic300Register.ReadPointerLow, 0);
        _sequencerBuffer.TryWrite((byte)Aic300Register.ReadPointerHigh, 0);
        _sequencerBuffer.TryWrite((byte)Aic300Register.DmaControl, Acb4000FirmwareBufferConstants.FirmwareDmaControl);
        _aic.TryWrite((byte)(Aic010MicroprogramLayout.AddressBase + Write.EccState), Write.CompletionState);
        _aic.TryWrite((byte)(Aic010MicroprogramLayout.AddressBase + Aic010MicroprogramLayout.ColumnStride + Write.DataState), Write.DataControl);
        _aic.SequencerWriteOperation((byte)(_aic.SequencerReadOperation() & Read.ReadOperationMask));
        _writeChannel.BeginSequenced();
    }

}
