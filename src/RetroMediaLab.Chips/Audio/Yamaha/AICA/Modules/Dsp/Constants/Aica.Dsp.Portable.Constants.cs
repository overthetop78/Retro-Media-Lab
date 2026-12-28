namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;

internal sealed unsafe partial class AicaDsp
{
    private const int PortableDataAddressBits = 13;
    private const int PortableArenaBytes = 4 * 1024 * 1024;
    private const int PortableBlockSteps = 16;
    private const int PortableServiceStride = 2;
    // RAM is the last read/write pair. The sample ROM has only a read service.
    private const int PortableSampleReadService = (int)PortableSpace.Ram * PortableServiceStride;
    private const ulong PortableFrontendRevision = 7;
    private const ulong PortableStateRevision = 4;
    private const ulong PortableServiceRevision = 3;

    private const int PortablePageShift = 12;
    private const int PortableSampleTableBits = 18;
    private const string PortableFrontendId = "8c0618da-d383-4283-bda4-d750f4c20948";
}
