namespace RetroMediaLab.Chips.Controllers.Common.Interfaces;

public interface IDiskGeometry
{
    int SectorSize { get; }
    long SectorCount { get; }
    long Cylinders { get; }
    int Heads { get; }
    int SectorsPerTrack { get; }
}
