using System.IO;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Serial.Enums;
using SerialConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Serial.Constants.SerialControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Serial.Services;

internal sealed partial class SerialController
{
    public const int ContextSize = 138;

    public byte[] SaveContext()
    {
        using var stream = new MemoryStream(ContextSize);
        using var writer = new BinaryWriter(stream);
        writer.Write(0x16450001u); writer.Write(_ticksPerSecond); writer.Write(_sourceClock);
        writer.Write(_clockDivider); writer.Write(_externalReceiveClock);
        writer.Write(_baudHalfPhase);
        writer.Write(_receiveClockHigh);
        writer.Write(_addressStrobeHigh);
        writer.Write(_selected);
        writer.Write(_busRegister);
        writer.Write(_busWriteActive);
        writer.Write(_busWriteRegister);
        writer.Write(_busWriteData);
        writer.Write(_busReadActive);
        writer.Write(_busReadData);
        writer.Write(_divisor);
        writer.Write(_interruptEnable);
        writer.Write(_lineControl);
        writer.Write(_modemControl);
        writer.Write(_lineStatus);
        writer.Write(_scratch);
        writer.Write(_received);
        writer.Write(_holding);
        writer.Write(_holdingFull);
        writer.Write(_transmitInterrupt);
        writer.Write(_irq);
        writer.Write(_clockPhase);
        writer.Write(_clockPeriod);
        writer.Write(_reset);
        writer.Write(_cts);
        writer.Write(_dsr);
        writer.Write(_ring);
        writer.Write(_dcd);
        writer.Write(_txd);
        writer.Write(_dtr);
        writer.Write(_rts);
        writer.Write(_out1);
        writer.Write(_out2);
        writer.Write(_modemStatus);
        writer.Write(_modemDelta);
        writer.Write(_rxd);
        writer.Write(_receiveStage);
        writer.Write(_receiveTicks);
        writer.Write(_receiveValue);
        writer.Write(_receiveControl);
        writer.Write(_receiveParityError);
        writer.Write(_receiveBreak);
        writer.Write(_lowTicks);
        writer.Write(_lowFrameTicks);
        writer.Write(_markTicks);
        writer.Write(_receiveInterruptTicks);
        writer.Write(_receiveInterruptStatus);
        writer.Write(_pendingReceiveInterruptStatus);
        writer.Write(_transmitLine);
        writer.Write(_transmitActive);
        writer.Write(_transmitIdle);
        writer.Write(_transmitFrame);
        writer.Write(_transmitRemaining);
        writer.Write(_transmitTicks);
        writer.Write(_transmitStopTicks);
        writer.Write(_transmitStartTicks);
        writer.Write(_transmitEmptyTicks);
        writer.Write(_transmitInterruptTicks);
        return stream.ToArray();
    }

    public bool CanLoadContext(ReadOnlySpan<byte> state) => ParseContext(state) is not null;

    public void LoadContext(ReadOnlySpan<byte> state)
    {
        var parsed = ParseContext(state) ?? throw new ArgumentException("Invalid NS16450 context.", nameof(state));
        _baudHalfPhase = parsed._baudHalfPhase;
        _receiveClockHigh = parsed._receiveClockHigh;
        _addressStrobeHigh = parsed._addressStrobeHigh;
        _selected = parsed._selected;
        _busRegister = parsed._busRegister;
        _busWriteActive = parsed._busWriteActive;
        _busWriteRegister = parsed._busWriteRegister;
        _busWriteData = parsed._busWriteData;
        _busReadActive = parsed._busReadActive;
        _busReadData = parsed._busReadData;
        _divisor = parsed._divisor;
        _interruptEnable = parsed._interruptEnable;
        _lineControl = parsed._lineControl;
        _modemControl = parsed._modemControl;
        _lineStatus = parsed._lineStatus;
        _scratch = parsed._scratch;
        _received = parsed._received;
        _holding = parsed._holding;
        _holdingFull = parsed._holdingFull;
        _transmitInterrupt = parsed._transmitInterrupt;
        _irq = parsed._irq;
        _clockPhase = parsed._clockPhase;
        _clockPeriod = parsed._clockPeriod;
        _reset = parsed._reset;
        _cts = parsed._cts;
        _dsr = parsed._dsr;
        _ring = parsed._ring;
        _dcd = parsed._dcd;
        _txd = parsed._txd;
        _dtr = parsed._dtr;
        _rts = parsed._rts;
        _out1 = parsed._out1;
        _out2 = parsed._out2;
        _modemStatus = parsed._modemStatus;
        _modemDelta = parsed._modemDelta;
        _rxd = parsed._rxd;
        _receiveStage = parsed._receiveStage;
        _receiveTicks = parsed._receiveTicks;
        _receiveValue = parsed._receiveValue;
        _receiveControl = parsed._receiveControl;
        _receiveParityError = parsed._receiveParityError;
        _receiveBreak = parsed._receiveBreak;
        _lowTicks = parsed._lowTicks;
        _lowFrameTicks = parsed._lowFrameTicks;
        _markTicks = parsed._markTicks;
        _receiveInterruptTicks = parsed._receiveInterruptTicks;
        _receiveInterruptStatus = parsed._receiveInterruptStatus;
        _pendingReceiveInterruptStatus = parsed._pendingReceiveInterruptStatus;
        _transmitLine = parsed._transmitLine;
        _transmitActive = parsed._transmitActive;
        _transmitIdle = parsed._transmitIdle;
        _transmitFrame = parsed._transmitFrame;
        _transmitRemaining = parsed._transmitRemaining;
        _transmitTicks = parsed._transmitTicks;
        _transmitStopTicks = parsed._transmitStopTicks;
        _transmitStartTicks = parsed._transmitStartTicks;
        _transmitEmptyTicks = parsed._transmitEmptyTicks;
        _transmitInterruptTicks = parsed._transmitInterruptTicks;
    }

    private SerialController? ParseContext(ReadOnlySpan<byte> state)
    {
        if (state.Length != ContextSize) return null;
        try
        {
            using var stream = new MemoryStream(state.ToArray(), writable: false);
            using var reader = new BinaryReader(stream);
            if (reader.ReadUInt32() != 0x16450001u || reader.ReadInt32() != _ticksPerSecond
                || reader.ReadInt32() != _sourceClock || reader.ReadInt32() != _clockDivider
                || ReadContextFlag(reader) != _externalReceiveClock) return null;
            var parsed = new SerialController(_ticksPerSecond, _sourceClock, _clockDivider, _externalReceiveClock);
            parsed._baudHalfPhase = ReadContextFlag(reader);
            parsed._receiveClockHigh = ReadContextFlag(reader);
            parsed._addressStrobeHigh = ReadContextFlag(reader);
            parsed._selected = ReadContextFlag(reader);
            parsed._busRegister = reader.ReadInt32();
            parsed._busWriteActive = ReadContextFlag(reader);
            parsed._busWriteRegister = reader.ReadInt32();
            parsed._busWriteData = reader.ReadByte();
            parsed._busReadActive = ReadContextFlag(reader);
            parsed._busReadData = reader.ReadByte();
            parsed._divisor = reader.ReadUInt16();
            parsed._interruptEnable = reader.ReadByte();
            parsed._lineControl = reader.ReadByte();
            parsed._modemControl = reader.ReadByte();
            parsed._lineStatus = reader.ReadByte();
            parsed._scratch = reader.ReadByte();
            parsed._received = reader.ReadByte();
            parsed._holding = reader.ReadByte();
            parsed._holdingFull = ReadContextFlag(reader);
            parsed._transmitInterrupt = ReadContextFlag(reader);
            parsed._irq = ReadContextFlag(reader);
            parsed._clockPhase = reader.ReadInt64();
            parsed._clockPeriod = reader.ReadInt64();
            parsed._reset = ReadContextFlag(reader);
            parsed._cts = ReadContextFlag(reader);
            parsed._dsr = ReadContextFlag(reader);
            parsed._ring = ReadContextFlag(reader);
            parsed._dcd = ReadContextFlag(reader);
            parsed._txd = ReadContextFlag(reader);
            parsed._dtr = ReadContextFlag(reader);
            parsed._rts = ReadContextFlag(reader);
            parsed._out1 = ReadContextFlag(reader);
            parsed._out2 = ReadContextFlag(reader);
            parsed._modemStatus = reader.ReadByte();
            parsed._modemDelta = reader.ReadByte();
            parsed._rxd = ReadContextFlag(reader);
            parsed._receiveStage = reader.ReadInt32();
            parsed._receiveTicks = reader.ReadInt32();
            parsed._receiveValue = reader.ReadInt32();
            parsed._receiveControl = reader.ReadByte();
            parsed._receiveParityError = ReadContextFlag(reader);
            parsed._receiveBreak = ReadContextFlag(reader);
            parsed._lowTicks = reader.ReadInt32();
            parsed._lowFrameTicks = reader.ReadInt32();
            parsed._markTicks = reader.ReadInt32();
            parsed._receiveInterruptTicks = reader.ReadInt32();
            parsed._receiveInterruptStatus = reader.ReadByte();
            parsed._pendingReceiveInterruptStatus = reader.ReadByte();
            parsed._transmitLine = ReadContextFlag(reader);
            parsed._transmitActive = ReadContextFlag(reader);
            parsed._transmitIdle = ReadContextFlag(reader);
            parsed._transmitFrame = reader.ReadUInt32();
            parsed._transmitRemaining = reader.ReadInt32();
            parsed._transmitTicks = reader.ReadInt32();
            parsed._transmitStopTicks = reader.ReadInt32();
            parsed._transmitStartTicks = reader.ReadInt32();
            parsed._transmitEmptyTicks = reader.ReadInt32();
            parsed._transmitInterruptTicks = reader.ReadInt32();
            if (parsed._clockPeriod != (long)_ticksPerSecond * _clockDivider * parsed._divisor
                || parsed._clockPhase < 0 || (parsed._clockPeriod == 0 ? parsed._clockPhase != 0 || parsed._baudHalfPhase : parsed._clockPhase >= parsed._clockPeriod)
                || (parsed._interruptEnable & ~SerialConstants.InterruptEnableMask) != 0
                || (parsed._modemControl & ~SerialConstants.ModemControlMask) != 0
                || (parsed._modemDelta & ~15) != 0 || (parsed._modemStatus & 15) != 0
                || (uint)parsed._busRegister > SerialConstants.RegisterMask || (uint)parsed._busWriteRegister > SerialConstants.RegisterMask
                || parsed._receiveStage < SerialConstants.ResynchronizingReceive || parsed._receiveStage > SerialConstants.MinimumDataBits + SerialConstants.WordLengthMask + 1
                || (uint)parsed._receiveTicks >= SerialConstants.Oversampling || (uint)parsed._receiveValue > SerialConstants.ByteMask
                || (uint)parsed._receiveInterruptTicks > SerialConstants.ReceiveInterruptDelay
                || (uint)parsed._transmitStartTicks > SerialConstants.TransmitStartDelay
                || (uint)parsed._transmitEmptyTicks > SerialConstants.TransmitEmptyDelay
                || (uint)parsed._transmitInterruptTicks > SerialConstants.QueuedTransmitInterruptDelay
                || (uint)parsed._transmitTicks > SerialConstants.Oversampling * 2 || (uint)parsed._transmitStopTicks > SerialConstants.Oversampling * 2
                || (uint)parsed._transmitRemaining > SerialConstants.MinimumDataBits + SerialConstants.WordLengthMask + 2
                || parsed._transmitFrame >= (1u << (SerialConstants.MinimumDataBits + SerialConstants.WordLengthMask + 2))
                || (uint)parsed._markTicks > SerialConstants.HalfBit
                || (uint)parsed._lowFrameTicks > SerialConstants.Oversampling * (SerialConstants.MinimumDataBits + SerialConstants.WordLengthMask + 4)
                || parsed._lowTicks < 0 || parsed._lowTicks > parsed._lowFrameTicks + 1
                || parsed._irq != (parsed.PendingInterrupt() != SerialControllerInterrupt.None)) return null;
            return parsed;
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException) { return null; }
    }

    private static bool ReadContextFlag(BinaryReader reader)
    {
        byte value = reader.ReadByte();
        if (value > 1) throw new InvalidDataException("Invalid NS16450 flag.");
        return value != 0;
    }
}
