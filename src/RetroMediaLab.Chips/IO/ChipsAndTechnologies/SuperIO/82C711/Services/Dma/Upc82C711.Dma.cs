namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services;

public sealed partial class Upc82C711
{
    /// <summary>Active logical strobes; physical /DACK, /IOR and /IOW are active low.</summary>
    public void SetDmaBus(bool acknowledge, bool read, bool write, bool terminalCount, byte value = 0xff)
    {
        bool enabled = (_driveControl & 8) != 0 && !_masterReset;
        bool dack = enabled && acknowledge;
        uint generation = _generation;
        Floppy.SetTerminalCount(dack && terminalCount);
        if (generation != _generation) return;
        Floppy.SetBus(false, read, write, true, dack, value);
    }
}
