namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MicroVsSystem.DonkeyKong3;

internal sealed partial class DonkeyKong3Board
{
    private short NextSample() => (_rPins & 1) != 0 ? (short)10000 : (short)0;
}
