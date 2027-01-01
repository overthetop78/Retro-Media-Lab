namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MicroVsSystem.Boxing;

internal sealed partial class BoxingBoard
{
    private short NextSample() => (_rPins & 1) != 0 ? (short)10000 : (short)0;
}
