using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Interfaces;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

/// <summary>NEC 765 drive-control section: physical STEP requests, PCN and interrupt causes.</summary>
/// <remarks>The board supplies ST3 input pins and applies STEP to its drives. In particular,
/// resetting the controller does not magically move a physical drive to cylinder zero.</remarks>
internal sealed partial class FloppyControllerDriveControl
    : IFloppyControllerDriveControl
{
    private readonly int _boardClock;
    private readonly int _controllerClock;
    private readonly int _recalibrationLimit;
    private readonly int _unitResponseClocks;
    private readonly Func<int, byte> _statusPins;
    private readonly Action<int, int> _step;
    private readonly byte[] _cylinders = new byte[FloppyConstants.DriveCount];
    private readonly byte[] _targets = new byte[FloppyConstants.DriveCount];
    private readonly byte[] _heads = new byte[FloppyConstants.DriveCount];
    private readonly bool[] _seeking = new bool[FloppyConstants.DriveCount];
    private readonly bool[] _recalibrating = new bool[FloppyConstants.DriveCount];
    private readonly bool[] _ready = new bool[FloppyConstants.DriveCount];
    private readonly int[] _remaining = new int[FloppyConstants.DriveCount];
    private readonly long[] _delay = new long[FloppyConstants.DriveCount];
    private readonly Queue<(byte Status, byte Cylinder)> _interrupts = new();
    private long _stepUnits;
    private byte _busyMask;
    private byte _seekingMask;
    private bool _irq;
    private bool _specified;
    private bool _resetPolling;
    private long _pollClockUnits;
    private uint _resetGeneration;

    public FloppyControllerDriveControl(Func<int, byte> statusPins, Action<int, int> step,
        int boardClockHz = FloppyConstants.ReferenceClockHz, int controllerClockHz = FloppyConstants.ReferenceClockHz,
        int recalibrationLimit = FloppyConstants.RecalibrationSteps, int unitResponseClocks = FloppyConstants.UnitResponseClocks)
    {
        ArgumentNullException.ThrowIfNull(statusPins);
        ArgumentNullException.ThrowIfNull(step);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(boardClockHz);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(controllerClockHz);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(recalibrationLimit);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(unitResponseClocks);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(unitResponseClocks, FloppyConstants.ReadyPollUnitClocks - 1);
        _unitResponseClocks = unitResponseClocks;
        _boardClock = boardClockHz;
        _controllerClock = controllerClockHz;
        _recalibrationLimit = recalibrationLimit;
        _statusPins = statusPins;
        _step = step;
        _stepUnits = (long)FloppyConstants.StepRateUnits * FloppyConstants.StepRateClocksPerUnit * _boardClock;
        Reset();
    }

    public Action<bool>? InterruptChanged { get; set; }
    public bool Irq => _irq;
    public byte BusyMask => _busyMask;
    public bool NonDma { get; private set; }
    public long HeadLoadTicks { get; private set; }
    public long HeadUnloadTicks { get; private set; }
    public byte PresentCylinder(int unit) => _cylinders[CheckedUnit(unit)];

    public Action<byte>? DriveStatusCompleted { get; set; }
}
