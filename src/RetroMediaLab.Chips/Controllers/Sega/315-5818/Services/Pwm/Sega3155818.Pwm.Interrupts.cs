namespace RetroMediaLab.Chips.Controllers.Sega.Chip3155818;

public sealed partial class Sega3155818
{
    public bool InterruptPending { get; private set; }
    public bool DmaRequest => _dmaRequest;
    public Action? InterruptChanged { get; set; }

    /// <summary>One qualified DMA request occurrence; no electrical pulse duration is simulated.</summary>
    public Action? DmaRequested { get; set; }

    public void Acknowledge()
    {
        InterruptPending = false;
        InterruptChanged?.Invoke();
    }
}
