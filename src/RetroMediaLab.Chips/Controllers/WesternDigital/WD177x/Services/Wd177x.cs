using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Contracts;
using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums;
using Phase = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums.Wd177xPhase;
using Wd177xConstants = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

public sealed partial class Wd177x : Interfaces.IWd177x
{
    private readonly Wd177xModel _model;
    private readonly int _clock;
    private readonly IReadOnlyList<int> _stepMilliseconds;
    private readonly Wd177xReadChannel _reader = new();
    private readonly Wd177xWriteChannel _writer = new();
    private readonly byte[] _id = new byte[Wd177xConstants.IdBytes];
    private byte _command;
    private byte _track;
    private byte _sector;
    private byte _data;
    private byte _errors;
    private byte _seekTarget;
    private byte _writeLatch;
    private bool _drq;
    private bool _irq;
    private bool _typeOne;
    private bool _forceIndex;
    private bool _forceImmediate;
    private bool _index;
    private bool _trackZero;
    private bool _writeProtected;
    private bool _readData;
    private bool _reset;
    private bool _motor;
    private bool _spinComplete;
    private bool _step;
    private bool _direction;
    private bool _verify;
    private bool _writeLatchFull;
    private bool _formatCrc;
    private bool _formatCrcRequested;
    private int _timer;
    private int _motorIndexes;
    private int _idleIndexes;
    private int _spinIndexes;
    private int _searchIndexes;
    private int _restoreSteps;
    private int _idOffset;
    private int _remaining;
    private int _searchBytes;
    private int _writeRun;
    private int _writeGapBytes;
    private ushort _crc;
    private Phase _phase;
    public long StepPulses { get; private set; }
    public long DataBytesRead { get; private set; }
    public long DataBytesWritten { get; private set; }
    public Wd177x(Wd177xModel model = Wd177xModel.Wd1770, int clockFrequency = Wd177xConstants.SiliconClock)
    {
        if (!Enum.IsDefined(model)) throw new ArgumentOutOfRangeException(nameof(model));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(clockFrequency);
        _model = model;
        _clock = clockFrequency;
        _stepMilliseconds = model == Wd177xModel.Wd1772 ? Wd177xConstants.Wd1772StepMilliseconds : Wd177xConstants.StepMilliseconds;
        _reader.ByteReceived += ReceiveByte;
        _writer.WriteDataChanged += (time, high) => WriteDataChanged?.Invoke(time, high);
        Reset();
    }
}
