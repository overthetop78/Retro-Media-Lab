namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.CrystalScreen.SuperMarioBros;

internal sealed partial class SuperMarioBrosBoard
{
    // La carte récupère R1 ; le MCU produit lui-même la porteuse du diviseur.
    private short NextSample() => (_rPins & 1) != 0 ? (short)10000 : (short)0;
}
