using System.Buffers.Binary;
using System.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    private uint ReadPciConfiguration(uint address, uint size)
    {
        Span<byte> bytes = stackalloc byte[sizeof(uint)];
        bytes.Clear();
        uint configAddress = address & (GapsPciConfigSize - 1);
        _device!.PciConfiguration.Slice((int)configAddress, (int)size).CopyTo(bytes);
        uint config = BinaryPrimitives.ReadUInt32LittleEndian(bytes);
        Debug.WriteLine($"pcidev->config(r{size}) {configAddress:x2} {config:x}");
        return config;
    }
}
