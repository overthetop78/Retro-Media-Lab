using System.Buffers.Binary;
using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private byte _serialStatusRead, _serialTxLength, _serialTxPosition, _serialTxByte, _serialTxNextByte;
    private bool _serialTxNextValid;
    private ushort _serialTxFrame;
    private byte _serialTxMode, _serialTxBrr, _serialRxStage, _serialRxMode, _serialRxBrr;
    private byte _serialRxShift, _serialRxExtra, _serialRxErrors, _serialRxPulses, _serialTxPulses;
    private ulong _serialTxStart, _serialRxSample, _serialClockOrigin, _serialNextClock;
    private bool _serialRxInput = true, _serialClockInput = true, _serialTxOutput = true, _serialClockOutput = true;
    private bool _serialProcessing;

    private void ResetSerialState()
    {
        _serialStatusRead = _serialTxLength = _serialTxPosition = _serialTxByte = _serialTxNextByte = 0;
        _serialTxNextValid = false; _serialTxFrame = 0;
        _serialTxMode = _serialTxBrr = _serialRxStage = _serialRxMode = _serialRxBrr = 0;
        _serialRxShift = _serialRxExtra = _serialRxErrors = _serialRxPulses = _serialTxPulses = 0;
        _serialTxStart = _serialRxSample = _serialClockOrigin = _serialNextClock = _serialReady = 0;
        _serialTxOutput = _serialClockOutput = true;
    }

    private void SaveSerialState(Span<byte> data)
    {
        if ((_io[0] & 0x80) == 0 && SerialClockIsOutput && _serialClockChanged is null)
            _serialClockOutput = ((Ticks - _serialClockOrigin) / (SerialBitClocks(_io[0], _io[1]) / 2) & 1) == 0;
        data[Sh7095Constants.SignalPinsOffset] |= (byte)((_serialRxInput ? 16 : 0) | (_serialClockInput ? 32 : 0)
            | (_serialTxOutput ? 64 : 0) | (_serialClockOutput ? 128 : 0));
        data[6148] = _serialStatusRead; data[6149] = _serialTxLength; data[6150] = _serialTxPosition;
        data[6151] = _serialTxByte; data[6152] = _serialTxNextByte; data[6153] = _serialTxNextValid ? (byte)1 : (byte)0;
        data[6154] = _serialRxStage; data[6155] = _serialRxMode; data[6156] = _serialTxMode;
        data[6157] = _serialRxShift; data[6158] = _serialRxExtra; data[6159] = _serialRxErrors;
        data[6160] = _serialRxPulses; data[6161] = _serialTxPulses;
        BinaryPrimitives.WriteUInt64LittleEndian(data[6162..], _serialTxStart);
        BinaryPrimitives.WriteUInt64LittleEndian(data[6170..], _serialRxSample);
        BinaryPrimitives.WriteUInt64LittleEndian(data[6178..], _serialClockOrigin);
        BinaryPrimitives.WriteUInt64LittleEndian(data[6186..], _serialNextClock);
        BinaryPrimitives.WriteUInt16LittleEndian(data[6202..], _serialTxFrame);
        data[6206] = _serialTxBrr; data[6207] = _serialRxBrr;
    }

    private void LoadSerialState(ReadOnlySpan<byte> data)
    {
        byte pins = data[Sh7095Constants.SignalPinsOffset];
        _serialRxInput = (pins & 16) != 0; _serialClockInput = (pins & 32) != 0;
        _serialTxOutput = (pins & 64) != 0; _serialClockOutput = (pins & 128) != 0;
        _serialStatusRead = data[6148]; _serialTxLength = data[6149]; _serialTxPosition = data[6150];
        _serialTxByte = data[6151]; _serialTxNextByte = data[6152]; _serialTxNextValid = data[6153] != 0;
        _serialRxStage = data[6154]; _serialRxMode = data[6155]; _serialTxMode = data[6156];
        _serialRxShift = data[6157]; _serialRxExtra = data[6158]; _serialRxErrors = data[6159];
        _serialRxPulses = data[6160]; _serialTxPulses = data[6161];
        _serialTxStart = BinaryPrimitives.ReadUInt64LittleEndian(data[6162..]);
        _serialRxSample = BinaryPrimitives.ReadUInt64LittleEndian(data[6170..]);
        _serialClockOrigin = BinaryPrimitives.ReadUInt64LittleEndian(data[6178..]);
        _serialNextClock = BinaryPrimitives.ReadUInt64LittleEndian(data[6186..]);
        _serialTxFrame = BinaryPrimitives.ReadUInt16LittleEndian(data[6202..]);
        _serialTxBrr = data[6206]; _serialRxBrr = data[6207];
    }

    private static bool CanLoadSerialState(ReadOnlySpan<byte> data)
    {
        if ((data[6148] & 7) != 0 || data[6149] > 12 || data[6153] > 1 || data[6154] > 11
            || data[6158] > 1 || (data[6159] & ~0x38) != 0 || data[6160] > 15 || data[6161] > 15) return false;
        if (data[6149] == 0 ? data[6150] != 0 : data[6150] != 255 && data[6150] >= data[6149]) return false;
        ulong ticks = BinaryPrimitives.ReadUInt64LittleEndian(data[6128..]);
        for (int i = 0; i < 4; i++)
        {
            int offset = i switch { 0 => 6136, 1 => 6170, 2 => 6186, _ => 6194 };
            ulong deadline = BinaryPrimitives.ReadUInt64LittleEndian(data[offset..]);
            if (!IsValidDeadline(deadline, ticks)) return false;
        }
        if (data[6149] == 0 && BinaryPrimitives.ReadUInt64LittleEndian(data[6136..]) != 0) return false;
        if (data[6154] == 0 && BinaryPrimitives.ReadUInt64LittleEndian(data[6170..]) != 0) return false;
        if (BinaryPrimitives.ReadUInt64LittleEndian(data[6162..]) > ticks || BinaryPrimitives.ReadUInt64LittleEndian(data[6178..]) > ticks) return false;
        return true;
    }
}
