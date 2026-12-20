namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaDsp
{
    private const int PortableDataAddressBits = 13;
    private const int PortableArenaBytes = 16 * 1024 * 1024;
    private const int PortableServiceStride = 2;

    private enum PortableSpace : ulong { State = 1, Data, Ram, Program }
    private const int PortableSteps = 128;
    private const int PortableProgramBytes = PortableSteps * 4 * sizeof(uint);
    private const int PortablePageShift = 12;
    private const string PortableFrontendId = "8c0618da-d383-4283-bda4-d750f4c20948";
    private const string PortableStateError = "Invalid AICA DSP native state.";
}
