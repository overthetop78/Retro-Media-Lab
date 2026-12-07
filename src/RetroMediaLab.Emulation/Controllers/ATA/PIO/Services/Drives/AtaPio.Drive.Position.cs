using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    private void Position(long block, bool writing)
    {
        var image = Current.Image!;
        var native = block * C.SectorBytes / image.SectorSize;
        var cylinder = image.Heads > 0 && image.SectorsPerTrack > 0
            ? (int)(native / image.SectorsPerTrack / image.Heads) : 0;
        var head = image.Heads > 0 && image.SectorsPerTrack > 0
            ? (int)(native / image.SectorsPerTrack % image.Heads) : 0;
        Current.Signals?.SetMotor(true);
        Current.Signals?.SetActivity(!writing, writing);
        Current.Signals?.Seek(cylinder, head, logicalBlock: block);
        if (Current.Track != cylinder) Current.Seeks++;
        Current.Track = cylinder;
    }
}
