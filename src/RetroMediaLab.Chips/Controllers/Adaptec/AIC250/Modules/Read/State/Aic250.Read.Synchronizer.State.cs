namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Read.Services;

internal sealed partial class Aic250ReadSynchronizer
{
    private ushort shift;
    private int alternatingCells;
    private int count;
    private int oscillatorCells;
    private bool previousCell;
    private bool clockCell;
    private bool acquired;
    private bool found;
}
