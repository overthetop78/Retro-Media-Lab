namespace RetroMediaLab.Chips.Controllers.Sega.SMPC;

public sealed partial class Smpc
{
    private void IntbackPeripheral()
    {
        int portModes = _state.IntbackPortModes;
        bool first = _state.FirstPeripheral != 0;
        _state.FirstPeripheral = 0;
        if (first && !_state.PeripheralPortsLatched)
            LatchPeripherals();

        int offset = CopyPeripheral(_state.Port1, _state.Output);
        CopyPeripheral(_state.Port2, _state.Output[offset..]);
        bool remaining = _state.Port1.Offset < _state.Port1.Size || _state.Port2.Offset < _state.Port2.Size;
        _state.Status = (byte)(PeripheralContinueStatus | (first ? PeripheralFirstPacketMask : 0)
            | (remaining ? PeripheralRemainingMask : 0) | (_state.ResetButton != 0 ? PeripheralResetButtonMask : 0)
            | (portModes & PeripheralModeBitsMask));
        _state.IntbackPhase = remaining ? SmpcIntbackPhase.WaitingForContinue : SmpcIntbackPhase.Idle;
        _state.Intback = (byte)(remaining ? 1 : 0);
        if (!remaining && _state.CollectionStart >= 0)
        {
            _state.CollectionDuration = Math.Max(1, _state.ElapsedMicroseconds - _state.CollectionStart);
            _state.CollectionKnown = true;
        }
    }

    private void LatchPeripherals()
    {
        int modes = _state.IntbackPortModes;
        bool collected = LatchPeripheral(_state.Port1, 0, modes & PeripheralModeMask);
        collected |= LatchPeripheral(_state.Port2, 1, (modes >> PeripheralModeShift) & PeripheralModeMask);
        if (collected)
            _bus.CompletePeripheralCollection();
        _state.PeripheralPortsLatched = true;
    }

    private bool LatchPeripheral(SmpcPortData destination, int port, int mode)
    {
        int limit = (SmpcPeripheralMode)mode switch
        {
            SmpcPeripheralMode.Bytes15 => PeripheralShortLength,
            SmpcPeripheralMode.Bytes255 => PeripheralFullLength,
            _ => 0
        };
        destination.Offset = 0;
        if (limit == 0)
        {
            destination.Size = 0;
            return false;
        }
        _bus.ReadPeripheralPort(port, destination.Data, out int length);
        destination.Size = Math.Clamp(length, 0, Math.Min(limit, destination.Data.Length));
        return true;
    }

    private static int CopyPeripheral(SmpcPortData port, Span<byte> output)
    {
        int count = Math.Min(port.Size - port.Offset, output.Length);
        if (count <= 0)
            return 0;
        port.Data.AsSpan(port.Offset, count).CopyTo(output);
        port.Offset += count;
        return count;
    }
}
