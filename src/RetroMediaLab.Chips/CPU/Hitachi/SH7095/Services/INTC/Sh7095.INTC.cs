using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void UpdateInterrupt()
    {
        int level = _nmiPending ? 16 : _externalLevel, vector = _nmiPending ? 11 : _externalVector;
        bool external = !_nmiPending && _externalLevel != 0;
        void Consider(int candidate, int irqVector) { if (candidate > level) { level = candidate; vector = irqVector & Sh7095Constants.InterruptVectorMask; external = false; } }
        if (_ubcPending && level < 16) { level = 15; vector = 12; external = false; }
        // VCRC high = capture, VCRC low = compare A/B, VCRD high = overflow.
        // 0x65 is the SCI transmit-end vector, not an FRT vector.
        // Equal-priority sources retain this hardware ordering (manual table 5.4).
        if ((_io[0x10b] & 3) == 3) Consider(_io[0xe2] >> 4, _io[0x10f]);
        int dmaPriority = _io[0xe2] & 15;
        if (dmaPriority > level)
        {
            if ((_io[0x18f] & 6) == 6) Consider(dmaPriority, _io[0x1a3]);
            else if ((_io[0x19f] & 6) == 6) Consider(dmaPriority, _io[0x1ab]);
        }
        if ((_io[0x80] & 0x80) != 0) Consider(_io[0xe3] >> 4, _io[0xe4]);
        if ((_io[0x1f3] & 0xc0) == 0xc0) Consider(_io[0xe3] >> 4, _io[0xe5]);
        int sciControl = _io[Sh7095Constants.SerialControlRegister];
        int sciStatus = _io[Sh7095Constants.SerialStatusRegister];
        int sciPriority = _io[0x60] >> 4;
        if ((sciControl & 0x40) != 0)
        {
            if ((sciStatus & Sh7095Constants.SerialErrors) != 0) Consider(sciPriority, _io[0x62]);
            if ((sciStatus & Sh7095Constants.SerialReceiveFull) != 0) Consider(sciPriority, _io[0x63]);
        }
        if ((sciControl & sciStatus & 0x80) != 0) Consider(sciPriority, _io[0x64]);
        if ((sciControl & sciStatus & 0x04) != 0) Consider(sciPriority, _io[0x65]);
        int frtPending = _io[0x11] & _io[0x10] & 0x8e;
        if (frtPending != 0)
        {
            int frtVector = (frtPending & 0x80) != 0 ? _io[0x66]
                : (frtPending & 0x0c) != 0 ? _io[0x67] : _io[0x68];
            Consider(_io[0x60] & 15, frtVector);
        }
        _selectedExternalInterrupt = external;
        Cpu.SetInterrupt(level, vector);
        if (_powerState == Enums.Sh7095PowerState.Sleep && !Cpu.Sleeping) _powerState = Enums.Sh7095PowerState.Running;
    }
}
