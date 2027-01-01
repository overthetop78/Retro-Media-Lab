namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.BlackJack;

internal sealed partial class BlackJackBoard
{
    private short NextSample() => (_rPins & 1) != 0 ? (short)10000 : (short)0;
}
