using System.IO;
using RetroMediaLab.Chips.IO.Acorn.Archimedes.Keyboard.Enums;
using ArchimedesKeyboardConstants = RetroMediaLab.Chips.IO.Acorn.Archimedes.Keyboard.Constants.ArchimedesKeyboardConstants;

namespace RetroMediaLab.Chips.IO.Acorn.Archimedes.Keyboard.Services;

public sealed partial class ArchimedesKeyboard
{
    public byte[] SaveContext()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(0x4b424401u);
        foreach (bool value in _wanted) writer.Write(value);
        foreach (bool value in _reported) writer.Write(value);
        writer.Write((int)_state); writer.Write(_outgoing.HasValue ? (int)_outgoing.Value : -1);
        writer.Write(_secondByte);
        writer.Write(_replyTicks);
        writer.Write(_pollTicks);
        writer.Write(_mouseX);
        writer.Write(_mouseY);
        writer.Write(_mouseLocked);
        writer.Write(_mouseRequested);
        writer.Write(ScanEnabled);
        writer.Write(MouseEnabled);
        writer.Write(Break);
        writer.Write(Leds);
        writer.Write(_commandResponses.Count);
        foreach (byte value in _commandResponses) writer.Write(value);
        return stream.ToArray();
    }

    public bool CanLoadContext(ReadOnlySpan<byte> state) => ParseContext(state) is not null;

    public void LoadContext(ReadOnlySpan<byte> state)
    {
        var parsed = ParseContext(state) ?? throw new ArgumentException("Invalid keyboard context.", nameof(state));
        parsed._wanted.CopyTo(_wanted, 0); parsed._reported.CopyTo(_reported, 0);
        _state = parsed._state; _outgoing = parsed._outgoing; _secondByte = parsed._secondByte;
        _replyTicks = parsed._replyTicks;
        _pollTicks = parsed._pollTicks;
        _mouseX = parsed._mouseX;
        _mouseY = parsed._mouseY;
        _mouseLocked = parsed._mouseLocked;
        _mouseRequested = parsed._mouseRequested;
        ScanEnabled = parsed.ScanEnabled;
        MouseEnabled = parsed.MouseEnabled;
        Break = parsed.Break;
        Leds = parsed.Leds;
        _commandResponses.Clear();
        foreach (byte value in parsed._commandResponses) _commandResponses.Enqueue(value);
    }

    private static ArchimedesKeyboard? ParseContext(ReadOnlySpan<byte> state)
    {
        const int fixedSize = 4 + ArchimedesKeyboardConstants.MatrixKeys * 2 + 8 + 1 + 16 + 5 + 1 + 4;
        if (state.Length < fixedSize) return null;
        try
        {
            using var stream = new MemoryStream(state.ToArray(), writable: false);
            using var reader = new BinaryReader(stream);
            if (reader.ReadUInt32() != 0x4b424401u) return null;
            var parsed = new ArchimedesKeyboard();
            for (int i = 0; i < ArchimedesKeyboardConstants.MatrixKeys; i++) parsed._wanted[i] = ReadContextFlag(reader);
            for (int i = 0; i < ArchimedesKeyboardConstants.MatrixKeys; i++) parsed._reported[i] = ReadContextFlag(reader);
            int protocol = reader.ReadInt32(), outgoing = reader.ReadInt32();
            if (protocol < 0 || protocol > (int)ArchimedesKeyboardState.Idle || outgoing < -1 || outgoing > byte.MaxValue) return null;
            parsed._state = (ArchimedesKeyboardState)protocol;
            parsed._outgoing = outgoing < 0 ? null : (byte)outgoing;
            parsed._secondByte = reader.ReadByte();
            parsed._replyTicks = reader.ReadInt32();
            parsed._pollTicks = reader.ReadInt32();
            parsed._mouseX = reader.ReadInt32();
            parsed._mouseY = reader.ReadInt32();
            parsed._mouseLocked = ReadContextFlag(reader);
            parsed._mouseRequested = ReadContextFlag(reader);
            parsed.ScanEnabled = ReadContextFlag(reader);
            parsed.MouseEnabled = ReadContextFlag(reader);
            parsed.Break = ReadContextFlag(reader);
            parsed.Leds = reader.ReadByte();
            if (parsed._replyTicks < 0 || parsed._replyTicks > ArchimedesKeyboardConstants.ReplyTicks
                || parsed._pollTicks <= 0 || parsed._pollTicks > ArchimedesKeyboardConstants.PollTicks
                || parsed._mouseX < ArchimedesKeyboardConstants.MouseMinimum || parsed._mouseX > ArchimedesKeyboardConstants.MouseMaximum
                || parsed._mouseY < ArchimedesKeyboardConstants.MouseMinimum || parsed._mouseY > ArchimedesKeyboardConstants.MouseMaximum || parsed.Leds > ArchimedesKeyboardConstants.LedMask) return null;
            int count = reader.ReadInt32();
            if (count < 0 || count != stream.Length - stream.Position) return null;
            for (int i = 0; i < count; i++) parsed._commandResponses.Enqueue(reader.ReadByte());
            return parsed;
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException) { return null; }
    }

    private static bool ReadContextFlag(BinaryReader reader)
    {
        byte value = reader.ReadByte();
        if (value > 1) throw new InvalidDataException("Invalid keyboard flag.");
        return value != 0;
    }
}
