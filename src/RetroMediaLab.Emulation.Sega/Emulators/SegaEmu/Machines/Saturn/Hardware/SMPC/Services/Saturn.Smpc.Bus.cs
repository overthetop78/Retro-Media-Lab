using RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn;

internal sealed class SaturnSmpcBus(
    Action startSlave,
    Action stopSlave,
    Action startM68k,
    Action stopM68k,
    Action resetVdp1,
    Action resetVdp2,
    Action resetScu,
    Action resetScsp,
    Action masterNmi,
    Action sendSystemManagerInterrupt,
    Action flushPort1,
    Action flushPort2,
    Action markFramePolled,
    Action<int> changeTiming,
    Action startMaster,
    Action<bool> setCdRunning,
    Action requestSystemReset,
    SmpcPortData port1,
    SmpcPortData port2) : ISmpcBus
{
    public void SetMasterCpuRunning(bool running)
    {
        if (running) startMaster();
    }
    public void SetSecondaryCpuRunning(bool running)
    {
        if (running) startSlave(); else stopSlave();
    }
    public void SetSoundCpuRunning(bool running)
    {
        if (running) startM68k(); else stopM68k();
    }
    public void SetCdBlockRunning(bool running) => setCdRunning(running);
    public void RequestSystemReset() => requestSystemReset();
    public void RequestClockChange(bool highDotClock)
    {
        resetVdp1(); resetVdp2(); resetScu(); resetScsp(); stopSlave();
        changeTiming(highDotClock ? 1 : 0);
    }
    public void RequestMasterNmi() => masterNmi();
    public void RequestSystemManagerInterrupt() => sendSystemManagerInterrupt();
    public void ReadPeripheralPort(int port, Span<byte> destination, out int length)
    {
        var source = port == 0 ? port1 : port2;
        length = Math.Clamp(source.Size, 0, Math.Min(source.Data.Length, destination.Length));
        source.Data.AsSpan(0, length).CopyTo(destination);
        if (port == 0) flushPort1();
        else flushPort2();
    }
    public void CompletePeripheralCollection() => markFramePolled();
    public SmpcPortData Port1 => port1;
    public SmpcPortData Port2 => port2;
}
