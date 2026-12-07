namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void RunDma(int cycles)
    {
        _dmaBudget += cycles; _inDma = true;
        try { while (_dmaBudget >= 2) { if (!TransferDma()) { _dmaBudget = 0; break; } _dmaBudget -= 2; } }
        finally { _inDma = false; }
    }
}
