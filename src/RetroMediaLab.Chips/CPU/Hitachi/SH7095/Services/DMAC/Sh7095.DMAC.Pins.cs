using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private byte _dackChannel;
    private bool _dackActiveHigh, _inDackSignal, _fallingClockEdge, _dackSdramTail;
    // Deassert on the falling edge immediately before this rising-edge cycle; zero means no scheduled edge.
    private ulong _dackReleaseAt;

    public event Action<Sh7095DmaSignal>? DackChanged;

    public bool ReadDackPin(int channel)
    {
        if ((uint)channel >= 2) throw new ArgumentOutOfRangeException(nameof(channel));
        return _dackChannel == channel + 1 && (_dackReleaseAt == 0 || Ticks < _dackReleaseAt) ? _dackActiveHigh : (Io32(0x18c + channel * 16) & 0x80) == 0;
    }

    private bool AcknowledgesCurrentDmaBeat()
    {
        var type = _busTransaction.Type;
        return type is Sh7095BusCycleType.DmaSingleRead or Sh7095BusCycleType.DmaSingleWrite
            || type == Sh7095BusCycleType.DmaRead && (_dmaTransaction.Control & 0x100) == 0
            || type == Sh7095BusCycleType.DmaWrite && (_dmaTransaction.Control & 0x100) != 0;
    }

    private bool StartDackAddress()
    {
        if (!AcknowledgesCurrentDmaBeat() || _dackChannel != 0) return true;
        uint generation = _signalGeneration;
        _dackChannel = (byte)(_dmaTransaction.Channel + 1);
        _dackActiveHigh = (_dmaTransaction.Control & 0x80) != 0;
        PublishDack(_dackChannel - 1, _dackActiveHigh, false);
        return generation == _signalGeneration;
    }

    private void StartDackBeat()
    {
        if (!AcknowledgesCurrentDmaBeat() && !_dackSdramTail) return;
        _dackReleaseAt = _busTransaction.NextEvent;
        StartDackAddress();
    }

    private void StartDackSdramTail()
    {
        if (!AcknowledgesCurrentDmaBeat() || _busTransaction.Aborted || _pendingBusReset != 0) return;
        _dackSdramTail = true; _dackReleaseAt = 0;
        StartDackAddress();
    }

    private void EndDackBeat(bool publish = true)
    {
        int channel = _dackChannel - 1; bool high = !_dackActiveHigh;
        _dackChannel = 0; _dackReleaseAt = 0; _dackSdramTail = false;
        if (publish) PublishDack(channel, high, true);
    }

    private void ResetDackPins()
    {
        if (_dackReleaseAt != 0 && _dackReleaseAt <= Ticks) { EndDackBeat(false); return; }
        if (_dackChannel == 0) { _dackReleaseAt = 0; _dackSdramTail = false; return; }
        int channel = _dackChannel - 1; bool high = !_dackActiveHigh;
        _dackChannel = 0; _dackReleaseAt = 0; _dackSdramTail = false;
        PublishDack(channel, high, _fallingClockEdge);
    }

    private void PublishDack(int channel, bool high, bool falling)
    {
        if (DackChanged is null) return;
        bool previous = _inDackSignal;
        _inDackSignal = true;
        try { DackChanged?.Invoke(new(channel, high, Ticks, falling)); }
        finally
        {
            _inDackSignal = previous;
            if (!previous && !_fallingClockEdge && !_executingCpu && !_inDma && !_processingPhysicalBus && _cpuTransition != CpuTransition.None)
                CompleteCpuTransition();
        }
    }
}
