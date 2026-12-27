namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;

/// <summary>Cycle de tampon parallèle du séquenceur ; son propriétaire garde la RAM et son adressage.</summary>
public interface IAic010SequencerBus
{
    byte ReadBuffer();
    void WriteBuffer(byte value);
    /// <summary>Change le mode et annule les demandes/confirmations précédentes, sans modifier la RAM.</summary>
    void ConfigureClockedTransfers(bool enabled);
    void RequestBufferRead();
    bool TryCompleteBufferRead(out byte value);
    void RequestBufferWrite(byte value);
    bool TryCompleteBufferWrite();
    void CancelBufferTransfers();
}
