namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private enum PortableHelper
    {
        FetchOpcode, Read8, Read16, Read32, ReadSigned16, Write8, Write16, Write32,
        UpdateCpsr, RestoreCpsr, MsrCpsr, MsrSpsr, SoftwareInterrupt, Undefined, AdvanceSample, FetchOpcodePair
    }
}
