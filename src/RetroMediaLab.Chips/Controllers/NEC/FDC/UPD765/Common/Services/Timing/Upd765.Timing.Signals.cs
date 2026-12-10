namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

public abstract partial class Upd765
{
    /// <summary>Time domain used by the WDATA/WE callbacks, including restored and stopped clocks.</summary>
    public ulong WriteSignalHalfClocks => _writer.HalfClocks;
}
