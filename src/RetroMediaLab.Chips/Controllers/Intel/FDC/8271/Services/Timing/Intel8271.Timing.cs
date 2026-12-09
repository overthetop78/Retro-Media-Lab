using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private int _delay;
    private int _stepTicks;
    private int _settleTicks;
    private int _loadTicks;

    private void UpdateTiming()
    {
        // Les unités sont des cycles du contrôleur : à 2 MHz elles doublent par rapport à 4 MHz.
        _stepTicks = TimingTicks(_special[C.StepRate]);
        _settleTicks = TimingTicks(_special[C.SettleTime]);
        _loadTicks = TimingTicks((_special[C.LoadUnload] & 15) * C.HeadLoadUnitMilliseconds);
    }

    private int TimingTicks(int standardMilliseconds) =>
        checked((int)((long)standardMilliseconds * C.ChipCyclesPerMillisecond * _clock / _chipClock));
}
