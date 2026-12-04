using RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.SN76489A.Constants;
using RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.SN76489A.Interfaces;

namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.SN76489A.Services;

/// <summary>Générateur TI SN76489AN : trois tons carrés et un bruit périodique ou pseudo-aléatoire.</summary>
/// <remarks>Ce composant ignore le modèle BBC, le VIA et la sortie physique. Tick reçoit une horloge d'entrée ;
/// Output représente la somme unipolaire des quatre voies avant le couplage analogique.
/// Les registres sont sélectionnés par les octets portant le bit 7 ; les octets suivants complètent le registre sélectionné.</remarks>
public sealed partial class Sn76489A : ISn76489A
{
    private readonly int[] _periods = new int[Sn76489AConstants.ToneChannels];
    private readonly int[] _counts = new int[Sn76489AConstants.ChannelCount];
    private readonly int[] _amplitudes = new int[Sn76489AConstants.ChannelCount];
    private readonly bool[] _levels = new bool[Sn76489AConstants.ToneChannels];
    private int _divider;
    private int _selected;
    private int _noise;
    private int _noisePeriod;
    private int _shift;
    private int _transferClocks;
    private byte _busData;
    private bool _chipSelected;
    private bool _writeEnabled;
    private int _output;

    public Sn76489A() : this(0) { }

    /// <summary>Choisit le délai CE→READY dans les bornes TI. Zéro conserve
    /// le contrat historique par clocks ; le raccordement daté choisit 90/150 ns.</summary>
    public Sn76489A(int readyAssertDelayNanoseconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(readyAssertDelayNanoseconds);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(readyAssertDelayNanoseconds,
            Sn76489AConstants.MaximumReadyAssertNanoseconds);
        _readyAssertDelay = readyAssertDelayNanoseconds;
        Reset();
    }

    /// <summary>Initialisation du modèle ; le circuit ne possède pas de broche RESET externe.</summary>
    public void Reset()
    {
        _hasClockSource = false;
        Array.Clear(_periods);
        Array.Clear(_counts);
        Array.Clear(_levels);
        // Convention déterministe du modèle, pas un état garanti à la mise sous tension du TI.
        Array.Fill(_amplitudes, Sn76489AConstants.Amplitudes[0]);
        _divider = 0;
        _selected = 0;
        _noise = 0;
        _noisePeriod = FixedNoisePeriod();
        _shift = Sn76489AConstants.NoiseSeed;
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
