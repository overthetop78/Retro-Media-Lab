namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services;

public sealed partial class Upc82C711
{
    public bool FloppyInterrupt => (_driveControl & 8) != 0 && !_masterReset && Floppy.Irq;
    public bool FloppyDataRequest => (_driveControl & 8) != 0 && !_masterReset && Floppy.Drq;
    public Action<bool>? FloppyInterruptChanged { get; set; }
    public Action<bool>? FloppyDataRequestChanged { get; set; }

    private void UpdateFloppyOutputs()
    {
        uint generation = _generation;
        bool irq = FloppyInterrupt;
        if (_irq != irq)
        {
            _irq = irq;
            FloppyInterruptChanged?.Invoke(irq);
            if (generation != _generation) return;
        }
        bool drq = FloppyDataRequest;
        if (_drq == drq) return;
        _drq = drq;
        FloppyDataRequestChanged?.Invoke(drq);
    }
}
