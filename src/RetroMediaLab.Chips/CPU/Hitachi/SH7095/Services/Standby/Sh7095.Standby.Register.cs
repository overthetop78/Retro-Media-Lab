namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void WriteStandbyControl(byte value)
    {
        byte previous = _io[0x91]; value &= 0xdf;
        if ((_io[0x80] & 0x20) != 0) value = (byte)((value & 0x7f) | (previous & 0x80));
        if (previous == value) return;
        _io[0x91] = value;
        if (((value & ~previous) & 0x10) != 0) WriteDmaOperation(Io32(0x1b0) & ~1u);
        uint generation = _signalGeneration;
        if (((value & ~previous) & 2) != 0) ResetStoppedTimer();
        if (generation != _signalGeneration) return;
        if (((value & ~previous) & 1) != 0) ResetStoppedSerial();
        if (generation == _signalGeneration) UpdateInterrupt();
    }
}
