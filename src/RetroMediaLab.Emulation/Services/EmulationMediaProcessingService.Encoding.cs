using RetroMediaLab.MediaEngine.Images.Writing.Encoding;

namespace RetroMediaLab.Emulation.Services;

internal sealed partial class EmulationMediaProcessingService
{
    public IReadOnlyList<bool> EncodeMfmTrack(int cylinder, int head, IReadOnlyList<(int Number, byte[] Data)> sectors, IReadOnlyDictionary<string, int> attributes, uint bitCellTicks, uint indexTimeTicks)
        => new IsoMfmTrackEncoder().Encode(new TrackEncodeRequest(cylinder, head,
            sectors.Select(sector => new TrackSector(sector.Number, sector.Data)).ToArray(),
            attributes, bitCellTicks, indexTimeTicks)).Bits;
}
