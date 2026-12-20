namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;

internal enum FloppyControllerDrivePhase

{

    Idle,

    Select,

    Seek,

    Direction,

    Step,

    Hold,

    Release,

    SenseRead,

    SenseTrackZero,

    SenseTwoSided,

    PollReady,

    PollHold

}
