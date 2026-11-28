using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Chips.Controllers.Sega.Modem;

internal sealed partial class V14Encoder
{
    public override void Write(byte value)
    {
        TransmitBit(0);
        for (int i = 0; i < 8; i++)
        {
            TransmitBit((byte)(value & 1));
            value >>= 1;
        }
        for (int i = 0; i < _txStopBits; i++)
            TransmitBit(1);
    }

    internal void Flush()
    {
        if (_txBitCount != 0)
        {
            while (_txBitCount != 0)
                TransmitBit(1);
        }
        else
        {
            for (int i = 0; i < 8; i++)
                TransmitBit(1);
        }
    }

    public override void Reset()
    {
        base.Reset();
        _txCurByte = 0;
        _txBitCount = 0;
        _txStopBits = 1;
    }

    private void TransmitBit(byte value)
    {
        _txCurByte = (byte)((_txCurByte >> 1) | (value << 7));
        _txBitCount++;
        if (_txBitCount == 8)
        {
            Buffer.Enqueue(_txCurByte);
            _txCurByte = 0;
            _txBitCount = 0;
        }
    }
}

internal sealed partial class V14Decoder
{
    public override void Write(byte value)
    {
        for (int i = 0; i < 8; i++)
        {
            if (_rxState == RxState.StopBit)
            {
                if ((value & 1) == 0)
                {
                    if (_charsSinceMissingStop < 4)
                        Trace.TraceInformation($"V.14 stop bit missing after {_charsSinceMissingStop} chars");
                    _charsSinceMissingStop = 0;
                    _rxState = RxState.Receiving;
                    _rxBitCount = 0;
                    _maxStopBits = Math.Max(_maxStopBits, _rxStopBits);
                }
                else
                {
                    _rxStopBits = 1;
                    _rxState = RxState.Idle;
                }
            }
            else if (_rxState == RxState.Idle)
            {
                if ((value & 1) == 0)
                {
                    _rxState = RxState.Receiving;
                    _rxBitCount = 0;
                    _maxStopBits = Math.Max(_maxStopBits, _rxStopBits);
                }
                else
                    _rxStopBits++;
            }
            else
            {
                _rxCurByte = (byte)((_rxCurByte >> 1) | ((value & 1) << 7));
                _rxBitCount++;
                if (_rxBitCount == 8)
                {
                    _rxState = RxState.StopBit;
                    Buffer.Enqueue(_rxCurByte);
                    _charsSinceMissingStop++;
                    _rxStopBits = 0;
                }
            }
            value >>= 1;
        }
    }

    internal int ReceivedStopBits()
    {
        int max = _maxStopBits;
        _maxStopBits = 0;
        return max;
    }

    public override void Reset()
    {
        base.Reset();
        _rxCurByte = 0;
        _rxState = RxState.Idle;
        _rxBitCount = 0;
        _charsSinceMissingStop = 0;
        _rxStopBits = 0;
        _maxStopBits = 0;
    }
}

file static class ModemHdlcCrc
{
    internal static ushort Calculate(IReadOnlyList<byte> data, int length = 0)
    {
        if (length == 0)
            length = data.Count;
        ushort crc = 0xffff;
        for (int i = 0; i < length; i++)
        {
            ushort word = (ushort)((crc ^ data[i]) & 0xff);
            word = (ushort)(word ^ ((word << 4) & 0xff));
            word = (ushort)((word << 8) ^ (word << 3) ^ (word >> 4));
            crc = (ushort)((crc >> 8) ^ word);
        }
        return (ushort)(crc ^ 0xffff);
    }
}

internal sealed partial class HdlcEncoder
{
    internal void SendFrame(IReadOnlyList<byte> data)
    {
        SendFlag();
        foreach (byte value in data)
            SendByte(value);
        ushort crc = ModemHdlcCrc.Calculate(data);
        SendByte((byte)(crc & 0xff));
        SendByte((byte)(crc >> 8));
        SendFlag();
    }

    internal void SendFlag()
    {
        _txBitBuffer |= 0x7eu << (8 + _txBitCount);
        _txBitBuffer >>= 8;
        Buffer.Enqueue((byte)(_txBitBuffer & 0xff));
    }

    private void SendByte(byte value)
    {
        _txBitBuffer |= (uint)value << (8 + _txBitCount);
        uint mask = 0x1f0u << _txBitCount;
        for (int i = 0; i < 8; i++)
        {
            if ((_txBitBuffer & mask) == mask)
            {
                uint leftShiftMask = 0xffffffffu << (8 + _txBitCount + i + 1);
                _txBitBuffer = ((_txBitBuffer & leftShiftMask) << 1) | (_txBitBuffer & ~leftShiftMask);
                _txBitCount++;
                mask <<= 1;
            }
            mask <<= 1;
        }
        _txBitCount += 8;
        while (_txBitCount >= 8)
        {
            _txBitBuffer >>= 8;
            Buffer.Enqueue((byte)(_txBitBuffer & 0xff));
            _txBitCount -= 8;
        }
    }

    public override void Reset()
    {
        base.Reset();
        _txBitCount = 0;
        _txBitBuffer = 0;
    }
}

internal sealed partial class HdlcDecoder
{
    public void Write(byte value)
    {
        for (int bit = 0; bit < 8; bit++)
        {
            if (_rxOnes >= 5)
            {
                if ((value & 1) == 1)
                {
                    _rxCurByte = (byte)((_rxCurByte >> 1) | 0x80);
                    _rxPosition++;
                }
                else
                {
                    if (_rxOnes == 6)
                    {
                        if (_rxFrame.Count != 0)
                        {
                            ushort crc = ModemHdlcCrc.Calculate(_rxFrame, _rxFrame.Count - 2);
                            if (crc != (_rxFrame[^2] | (_rxFrame[^1] << 8)))
                                Trace.TraceWarning("Invalid CRC in received frame");
                            else
                            {
                                _rxFrame.RemoveAt(_rxFrame.Count - 1);
                                _rxFrame.RemoveAt(_rxFrame.Count - 1);
                                _frames.Enqueue(_rxFrame);
                                _rxFrame = [];
                            }
                            _rxFrame.Clear();
                        }
                        _rxCurByte = 0;
                        _rxPosition = 0;
                    }
                    else if (_rxOnes > 6)
                    {
                        Trace.TraceInformation("HDLC abort received");
                        _rxCurByte = 0;
                        _rxPosition = 1;
                        _rxFrame.Clear();
                    }
                    _rxOnes = 0;
                }
            }
            else
            {
                _rxCurByte = (byte)((_rxCurByte >> 1) | ((value & 1) << 7));
                _rxPosition++;
            }
            if (_rxPosition == 8)
            {
                _rxFrame.Add(_rxCurByte);
                _rxCurByte = 0;
                _rxPosition = 0;
            }
            if ((value & 1) == 1)
                _rxOnes++;
            else
                _rxOnes = 0;
            value >>= 1;
        }
    }

    internal List<byte> GetFrame()
    {
        if (_frames.Count == 0)
            return [];
        return _frames.Dequeue();
    }

    internal void Reset()
    {
        _frames.Clear();
        _rxFrame.Clear();
        _rxPosition = 0;
        _rxCurByte = 0;
        _rxOnes = 0;
    }
}

file static class ModemV42Sequence
{
    internal static bool LessThanOrEqual(int left, int right)
    {
        if (left == right)
            return true;
        int remainder = 128 - left;
        return (right + remainder) % 128 <= 64;
    }

    internal static int Increment(int value) => (value + 1) % 128;

    internal static int Decrement(int value) => value == 0 ? 127 : value - 1;
}

internal sealed partial class V42Protocol
{
    private sealed partial class Timer
    {
        internal void Start() => _start = Sh4DreamcastRuntime.Scheduler.Now64();

        internal bool Expired() => Sh4DreamcastRuntime.Scheduler.Now64() - _start >= _duration;
    }

    private void HandleFrame()
    {
        if (!_hdlcDecoder.FrameAvailable())
            return;
        List<byte> rxFrame = _hdlcDecoder.GetFrame();
        if (rxFrame.Count < 2)
        {
            Trace.TraceWarning($"Invalid frame: {rxFrame.Count} bytes");
            return;
        }
        if ((rxFrame[0] & 1) == 0)
        {
            Trace.TraceWarning("Invalid frame: Unexpected extended address");
            return;
        }
        if ((rxFrame[0] >> 2) != 0)
        {
            Trace.TraceWarning($"Invalid frame: Unknown address {rxFrame[0] >> 2:x2}");
            return;
        }
        if ((rxFrame[1] & 3) != 3 && rxFrame[1] != 0x0d)
            AckIFrame(rxFrame[2] >> 1);
        _inactivityTimer.Start();

        switch (rxFrame[1] & 0xef)
        {
            case 0x01:
                if (!_receiverReady)
                    Trace.TraceInformation("Received RR");
                _receiverReady = true;
                break;
            case 0x05:
                if (_receiverReady)
                    Trace.TraceWarning("Received RNR");
                _receiverReady = false;
                break;
            case 0x09:
                _receiverReady = true;
                HandleReject(rxFrame[2]);
                break;
            case 0x0d:
                Trace.TraceWarning("Received SREJ");
                break;
            case 0x6f:
                HandleSabme(rxFrame[0], rxFrame[1]);
                break;
            case 0x0f:
                break;
            case 0x03:
                Trace.TraceWarning("Received UI");
                break;
            case 0x43:
                HandleDisc(rxFrame[0]);
                break;
            case 0x63:
                _receiverReady = true;
                break;
            case 0x87:
                Trace.TraceWarning("Received FRMR");
                break;
            case 0xaf:
                HandleXid(rxFrame);
                break;
            case 0xe3:
                break;
            default:
                if ((rxFrame[1] & 1) != 0)
                {
                    Trace.TraceWarning($"Invalid HDLC command: {rxFrame[1]:x2}");
                    return;
                }
                if (_phase != Phase.Connected)
                {
                    Trace.TraceWarning("I-frame received but not connected");
                    return;
                }
                HandleIFrame(rxFrame);
                break;
        }
    }

    private void HandleSabme(byte address, byte control)
    {
        if (_phase == Phase.Connected)
            Trace.TraceWarning("V.42: SABME received while already connected");
        else
            Trace.TraceInformation("V.42: Received SABME");
        SendFrame([address, (byte)(0x63 | (control & 0x10))]);
        _phase = Phase.Connected;
        _txSeqNum = 0;
        _rxSeqNum = 0;
        _txSeqAck = 0;
        _receiverReady = true;
    }

    private void HandleDisc(byte address)
    {
        Trace.TraceInformation("V.42: Received DISC");
        _phase = Phase.Release;
        SendFrame([address, 0x73]);
    }

    private void HandleIFrame(IReadOnlyList<byte> rxFrame)
    {
        int seqNum = rxFrame[1] >> 1;
        if (seqNum != _rxSeqNum)
        {
            Trace.TraceInformation($"Received frame num out of sequence: expected {seqNum} but recv {_rxSeqNum}");
            SendFrame([rxFrame[0], 9, _rxSeqNum]);
            return;
        }
        _rxSeqNum = (byte)ModemV42Sequence.Increment(_rxSeqNum);
        if (_compressionEnabled)
        {
            try
            {
                for (int i = 3; i < rxFrame.Count; i++)
                    _decompressor.Write(rxFrame[i]);
                while (true)
                {
                    int value = _decompressor.Read();
                    if (value == -1)
                        break;
                    _outputStream.Write(unchecked((byte)value));
                }
            }
            catch (ModemV42BisException)
            {
                SendFrame([1, 0x43]);
                _phase = Phase.Release;
                _sentIFrames.Clear();
                return;
            }
        }
        else
        {
            for (int i = 3; i < rxFrame.Count; i++)
                _outputStream.Write(rxFrame[i]);
        }
        if ((rxFrame[2] & 1) != 0 || _inputStream.Available() == 0)
            SendFrame([rxFrame[0], 1, (byte)((_rxSeqNum << 1) | (rxFrame[2] & 1))]);
    }

    private void HandleXid(List<byte> rxFrame)
    {
        uint maxCodeWords = 512;
        int maxStringLength = 6;
        _compressionEnabled = false;
        if (rxFrame[2] != 0x82)
        {
            Trace.TraceWarning($"Unexpected XID format: {rxFrame[2]:x2}");
            return;
        }
        int userDataOffset = 0;
        for (int i = 3; i < rxFrame.Count - 2;)
        {
            ushort groupSize = (ushort)(rxFrame[i + 1] * 256 + rxFrame[i + 2]);
            const byte parameterGroup = 0x80;
            const byte privateGroup = 0xf0;
            const byte userDataGroup = 0xff;
            byte groupId = rxFrame[i];
            if (groupId == userDataGroup)
                userDataOffset = i;
            else if (groupId != parameterGroup && groupId != privateGroup)
            {
                Trace.TraceInformation($"Unexpected XID GI: {rxFrame[i]:x2}");
                i += groupSize + 3;
                continue;
            }
            i += 3;
            int end = i + groupSize;
            while (i < end)
            {
                byte parameterId = rxFrame[i++];
                byte parameterSize = rxFrame[i++];
                switch (parameterId)
                {
                    case 0:
                        break;
                    case 1:
                        if (groupId == privateGroup)
                        {
                            Debug.WriteLine($"xid: Data compression request {rxFrame[i]:x}");
                            if (rxFrame[i] == 3)
                                _compressionEnabled = true;
                            else
                                rxFrame[i] = 0;
                        }
                        break;
                    case 2:
                        if (groupId == privateGroup)
                        {
                            if (parameterSize <= 4)
                            {
                                uint value = 0;
                                for (byte j = 0; j < parameterSize; j++)
                                    value = (value << 8) | rxFrame[i + j];
                                Debug.WriteLine($"xid: Number of codewords {value}");
                                maxCodeWords = value;
                            }
                            else
                                Trace.TraceWarning($"Unexpected param length for PI {parameterId}: {parameterSize:x}");
                        }
                        break;
                    case 3:
                        if (groupId == parameterGroup)
                        {
                            if (parameterSize <= 4)
                            {
                                uint value = 0;
                                for (byte j = 0; j < parameterSize; j++)
                                    value |= (uint)rxFrame[i + j] << (8 * j);
                                Debug.WriteLine($"xid: HDLC optional function {value:x}");
                            }
                            else
                                Trace.TraceWarning($"Unexpected param length for PI {parameterId}: {parameterSize:x}");
                        }
                        else if (groupId == privateGroup)
                        {
                            if (parameterSize <= 4)
                            {
                                uint value = 0;
                                for (byte j = 0; j < parameterSize; j++)
                                    value = (value << 8) | rxFrame[i + j];
                                Debug.WriteLine($"xid: Maximum string length {value}");
                                maxStringLength = unchecked((int)value);
                            }
                            else
                                Trace.TraceWarning($"Unexpected param length for PI {parameterId}: {parameterSize:x}");
                        }
                        break;
                    case 5:
                        if (groupId == parameterGroup)
                        {
                            if (parameterSize <= 4)
                            {
                                uint value = 0;
                                for (byte j = 0; j < parameterSize; j++)
                                    value = (value << 8) | rxFrame[i + j];
                                _txMaxSize = value / 8;
                                Debug.WriteLine($"xid: Max tx len {value} bits");
                            }
                            else
                                Trace.TraceWarning($"Unexpected param length for PI {parameterId}: {parameterSize:x}");
                        }
                        break;
                    case 6:
                        if (groupId == parameterGroup)
                        {
                            if (parameterSize <= 4)
                            {
                                uint value = 0;
                                for (byte j = 0; j < parameterSize; j++)
                                    value = (value << 8) | rxFrame[i + j];
                                Debug.WriteLine($"xid: Max rx len {value} bits");
                            }
                            else
                                Trace.TraceWarning($"Unexpected param length for PI {parameterId}: {parameterSize:x}");
                        }
                        break;
                    case 7:
                        if (groupId == parameterGroup)
                        {
                            if (parameterSize <= 4)
                            {
                                uint value = 0;
                                for (byte j = 0; j < parameterSize; j++)
                                    value = (value << 8) | rxFrame[i + j];
                                _txWindow = unchecked((int)value);
                                Debug.WriteLine($"xid: Tx window {value}");
                            }
                            else
                                Trace.TraceWarning($"Unexpected param length for PI {parameterId}: {parameterSize:x}");
                        }
                        break;
                    case 8:
                        if (groupId == parameterGroup)
                        {
                            if (parameterSize <= 4)
                            {
                                uint value = 0;
                                for (byte j = 0; j < parameterSize; j++)
                                    value = (value << 8) | rxFrame[i + j];
                                Debug.WriteLine($"xid: Rx window {value}");
                            }
                            else
                                Trace.TraceWarning($"Unexpected param length for PI {parameterId}: {parameterSize:x}");
                        }
                        break;
                    default:
                        Trace.TraceWarning($"Unexpected PI {parameterId} (size {parameterSize:x}, group id {groupId:x})");
                        break;
                }
                i += parameterSize;
            }
        }
        if (userDataOffset != 0)
            rxFrame.RemoveRange(userDataOffset, rxFrame.Count - userDataOffset);
        SendFrame(rxFrame);
        if (_compressionEnabled)
        {
            Trace.TraceInformation($"V.42bis compression enabled: max dictionary size {maxCodeWords}");
            _compressor = new(maxCodeWords, maxStringLength);
            _decompressor = new(maxCodeWords, maxStringLength);
        }
    }

    private void HandleReject(byte control2)
    {
        int sequence = control2 >> 1;
        Trace.TraceInformation($"Received REJECT {sequence}");
        while (ModemV42Sequence.LessThanOrEqual(sequence, ModemV42Sequence.Decrement(_txSeqNum)))
        {
            if (!_sentIFrames.TryGetValue(sequence, out List<byte>? frame))
            {
                Trace.TraceWarning("REJ frame not found");
                continue;
            }
            frame[2] = (byte)(_rxSeqNum << 1);
            SendFrame(frame);
            sequence = ModemV42Sequence.Increment(sequence);
        }
    }

    private void SendIFrame()
    {
        if (!_receiverReady || _inputStream.Available() == 0)
            return;
        int window = _txSeqNum - _txSeqAck;
        if (window < 0)
            window += 128;
        if (window >= _txWindow)
            return;

        List<byte> frame = new(_inputStream.Available() + 3);
        frame.Add(1);
        frame.Add((byte)(_txSeqNum << 1));
        _txSeqNum = (byte)ModemV42Sequence.Increment(_txSeqNum);
        frame.Add((byte)(_rxSeqNum << 1));
        if (_compressionEnabled)
        {
            while (_compressor.Available() < unchecked((int)_txMaxSize))
            {
                int value = _inputStream.Read();
                if (value == -1)
                    break;
                _compressor.Write(unchecked((byte)value));
            }
            _compressor.Flush();
            while ((uint)(frame.Count - 3) < _txMaxSize)
            {
                int value = _compressor.Read();
                if (value == -1)
                    break;
                frame.Add((byte)(value & 0xff));
            }
            if (frame.Count == 3)
            {
                _txSeqNum = (byte)ModemV42Sequence.Decrement(_txSeqNum);
                return;
            }
        }
        else
        {
            while ((uint)(frame.Count - 3) < _txMaxSize)
            {
                int value = _inputStream.Read();
                if (value == -1)
                    break;
                frame.Add((byte)(value & 0xff));
            }
        }
        SendFrame(frame);
        _sentIFrames[frame[1] >> 1] = frame;
    }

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
                Trace.TraceInformation("Switching to V.14 mode");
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
            if ((value is 0x11 or 0x91)
                && (_v14Decoder.ReceivedStopBits() == 9 || _v14Decoder.ReceivedStopBits() == 17))
            {
                _phase = Phase.Detection;
                _lastRx = value;
                _odpCount = 1;
            }
        }
        else if (_phase == Phase.Detection)
        {
            if ((value is 0x11 or 0x91)
                && (_v14Decoder.ReceivedStopBits() == 9 || _v14Decoder.ReceivedStopBits() == 17)
                && value != _lastRx)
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

    internal void Reset()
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

    private void AckIFrame(int seqNum)
    {
        if (ModemV42Sequence.LessThanOrEqual(_txSeqAck, seqNum))
        {
            for (int seq = ModemV42Sequence.Decrement(_txSeqAck); ModemV42Sequence.LessThanOrEqual(seq, ModemV42Sequence.Decrement(seqNum)); seq = ModemV42Sequence.Increment(seq))
                _sentIFrames.Remove(seq);
            _txSeqAck = unchecked((byte)seqNum);
        }
        else
            Trace.TraceWarning($"Ack seq# {seqNum} < prev acked {_txSeqAck}");
    }
}

internal sealed partial class V8bisProtocol
{
    internal byte DetectTone()
    {
        switch (_toneState)
        {
            case 0:
                if (_toneTime == 0)
                    _toneTime = Sh4DreamcastRuntime.Scheduler.Now64();
                else if (Sh4DreamcastRuntime.Scheduler.Now64() - _toneTime >= Sh4Scheduler.MainClock / 1000 * 400)
                {
                    _toneState++;
                    _toneTime = Sh4DreamcastRuntime.Scheduler.Now64();
                }
                break;
            case 1:
                if (Sh4DreamcastRuntime.Scheduler.Now64() - _toneTime >= Sh4Scheduler.MainClock / 1000 * 100)
                {
                    _toneState++;
                    _toneTime = Sh4DreamcastRuntime.Scheduler.Now64();
                }
                return 0xe0;
            case 2:
                return 0x20;
        }
        return 0;
    }

    private void SendCl()
    {
        _dataMode = true;
        byte[] cl =
        [
            0x12, 0xc3, 0x80, 0x80, 0x01, 0x80, 0x0f, 0x30, 0xff,
            0x09, 0xb5, 0x02, 0x00, 0x94, 0x81, 0x83, 0x43, 0x47, 0xc4
        ];
        _encoder.SendFlag();
        _encoder.SendFrame(cl);
        _encoder.SendFlag();
        _encoder.SendFlag();
    }

    private void SendAck(int number = 1)
    {
        _encoder.SendFlag();
        _encoder.SendFrame([unchecked((byte)(0x13 + number))]);
        _encoder.SendFlag();
        _encoder.SendFlag();
    }

    private void SendNak(int number = 1)
    {
        _encoder.SendFlag();
        _encoder.SendFrame([unchecked((byte)(7 + number))]);
        _encoder.SendFlag();
        _encoder.SendFlag();
    }

    internal void EmitTone(byte tone)
    {
        if (_toneState == 2 && tone == 0x33)
            SendCl();
    }

    public int Read()
    {
        if (!_dataMode)
            return -1;
        return _encoder.Read();
    }

    public int Available()
    {
        if (!_dataMode)
            return 0;
        return _encoder.Available();
    }

    private static int ParameterSize(IReadOnlyList<byte> frame, int begin, int end, uint delimiterMask = 0x80)
    {
        int index = begin;
        while (index < end && (frame[index] & delimiterMask) == 0)
            index++;
        return index - begin + 1;
    }

    public void Write(byte value)
    {
        if (!_dataMode)
            return;
        _decoder.Write(value);
        if (!_decoder.FrameAvailable())
            return;

        List<byte> frame = _decoder.GetFrame();
        byte frameType = (byte)(frame[0] & 0xf);
        switch (frameType)
        {
            case 1:
                int index = 1;
                bool v8 = (frame[index] & 1) != 0;
                bool shortV8 = (frame[index] & 2) != 0;
                bool transmitAck = (frame[index] & 8) != 0;
                bool hasNonStandardField = (frame[index] & 0x40) != 0;
                int size = ParameterSize(frame, index, frame.Count);
                index += size;
                size = ParameterSize(frame, index, frame.Count);
                if ((frame[index] & 0x7f) != 0)
                {
                    index += size;
                    index += ParameterSize(frame, index, frame.Count);
                }
                else
                    index += size;
                index += ParameterSize(frame, index, frame.Count);
                size = ParameterSize(frame, index, frame.Count);
                byte spar1 = frame[index];
                if ((spar1 & 1) == 0)
                {
                    Trace.TraceWarning("V.8 bis MS: Data bit not set in field S - SPar1");
                    SendNak();
                    break;
                }
                index += size;
                bool v42 = (frame[index] & 2) != 0;
                bool v42bis = (frame[index] & 4) != 0;
                bool v14 = (frame[index] & 8) != 0;
                int speed = 0;
                if ((frame[index] & 0xc0) == 0)
                {
                    ++index;
                    if ((frame[index] & 0x10) != 0)
                        speed = 33600;
                    else if ((frame[index] & 0x20) != 0)
                        speed = 14400;
                    if (speed == 0 && (frame[index] & 0xc0) == 0)
                    {
                        ++index;
                        if ((frame[index] & 1) != 0)
                            speed = 9600;
                        else if ((frame[index] & 2) != 0)
                            speed = 2400;
                        else if ((frame[index] & 4) != 0)
                            speed = 1200;
                        else if ((frame[index] & 8) != 0)
                            speed = 300;
                    }
                }
                index += ParameterSize(frame, index, frame.Count);
                if (hasNonStandardField && frame[index] >= 5 && frame[index + 2] == 2)
                {
                    if (frame[index + 3] == 0 && frame[index + 4] == 0x94)
                        speed = 56000;
                }
                index += frame[index];
                if (transmitAck)
                    SendAck(1);
                Debug.WriteLine($"V8bis: received MS: V8 {(v8 ? 1 : 0)} sV8 {(shortV8 ? 1 : 0)} V14 {(v14 ? 1 : 0)} V42 {(v42 ? 1 : 0)} V42bis {(v42bis ? 1 : 0)} speed {speed}");
                break;
            default:
                Trace.TraceWarning($"Unhandled V.8 bis frame type {frameType}");
                break;
        }
        _done = true;
    }

    internal void Reset()
    {
        _encoder.Reset();
        _decoder.Reset();
        _dataMode = false;
        _toneState = 0;
        _toneTime = 0;
        _done = false;
    }
}
