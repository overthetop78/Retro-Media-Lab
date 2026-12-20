namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn;

/// <summary>Machine-owned output for the external MPEG background plane.</summary>
public interface ISaturnVideoOutput
{
    void PutExternalBackgroundPixel(int priority, int x, int y, uint pixel);
}
