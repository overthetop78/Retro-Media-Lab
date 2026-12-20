using RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Contracts;

/// <summary>Drive-control output levels exchanged with the external drive wiring.</summary>
[Flags]
public enum Intel8271DrivePins : byte
{
    WriteEnable = Intel8271Constants.OutputWriteEnable,
    Step = Intel8271Constants.OutputStep,
    Direction = Intel8271Constants.OutputDirection,
    LoadHead = Intel8271Constants.OutputLoadHead,
    LowCurrent = Intel8271Constants.OutputLowCurrent,
    Optional = Intel8271Constants.OptionalOutput,
    Drive0Select = Intel8271Constants.Drive0Select,
    Drive1Select = Intel8271Constants.Drive1Select,
    DriveSelectMask = Intel8271Constants.DriveSelectMask
}
