using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

internal sealed partial class FloppyController
{
    private FloppyControllerPowerState _powerState;
    private long _powerDelay;
    public FloppyControllerPowerState PowerState => _powerState;
    private bool PowerClockStopped => _powerState is FloppyControllerPowerState.Standby or FloppyControllerPowerState.Waking;

    /// <summary>Registre auxiliaire CMOS A0=0. Les 765A/B n'ont pas ce registre.</summary>
    public void WriteAuxiliaryCommand(byte value)
    {
        if (_resetAsserted || _model != FloppyControllerModel.Upd72065B) return;
        switch ((FloppyControllerAuxiliaryCommand)value)
        {
            case FloppyControllerAuxiliaryCommand.SetStandby when _powerState == FloppyControllerPowerState.Active:
                _powerState = FloppyControllerPowerState.EnteringStandby;
                _powerDelay = FloppyConstants.StandbyHoldClocks;
                break;
            case FloppyControllerAuxiliaryCommand.ResetStandby when _powerState is FloppyControllerPowerState.Standby or FloppyControllerPowerState.EnteringStandby:
                _powerState = FloppyControllerPowerState.Waking;
                _powerDelay = FloppyConstants.StandbyRecoveryClocks;
                break;
            case FloppyControllerAuxiliaryCommand.SoftwareReset:
                Reset();
                _drives.ReleaseReset();
                break;
        }
    }

    private void ResetPower()
    {
        _powerState = FloppyControllerPowerState.Active;
        _powerDelay = 0;
    }
}
