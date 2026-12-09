using System.Numerics;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private int SerialTxTendPosition => (_serialTxMode & 0x80) != 0 ? 7
        : _serialTxLength - ((_serialTxMode & 8) != 0 ? 2 : 1);

    private void StartSerialTransmission()
    {
        if (SerialModuleStopped || _serialTxLength != 0 || (_io[2] & 0x20) == 0
            || (_io[0] & 0x80) != 0 && (_io[4] & 0x38) != 0) return;
        if (_serialTxNextValid) { BeginSerialTransmitFrame(_serialTxNextByte, Ticks); return; }
        if ((_io[4] & 0x80) != 0) return;
        byte data = _io[3]; SetSerialFlags(0x80);
        BeginSerialTransmitFrame(data, Ticks);
    }

    private void BeginSerialTransmitFrame(byte data, ulong start)
    {
        _serialTxByte = data; _serialTxMode = _io[0]; _serialTxBrr = _io[1]; _serialTxStart = start;
        _serialTxNextValid = false; _serialTxPulses = 15; _io[4] &= 0xfb;
        if ((_serialTxMode & 0x80) != 0)
        {
            _serialTxFrame = data; _serialTxLength = 8; _serialTxPosition = 255;
        }
        else
        {
            int bits = (_serialTxMode & 0x40) != 0 ? 7 : 8;
            uint frame = (uint)(data & ((1 << bits) - 1)) << 1;
            int position = bits + 1;
            if ((_serialTxMode & 0x24) != 0)
            {
                int extra = (_serialTxMode & SciMp) != 0 ? (SerialMultiprocessorTransmitBit ? 1 : 0)
                    : (BitOperations.PopCount((uint)(data & ((1 << bits) - 1))) & 1) ^ ((_serialTxMode >> 4) & 1);
                frame |= (uint)extra << position++;
            }
            int stops = (_serialTxMode & 8) != 0 ? 2 : 1;
            frame |= (uint)((1 << stops) - 1) << position;
            _serialTxFrame = (ushort)frame; _serialTxLength = (byte)(position + stops);
            _serialTxPosition = (_io[2] & 2) != 0 ? (byte)255 : (byte)0;
        }
        UpdateInterrupt();
        uint generation = _signalGeneration;
        if (_serialTxPosition == 0)
        {
            DriveSerialTransmit((_serialTxFrame & 1) != 0);
            if (generation != _signalGeneration) return;
        }
        UpdateSerialClockSchedule();
        if (generation != _signalGeneration) return;
        UpdateSerialTransmitDeadline();
    }

    private void SerialTransmitTend()
    {
        if ((_io[4] & 0x80) == 0)
        {
            _serialTxNextByte = _io[3]; _serialTxNextValid = true; SetSerialFlags(0x80);
        }
        else SetSerialFlags(4);
        UpdateInterrupt();
    }

    private void FinishSerialTransmitFrame(ulong nextStart)
    {
        // Unobserved asynchronous bits are skipped, but the final mark level is real state.
        if ((_serialTxMode & 0x80) == 0 && _serialTransmitChanged is null) _serialTxOutput = true;
        byte sent = _serialTxByte;
        bool queued = _serialTxNextValid;
        byte next = _serialTxNextByte;
        _serialTxLength = _serialTxPosition = 0; _serialTxNextValid = false; _serialReady = 0;
        uint generation = _signalGeneration;
        if (queued && (_io[2] & 0x20) != 0)
        {
            if ((_io[0] & 0x80) == 0 || (_io[4] & 0x38) == 0) BeginSerialTransmitFrame(next, nextStart);
            else { _serialTxNextByte = next; _serialTxNextValid = true; }
        }
        else StartSerialTransmission();
        if (generation == _signalGeneration) SerialTransmitted?.Invoke(sent);
    }

    private void MaterializeAsyncTransmit()
    {
        while (_serialTxLength != 0 && (_serialTxMode & 0x80) == 0 && (_io[2] & 2) == 0)
        {
            ulong period = SerialBitClocks(_serialTxMode, _serialTxBrr);
            int position = (int)Math.Min((ulong)_serialTxLength, (Ticks - _serialTxStart) / period);
            uint generation = _signalGeneration;
            if (_serialTxPosition < SerialTxTendPosition && position >= SerialTxTendPosition) SerialTransmitTend();
            if (generation != _signalGeneration) return;
            if (position == _serialTxLength)
            {
                ulong next = _serialTxStart + period * _serialTxLength;
                FinishSerialTransmitFrame(next);
                if (generation != _signalGeneration) return;
                continue;
            }
            _serialTxPosition = (byte)position;
            DriveSerialTransmit((_serialTxFrame & (1 << position)) != 0);
            if (generation != _signalGeneration) return;
            break;
        }
        UpdateSerialTransmitDeadline();
    }

    private void ClockSerialTransmit()
    {
        if (_serialTxLength == 0) return;
        int position = _serialTxPosition == 255 ? 0 : _serialTxPosition + 1;
        uint generation = _signalGeneration;
        if (position == _serialTxLength)
        {
            FinishSerialTransmitFrame(Ticks);
            if (generation != _signalGeneration || _serialTxLength == 0) return;
            position = 0;
        }
        _serialTxPosition = (byte)position;
        if (position == SerialTxTendPosition) SerialTransmitTend();
        if (generation == _signalGeneration) DriveSerialTransmit((_serialTxFrame & (1 << position)) != 0);
    }

    private void UpdateSerialTransmitDeadline()
    {
        _serialReady = 0;
        if (_serialTxLength == 0 || (_serialTxMode & 0x80) != 0 || (_io[2] & 2) != 0) return;
        ulong period = SerialBitClocks(_serialTxMode, _serialTxBrr);
        int nextPosition = _serialTxLength;
        if (_serialTransmitChanged is not null) nextPosition = _serialTxPosition + 1;
        bool observeTend = (_io[2] & 4) != 0 || (_io[4] & 0x80) == 0 && (_io[2] & 0x80) != 0;
        if (observeTend && _serialTxPosition < SerialTxTendPosition) nextPosition = Math.Min(nextPosition, SerialTxTendPosition);
        _serialReady = _serialTxStart + period * (uint)nextPosition;
    }
}
