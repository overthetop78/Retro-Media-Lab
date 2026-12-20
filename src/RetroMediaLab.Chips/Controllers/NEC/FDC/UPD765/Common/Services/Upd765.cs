using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Contracts;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Interfaces;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
public abstract partial class Upd765 : IUpd765
{
    private readonly Func<int, byte> _statusPins;
    private readonly Upd765DriveControl _drives;
    private readonly Upd765Model _model;
    private readonly int _clock;
    private readonly long _registerTicks;
    private readonly Upd765ReadChannel _reader = new();
    private readonly Upd765WriteChannel _writer = new();
    private readonly byte[] _parameters = new byte[Upd765Constants.CommandBytes];
    private readonly byte[] _results = new byte[Upd765Constants.ResultBytes];
    private readonly byte[] _id = new byte[Upd765Constants.IdFieldBytes];
    private readonly byte[] _formatId = new byte[Upd765Constants.IdentifierBytes];
    private readonly long[] _unload = new long[Upd765Constants.DriveCount];
    private readonly bool[] _loaded = new bool[Upd765Constants.DriveCount];
    private readonly long[] _readBytes = new long[Upd765Constants.DriveCount];
    private readonly long[] _writtenBytes = new long[Upd765Constants.DriveCount];
    private Upd765Phase _phase;
    private Upd765SerialPhase _serialPhase;
    private Upd765Command _command;
    private Upd765DataRate _rate = Upd765DataRate.Kbps500;
    private int _parameterCount;
    private int _expected;
    private int _resultCount;
    private int _resultOffset;
    private int _unit;
    private int _head;
    private byte _cylinder;
    private byte _logicalHead;
    private byte _record;
    private byte _size;
    private long _delay;
    private bool _mfmOutput;
    private bool _request;
    private bool _resultInterrupt;
    private bool _irq;
    private bool _tcPin;
    private bool _terminalCount;
    private bool _stickyDrq;
    private bool _dmaSuppressed;
    private bool _dmaAcknowledged;
    private byte _dataLatch;
    private byte _hostData;
    private bool _hostDataReady;
    private int _offset;
    private int _hostOffset;
    private int _length;
    private int _hostLength;
    private bool _dataError;
    private bool _controlMark;
    private bool _scanEqual;
    private bool _scanSatisfied;
    private int _trackFields;
    private byte _trackStatus1;
    private byte _trackStatus2;
    private uint _generation;

    protected Upd765(Func<int, byte> statusPins, Action<int, int> step,
        int clockFrequency, Upd765Model model)
    {
        ArgumentNullException.ThrowIfNull(statusPins);
        ArgumentNullException.ThrowIfNull(step);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(clockFrequency);
        if (!Enum.IsDefined(model)) throw new ArgumentOutOfRangeException(nameof(model));
        _statusPins = statusPins;
        _clock = clockFrequency;
        _model = model;
        _registerTicks = Upd765Constants.RegisterClocks;
        _drives = new(statusPins, step, clockFrequency, clockFrequency,
            model == Upd765Model.Upd72065B ? Upd765Constants.CmosRecalibrationSteps : Upd765Constants.RecalibrationSteps,
            model == Upd765Model.Upd72065B ? Upd765Constants.CmosUnitResponseClocks : Upd765Constants.UnitResponseClocks);
        _drives.DriveStatusCompleted = status => Result([status]);
        _drives.OutputsChanged = () => DriveSignalsChanged?.Invoke();
        _drives.InterruptChanged = _ => UpdateInterrupt();
        _reader.ByteReceived += ReceiveSerialByte;
        _writer.PreviewNextWord = PreviewNextWriteWord;
        _writer.PrecompensationChanged += (time, value) => PrecompensationChanged?.Invoke(time, value);
        _writer.WordRequested += RequestWriteWord;
        _writer.WordCompleted += CompleteWriteWord;
        _writer.WriteDataChanged += (time, active) => WriteDataChanged?.Invoke(time, active);
        _writer.WriteEnableChanged += (time, active) => WriteEnableChanged?.Invoke(time, active);
        Reset();
    }
}
