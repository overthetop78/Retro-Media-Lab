namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    private uint ReadPciConfiguration(
        uint address,
        uint size)
    {
        if (_device is not { } device)
            return UnmappedRead(size);

        int offset = (int)(
            address & (GapsPciConfigSize - 1));

        ReadOnlySpan<byte> configuration =
            device.PciConfiguration;

        if (offset > configuration.Length - (int)size)
            return UnmappedRead(size);

        return ReadLittleEndian(
            configuration[offset..],
            size);
    }
}
