namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

internal sealed partial class FloppyController
{
    /// <summary>Time domain used by the WDATA/WE callbacks, including restored and stopped clocks.</summary>
    public ulong WriteSignalHalfClocks => _writer.HalfClocks;
}
