using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void UpdateInterrupt()
    {
        int level = _externalLevel, vector = _externalVector;
        void Consider(int candidate, int irqVector) { if (candidate > level) { level = candidate; vector = irqVector & C.InterruptVectorMask; } }
        // VCRC high = capture, VCRC low = compare A/B, VCRD high = overflow.
        // 0x65 is the SCI transmit-end vector, not an FRT vector.
        if ((_io[0x11] & _io[0x10] & 0x8e) != 0) Consider(_io[0x60] & 15, (_io[0x11] & 0x80) != 0 ? _io[0x66] : (_io[0x11] & 0x0c) != 0 ? _io[0x67] : _io[0x68]);
        for (int channel = 0; channel < 2; channel++) if ((Io32(0x18c + channel * 16) & 6) == 6) Consider(_io[0xe2] & 15, (int)Io32(0x1a0 + channel * 8));
        if ((_io[0x80] & 0x80) != 0) Consider(_io[0xe3] >> 4, _io[0xe4]);
        if ((_io[4] & _io[2] & 0xc0) != 0) Consider(_io[0x60] >> 4, (_io[4] & 0x40) != 0 ? _io[0x63] : _io[0x64]);
        if ((_io[0x10b] & 3) == 3) Consider(_io[0xe2] >> 4, (int)Io32(0x10c));
        Cpu.SetInterrupt(level, vector);
    }
}
