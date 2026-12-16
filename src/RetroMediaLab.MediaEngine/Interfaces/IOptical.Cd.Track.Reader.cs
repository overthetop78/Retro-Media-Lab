namespace RetroMediaLab.MediaEngine.Interfaces;

public interface IOpticalCdTrackReader
{
    byte[] ReadTableOfContents();

    byte[] ReadFullTableOfContents()
        => throw new NotSupportedException();

    byte[] ReadRawCdFrames(uint firstBlock, byte blockCount)
        => throw new NotSupportedException();

    byte[] ReadRawCdSectors(
        uint firstBlock,
        byte blockCount,
        bool audio);

    byte[] ReadRawCdSectorsWithSubchannels(
        uint firstBlock,
        byte blockCount,
        bool audio);
}
