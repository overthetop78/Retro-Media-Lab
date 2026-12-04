namespace RetroMediaLab.Chips.Audio.Sega.PicoAdpcm;

public sealed partial class PicoAdpcm
{
    public bool InterruptPending => _irq;
    public ushort Status => (ushort)((_control & 0x7fff) | (_count == 0 && _phase <= Start ? 0x8000 : 0));

    public void WriteData(ushort value, uint cycles)
    {
        Update(cycles);
        Push((byte)(value >> 8));
        Push((byte)value);
    }

    public void WriteControl(ushort value, uint cycles)
    {
        Update(cycles);
        int oldFilter = _filterIndex;
        _control = value;
        _gain = (8 - (value & 7)) * 4;
        _filterIndex = (value >> 6) & 3;
        if (_filterIndex != oldFilter)
        {
            Array.Clear(_x);
            Array.Clear(_y);
            ConfigureFilter();
        }
        if ((value & 0x4000) == 0) SetInterrupt(false);
        if ((value & 0x8000) != 0)
        {
            _phase = Start;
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
