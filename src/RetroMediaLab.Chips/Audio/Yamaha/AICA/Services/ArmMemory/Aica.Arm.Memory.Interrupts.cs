namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaArmMemory
{
    private bool LatchPendingInterrupt()
    {
        if (!ArmInterruptLatched && SourceInterruptPending)
        {
            ArmInterruptLatched = true;
            ArmInterruptLevel = SourceInterruptLevel;
            return true;
        }
        return false;
    }

    internal void InterruptChange(uint bits, uint level)
    {
        SourceInterruptPending = bits != 0;
        if (SourceInterruptPending)
            SourceInterruptLevel = level;
        if (LatchPendingInterrupt())
            _aica.Arm.UpdateInterruptController();
    }

    private void AcknowledgeInterrupt()
    {
        ArmInterruptLatched = false;
        LatchPendingInterrupt();
        _aica.Arm.UpdateInterruptController();
    }
}
