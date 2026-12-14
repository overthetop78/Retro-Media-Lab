using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Network.Rockwell.R6785;
using RetroMediaLab.Network.Interfaces;
using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Modem;
internal sealed partial class DreamcastModem
{
    public int ClockFrequency => _host.ClockFrequency;
    public ulong NowTicks => _host.NowTicks;

    private ulong NowNanoseconds() => NowTicks * (NanosecondsPerSecond / (ulong)ClockFrequency);
    public void RequestCallback(int ticks) => _host.Request(_schedulerId, ticks);
    public void Initialize()
    {
        if (_schedulerId < 0)
            _schedulerId = _host.Register(Advance);
    }

    public void Terminate()
    {
        try
        {
            Reset();
        }
        finally
        {
            if (_schedulerId >= 0)
            {
                _host.Unregister(_schedulerId);
                _schedulerId = -1;
            }
        }
    }

    private int Advance()
    {
        var previous = _chip.OperatingState;
        int next = _chip.Advance();
        if (previous == R6785OperatingState.EndDsp && _chip.OperatingState == R6785OperatingState.Normal)
            _resetRegister = 0;
        return next;
    }
}
