namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Contracts;

public readonly record struct Wd177xDriveOutputState(bool Motor, bool Step, bool Direction,
    bool WriteGate, bool Active, bool Reading, bool Writing, bool DoubleDensity);
