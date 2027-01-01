namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.PanoramaScreen.Popeye;

internal sealed partial class PopeyeBoard
{
    private short NextSample() => (_rPins & 1) != 0 ? (short)10000 : (short)0;
}
