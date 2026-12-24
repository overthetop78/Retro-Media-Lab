using RetroMediaLab.Chips.Logic.Common.Services;

namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN76489A.Services;

public sealed partial class Sn76489A
{
    private readonly int[] _periods = new int[ToneChannels];
    private readonly int[] _counts = new int[ChannelCount];
    private readonly int[] _amplitudes = new int[ChannelCount];
    private readonly bool[] _levels = new bool[ToneChannels];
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
    private readonly int _readyAssertDelay;
    private bool _readyOutput, _directTransfer, _clockHigh, _publishing;
    private bool _waitingForWrite;
    private bool _publishedReadyOutput;
    private long _inputClockCount;
    private long? _readyDue, _announcedReadyDue;
    private RationalClockInput _clockInput;
    private bool _hasClockSource, _advancingClockSource;
}
