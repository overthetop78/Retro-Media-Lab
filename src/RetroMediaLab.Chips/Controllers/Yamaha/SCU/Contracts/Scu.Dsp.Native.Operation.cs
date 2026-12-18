namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;

public sealed partial class Scu
{
    private enum DspSlot
    {
        AC, P, ALU, Multiply, RX, RY, RA0, WA0, PC, TOP, LOP, Control,
        Jump, Delayed, CT0, CT1, CT2, CT3,
        // Borne des champs matériels ; aucun pointeur MD n’est stocké dans cet enum.
        Md
    }
}
