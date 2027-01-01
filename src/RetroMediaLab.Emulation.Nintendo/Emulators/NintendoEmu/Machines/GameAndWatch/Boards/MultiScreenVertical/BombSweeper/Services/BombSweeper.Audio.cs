namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.BombSweeper;

internal sealed partial class BombSweeperBoard
{
    private short NextSample() => (_rPins & 1) != 0 ? (short)10000 : (short)0;
}
