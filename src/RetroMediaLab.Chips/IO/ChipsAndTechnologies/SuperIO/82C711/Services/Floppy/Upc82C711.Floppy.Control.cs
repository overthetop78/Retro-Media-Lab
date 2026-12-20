using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services;

public sealed partial class Upc82C711
{
    public void PowerOn()
    {
        _crystalTicks = 0;
        Configuration.PowerOn();
        Reset();
    }

    /// <summary>Host hardware reset does not clear CR0..CR3 (datasheet §1.1).</summary>
    public void Reset() => ResetCore(false);

    private void ResetCore(bool masterReset)
    {
        uint generation = ++_generation;
        _driveControl = _rateControl = 0;
        _masterReset = masterReset;
        Floppy.SetReset(true);
        if (generation != _generation) return;
        Floppy.Reset();
        if (generation != _generation) return;
        ApplyDataRate();
        if (generation != _generation) return;
        UpdateFloppyOutputs();
        if (generation == _generation) DriveControlChanged?.Invoke();
    }

    public void SetReset(bool asserted)
    {
        if (_masterReset == asserted) return;
        if (asserted)
        {
            ResetCore(true);
        }
        else _masterReset = false;
    }

    private void WriteDriveControl(byte value)
    {
        if (_masterReset || _driveControl == value) return;
        _driveControl = value;
        uint generation = ++_generation;
        Floppy.SetReset((value & 4) == 0);
        if (generation != _generation) return;
        UpdateFloppyOutputs();
        if (generation != _generation) return;
        DriveControlChanged?.Invoke();
    }

    private void WriteRateControl(byte value)
    {
        if (_masterReset) return;
        _rateControl = (byte)(value & 3);
        ApplyDataRate();
    }

    private void ApplyDataRate() => Floppy.DataRate = _rateControl switch
    {
        0 => FloppyControllerDataRate.Kbps500,
        1 => _driveTypeHigh ? FloppyControllerDataRate.Kbps300 : FloppyControllerDataRate.Kbps250,
        2 => FloppyControllerDataRate.Kbps250,
        _ => FloppyControllerDataRate.Kbps1000
    };
}
