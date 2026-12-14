using System.Diagnostics;
using System.IO;
using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V14;
using RetroMediaLab.Network.Protocols.HDLC;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V42Bis;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Network.Protocols.V42;
public sealed partial class V42Protocol : IModemInStream, IModemOutStream
{
    public V42Protocol(IModemInStream input, IModemOutStream output, Func<ulong> nowNanoseconds)
    {
        _detectionTimer = new(nowNanoseconds, DetectionDurationNanoseconds);
        _inactivityTimer = new(nowNanoseconds, InactivityDurationNanoseconds);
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
    private V42BisCompressor _compressor = new();
    private V42BisDecompressor _decompressor = new();
    private bool _compressionEnabled;
    private readonly V42Timer _detectionTimer;
    private readonly V42Timer _inactivityTimer;
    private void SendFlag() => _hdlcEncoder.SendFlag();
    private void SendFrame(IReadOnlyList<byte> data) => _hdlcEncoder.SendFrame(data);
    public int Read()
    {
        if (_phase is Phase.None or Phase.Detection)
        {
            _v14Encoder.Flush();
            return _v14Encoder.Read();
        }
        else if (_phase == Phase.V14)
        {
            if (_v14PipeIn.Available() == 0)
                _v14Encoder.Flush();
            return _v14PipeIn.Read();
        }

        if (_hdlcEncoder.Available() == 0)
        {
            if (_phase == Phase.Connected)
            {
                SendIFrame();
                if (_hdlcEncoder.Available() != 0)
                    return _hdlcEncoder.Read();
                if (_inactivityTimer.Expired())
                {
                    SendFrame([1, 1, (byte)((_rxSeqNum << 1) | 1)]);
                    if (_hdlcEncoder.Available() != 0)
                        return _hdlcEncoder.Read();
                }
            }

            SendFlag();
        }

        return _hdlcEncoder.Read();
    }

    public void Write(byte value)
    {
        if (_phase is Phase.None or Phase.Detection)
        {
            if (_detectionTimer.Expired())
            {
                Trace.TraceInformation(ModemProtocolDiagnostics.WriteMessage42);
                _phase = Phase.V14;
            }
            else
            {
                _v14Decoder.Write(value);
                int decoded = _v14Decoder.Read();
                if (decoded == -1)
                    return;
                value = unchecked((byte)decoded);
            }
        }

        if (_phase == Phase.None)
        {
            if ((value is 0x11 or 0x91) && (_v14Decoder.ReceivedStopBits() == 9 || _v14Decoder.ReceivedStopBits() == 17))
            {
                _phase = Phase.Detection;
                _lastRx = value;
                _odpCount = 1;
            }
        }
        else if (_phase == Phase.Detection)
        {
            if ((value is 0x11 or 0x91) && (_v14Decoder.ReceivedStopBits() == 9 || _v14Decoder.ReceivedStopBits() == 17) && value != _lastRx)
            {
                _odpCount++;
                if (_odpCount == 4)
                {
                    _odpCount = 0;
                    _v14Encoder.SetStopBits(9);
                    _v14Encoder.Write((byte)'E');
                    _v14Encoder.Write((byte)'C');
                    _v14Encoder.SetStopBits(1);
                }
            }
            else
            {
                _odpCount = 0;
                if (value == 0x7e)
                    _phase = Phase.Establish;
            }

            _lastRx = value;
        }
        else if (_phase is Phase.Establish or Phase.Connected)
        {
            _hdlcDecoder.Write(value);
            HandleFrame();
        }
        else if (_phase == Phase.V14)
            _v14PipeOut.Write(value);
    }

    public void Reset()
    {
        _phase = Phase.None;
        _lastRx = 0;
        _odpCount = 0;
        _v14Encoder.Reset();
        _v14Decoder.Reset();
        _hdlcEncoder.Reset();
        _hdlcDecoder.Reset();
        _txSeqNum = 0;
        _rxSeqNum = 0;
        _txSeqAck = 0;
        _receiverReady = true;
        _txMaxSize = 128;
        _txWindow = 15;
        _sentIFrames.Clear();
        _detectionTimer.Start();
        _compressor.Reset();
        _decompressor.Reset();
    }

    public void CaptureContext(BinaryWriter writer)
    {
        ModemContextFunctions.Header(writer);
        writer.Write((int)_phase);
        writer.Write(_lastRx);
        writer.Write(_odpCount);
        _v14Encoder.CaptureContext(writer);
        _v14Decoder.CaptureContext(writer);
        _hdlcEncoder.CaptureContext(writer);
        _hdlcDecoder.CaptureContext(writer);
        writer.Write(_txSeqNum);
        writer.Write(_rxSeqNum);
        writer.Write(_txSeqAck);
        writer.Write(_receiverReady);
        writer.Write(_txMaxSize);
        writer.Write(_txWindow);
        writer.Write(_sentIFrames.Count);
        foreach (var frame in _sentIFrames)
        {
            writer.Write(frame.Key);
            ModemContextFunctions.WriteBytes(writer, frame.Value);
        }

        writer.Write(_compressor.MaximumCodeWords);
        writer.Write(_compressor.MaximumStringLength);
        _compressor.CaptureContext(writer);
        writer.Write(_decompressor.MaximumCodeWords);
        writer.Write(_decompressor.MaximumStringLength);
        _decompressor.CaptureContext(writer);
        writer.Write(_compressionEnabled);
        _detectionTimer.CaptureContext(writer);
        _inactivityTimer.CaptureContext(writer);
    }

    public void RestoreContext(BinaryReader reader)
    {
        ModemContextFunctions.Header(reader);
        _phase = (Phase)reader.ReadInt32();
        _lastRx = reader.ReadByte();
        _odpCount = reader.ReadInt32();
        _v14Encoder.RestoreContext(reader);
        _v14Decoder.RestoreContext(reader);
        _hdlcEncoder.RestoreContext(reader);
        _hdlcDecoder.RestoreContext(reader);
        _txSeqNum = reader.ReadByte();
        _rxSeqNum = reader.ReadByte();
        _txSeqAck = reader.ReadByte();
        _receiverReady = reader.ReadBoolean();
        _txMaxSize = reader.ReadUInt32();
        _txWindow = reader.ReadInt32();
        _sentIFrames.Clear();
        {
            int count = ModemContextFunctions.Count(reader);
            for (int i = 0; i < count; i++)
                _sentIFrames.Add(reader.ReadInt32(), new List<byte>(ModemContextFunctions.ReadBytes(reader)));
        }

        _compressor = new V42BisCompressor(reader.ReadUInt32(), reader.ReadInt32());
        _compressor.RestoreContext(reader);
        _decompressor = new V42BisDecompressor(reader.ReadUInt32(), reader.ReadInt32());
        _decompressor.RestoreContext(reader);
        _compressionEnabled = reader.ReadBoolean();
        _detectionTimer.RestoreContext(reader);
        _inactivityTimer.RestoreContext(reader);
    }
}
