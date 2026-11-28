namespace RetroMediaLab.Chips.Controllers.Sega.Modem;

internal sealed partial class V14Encoder : ModemBufferedTransformer
{
    internal void SetStopBits(int txStopBits) => _txStopBits = txStopBits;

    private byte _txCurByte;
    private uint _txBitCount;
    private int _txStopBits = 1;
}

internal sealed partial class V14Decoder : ModemBufferedTransformer
{
    private enum RxState
    {
        Idle,
        Receiving,
        StopBit
    }

    private byte _rxCurByte;
    private RxState _rxState = RxState.Idle;
    private uint _rxBitCount;
    private int _charsSinceMissingStop;
    private int _rxStopBits;
    private int _maxStopBits;
}

internal sealed partial class HdlcDecoder : IModemOutStream
{
    internal bool FrameAvailable() => _frames.Count != 0;

    private readonly Queue<List<byte>> _frames = new();
    private List<byte> _rxFrame = [];
    private int _rxOnes;
    private int _rxPosition;
    private byte _rxCurByte;
}

internal sealed partial class HdlcEncoder : ModemBufferedTransformer
{
    public override void Write(byte value)
    {
    }

    private uint _txBitBuffer;
    private int _txBitCount;
}

internal sealed partial class V42Protocol : IModemInStream, IModemOutStream
{
    internal V42Protocol(IModemInStream input, IModemOutStream output)
    {
        _inputStream = input;
        _outputStream = output;
        _v14PipeIn = new(_v14Encoder, _inputStream);
        _v14PipeOut = new(_v14Decoder, _outputStream);
    }

    public int Available() => 1;

    private readonly IModemInStream _inputStream;
    private readonly IModemOutStream _outputStream;

    private enum Phase
    {
        None,
        Detection,
        Establish,
        Connected,
        Release,
        V14
    }

    private Phase _phase = Phase.None;
    private byte _lastRx;
    private int _odpCount;
    private readonly V14Encoder _v14Encoder = new();
    private readonly V14Decoder _v14Decoder = new();
    private readonly ModemPipeIn _v14PipeIn;
    private readonly ModemPipeOut _v14PipeOut;
    private readonly HdlcEncoder _hdlcEncoder = new();
    private readonly HdlcDecoder _hdlcDecoder = new();
    private byte _txSeqNum;
    private byte _rxSeqNum;
    private byte _txSeqAck;
    private bool _receiverReady = true;
    private uint _txMaxSize = 128;
    private int _txWindow = 15;
    private readonly Dictionary<int, List<byte>> _sentIFrames = new();
    private ModemV42BisCompressor _compressor = new();
    private ModemV42BisDecompressor _decompressor = new();
    private bool _compressionEnabled;

    private sealed partial class Timer(ulong duration)
    {
        private ulong _start;
        private readonly ulong _duration = duration * 200000;
    }

    private readonly Timer _detectionTimer = new(750);
    private readonly Timer _inactivityTimer = new(1000);

    private void SendFlag() => _hdlcEncoder.SendFlag();

    private void SendFrame(IReadOnlyList<byte> data) => _hdlcEncoder.SendFrame(data);
}

internal sealed partial class V8bisProtocol : IModemInStream, IModemOutStream
{
    internal bool Completed() => Available() == 0 && _done;

    private readonly HdlcEncoder _encoder = new();
    private readonly HdlcDecoder _decoder = new();
    private int _toneState;
    private ulong _toneTime;
    private bool _dataMode;
    private bool _done;
}
