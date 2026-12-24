namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN76489A.Services;

/// <summary>Générateur TI SN76489A : trois tons carrés et un bruit périodique ou pseudo-aléatoire.</summary>
/// <remarks>Ce composant ignore le modèle BBC, le VIA et la sortie physique. Tick reçoit une horloge d'entrée ;
/// Output représente la somme unipolaire des quatre voies avant le couplage analogique.
/// Les registres sont sélectionnés par les octets portant le bit 7 ; les octets suivants complètent le registre sélectionné.</remarks>
public sealed partial class Sn76489A
{

    public Sn76489A() : this(0) { }

    /// <summary>Fixe le délai de mise à l'état bas de READY. Zéro applique cette transition
    /// sans retard en nanosecondes ; les clocks de transfert restent décomptées.</summary>
    public Sn76489A(int readyAssertDelayNanoseconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(readyAssertDelayNanoseconds);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(readyAssertDelayNanoseconds,
            MaximumReadyAssertNanoseconds);
        _readyAssertDelay = readyAssertDelayNanoseconds;
        Reset();
    }

    /// <summary>Initialisation du modèle ; le circuit ne possède pas de broche RESET externe.</summary>
    /// <remarks>Le temps absolu de réception n'est pas reculé. Une source d'horloge externe
    /// est détachée ; son propriétaire rétablit le raccordement si nécessaire.</remarks>
    public void Reset()
    {
        _hasClockSource = false;
        Array.Clear(_periods);
        Array.Clear(_counts);
        Array.Clear(_levels);
        // Convention déterministe du modèle, pas un état garanti à la mise sous tension du TI.
        Array.Fill(_amplitudes, AmplitudeTable[0]);
        _divider = 0;
        _selected = 0;
        _noise = 0;
        _noisePeriod = FixedNoisePeriod();
        _shift = NoiseSeed;
        _transferClocks = 0;
        _waitingForWrite = false;
        _busData = 0;
        _chipSelected = false;
        _writeEnabled = false;
        _directTransfer = false;
        _readyOutput = true;
        _readyDue = null;
        _inputClockCount = 0;
        _clockHigh = false;
        UpdateOutput();
        PublishReady();
        PublishReadyDeadline();
    }

}
