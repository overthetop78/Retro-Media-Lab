using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Interfaces;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
internal sealed partial class FloppyController : IFloppyController
{
    private readonly Func<int, byte> _statusPins;
    private readonly FloppyControllerDriveControl _drives;
    private readonly FloppyControllerModel _model;
    private readonly int _clock;
    private readonly long _registerTicks;
    private readonly FloppyControllerReadChannel _reader = new();
    private readonly FloppyControllerWriteChannel _writer = new();
    private readonly byte[] _parameters = new byte[FloppyConstants.CommandBytes];
    private readonly byte[] _results = new byte[FloppyConstants.ResultBytes];
    private readonly byte[] _id = new byte[FloppyConstants.IdFieldBytes];
    private readonly byte[] _formatId = new byte[FloppyConstants.IdentifierBytes];
    private readonly long[] _unload = new long[FloppyConstants.DriveCount];
    private readonly bool[] _loaded = new bool[FloppyConstants.DriveCount];
    private readonly long[] _readBytes = new long[FloppyConstants.DriveCount];
    private readonly long[] _writtenBytes = new long[FloppyConstants.DriveCount];
    private FloppyControllerPhase _phase;
    private FloppyControllerSerialPhase _serialPhase;
    private FloppyControllerCommand _command;
    private FloppyControllerDataRate _rate = FloppyControllerDataRate.Kbps500;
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

    internal FloppyController(Func<int, byte> statusPins, Action<int, int> step,
        int clockFrequency, FloppyControllerModel model)
    {
        ArgumentNullException.ThrowIfNull(statusPins);
        ArgumentNullException.ThrowIfNull(step);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(clockFrequency);
        if (!Enum.IsDefined(model)) throw new ArgumentOutOfRangeException(nameof(model));
        _statusPins = statusPins;
        _clock = clockFrequency;
        _model = model;
        _registerTicks = FloppyConstants.RegisterClocks;
        _drives = new(statusPins, step, clockFrequency, clockFrequency,
            model == FloppyControllerModel.Upd72065B ? FloppyConstants.CmosRecalibrationSteps : FloppyConstants.RecalibrationSteps,
            model == FloppyControllerModel.Upd72065B ? FloppyConstants.CmosUnitResponseClocks : FloppyConstants.UnitResponseClocks);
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
