using System.IO;
using RetroMediaLab.Chips.Common.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

public sealed partial class Smpc
{
    public void CaptureContext(BinaryWriter writer)
    {
        writer.Write(ContextVersion);
        writer.Write(_state.DotSelect);
        writer.Write(_state.MasterNmi);
        writer.Write(_state.SoundReset);
        writer.Write(_state.SystemReset);
        writer.Write(_state.ResetButton);
        writer.Write(_state.Ste);
        writer.Write(_state.ResetDisabled);
        writer.Write(_state.FirstPeripheral);
        writer.Write((byte)_state.RegionId);
        writer.Write(_state.Timing);
        writer.Write(_state.ActiveCommand);
        writer.Write(_state.PendingCommand);
        writer.Write(_state.CommandActive);
        writer.Write(_state.HasPendingCommand);
        writer.Write(_state.CommandPublished);
        writer.Write(_state.ResetButtonFrames);
        writer.Write((byte)_state.IntbackPhase);
        writer.Write(_state.IntbackElapsed);
        writer.Write(_state.IntbackPortModes);
        writer.Write(_state.PeripheralPortsLatched);
        writer.Write(_state.ElapsedMicroseconds);
        writer.Write(_state.LastVBlankIn);
        writer.Write(_state.VideoPeriod);
        writer.Write(_state.CollectionStart);
        writer.Write(_state.CollectionScheduled);
        writer.Write(_state.CollectionDuration);
        writer.Write(_state.CollectionKnown);
        writer.Write(_state.CommandInputs);
        writer.Write(_state.ResetButtonNmiSent);
        writer.Write(_state.ResetButtonPulse);
        writer.Write(_state.SlaveRunning);
        writer.Write(_state.CdRunning);
        writer.Write(_state.Registers);
        writer.Write(_state.Smem);
        writer.Write(_state.PortDataLatches);
        WritePortContext(writer, _state.Port1);
        WritePortContext(writer, _state.Port2);
        writer.Write(_state.Rtc.Data);
        writer.Write(_state.Rtc.Microseconds);
        writer.Write(_intbackWaitForLine);
        writer.Write(_lastContinueInput);
    }

    public void RestoreContext(BinaryReader reader)
    {
        if (reader.ReadInt32() != ContextVersion)
            throw new ChipException(ChipError.InvalidContext, ChipName);
        var state = new SmpcState();
        state.DotSelect = reader.ReadByte();
        state.MasterNmi = reader.ReadByte();
        state.SoundReset = reader.ReadByte();
        state.SystemReset = reader.ReadByte();
        state.ResetButton = reader.ReadByte();
        state.Ste = reader.ReadByte();
        state.ResetDisabled = reader.ReadByte();
        state.FirstPeripheral = reader.ReadByte();
        state.RegionId = (SmpcRegion)reader.ReadByte();
        state.Timing = reader.ReadInt32();
        state.ActiveCommand = reader.ReadByte();
        state.PendingCommand = reader.ReadByte();
        state.CommandActive = reader.ReadBoolean();
        state.HasPendingCommand = reader.ReadBoolean();
        state.CommandPublished = reader.ReadBoolean();
        state.ResetButtonFrames = reader.ReadByte();
        state.IntbackPhase = (SmpcIntbackPhase)reader.ReadByte();
        state.IntbackElapsed = reader.ReadInt32();
        state.IntbackPortModes = reader.ReadByte();
        state.PeripheralPortsLatched = reader.ReadBoolean();
        state.ElapsedMicroseconds = reader.ReadInt64();
        state.LastVBlankIn = reader.ReadInt64();
        state.VideoPeriod = reader.ReadInt64();
        state.CollectionStart = reader.ReadInt64();
        state.CollectionScheduled = reader.ReadInt64();
        state.CollectionDuration = reader.ReadInt64();
        state.CollectionKnown = reader.ReadBoolean();
        reader.BaseStream.ReadExactly(state.CommandInputs);
        state.ResetButtonNmiSent = reader.ReadBoolean();
        state.ResetButtonPulse = reader.ReadBoolean();
        state.SlaveRunning = reader.ReadBoolean();
        state.CdRunning = reader.ReadBoolean();
        reader.BaseStream.ReadExactly(state.Registers);
        reader.BaseStream.ReadExactly(state.Smem);
        reader.BaseStream.ReadExactly(state.PortDataLatches);
        ReadPortContext(reader, state.Port1);
        ReadPortContext(reader, state.Port2);
        reader.BaseStream.ReadExactly(state.Rtc.Data);
        state.Rtc.Microseconds = reader.ReadInt64();
        bool waiting = reader.ReadBoolean();
        byte continueInput = reader.ReadByte();
        if (state.IntbackPhase > SmpcIntbackPhase.PeripheralTransfer || state.IntbackElapsed < 0
            || state.IntbackElapsed > IntbackMaximumMicroseconds || state.Rtc.Microseconds < 0 || state.Rtc.Microseconds >= MicrosecondsPerSecond
            || state.Timing < 0 || (state.CommandActive && state.Timing == 0)
            || state.ElapsedMicroseconds < 0 || state.LastVBlankIn < -1
            || state.LastVBlankIn > state.ElapsedMicroseconds || state.VideoPeriod < 0
            || state.CollectionStart < -1 || state.CollectionStart > state.ElapsedMicroseconds
            || state.CollectionScheduled < -1 || state.CollectionDuration < 0
            || (state.CollectionKnown && state.CollectionDuration == 0)
            || waiting != (state.IntbackPhase == SmpcIntbackPhase.WaitingForVBlankOut)
            || (state.IntbackPhase != SmpcIntbackPhase.Idle && state.ActiveCommand != (byte)SmpcCommand.Intback)
            || ((state.IntbackPhase is SmpcIntbackPhase.StatusPending or SmpcIntbackPhase.WaitingForVBlankOut
                or SmpcIntbackPhase.PeripheralTransfer) && !state.CommandActive)
            || (state.IntbackPhase == SmpcIntbackPhase.WaitingForContinue && state.CommandActive))
            throw new ChipException(ChipError.InvalidContext, ChipName);
        _state = state;
        _intbackWaitForLine = waiting;
        _lastContinueInput = continueInput;
        unchecked { _resetGeneration++; }
    }

    private static void WritePortContext(BinaryWriter writer, SmpcPortData port)
    {
        writer.Write(port.Offset);
        writer.Write(port.Size);
        writer.Write(port.Data);
    }

    private static void ReadPortContext(BinaryReader reader, SmpcPortData port)
    {
        port.Offset = reader.ReadInt32();
        port.Size = reader.ReadInt32();
        if (port.Offset < 0 || port.Size < port.Offset || port.Size > PeripheralBufferLength)
            throw new ChipException(ChipError.InvalidContext, ChipName);
        reader.BaseStream.ReadExactly(port.Data);
    }
}
