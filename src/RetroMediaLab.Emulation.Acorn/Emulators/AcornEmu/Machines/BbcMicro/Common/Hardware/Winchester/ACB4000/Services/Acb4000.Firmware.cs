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
    private void InitializeAic()
    {
        _nativeReadOperation = false;
        _aicSystemClockFraction = 0;
        _aicHostTimeFraction = 0;
        _aic.Reset();
        InitializeEcc();
        _sequencerBuffer.TryWrite(B.ResetControl, B.HoldReset);
        _sequencerBuffer.TryWrite(B.ResetControl, 0);
        _sequencerBuffer.TryWrite(B.BufferSize, Acb4000FirmwareBufferConstants.FirmwareBufferSize);
        _sequencerBuffer.TryWrite(B.DmaControl, Acb4000FirmwareBufferConstants.FirmwareDmaControl);
        var program = F.Program;
        for (var column = 0; column < S.ColumnCount; column++)
            for (var state = 0; state < S.StateCount; state++)
                _aic.TryWrite((byte)(S.RamBase + column * S.ColumnStride + state), program[column * S.StateCount + state]);
        _aic.TryWrite(R.WriteAddressMark, F.InitialWriteAddressMark);
        _aic.TryWrite(R.DetectAddressMark, F.InitialDetectAddressMark);
        _aic.TryWrite(R.GpioControl, F.InitialGpioControl);
        _aic.TryWrite(R.ClockStack, F.InitialClockControl);
        ConfigureClockedBufferTransfers(true);
    }

}
