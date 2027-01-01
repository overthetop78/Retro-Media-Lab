namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.PanoramaScreen.MariosBombsAway;

internal sealed partial class MariosBombsAwayBoard
{
    private short NextSample() => (_rPins & 1) != 0 ? (short)10000 : (short)0;
}
