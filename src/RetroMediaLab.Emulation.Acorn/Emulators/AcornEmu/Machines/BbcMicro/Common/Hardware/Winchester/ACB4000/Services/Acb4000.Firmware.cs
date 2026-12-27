using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Enums;
using Acb4000AicFirmwareConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000AicFirmwareConstants;
using Read = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000ReadSequencerConstants;
using Write = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000WriteSequencerConstants;
using BusTime = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000BusConstants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public sealed partial class Acb4000
{
    private void InitializeAic()
    {
        _nativeReadOperation = false;
        _aicSystemClockFraction = 0;
        _aicHostTimeFraction = 0;
        _aic.Reset();
        InitializeEcc();
        _sequencerBuffer.TryWrite((byte)Aic300Register.ResetControl, (byte)Aic300ResetControl.HoldReset);
        _sequencerBuffer.TryWrite((byte)Aic300Register.ResetControl, 0);
        _sequencerBuffer.TryWrite((byte)Aic300Register.BufferSize, Acb4000FirmwareBufferConstants.FirmwareBufferSize);
        _sequencerBuffer.TryWrite((byte)Aic300Register.DmaControl, Acb4000FirmwareBufferConstants.FirmwareDmaControl);
        var program = Acb4000AicFirmwareConstants.Program;
        for (var column = 0; column < Aic010MicroprogramLayout.ColumnCount; column++)
            for (var state = 0; state < Aic010MicroprogramLayout.StateCount; state++)
                _aic.TryWrite((byte)(Aic010MicroprogramLayout.AddressBase + column * Aic010MicroprogramLayout.ColumnStride + state), program[column * Aic010MicroprogramLayout.StateCount + state]);
        _aic.TryWrite((byte)Aic010Register.WriteAddressMark, Acb4000AicFirmwareConstants.InitialWriteAddressMark);
        _aic.TryWrite((byte)Aic010Register.DetectAddressMark, Acb4000AicFirmwareConstants.InitialDetectAddressMark);
        _aic.TryWrite((byte)Aic010Register.GpioControl, Acb4000AicFirmwareConstants.InitialGpioControl);
        _aic.TryWrite((byte)Aic010Register.ClockStack, Acb4000AicFirmwareConstants.InitialClockControl);
        ConfigureClockedBufferTransfers(true);
    }

}
