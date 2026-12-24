namespace RetroMediaLab.Chips.Audio.Sega.Chip3155641;

public sealed partial class Sega3155641
{
    public bool InterruptPending => _irq;
    public ushort Status => (ushort)((_control & StatusControlMask) | (_count == 0 && (int)_phase <= (int)DecoderPhase.Start ? ReadyStatusBit : 0));

    public void WriteData(ushort value, uint cycles)
    {
        Update(cycles);
        Push((byte)(value >> 8));
        Push((byte)value);
    }

    public void WriteControl(ushort value, uint cycles)
    {
        Update(cycles);
        FilterMode oldFilter = _filterMode;
        _control = value;
        _gain = (GainLevelCount - (value & GainLevelMask)) * GainStep;
        _filterMode = (FilterMode)((value >> FilterSelectionShift) & FilterSelectionMask);
        if (_filterMode != oldFilter)
        {
            Array.Clear(_x);
            Array.Clear(_y);
            ConfigureFilter();
        }
        if ((value & InterruptEnableBit) == 0) SetInterrupt(false);
        if ((value & ResetControlBit) != 0)
        {
            _phase = DecoderPhase.Start;
            _sample = _samplePosition = _decoderState = 0;
            _nibbles = _silence = _count = _head = 0;
            SetInterrupt(false);
        }
    }

    public void AcknowledgeInterrupt() => SetInterrupt(false);

    private void SetInterrupt(bool value)
    {
        if (_irq == value) return;
        _irq = value;
        _interrupt(value);
    }
}
