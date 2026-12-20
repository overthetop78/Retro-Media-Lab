using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using Acb4000Constants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000Constants;
using Acb4000CommandOptionConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000CommandOptionConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public sealed partial class Acb4000
{
    public bool ExpandedCommandsEnabled { get; private set; }

    /// <summary>Entrée matérielle I–J ; la connexion physique est indépendante du RESET SCSI.</summary>
    public void SetExpandedCommandSet(bool enabled) => ExpandedCommandsEnabled = enabled;

    private bool TryExecuteCommandOption()
    {
        switch (_code)
        {
            case Acb4000CommandCode.ExpandedCheckTrack:
            case Acb4000CommandCode.ExpandedRamDiagnostic:
            case Acb4000CommandCode.ExpandedDriveDiagnostic:
            case Acb4000CommandCode.ExpandedControllerDiagnostic:
                // Appendix B explicitly specifies acceptance without repeating these operations.
                Complete(ExpandedCommandsEnabled ? Acb4000Constants.NoSense : Acb4000Constants.InvalidCommand);
                return true;
            case Acb4000CommandCode.ExpandedInitialize:
                if (!ExpandedCommandsEnabled) { Complete(Acb4000Constants.InvalidCommand); return true; }
                // Firmware 103D–104D consumes the SASI parameter block but does not apply it.
                Receive(Acb4000CommandOptionConstants.InitializeParameterLength);
                return true;
            case Acb4000CommandCode.ExpandedReadEccBurst:
                if (!ExpandedCommandsEnabled) { Complete(Acb4000Constants.InvalidCommand); return true; }
                _buffer[0] = Acb4000CommandOptionConstants.MaximumEccBurstLength;
                Reply(Acb4000CommandOptionConstants.EccBurstResponseLength);
                return true;
            case Acb4000CommandCode.ExpandedReadBuffer:
                if (!ExpandedCommandsEnabled) { Complete(Acb4000Constants.InvalidCommand); return true; }
                Reply(ExpandedBufferLength);
                return true;
            case Acb4000CommandCode.TranslateOrExpandedWriteBuffer:
                if (!ExpandedCommandsEnabled) return false;
                Receive(ExpandedBufferLength);
                return true;
            default:
                return false;
        }
    }

    private int ExpandedBufferLength => _modeSelected[Unit] || _parametersLoaded[Unit]
        ? _modeParameters[Unit].BlockSize : Acb4000Constants.DefaultBlockSize;
}
