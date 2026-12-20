using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Contracts;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services.Configuration;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services;

/// <summary>82C711 bus and floppy circuitry; media and attached peripherals belong to the board.</summary>
public sealed partial class Upc82C711
{
    private readonly Func<int, byte> _driveStatus;
    private readonly Action<int, int> _step;
    private readonly bool _driveTypeHigh;
    private byte _driveControl;
    private byte _rateControl;
    private bool _masterReset;
    private bool _irq;
    private bool _drq;
    private uint _generation;

    public Upc82C711(Func<int, byte> driveStatus, Action<int, int> step,
        bool driveTypeHigh = false, bool alternatePrecompensation = false)
    {
        ArgumentNullException.ThrowIfNull(driveStatus);
        ArgumentNullException.ThrowIfNull(step);
        _driveStatus = driveStatus;
        _step = step;
        _driveTypeHigh = driveTypeHigh;
        AlternatePrecompensation = alternatePrecompensation;
        Floppy = new FloppyController(_ => _driveStatus(SelectedDrive), (_, direction) => _step(SelectedDrive, direction),
            FloppyControllerConstants.ReferenceClockHz, FloppyControllerModel.Upd72065B);
        Floppy.InterruptChanged = _ => UpdateFloppyOutputs();
        Floppy.DataRequestChanged = _ => UpdateFloppyOutputs();
        PowerOn();
    }

    internal Upc82C711Configuration Configuration { get; } = new();
    internal FloppyController Floppy { get; }
    public Func<UpcPeripheral, int, byte>? ReadPeripheral { get; set; }
    public Action<UpcPeripheral, int, byte>? WritePeripheral { get; set; }
    /// <summary>Logical disk-change state, already normalized from the active-low drive pin.</summary>
    public Func<int, bool>? DiskChanged { get; set; }
    public Action? DriveControlChanged { get; set; }
    public int SelectedDrive => _driveControl & 3;
    public byte DriveControl => _driveControl;
    public bool MotorEnabled(int drive)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(drive);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(drive, 3);
        return (_driveControl & (0x10 << drive)) != 0;
    }


}
