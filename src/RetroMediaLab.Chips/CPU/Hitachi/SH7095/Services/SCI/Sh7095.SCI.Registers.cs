namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private byte ReadSerialStatus()
    {
        byte status = _io[4]; _serialStatusRead = (byte)(status & 0xf8); return status;
    }

    private void SetSerialFlags(byte bits)
    {
        _serialStatusRead &= (byte)~(bits & ~_io[4]);
        _io[4] |= bits;
    }

    private void WriteSerialRegister(int offset, byte value)
    {
        uint generation = _signalGeneration;
        switch (offset)
        {
            case 0:
            case 1:
                _io[offset] = value; _serialClockOrigin = Ticks; _serialNextClock = 0;
                break;
            case 2:
                _io[2] = value;
                if ((value & 0x20) == 0)
                {
                    _serialTxLength = _serialTxPosition = 0; _serialReady = 0; _serialTxNextValid = false;
                    SetSerialFlags(0x84); DriveSerialTransmit(true);
                    if (generation != _signalGeneration) return;
                }
                if ((value & 0x10) == 0) { _serialRxStage = 0; _serialRxSample = 0; }
                break;
            case 3: _io[3] = value; break;
            case 4:
                byte cleared = (byte)(_serialStatusRead & ~value & 0xf8);
                _serialStatusRead &= (byte)~cleared;
                _io[4] = (byte)((_io[4] & ~cleared & 0xfe) | (value & 1));
                if ((cleared & 0x80) != 0) _io[4] &= 0xfb;
                if ((_io[2] & 0x20) == 0) SetSerialFlags(0x84);
                break;
            case 5: return; // RDR is read-only.
        }
        StartSerialTransmission();
        if (generation != _signalGeneration) return;
        if ((_io[0] & 0x80) == 0 && !_serialRxInput && _serialRxStage == 0) BeginSerialReceive();
        UpdateSerialClockSchedule();
        if (generation != _signalGeneration) return;
        UpdateSerialTransmitDeadline(); UpdateInterrupt();
    }
}
