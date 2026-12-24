namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed partial class AicaArmMemory
{
    private readonly Aica _aica;

    internal bool SourceInterruptPending;
    internal uint SourceInterruptLevel;
    internal bool ArmInterruptLatched;
    internal uint ArmInterruptLevel;
    internal uint ArmAcknowledgeRegister;
}
