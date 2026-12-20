namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn;

internal sealed partial class SaturnMachine
{
    private void CompleteVideoFrame()
    {
        Video.EndVdp2Draw(Vdp2, Vdp1);
        Vdp1.VBlankIn();
    }

    private void BeginVideoFrame(bool displayOn)
    {
        Video.StartVdp2Draw(Vdp2);
        if (displayOn) Video.DrawVdp2Screens(Vdp2, Vdp1);
        else Video.DisplayVdp2Off();
        Vdp1.VBlankOut();
    }

    private void SendVideoVBlankIn()
    {
        Scu.SendVBlankIn();
        if (_slaveRunning) SendSlaveInterrupt(0x43, 6);
    }

    private void SendVideoHBlankIn()
    {
        Scu.SendHBlankIn();
        if (_slaveRunning) SendSlaveInterrupt(0x41, 2);
    }
}
