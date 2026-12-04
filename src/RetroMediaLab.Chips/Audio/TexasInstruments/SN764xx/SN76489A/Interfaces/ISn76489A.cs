using RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.SN76489A.Contracts;
using RetroMediaLab.Chips.Logic.Common.Contracts;

namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.SN76489A.Interfaces;
/// <summary>Contrat matériel du composant Sn76489A ; aucune ressource hôte n'est possédée par ce contrat.</summary>
public interface ISn76489A
{
    Sn76489AState CaptureState();
    void RestoreState(Sn76489AState state);
    /// <summary>Somme mono instantanée, avant le couplage analogique de la carte.</summary>
    int Output { get; }
    /// <summary>Changement de niveau uniquement ; le récepteur conserve sa dernière entrée.</summary>
    Action<int>? OutputChanged { get; set; }
    /// <summary>True lorsque la sortie READY à collecteur ouvert est relâchée.</summary>
    bool Ready { get; }
    Action<bool>? ReadyChanged { get; set; }
    long InputClockCount { get; }
    long TimeNanoseconds { get; }
    long? NextEventNanoseconds { get; }
    Action<long?>? NextEventNanosecondsChanged { get; set; }
    void AdvanceTo(long timeNanoseconds);
    void ReceiveClock(long timeNanoseconds, bool high);
    void ReceiveClockSource(RationalClockSource source);
    void SetBus(long timeNanoseconds, byte value, bool chipSelected, bool writeEnabled);
    /// <summary>Périodes avant le prochain événement matériel interne.</summary>
    int ClocksUntilNextEvent { get; }

    void Reset();
    /// <summary>Transfert déjà validé par le propriétaire du bus.</summary>
    void Write(byte value);
    /// <summary>Maintient les données et CE/WE jusqu'au prochain appel ; true signifie une broche active basse.</summary>
    void SetBus(byte value, bool chipSelected, bool writeEnabled);
    void Tick();
    /// <summary>Périodes complètes sans changement externe entre les fronts.</summary>
    void AdvanceClocks(int clocks);
}
