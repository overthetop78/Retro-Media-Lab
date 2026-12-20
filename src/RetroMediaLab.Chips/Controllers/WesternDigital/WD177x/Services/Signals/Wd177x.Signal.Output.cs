using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums;
using Phase = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums.Wd177xPhase;
using Wd177xConstants = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

public sealed partial class Wd177x
{
    public bool Motor => _motor;
    public bool Step => _step;
    public bool Direction => _direction;
    public bool WriteGate => _writer.Gate;
    public bool WriteData => _writer.WriteData;
    public bool Active => _phase != Phase.Idle;
    private bool CommandWrites => (_command & Wd177xConstants.CommandGroupMask) == Wd177xConstants.WriteSectorCommand
        || (_command & Wd177xConstants.CommandMask) == Wd177xConstants.WriteTrackCommand;
    public bool Writing => Active && CommandWrites;
    public bool Reading => Active && !_typeOne && !CommandWrites;
    public event Action<ulong, bool>? WriteDataChanged;
    public event Action? DriveSignalsChanged;
    private readonly record struct DriveOutputs(bool Motor, bool Step, bool Direction,
        bool WriteGate, bool Active, bool Reading, bool Writing, bool DoubleDensity);

    private DriveOutputs _publishedDriveOutputs;

    // Called at output-mutating operations, never as surveillance in Tick.
    private void PublishDriveSignals()
    {
        var outputs = new DriveOutputs(_motor, _step, _direction, _writer.Gate,
            Active, Reading, Writing, DoubleDensity);
        if (_publishedDriveOutputs == outputs) return;
        _publishedDriveOutputs = outputs;
        DriveSignalsChanged?.Invoke();
    }
}
