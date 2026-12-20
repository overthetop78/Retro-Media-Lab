using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private readonly int _transferDeadlineTicks;
    private bool _dataRequest;
    private bool _awaitingData;
    public bool Drq => _dataRequest && (_mode & Intel8271Constants.NonDmaMode) == 0;
}
